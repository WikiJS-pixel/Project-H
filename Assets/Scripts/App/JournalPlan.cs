using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{
    /// <summary>
    /// What the journal shows in the evening. The rules say what may be written; this says in what order and under which text ids.
    /// Nothing here may tell the player which sentence is which, or what a line will do. Uses no Unity types.
    /// </summary>
    public static class JournalPlan
    {
        /// <summary>In this scene Lidin shows Alexei the pencil ticks. Until then he has never seen them, and neither has the player.</summary>
        public const string TicksShownIn = "service.lidin";

        /// <summary>What Alexei noticed today and has not written yet, in the order it happened. All of it, with nothing left out or marked.</summary>
        public static IReadOnlyList<string> Unwritten(GameState s, GameContent c)
        {
            var written = Today(s).Entries.Select(e => e.Observation).ToList();
            return s.Observed.Where(o => c.Observations[o].Day == s.Day && !written.Contains(o)).ToList();
        }

        /// <summary>The page of this evening. It exists before the first line does.</summary>
        public static FilePage Today(GameState s) => s.Pages.LastOrDefault(p => p.Day == s.Day) ?? new FilePage(s.Day, Array.Empty<FileEntry>());

        /// <summary>Every page of the book, today's last.</summary>
        public static IReadOnlyList<FilePage> Pages(GameState s) => s.Pages.Where(p => p.Day != s.Day).Append(Today(s)).ToList();

        public static bool IsFull(GameState s) => Today(s).Entries.Count >= Rules.MaxEntries;

        public static bool CanTear(FilePage page, GameState s) => page.Sealed && !page.Torn && page.Day != s.Day;

        /// <summary>
        /// The three sentences carry no labels, and their order differs from one observation to the next, but is always the same for one.
        /// So nobody can learn that the first is the hostile one.
        /// </summary>
        public static IReadOnlyList<Framing> Order(string observation)
        {
            var turn = observation.Sum(ch => ch) % 3;
            return new[] { Framing.Accuse, Framing.Record, Framing.Explain }.Select((_, i) => (Framing)((i + turn) % 3)).ToList();
        }

        public static string SentenceId(string observation, Framing framing) => "file." + observation + "." + framing.ToString().ToLowerInvariant();

        /// <summary>A few neutral words that remind the player of what he saw.</summary>
        public static string ReminderId(string observation) => "file." + observation + ".seen";

        /// <summary>Whether a pencil tick stands against this line: Lidin passed it on, because it speaks against somebody the readers can reach.</summary>
        public static bool IsTicked(FilePage page, FileEntry entry, GameState s, GameContent c) =>
            (s.Done.Contains(TicksShownIn) || s.Running == TicksShownIn) && page.Read && entry.Framing != Framing.Explain
            && c.Observations[entry.Observation].About.Any(p => c.People[p].Limit > 0);
    }
}
