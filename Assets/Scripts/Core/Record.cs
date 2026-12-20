using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public enum PageSource { Original, LidinCopy, TornStub }
    public enum ChargeStrength { Empty, Weak, Stands }

    /// <summary>What the investigator asks, chosen by who is missing from the File.</summary>
    public enum Question { TheChildren, OneChild, TheServants, Everyone }

    /// <summary>
    /// The entries the investigator reads aloud. Any of them can be null.
    /// If Child is null, he turns to an empty line instead.
    /// </summary>
    public sealed record Reading(FileEntry Harsh, FileEntry Child, FileEntry Third);

    public sealed record RecordPage(string Day, PageSource Source, bool WasTorn, IReadOnlyList<FileEntry> Entries);

    /// <summary>Everything that reached 1919, and what it says. Built from the state, never stored.</summary>
    public sealed class SurvivingRecord
    {
        private readonly GameContent _content;

        public IReadOnlyList<RecordPage> Pages { get; }
        public IReadOnlyList<FileEntry> Entries { get; }
        public Question Question { get; }
        public Reading Reading { get; }

        public SurvivingRecord(GameState state, GameContent content)
        {
            _content = content;
            state.Decisions.TryGetValue(Rules.FileDecision, out var fate);
            var burned = fate == Rules.Burned;

            var pages = new List<RecordPage>();
            foreach (var p in state.Pages)
            {
                if (!burned && !p.Torn) pages.Add(new RecordPage(p.Day, PageSource.Original, false, p.Entries));
                else if (p.Copied) pages.Add(new RecordPage(p.Day, PageSource.LidinCopy, p.Torn, p.Entries));
                else if (!burned) pages.Add(new RecordPage(p.Day, PageSource.TornStub, true, Array.Empty<FileEntry>()));
            }
            Pages = pages;
            Entries = pages.SelectMany(p => p.Entries).ToList();
            Question = Ask();
            Reading = Choose();
        }

        public bool Names(string person) => Entries.Any(e => About(e).Contains(person));

        /// <summary>How a surviving observation was framed, or null if it is not in the record.</summary>
        public Framing? Wrote(string observation) =>
            Entries.Where(e => e.Observation == observation).Select(e => (Framing?)e.Framing).FirstOrDefault();

        public ChargeStrength Strength(string charge) => Charges.Strength(Entries, charge, _content);

        /// <summary>
        /// Harsh: the first accusation of Nicholas.
        /// Child: the last entry about a child that does not accuse. Only if there is none, an accusation.
        /// Third: something that rests on forged evidence, otherwise the last entry left.
        /// </summary>
        private Reading Choose()
        {
            var harsh = Entries.FirstOrDefault(e => e.Framing == Framing.Accuse && Group(e, PersonGroup.Nicholas));
            var children = Entries.Where(e => e != harsh && Group(e, PersonGroup.Child)).ToList();
            var child = children.LastOrDefault(e => e.Framing != Framing.Accuse) ?? children.LastOrDefault();
            var rest = Entries.Where(e => e != harsh && e != child).ToList();
            return new Reading(harsh, child, rest.FirstOrDefault(IsForged) ?? rest.LastOrDefault());
        }

        private Question Ask()
        {
            var children = _content.People.Values.Where(p => p.Group == PersonGroup.Child).ToList();
            var servants = _content.People.Values.Where(p => p.Group == PersonGroup.Servant).ToList();
            if (!children.Any(p => Names(p.Id))) return Question.TheChildren;
            if (!children.All(p => Names(p.Id))) return Question.OneChild;
            return servants.All(p => Names(p.Id)) ? Question.Everyone : Question.TheServants;
        }

        private IReadOnlyList<string> About(FileEntry e) => _content.Observations[e.Observation].About;
        private bool Group(FileEntry e, PersonGroup group) => About(e).Any(id => _content.People[id].Group == group);
        private bool IsForged(FileEntry e)
        {
            var charge = _content.Observations[e.Observation].Charge;
            return charge != null && _content.Charges[charge].False;
        }
    }

    public static class Charges
    {
        /// <summary>Every entry that is still in the File, for use while it is being written.</summary>
        public static IReadOnlyList<FileEntry> InFile(GameState state) =>
            state.Pages.Where(p => !p.Torn).SelectMany(p => p.Entries).ToList();

        /// <summary>An accusation counts 2, a bare fact 1, an explanation 0. A charge stands at 3.</summary>
        public static ChargeStrength Strength(IEnumerable<FileEntry> entries, string charge, GameContent content)
        {
            var sum = entries
                .Where(e => content.Observations[e.Observation].Charge == charge)
                .Sum(e => e.Framing == Framing.Accuse ? 2 : e.Framing == Framing.Record ? 1 : 0);
            return sum == 0 ? ChargeStrength.Empty : sum < 3 ? ChargeStrength.Weak : ChargeStrength.Stands;
        }

        /// <summary>The entries quoted under one heading of the indictment. Explanations are left out, as Lidin would.</summary>
        public static IReadOnlyList<FileEntry> Quoted(IEnumerable<FileEntry> entries, string charge, GameContent content) =>
            entries.Where(e => e.Framing != Framing.Explain && content.Observations[e.Observation].Charge == charge).ToList();
    }
}
