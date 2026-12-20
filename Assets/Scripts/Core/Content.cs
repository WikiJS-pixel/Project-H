using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum Framing { Accuse, Explain, Record }
    public enum TrustGroup { Family, Barracks, Town, Lidin }
    public enum TrustBand { Cold = 0, Neutral = 1, Warm = 2 }
    
    /// <summary>Scenes: played in order. Explore: the player walks freely until a main activity ends the phase.</summary>
    public enum PhaseKind { Scenes, Explore, CaseFile }

    public enum PersonGroup { Nicholas, Alexandra, Child, Servant, Other }
    public enum VoiceStyle { Plain, OldSpelling, NewSpelling, Handwriting }

    public sealed record PersonDef(string Id, PersonGroup Group, VoiceStyle Voice, bool Historical);

    public sealed record FlagDef(string Id, string Note);

    /// <summary>A choice the game remembers by name. It is made once. A major one needs press and hold.</summary>
    public sealed record DecisionDef(string Id, IReadOnlyList<string> Options, bool Major = false);

    /// <summary>One heading of the indictment. False means the evidence is forged.</summary>
    public sealed record ChargeDef(string Id, bool False = false);

    /// <summary>Something Alexei can write down on the evening of Day. Its texts are file.{Id}.accuse, .explain and .record.</summary>
    public sealed record ObservationDef(string Id, string Day, IReadOnlyList<string> About, string Charge = null);

    /// <summary>One background the player can walk in. Id is also the name of its Unity scene.</summary>
    public sealed record PlaceDef(string Id, IReadOnlyList<ExitDef> Exits);

    /// <summary>A door or path. The player leaves at Spot and appears at Arrive in the other place.</summary>
    public sealed record ExitDef(string To, string Spot, string Arrive, Needs Needs = null);

    /// <summary>One Ink scene, found at a Spot of a Place.</summary>
    public sealed record ActivityDef(string Id, string Place, string Spot, string Knot)
    {
        /// <summary>A main activity takes the rest of the phase. Everything else costs no time.</summary>
        public bool Main { get; init; }

        /// <summary>Can be played again. Used for short remarks. It may not change trust or make a decision.</summary>
        public bool Repeats { get; init; }

        /// <summary>Who takes part. The journal lists people from here.</summary>
        public IReadOnlyList<string> With { get; init; } = Array.Empty<string>();
        public Needs Needs { get; init; }
    }

    /// <summary>A person standing somewhere during a phase, whether or not there is anything to say to them.</summary>
    public sealed record CastDef(string Person, string Place, string Spot, string Pose = null, Needs Needs = null);

    /// <summary>A word the player can look up. It is listed in the journal from Day on.</summary>
    public sealed record TermDef(string Id, string Day);

    /// <summary>Every stated part must be true.</summary>
    public sealed record Needs
    {
        public IReadOnlyList<string> Flags { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> NotFlags { get; init; } = Array.Empty<string>();
        public IReadOnlyList<TrustGroup> Warm { get; init; } = Array.Empty<TrustGroup>();
    }

    public sealed record PhaseDef(PhaseKind Kind)
    {
        public IReadOnlyList<string> Activities { get; init; } = Array.Empty<string>();

        // Explore only
        /// <summary>Places that are open now.</summary>
        public IReadOnlyList<string> Places { get; init; } = Array.Empty<string>();
        public IReadOnlyList<CastDef> Cast { get; init; } = Array.Empty<CastDef>();

        /// <summary>Where Alexei starts. Null means he stays where he is.</summary>
        public string Place { get; init; }
        public string Spot { get; init; }
    }

    public sealed record DayDef(string Id, IReadOnlyList<PhaseDef> Phases)
    {
        /// <summary>When this day ends, Lidin copies every page that is not torn.</summary>
        public bool LidinCopies { get; init; }
    }

    /// <summary>All loaded and checked content. Days are played in list order.</summary>
    public sealed record GameContent(
        string Campaign,
        IReadOnlyList<DayDef> Days,
        IReadOnlyDictionary<string, PersonDef> People,
        IReadOnlyDictionary<string, FlagDef> Flags,
        IReadOnlyDictionary<string, DecisionDef> Decisions,
        IReadOnlyDictionary<string, ChargeDef> Charges,
        IReadOnlyDictionary<string, ObservationDef> Observations,
        IReadOnlyDictionary<string, ActivityDef> Activities,
        IReadOnlyDictionary<string, PlaceDef> Places,
        IReadOnlyDictionary<string, TermDef> Terms);
}
