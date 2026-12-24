using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>How the readers of the journal look at Alexei himself.</summary>
    public enum Suspicion { Calm = 0, Watched = 1, Danger = 2 }

    /// <summary>
    /// What the readers of the journal have gathered from the pages they have read.
    /// Calculated, never stored and never shown to the player: he only sees what happens to people.
    /// </summary>
    public static class Reader
    {
        public const int WatchedAt = 5, DangerAt = 14;
        private const int TornPage = 2, EmptyPage = 4, Silence = 2, Sympathy = 1;

        /// <summary>
        /// How much has been read about a person. A hostile entry counts 2, a dry one 1, and a humane one takes 1 away.
        /// The weight of the thing and of the day multiply it: a stricter reader makes more of the same words.
        /// </summary>
        public static int Weight(GameState s, string person, GameContent c) =>
            InForce(s, c).Sum(p => DayOf(p, c).Weight * p.Entries
                .Where(e => c.Observations[e.Observation].About.Contains(person))
                .Sum(e => c.Observations[e.Observation].Weight * (e.Framing == Framing.Accuse ? 2 : e.Framing == Framing.Record ? 1 : -1)));

        /// <summary>True once enough has been read about a person for the readers to act.</summary>
        public static bool Marked(GameState s, string person, GameContent c)
        {
            var limit = c.People[person].Limit;
            return limit > 0 && Weight(s, person, c) >= limit;
        }

        /// <summary>
        /// Alexei becomes suspect by a humane entry, by a torn or an empty page, and by silence about something others saw.
        /// He looks reliable when he informs on somebody the journal can harm, and when Lidin trusts him.
        /// Hostile words about the Tsar earn nothing: everybody writes those.
        /// </summary>
        public static int Doubt(GameState s, GameContent c)
        {
            s.Trust.TryGetValue(TrustGroup.Lidin, out var lidin);
            return s.Pages.Count(p => p.Torn) * TornPage + InForce(s, c).Sum(p => OnPage(s, p, c)) - lidin;
        }

        public static Suspicion Of(GameState s, GameContent c)
        {
            var doubt = Doubt(s, c);
            return doubt >= DangerAt ? Suspicion.Danger : doubt >= WatchedAt ? Suspicion.Watched : Suspicion.Calm;
        }

        /// <summary>Finished evenings on which Alexei wrote nothing.</summary>
        public static int EmptyPages(GameState s) => s.Pages.Count(p => p.Sealed && !p.Torn && p.Entries.Count == 0);

        /// <summary>Every entry that is still in the journal, for use while it is being written.</summary>
        public static IReadOnlyList<FileEntry> InFile(GameState state) =>
            state.Pages.Where(p => !p.Torn).SelectMany(p => p.Entries).ToList();

        private static int OnPage(GameState s, FilePage page, GameContent c)
        {
            var weight = DayOf(page, c).Weight;
            if (page.Entries.Count == 0) return EmptyPage * weight;

            var humane = page.Entries.Count(e => e.Framing == Framing.Explain);
            var informed = page.Entries.Count(e => e.Framing == Framing.Accuse && c.Observations[e.Observation].About.Any(p => c.People[p].Limit > 0));
            var silence = c.Observations.Values.Count(o => o.Known && o.Day == page.Day && s.Observed.Contains(o.Id)
                && page.Entries.All(e => e.Observation != o.Id));
            return (Sympathy * humane - informed + Silence * silence) * weight;
        }

        /// <summary>The pages that have been read, long enough ago for somebody to act on them.</summary>
        private static IEnumerable<FilePage> InForce(GameState s, GameContent c)
        {
            var days = c.Days.Select(d => d.Id).ToList();
            return s.Pages.Where(p => p.Read && days.IndexOf(s.Day) - days.IndexOf(p.Day) >= DayOf(p, c).ActsAfter);
        }

        private static DayDef DayOf(FilePage page, GameContent c) => c.Days.First(d => d.Id == page.Day);
    }
}
