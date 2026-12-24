using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public enum PageSource { Original, LidinCopy, TornStub }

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

        /// <summary>
        /// Harsh: the first accusation of Nicholas.
        /// Child: the last entry about a child that does not accuse. Only if there is none, an accusation.
        /// Third: an entry about somebody outside the family and its people: a guard, a nun. Hostile first. Otherwise the last entry left.
        /// </summary>
        private Reading Choose()
        {
            var harsh = Entries.FirstOrDefault(e => e.Framing == Framing.Accuse && Group(e, PersonGroup.Nicholas));
            var children = Entries.Where(e => e != harsh && Group(e, PersonGroup.Child)).ToList();
            var child = children.LastOrDefault(e => e.Framing != Framing.Accuse) ?? children.LastOrDefault();
            var rest = Entries.Where(e => e != harsh && e != child).ToList();
            var others = rest.Where(e => Group(e, PersonGroup.Other)).ToList();
            return new Reading(harsh, child, others.LastOrDefault(e => e.Framing == Framing.Accuse) ?? others.LastOrDefault() ?? rest.LastOrDefault());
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
    }
}
