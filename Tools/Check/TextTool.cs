using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.App;
using Game.Core;

namespace Game.Check
{
    /// <summary>
    /// The text command for writers.
    ///   text                 adds missing #id: tags, copies the drafted text into story.csv, adds empty rows, drafts ru_plain
    ///   text list            lists every text that is missing or not approved
    ///   text approve ID...   approves texts that are written in both languages. An ID ending in * means all that start so
    /// </summary>
    internal static class TextTool
    {
        public static int Run(string[] args, IReadOnlyList<GameContent> campaigns, InkScan scan)
        {
            var command = args.Length == 0 ? "update" : args[0];
            switch (command)
            {
                case "update": return Update(campaigns, scan);
                case "list": return List(campaigns, scan);
                case "approve": return Approve(args.Skip(1).ToList());
                default:
                    Console.WriteLine("Use: text, text list, or text approve ID...");
                    return 2;
            }
        }

        // ---- text ----

        private static int Update(IReadOnlyList<GameContent> campaigns, InkScan scan)
        {
            // 1. Missing ids
            if (scan.Missing.Count > 0)
            {
                AddIds(scan);
                scan = InkFiles.Scan(campaigns, InkFiles.Included(InkFiles.Root));
                var errors = Report.Print(scan.Problems);
                if (errors > 0) { Console.WriteLine("Fix these first, then run text again."); return 1; }
            }

            var tables = TextFiles.ReadAll();

            // 2. story.csv follows the Ink files
            var old = tables["story.csv"].ToDictionary(r => r.Id);
            var story = new List<TextRow>();
            int added = 0, changed = 0;
            foreach (var t in scan.Texts)
            {
                var isNew = !old.TryGetValue(t.Id, out var row);
                row = (row ?? TextRow.Empty(t.Id)) with { By = t.Speaker ?? "" };
                if (t.Draft == "ru" && row.Ru != t.Text)
                {
                    // A modern spelling that was drafted from the old text is drafted again.
                    var draftedPlain = row.RuPlain == TextTable.PlainSpelling(row.Ru);
                    row = row with { Ru = t.Text, RuPlain = draftedPlain ? "" : row.RuPlain };
                    if (!isNew) changed++;
                }
                if (t.Draft == "en" && row.En != t.Text)
                {
                    row = row with { En = t.Text };
                    if (!isNew) changed++;
                }
                if (isNew) added++;
                story.Add(row);
                old.Remove(t.Id);
            }
            story.AddRange(old.Values);

            // 3. Empty rows for the File and the names
            var file = WithRows(tables["file.csv"], TextFiles.FileIds(campaigns[0]), out var fileAdded);
            var ui = WithRows(tables["ui.csv"], TextFiles.UiIds(campaigns), out var uiAdded);

            // 4. Modern spelling
            var plain = 0;
            List<TextRow> Plain(List<TextRow> rows) => rows.Select(r =>
            {
                if (r.Ru.Length == 0 || r.RuPlain.Length > 0 || TextTable.PlainSpelling(r.Ru) == r.Ru) return r;
                plain++;
                return r with { RuPlain = TextTable.PlainSpelling(r.Ru) };
            }).ToList();
            story = Plain(story);
            file = Plain(file);
            ui = Plain(ui);

            TextFiles.Write("story.csv", story);
            TextFiles.Write("file.csv", file);
            TextFiles.Write("ui.csv", ui);

            Console.WriteLine($"story.csv: {added} lines added, {changed} changed.");
            if (old.Count > 0) Console.WriteLine($"story.csv: {old.Count} lines are no longer in any Ink file. They are kept at the end. Delete them by hand if they were never released.");
            Console.WriteLine($"file.csv: {fileAdded} rows added. ui.csv: {uiAdded} rows added.");
            if (plain > 0) Console.WriteLine($"ru_plain: {plain} lines drafted in modern spelling. A person should check them.");
            return TextFiles.Check(campaigns, InkFiles.Scan(campaigns, InkFiles.Included(InkFiles.Root)), false);
        }

        private static List<TextRow> WithRows(List<TextRow> rows, List<string> ids, out int added)
        {
            var have = rows.ToDictionary(r => r.Id);
            var result = ids.Select(id => have.TryGetValue(id, out var r) ? r : TextRow.Empty(id)).ToList();
            added = ids.Count(id => !have.ContainsKey(id));
            result.AddRange(rows.Where(r => !ids.Contains(r.Id)));
            return result;
        }

