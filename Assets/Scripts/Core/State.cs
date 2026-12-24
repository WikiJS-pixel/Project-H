using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Every lasting fact of one playthrough. Only IDs, never text. Never changed in place.</summary>
    public sealed record GameState
    {
        public string Day { get; init; }
        public int Phase { get; init; }
        public bool Over { get; init; }

        /// <summary>Where Alexei stands. The exact step inside a place is not a lasting fact.</summary>
        public string Place { get; init; }
        public string Spot { get; init; }

        /// <summary>The activity being played now, or null.</summary>
        public string Running { get; init; }

        public IReadOnlyList<string> Done { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Flags { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Observed { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, string> Decisions { get; init; } = new Dictionary<string, string>();

        /// <summary>From -3 to 3. Read it through Rules.Band.</summary>
        public IReadOnlyDictionary<TrustGroup, int> Trust { get; init; } = new Dictionary<TrustGroup, int>();

        /// <summary>One page per evening, in order. An evening with nothing written still leaves a page.</summary>
        public IReadOnlyList<FilePage> Pages { get; init; } = Array.Empty<FilePage>();
    }

    /// <summary>A torn page keeps its entries here, because Lidin may hold a copy.</summary>
    public sealed record FilePage(string Day, IReadOnlyList<FileEntry> Entries)
    {
        public bool Sealed { get; init; }
        public bool Torn { get; init; }
        public bool Copied { get; init; }

        /// <summary>The readers have seen this page. They do by the next day. Tearing it out later does not take the words back.</summary>
        public bool Read { get; init; }
    }

    public sealed record FileEntry(string Observation, Framing Framing);
}
