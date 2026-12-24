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
    /// <summary>Reads and writes the three text tables, and runs C15.</summary>
    internal static class TextFiles
    {
        public static readonly string[] Tables = { "story.csv", "file.csv", "ui.csv" };
        public static readonly string[] Framings = { "accuse", "explain", "record" };

        public static string Folder => Path.Combine(ContentFiles.FindProject(), "Assets", "Data", "Text");

        /// <summary>The rows of each table. A table that does not exist yet is empty.</summary>
        public static Dictionary<string, List<TextRow>> ReadAll() => Tables.ToDictionary(t => t, t =>
        {
            var path = Path.Combine(Folder, t);
            return File.Exists(path) ? TextTable.Read(t, File.ReadAllText(path)) : new List<TextRow>();
        });

        public static TextTable Load() => TextTable.Load(ReadAll().Select(p => (p.Key, TextTable.Write(p.Value))));

        /// <summary>Writes a table only if it changed. With a byte order mark, so that spreadsheets read the Cyrillic correctly.</summary>
        public static bool Write(string table, IEnumerable<TextRow> rows)
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, table);
            var text = TextTable.Write(rows);
            if (File.Exists(path) && File.ReadAllText(path) == text) return false;
            File.WriteAllText(path, text, new UTF8Encoding(true));
            return true;
        }

        /// <summary>Every text the game asks for besides the story: three sentences and a reminder per observation, and names.</summary>
        public static List<string> FileIds(GameContent c) =>
            c.Observations.Keys.SelectMany(o => Framings.Append("seen").Select(f => "file." + o + "." + f)).ToList();

        public static List<string> UiIds(IReadOnlyList<GameContent> campaigns)
        {
            var c = campaigns[0];
            return c.People.Keys.Select(id => "person." + id)
                .Concat(c.Activities.Values.SelectMany(a => a.With).Distinct().Select(StagePlan.NoteOf))
                .Concat(c.Places.Keys.Select(id => "place." + id))
                .Concat(campaigns.SelectMany(x => x.Days).Select(d => "day." + d.Id).Distinct())
                .Concat(c.Terms.Keys.Select(id => "term." + id))
                .Concat(UiText.All)
                .Concat(campaigns.SelectMany(StagePlan.SpotNames).Distinct())
                .Concat(LayoutIds())
                .Distinct().ToList();
        }

        /// <summary>A text in a UXML file that starts with # is the id of a row in ui.csv.</summary>
        private static IEnumerable<string> LayoutIds()
        {
            var folder = Path.Combine(ContentFiles.FindProject(), "Assets", "UI");
            if (!Directory.Exists(folder)) return new string[0];
            return Directory.GetFiles(folder, "*.uxml", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "text=\"#([^\"]+)\"").Cast<Match>()).Select(m => m.Groups[1].Value).Distinct().ToList();
        }

        public static List<string> AllIds(IReadOnlyList<GameContent> campaigns, InkScan scan) =>
            scan.Texts.Select(t => t.Id).Concat(FileIds(campaigns[0])).Concat(UiIds(campaigns)).ToList();

        /// <summary>C15. Returns the number of errors. Unfinished text is only an error in a release.</summary>
        public static int Check(IReadOnlyList<GameContent> campaigns, InkScan scan, bool release)
        {
            TextTable table;
            try { table = Load(); }
            catch (ContentException e) { return Report.Error("C15", e.Message); }

            var problems = new List<Problem>();
            foreach (var file in scan.Texts.Where(t => t.Draft == null).Select(t => t.File).Distinct())
                problems.Add(new Problem("C15", release, file + " has no // draft: ru or // draft: en line, so its text is not copied to story.csv"));

            var behind = scan.Texts.Where(t => t.Draft != null && Drafted(table, t) != t.Text).ToList();
            if (behind.Count > 0)
                problems.Add(new Problem("C15", release, $"story.csv is behind the Ink files in {behind.Count} lines, starting with '{behind[0].Id}'. "
                    + "Run: dotnet run --project Tools/Check -- text"));

            var old = table.Rows.Values.Where(r => TextTable.HasOldSpelling(r.Ru)).ToList();
            problems.AddRange(old.Select(r => new Problem("C15", true, "'" + r.Id + "' uses the old spelling (ѣ, і, ѳ, ѵ or a final ъ). The game uses modern spelling only")));

            var ids = AllIds(campaigns, scan);
            var noRu = ids.Where(id => table.Get(id, GameLanguage.Ru) == null).ToList();
            var noEn = ids.Where(id => table.Get(id, GameLanguage.En) == null).ToList();
            var open = ids.Where(id => !table.Rows.TryGetValue(id, out var r) || !r.IsApproved).ToList();
            if (release)
            {
                problems.AddRange(noRu.Select(id => new Problem("C15", true, "'" + id + "' has no Russian text")));
                problems.AddRange(noEn.Select(id => new Problem("C15", true, "'" + id + "' has no English text")));
                problems.AddRange(open.Select(id => new Problem("C15", true, "'" + id + "' is not approved")));
            }

            var errors = Report.Print(problems);
            Console.WriteLine($"Text: {ids.Count} texts. Missing in Russian: {noRu.Count}. Missing in English: {noEn.Count}. Not approved: {open.Count}.");
            return errors;
        }

        public static string Drafted(TextTable table, InkText t) =>
            table.Rows.TryGetValue(t.Id, out var row) ? (t.Draft == "ru" ? row.Ru : row.En) : null;
    }
}