        private static void AddIds(InkScan scan)
        {
            var used = new HashSet<string>(scan.Texts.Select(t => t.Id));
            foreach (var group in scan.Missing.GroupBy(m => m.File))
            {
                var path = Path.Combine(InkFiles.Root, group.Key);
                var bytes = File.ReadAllBytes(path);
                var bom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
                var lines = File.ReadAllText(path).Split('\n');
                var count = 0;

                foreach (var missing in group.GroupBy(m => m.Line).Select(g => g.First()))
                {
                    var i = missing.Line - 1;
                    var cr = lines[i].EndsWith("\r");
                    var id = NextId(missing.Knot, used);
                    var line = InsertId(cr ? lines[i].TrimEnd('\r') : lines[i], id, missing.IsChoice);
                    if (line == null) { Console.WriteLine($"{group.Key}, line {missing.Line}: add an #id: here by hand"); continue; }
                    lines[i] = line + (cr ? "\r" : "");
                    used.Add(id);
                    count++;
                }
                File.WriteAllText(path, string.Join("\n", lines), new UTF8Encoding(bom));
                Console.WriteLine($"{group.Key}: {count} ids added.");
            }
        }

        /// <summary>knot.NNNN, ten more than the highest number the knot already uses.</summary>
        private static string NextId(string knot, HashSet<string> used)
        {
            var numbers = used.Select(id => Regex.Match(id, "^" + Regex.Escape(knot) + @"\.(\d{4})$"))
                .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).ToList();
            var n = numbers.Count == 0 ? 10 : (numbers.Max() / 10 + 1) * 10;
            while (used.Contains($"{knot}.{n:0000}")) n += 10;
            return $"{knot}.{n:0000}";
        }

        /// <summary>Puts #id: into one line of Ink, before its other tags. Returns null if it cannot tell where.</summary>
        public static string InsertId(string line, string id, bool choice)
        {
            var comment = line.IndexOf("//", StringComparison.Ordinal);
            var body = comment < 0 ? line : line.Substring(0, comment);
            var tail = comment < 0 ? "" : line.Substring(comment);
            var tag = "#id:" + id;

            if (choice)
            {
                int open = body.IndexOf('['), close = body.LastIndexOf(']');
                if (open < 0 || close < open) return null;
                var hash = body.IndexOf('#', open);
                body = hash >= 0 && hash < close
                    ? body.Insert(hash, tag + " ")
                    : body.Substring(0, close).TrimEnd() + " " + tag + body.Substring(close);
            }
            else
            {
                var hash = body.IndexOf('#');
                var divert = Regex.Match(body, @"\s*->\s*[\w.]+\s*$");
                if (hash >= 0) body = body.Insert(hash, tag + " ");
                else if (divert.Success) body = body.Substring(0, divert.Index).TrimEnd() + " " + tag + " " + body.Substring(divert.Index).TrimStart();
                else body = body.TrimEnd() + " " + tag + (tail.Length > 0 ? " " : "");
            }
            return body + tail;
        }

        // ---- text list ----

        private static int List(IReadOnlyList<GameContent> campaigns, InkScan scan)
        {
            var table = TextFiles.Load();
            var count = 0;
            foreach (var id in TextFiles.AllIds(campaigns, scan))
            {
                table.Rows.TryGetValue(id, out var row);
                var missing = new List<string>();
                if (table.Get(id, GameLanguage.Ru) == null) missing.Add("no Russian");
                if (table.Get(id, GameLanguage.En) == null) missing.Add("no English");
                if (missing.Count == 0 && row?.IsApproved != true) missing.Add(row?.Approved.Length > 0 ? "changed since it was approved" : "not approved");
                if (missing.Count == 0) continue;
                Console.WriteLine($"{id}: {string.Join(", ", missing)}");
                count++;
            }
            Console.WriteLine(count == 0 ? "Every text is written and approved." : $"{count} texts need work.");
            return 0;
        }

        // ---- text approve ----

        private static int Approve(List<string> patterns)
        {
            if (patterns.Count == 0) { Console.WriteLine("Name the ids to approve, for example: text approve children_cards.0020 file.children.*"); return 2; }
            bool Matches(string id) => patterns.Any(p => p.EndsWith("*") ? id.StartsWith(p.TrimEnd('*'), StringComparison.Ordinal) : id == p);

            int approved = 0, skipped = 0;
            foreach (var table in TextFiles.ReadAll())
            {
                var rows = table.Value.Select(r =>
                {
                    if (!Matches(r.Id) || r.IsApproved) return r;
                    if (r.Ru.Length == 0 || r.En.Length == 0) { skipped++; Console.WriteLine(r.Id + ": not approved, because it is not written in both languages"); return r; }
                    approved++;
                    return r with { Approved = TextTable.Fingerprint(r.Ru, r.RuPlain, r.En) };
                }).ToList();
                TextFiles.Write(table.Key, rows);
            }
            Console.WriteLine($"{approved} texts approved, {skipped} skipped.");
            return 0;
        }
    }
}
