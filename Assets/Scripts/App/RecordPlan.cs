using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{
    /// <summary>Book: a page of the journal itself. Copy: written out by Lidin. CopyOfTorn: the same, and the page in the book is gone. Stub: only that is left.</summary>
    public enum SheetKind { Book, Copy, CopyOfTorn, Stub }

    /// <summary>One page as it lies on a table. Only text ids.</summary>
    public sealed record Sheet(string Day, SheetKind Kind, IReadOnlyList<SheetLine> Lines)
    {
        /// <summary>The line of the last night, under the page of the last evening, or null.</summary>
        public string LastLineId { get; init; }

        /// <summary>Alexei has put his full name under it.</summary>
        public bool IsSigned { get; init; }
    }

    public sealed record SheetLine(string TextId, bool IsTicked);

    /// <summary>A line somebody points at. Line counts from 0. If it is not less than the number of lines of the sheet, it is an empty one.</summary>
    public sealed record SheetMark(int Sheet, int Line);

    /// <summary>
    /// The pages that a scene shows with #show:. Until the fate of the journal is decided they are the book itself,
    /// and afterwards whatever of it has reached 1919. Uses no Unity types.
    /// </summary>
    public static class RecordPlan
    {
        /// <summary>The words Alexei wrote on the last night, in the scene of that night.</summary>
        private static string LastLineOf(string decision) =>
            decision == "heard" ? "watch_night.0130" : decision == "truck" ? "watch_night.0150" : decision == "quiet" ? "watch_night.0170" : null;

        private const string LastLogDecision = "last_log";

        /// <summary>A page of the book as long as Alexei has it.</summary>
        public static Sheet SheetOf(FilePage page, GameState s, GameContent c) =>
            new Sheet(page.Day, page.Torn ? SheetKind.Stub : SheetKind.Book, page.Torn ? Array.Empty<SheetLine>() : Lines(page.Entries, page, s, c));

        public static IReadOnlyList<Sheet> Sheets(GameState s, GameContent c)
        {
            s.Decisions.TryGetValue(Rules.FileDecision, out var fate);
            var survived = fate == null
                ? s.Pages.Select(p => SheetOf(p, s, c)).ToList()
                : new SurvivingRecord(s, c).Pages.Select(p => new Sheet(p.Day, KindOf(p), Lines(p.Entries, p.Source == PageSource.Original ? s.Pages.First(x => x.Day == p.Day) : null, s, c))).ToList();

            var last = survived.Count - 1;
            if (fate == null || last < 0 || survived[last].Kind != SheetKind.Book) return survived;
            s.Decisions.TryGetValue(LastLogDecision, out var words);
            survived[last] = survived[last] with { LastLineId = LastLineOf(words), IsSigned = fate == "named" };
            return survived;
        }

        /// <summary>
        /// What the investigator reads: something hostile about the Tsar, something about a stranger, and last something about a child.
        /// If there is nothing about any child, he turns to an empty line instead. What else is missing he only leaves out.
        /// </summary>
        public static IReadOnlyList<SheetMark> Reading(GameState s, GameContent c)
        {
            var sheets = Sheets(s, c);
            var reading = new SurvivingRecord(s, c).Reading;
            var marks = new[] { reading.Harsh, reading.Third }.Where(e => e != null).Select(e => Find(sheets, e)).ToList();
            marks.Add(reading.Child != null ? Find(sheets, reading.Child) : Empty(sheets));
            return marks;
        }

        /// <summary>The page at which the player begins to turn them himself.</summary>
        public static int FirstSheet(GameState s, GameContent c)
        {
            var sheets = Sheets(s, c);
            if (sheets.Count == 0) return 0;
            if (s.Decisions.ContainsKey(Rules.FileDecision)) return Reading(s, c).Last().Sheet;   // his finger is still there
            var ticked = s.Running == JournalPlan.TicksShownIn ? sheets.ToList().FindIndex(p => p.Lines.Any(l => l.IsTicked)) : -1;
            return Math.Max(0, ticked);
        }

        private static SheetKind KindOf(RecordPage page) =>
            page.Source == PageSource.Original ? SheetKind.Book : page.Source == PageSource.TornStub ? SheetKind.Stub : page.WasTorn ? SheetKind.CopyOfTorn : SheetKind.Copy;

        private static IReadOnlyList<SheetLine> Lines(IReadOnlyList<FileEntry> entries, FilePage original, GameState s, GameContent c) =>
            entries.Select(e => new SheetLine(JournalPlan.SentenceId(e.Observation, e.Framing), original != null && JournalPlan.IsTicked(original, e, s, c))).ToList();

        private static SheetMark Find(IReadOnlyList<Sheet> sheets, FileEntry entry)
        {
            var id = JournalPlan.SentenceId(entry.Observation, entry.Framing);
            var sheet = sheets.ToList().FindIndex(p => p.Lines.Any(l => l.TextId == id));
            return new SheetMark(sheet, sheets[sheet].Lines.ToList().FindIndex(l => l.TextId == id));
        }

        /// <summary>The first line nobody has written on. A book that is full to the last line still has room under each page.</summary>
        private static SheetMark Empty(IReadOnlyList<Sheet> sheets)
        {
            var sheet = sheets.ToList().FindIndex(p => p.Kind != SheetKind.Stub && p.Lines.Count < Rules.MaxEntries);
            if (sheet < 0) sheet = sheets.ToList().FindIndex(p => p.Kind != SheetKind.Stub);
            return new SheetMark(Math.Max(0, sheet), sheet < 0 ? 0 : sheets[sheet].Lines.Count);
        }
    }
}
