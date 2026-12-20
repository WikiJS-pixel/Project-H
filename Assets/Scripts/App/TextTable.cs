using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Game.App
{
    public enum GameLanguage { Ru, En }

    /// <summary>One row of a text table. Empty cells are empty strings, never null.</summary>
    public sealed record TextRow(string Id, string By, string Note, string Ru, string RuPlain, string En, string Approved)
    {
        public static TextRow Empty(string id) => new TextRow(id, "", "", "", "", "", "");

        /// <summary>Approval expires by itself when either language changes.</summary>
        public bool IsApproved => Approved.Length > 0 && Approved == TextTable.Fingerprint(Ru, RuPlain, En);

        public string Get(GameLanguage language, bool plain) =>
            language == GameLanguage.En ? En : plain && RuPlain.Length > 0 ? RuPlain : Ru;
    }

    /// <summary>
    /// The text of the game in both languages, read from story.csv, file.csv and ui.csv.
    /// Uses no Unity types, so the check tool can use it too.
    /// </summary>
    public sealed class TextTable
    {
        public static readonly string[] Columns = { "id", "by", "note", "ru", "ru_plain", "en", "approved" };

        private readonly Dictionary<string, TextRow> _rows = new Dictionary<string, TextRow>();

        public IReadOnlyDictionary<string, TextRow> Rows => _rows;

        /// <param name="files">The name and the text of each table.</param>
        public static TextTable Load(IEnumerable<(string Name, string Text)> files)
        {
            var table = new TextTable();
            var home = new Dictionary<string, string>();
            foreach (var (name, text) in files)
                foreach (var row in Read(name, text))
                {
                    if (home.TryGetValue(row.Id, out var other))
                        throw new ContentException(name + ": '" + row.Id + "' is also in " + other);
                    home.Add(row.Id, name);
                    table._rows.Add(row.Id, row);
                }
            return table;
        }

        /// <summary>The text, or null if it has not been written yet.</summary>
        public string Get(string id, GameLanguage language, bool plain = false)
        {
            if (!_rows.TryGetValue(id, out var row)) return null;
            var text = row.Get(language, plain);
            return text.Length == 0 ? null : text;
        }

        // ---- CSV ----

        public static List<TextRow> Read(string name, string csv)
        {
            var rows = new List<TextRow>();
            var records = Parse(name, csv);
            if (records.Count == 0) return rows;

            var header = records[0].Cells.Select(c => c.Trim()).ToArray();
            if (!header.SequenceEqual(Columns))
                throw new ContentException(name + ": the first line must be: " + string.Join(",", Columns));

            var seen = new HashSet<string>();
            foreach (var (line, cells) in records.Skip(1))
            {
                if (cells.All(c => c.Trim().Length == 0)) continue;
                if (cells.Count != Columns.Length)
                    throw new ContentException(name + ", line " + line + ": there should be " + Columns.Length + " columns, not " + cells.Count);
                var id = cells[0].Trim();
                if (id.Length == 0) throw new ContentException(name + ", line " + line + ": the id is empty");
                if (!seen.Add(id)) throw new ContentException(name + ", line " + line + ": '" + id + "' is there twice");
                rows.Add(new TextRow(id, cells[1].Trim(), cells[2], cells[3], cells[4], cells[5], cells[6].Trim()));
            }
            return rows;
        }

        public static string Write(IEnumerable<TextRow> rows)
        {
            var text = new StringBuilder(string.Join(",", Columns)).Append('\n');
            foreach (var r in rows)
                text.Append(string.Join(",", new[] { r.Id, r.By, r.Note, r.Ru, r.RuPlain, r.En, r.Approved }.Select(Quote))).Append('\n');
            return text.ToString();
        }

        private static string Quote(string cell) =>
            cell.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0 && cell.Trim() == cell ? cell : "\"" + cell.Replace("\"", "\"\"") + "\"";

        /// <summary>Splits CSV into records. A cell in quotes may hold commas, quotes and line breaks.</summary>
        private static List<(int Line, List<string> Cells)> Parse(string name, string csv)
        {
            var records = new List<(int, List<string>)>();
            var cells = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false, any = false;
            int line = 1, start = 1;

            for (var i = 0; i < csv.Length; i++)
            {
                var ch = csv[i];
                if (i == 0 && ch == '\uFEFF') continue;
                if (quoted)
                {
                    if (ch == '"' && i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i++; }
                    else if (ch == '"') quoted = false;
                    else if (ch == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') { }
                    else { if (ch == '\n') line++; cell.Append(ch); }
                    continue;
                }
                switch (ch)
                {
                    case '"': quoted = true; any = true; break;
                    case ',': cells.Add(cell.ToString()); cell.Clear(); any = true; break;
                    case '\r': break;
                    case '\n':
                        if (any || cell.Length > 0) { cells.Add(cell.ToString()); records.Add((start, cells)); }
                        cells = new List<string>(); cell.Clear(); any = false; line++; start = line;
                        break;
                    default: cell.Append(ch); any = true; break;
                }
            }
            if (quoted) throw new ContentException(name + ", line " + start + ": a quote is never closed");
            if (any || cell.Length > 0) { cells.Add(cell.ToString()); records.Add((start, cells)); }
            return records;
        }

        // ---- Helpers for the text tool ----

        /// <summary>The first 8 characters of SHA-256 of ru|ru_plain|en.</summary>
        public static string Fingerprint(string ru, string ruPlain, string en)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ru + "|" + ruPlain + "|" + en));
                return string.Concat(hash.Take(4).Select(b => b.ToString("x2")));
            }
        }

        /// <summary>
        /// Old Russian spelling to modern, for the mechanical cases only: ѣ, і, ѳ, ѵ and a final ъ.
        /// Endings such as -аго are left alone. A person checks the result.
        /// </summary>
        public static string PlainSpelling(string ru)
        {
            var text = ru.Replace('ѣ', 'е').Replace('Ѣ', 'Е').Replace('і', 'и').Replace('І', 'И')
                         .Replace('ѳ', 'ф').Replace('Ѳ', 'Ф').Replace('ѵ', 'и').Replace('Ѵ', 'И');
            return Regex.Replace(text, @"[ъЪ](?!\p{L})", "");
        }
    }
}
