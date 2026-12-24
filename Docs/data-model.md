# Data model and code contract

**Project:** Not Relevant to the Case / К делу не относится
**Contract version:** 2 · **Updated:** 22 December 2026
**Language level:** C# 9, .NET Standard 2.1 · **Namespaces:** `Game.Core`, `Game.Story`

Code, Ink scripts, content files and saves all follow this file. If the code and this file disagree, fix one of them in the same commit. Folders and tools are in `architecture.md`. Paths below start from `Assets`.

**Status:** the C# here compiles at this language level against the Ink source in plugin 2.0.0. A test program outside Unity has walked through and played the prototype content with it. It has not been run inside Unity yet.

## 1. Rules of the contract

| # | Rule | Why |
| --- | --- | --- |
| R1 | `GameState` is the only place for lasting facts. Ink remembers only the scene being played | Two sources of truth drift apart |
| R2 | State changes only through a `GameCommand` | Every change can be tested and replayed |
| R3 | State holds IDs, never text | The language can change at any moment, even in 1919 |
| R4 | `Game.Core` uses nothing. `Game.Story` uses only Core and Ink. Neither uses Unity | The whole game can be played in a test |
| R5 | A shipped ID is never renamed or reused | Saves and translations depend on it |
| R6 | Ink has no randomness: no `RANDOM`, no shuffles | Saves work by replaying choices |
| R7 | Nothing shown to the player mentions trust, framings, charge points or missing people | Design rule |
| R8 | Core knows places, doors and spots, but no coordinates | Art can move without touching rules or saves |

## 2. Words used here

| Word | Meaning |
| --- | --- |
| Day | One of the ten days. It has an ID, not a number |
| Phase | A part of a day: scenes in order, free exploration, or the File |
| Place | One background the player can walk in |
| Spot | A named point in a place: a door, a person, a thing to look at |
| Exit | A door or path from a spot in one place to a spot in another |
| Activity | One playable Ink scene, found at a spot. ("Scene" alone would be confused with Unity scenes) |
| Main activity | One that takes the rest of the phase. All others are free |
| Cast | People standing somewhere during a phase |
| Observation | Something Alexei could write down |
| Entry | An observation that was written, with its framing |
| Page | One evening's entries |
| Charge | A heading of the indictment |
| Decision | A choice remembered by name and made once |
| Flag | A small yes/no fact for later scenes |

In code the File (Дело) is `CaseFile`, so that nobody confuses it with `System.IO.File`.

## 3. IDs

IDs are plain strings: lowercase Latin letters, digits, underscores and dots. The check tool (section 12) proves that every ID in content and Ink exists, so the code needs no special ID types.

| Kind | Pattern | Example |
| --- | --- | --- |
| Person, place, flag, charge, decision, term | `name` | `anastasia`, `yard`, `refused_cards`, `january` |
| Day | `name` | `children` |
| Spot | `name`, unique inside its place | `woodpile`, `dining_table` |
| Activity, observation | `day.name` | `children.cards`, `children.card_lesson` |
| Ink knot | `day_name` | `children_cards` |
| Story text | `knot.NNNN` | `children_cards.0020` |
| File text | `file.<observation>.<framing>` | `file.children.card_lesson.explain` |
| Interface text | `ui.…`, `person.<id>`, `place.<id>`, `day.<id>`, `term.<id>` | `person.demidova` |

- **No day numbers.** Days get merged and moved while a story is written, and a shipped ID cannot follow them. If `children.cards` ever moves to another day, its ID stays and only its data changes.
- The hero and the Tsar's son share a first name. Use `alexei_gorin` and `tsarevich`. The ID `alexei` is forbidden.

## 4. Content

Read-only data, loaded once at startup. Writers change these files, not code.

```csharp
// Scripts/Core/Content.cs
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
    public enum VoiceStyle { Plain, Official, Handwriting }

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
```

A type that Unity is missing:

```csharp
// Scripts/Core/IsExternalInit.cs
// Unity does not ship this type, and C# 9 records need it.
// It is public so that records in the other assemblies compile too.
namespace System.Runtime.CompilerServices { public static class IsExternalInit { } }
```

### Files

JSON, camelCase names, enum names exactly as above. One file per kind in `Data/Content`. Samples from the prototype:

```json
// people.json
{ "id": "anastasia", "group": "Child", "voice": "Plain",       "historical": true }
{ "id": "lidin",     "group": "Other", "voice": "Official",    "historical": false }
{ "id": "alexei_gorin", "group": "Other", "voice": "Handwriting", "historical": false }

// charges.json
{ "id": "january" }
{ "id": "escape", "false": true }

// decisions.json
{ "id": "teacher", "options": ["priest", "factory", "mother"] }
{ "id": "file",    "options": ["delivered", "hidden", "burned", "named"], "major": true }

// observations.json
{ "id": "children.card_lesson",  "day": "children", "about": ["anastasia"] }
{ "id": "children.kitchen",      "day": "children", "about": ["kharitonov", "trupp"] }
{ "id": "children.matvei_fired", "day": "children", "about": ["nicholas"], "charge": "january" }

// activities.json
{ "id": "children.cards", "place": "upper_floor", "spot": "dining_table",
  "knot": "children_cards", "with": ["anastasia"], "main": true }
{ "id": "whitewash.senka_again", "place": "guardroom", "spot": "bunk",
  "knot": "whitewash_senka_again", "with": ["senka"], "repeats": true, "needs": { "flags": ["met_senka"] } }

// places.json
{ "id": "yard", "exits": [ { "to": "guardroom", "spot": "back_door", "arrive": "back_door" },
                           { "to": "street",    "spot": "gate",      "arrive": "house_gate" } ] }

// terms.json
{ "id": "cheka", "day": "whitewash" }
```

(Each file is an array. The comments are only for this page.)

`voice` chooses the typeface a person speaks in. The game uses modern Russian spelling only, so type alone tells the voices apart.

One day of `campaign.prototype.json`, which holds all ten:

```json
    { "id": "whitewash",
      "phases": [
        { "kind": "Scenes", "activities": ["whitewash.file"] },
        { "kind": "Explore", "place": "guardroom", "spot": "table",
          "places": ["guardroom", "upper_floor", "yard"],
          "activities": ["whitewash.rooms", "whitewash.woodpile", "whitewash.senka", "whitewash.senka_again"],
          "cast": [
            { "person":  "senka", "place":  "guardroom", "spot":  "bunk" },
            { "person":  "maria", "place":  "upper_floor", "spot":  "corridor" },
            { "person":  "demidova", "place":  "upper_floor", "spot":  "linen" },
            { "person":  "nicholas", "place":  "yard", "spot":  "woodpile", "pose":  "sawing" } ] },
        { "kind": "Explore", "place": "street", "spot": "house_gate",
          "places": ["street", "home", "agafya_room"],
          "activities": ["whitewash.mother", "whitewash.agafya"] },
        { "kind": "Explore", "place": "guardroom", "spot": "back_door",
          "places": ["guardroom"],
          "activities": ["whitewash.letter", "whitewash.workers"],
          "cast": [
            { "person":  "senka", "place":  "guardroom", "spot":  "far_table" },
            { "person":  "fyodor", "place":  "guardroom", "spot":  "stove" } ] },
        { "kind": "CaseFile" } ] }
```

### Rules for exploration

- **Main or free.** In every Explore phase at least one main activity is always open, and normally two or more, so that choosing one means losing another. Finishing one ends the phase, and the rest are lost. Free activities cost no time and can be done in any order before that.
- **Several activities may share a spot.** The first one in the phase's list that is available is offered. Put a short `repeats` remark last, so people always have something to say.
- **Doors are always possible in both directions.** Which places are open is decided by the phase, not by the door. From `yurovsky` on, no phase lists `upper_floor`.
- **Cast is separate from activities.** Trupp can stand in the corridor for a whole day with nothing to say. The player can see him and walk past.

### Rules for observations

- `Child` means the five Romanov children. `Servant` means the four who died with them: Botkin, Demidova, Kharitonov and Trupp. The code counts these groups, so nobody else may be in them. Nagorny and Leonid Sednev are `Other`.
- **One observation names one person, two at most.** If a single entry could name all five children, the investigator's question would be too easy to escape.
- An observation about a child or a servant has no charge. That gap is the theme of the game.

## 5. State

```csharp
// Scripts/Core/State.cs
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
    }

    public sealed record FileEntry(string Observation, Framing Framing);
}
```

State is never changed in place. A command returns a new `GameState`, and the old one stays valid. This is what lets a save keep the moment an activity began.

## 6. Commands

```csharp
// Scripts/Core/Commands.cs
namespace Game.Core
{
    /// <summary>The only way to change the state.</summary>
    public abstract record GameCommand;

    // Sent by screens
    public sealed record Enter(string Place) : GameCommand;
    public sealed record StartActivity(string Activity) : GameCommand;
    public sealed record FinishActivity : GameCommand;
    public sealed record WriteEntry(string Observation, Framing Framing) : GameCommand;
    public sealed record TearPage(string Day) : GameCommand;
    public sealed record Advance : GameCommand;

    // Sent by Ink
    public sealed record SetFlag(string Flag) : GameCommand;
    public sealed record AddTrust(TrustGroup Group, int Delta) : GameCommand;
    public sealed record Observe(string Observation) : GameCommand;
    public sealed record Decide(string Decision, string Option) : GameCommand;

    /// <summary>Error is null when the command was accepted. Otherwise State is the unchanged input.</summary>
    public sealed record Result(GameState State, string Error)
    {
        public bool Ok => Error == null;
    }
}
```

`Rules.Apply(state, command)` is pure: no clock, no files, no random numbers.

| Command | Accepted when | Effect |
| --- | --- | --- |
| `Enter` | During exploration, through an open door | Moves Alexei to the other side of the door |
| `StartActivity` | Nothing is running, and the activity is offered now and here | Sets `Running`, moves Alexei to its spot |
| `FinishActivity` | Something is running | Moves it to `Done`, unless it `Repeats` |
| `SetFlag` | The flag exists | Sets it. Repeating changes nothing |
| `AddTrust` | `Delta` is 1 or -1 | Keeps the value between -3 and 3 |
| `Observe` | The observation exists and belongs to today | Stores it. Repeating changes nothing |
| `Decide` | The option exists and the decision is not made yet | Stores it for good |
| `WriteEntry` | It is the File phase, the observation is from today and unwritten, the page has fewer than 3 entries, and the File's fate is undecided | Adds the entry |
| `TearPage` | It is the File phase, the page is from an earlier evening, and the File's fate is undecided | Marks it torn |
| `Advance` | The phase is finished. A File phase can always be finished | See below |

`Advance` does this, in order:

1. If leaving the File, make sure today has a page, even an empty one, and seal it.
2. If the day is over and `LidinCopies` is set, mark every untorn page as copied. In the full game this happens at the end of `letters` (Day 5).
3. Go to the next phase, the next day in the list, or the end. If the new phase has a starting place, put Alexei there.

Trust is read only as a band: -2 or less is `Cold`, 2 or more is `Warm`, anything else is `Neutral`.

`Enter` is accepted when a door leads there from the current place, the place is open in this phase, and the door's needs are met. `StartActivity` also needs Alexei to be in the right place.

### What to show now

`Rules.GetNext(state)` answers one question: what should the screen be? Unity and the test player both follow it, so they cannot disagree about the order of the game.

| `NextKind` | Show |
| --- | --- |
| `Play` | The activity in `Activities[0]`. If it is already in `Running`, continue it. Otherwise start it |
| `Explore` | The place Alexei is in. `Activities`, `Exits` and `Cast` say what is live right now |
| `WriteFile` | The File |
| `Advance` | Nothing. Send `Advance` at once |
| `End` | The credits |

### The session

`Session` holds the current state and is the only object that replaces it. Screens call `Submit` and listen to one event, `Changed(before, after)`. A rejected command is a bug: development builds stop and show the line ID, release builds log it and go on.

### The journal

Calculated from the state, never stored.

```csharp
// Scripts/Core/Journal.cs
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>What the journal shows. Calculated, never stored. It never says who is missing from the File.</summary>
    public static class Journal
    {
        public static IReadOnlyList<string> PeopleMet(GameState state, GameContent content) =>
            state.Done.SelectMany(a => content.Activities[a].With).Distinct().ToList();

        public static IReadOnlyList<string> Terms(GameState state, GameContent content)
        {
            var days = content.Days.Select(d => d.Id).ToList();
            return content.Terms.Values.Where(t => days.IndexOf(t.Day) <= days.IndexOf(state.Day)).Select(t => t.Id).ToList();
        }
    }
}
```

## 7. The surviving record

The most important calculation in the game: which pages reach 1919, and who is missing from them.

| | Page not torn | Torn, Lidin has a copy | Torn, no copy |
| --- | --- | --- | --- |
| File handed in, hidden, named or undecided | The original | The copy, marked as torn | An empty stub |
| File burned | The copy, if there is one | The copy, marked as torn | Nothing |

```csharp
// Scripts/Core/Record.cs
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
```

- The record is always calculated from the state and never saved.
- Any part of `Reading` can be null. If `Child` is null, the screen turns to an empty line of the `children` page and waits. If the children were only ever accused, he reads one of those accusations.
- Choosing `named` does not count as writing about the children. Alexei added their names when it was too late, and a writer handles it with `decision("file")`.
- The indictment on Day 7 is built from the charges that stand: each heading, then `Charges.Quoted` for it, in the order written.
- While the File is being written, the list of charges uses `Charges.Strength` with `Charges.InFile`, which leaves out torn pages: `Empty` is the bare heading, `Weak` is faint ink, `Stands` is dark.

## 8. Ink

All scenes are included by `Main.ink`. Every activity starts from a clean Ink state at its knot. Anything that must outlive the scene goes through a function.

### Functions

| Function | Kind | Returns or does |
| --- | --- | --- |
| `flag(id)` | Query | `true` or `false` |
| `seen(id)` | Query | Whether this was observed |
| `trust(group)` | Query | `COLD`, `NEUTRAL` or `WARM` |
| `decision(id)` | Query | The chosen option, or `""` |
| `question()` | Query | `"TheChildren"`, `"OneChild"`, `"TheServants"` or `"Everyone"` |
| `names(person)` | Query | Whether a surviving entry is about this person |
| `wrote(id)` | Query | `"Accuse"`, `"Explain"`, `"Record"`, or `""` if it did not survive |
| `charge(id)` | Query | `"Empty"`, `"Weak"` or `"Stands"`, from the surviving pages |
| `set_flag(id)` | Command | `SetFlag` |
| `add_trust(group, delta)` | Command | `AddTrust` |
| `observe(id)` | Command | `Observe` |
| `decide(id, option)` | Command | `Decide` |

Groups are `"Family"`, `"Barracks"`, `"Town"` and `"Lidin"`.

Ink reads ahead while it prepares text. Queries are bound with `lookaheadSafe: true` and commands with `lookaheadSafe: false`. Without this a command could run early or twice.

`Contract.ink` declares all twelve functions with fallback bodies, so a writer can play any scene in Inky. The game itself turns fallbacks off.

### Tags

| Tag | Where | Meaning |
| --- | --- | --- |
| `#id:` | Every line and choice | Text ID. The tool adds missing ones |
| `#by:` | Spoken lines | Speaker. Without it, the line is narration |
| `#pose:` | Optional | Portrait |
| `#sfx:` | Optional | Sound |
| `#go:` | Optional | `person@spot`: this person walks there. Picture only, changes no facts |
| `#play:` | Optional | A hand activity: `cards`, `saw`, `sugar`… The line waits until it ends |
| `#show:` | Optional | `reading`, `pages`, `charges`, `indictment` or `log` |
| `#hold` | Choices that make a major decision | Press and hold |

### Writing rules

1. One line is one complete sentence or thought. No variables, glue or `{a|b}` inside text. To vary a line, write two lines.
2. All choice text goes inside `[ ]`, with its tags. If Alexei says it aloud, write the spoken line separately.
3. Commands go on their own `~` line, at the start of a branch.
4. `decide` for a major decision comes directly after a `#hold` choice.

### Persuasion

There are no dice and no separate system. The scene counts what the player has already done, good and bad, and Alexei must accept the result:

```ink
~ temp points = 0
{ flag("told_matvei_about_father"):
    ~ points += 1
}
{ decision("letters") == "report":
    ~ points -= 1
}
{ points > 0: -> matvei_agrees | -> matvei_refuses }
```

### Example: an ordinary scene

```ink
// Data/Story/Children/Cards.ink
// draft: ru

=== children_cards
Вечером пост Алексея — у дверей столовой. Семья поужинала и разошлась. За столом осталась одна Анастасия, младшая дочь, с колодой карт. #id:children_cards.0010
Она раскладывает пасьянс, не глядя на руки, и проигрывает его уже в третий раз. #id:children_cards.0020
Вы играете в карты, господин часовой? #id:children_cards.0030 #by:anastasia
Не смотрите так. Мне шестнадцать лет, и мне скучно до смерти. #id:children_cards.0040 #by:anastasia
{ flag("told_maria_father"):
    Маша сказала, что у вас умер отец. Я не буду об этом спрашивать. Я хочу только играть. #id:children_cards.0050 #by:anastasia
}
* [Сесть за стол. #id:children_cards.0060]
    ~ add_trust("Family", 1)
    ~ observe("children.card_lesson")
    Одну партию. #id:children_cards.0070 #by:alexei_gorin #go:alexei_gorin@dining_chair
    Она учит его <t=bezique>безику</t> и жульничает, даже не пытаясь это скрыть. #id:children_cards.0080 #play:cards
    Папа всегда проигрывает. Он думает о другом. #id:children_cards.0090 #by:anastasia
    Вы тот, кто всё записывает? Тогда запишите, что я выиграла. #id:children_cards.0095 #by:anastasia
* {seen("whitewash.maria_asks")} [Спросить, почему она не играет с Марией. #id:children_cards.0100]
    ~ observe("children.card_lesson")
    А с Марией Николаевной вы не играете? #id:children_cards.0110 #by:alexei_gorin
    Машка поддаётся. С ней скучно. Садитесь же. #id:children_cards.0120 #by:anastasia
    Он садится. Она раздаёт карты и объясняет правила, слишком быстро, чтобы их можно было запомнить. #id:children_cards.0130 #play:cards
* [Промолчать. #id:children_cards.0140]
    ~ set_flag("refused_cards")
    Алексей смотрит мимо неё, на дверь. #id:children_cards.0150
    Как хотите. Тогда я сыграю за вас, и вы проиграете. #id:children_cards.0160 #by:anastasia
- В коридоре скрипит половица. Анастасия прячет карты под скатерть, хотя карты ей никто не запрещал. #id:children_cards.0170 #sfx:floorboard
-> END
```

### Example: the question

The code says *which* question it is. The writer decides how it sounds and which missing child comes first.

```ink
// Data/Story/Interrogation/Table.ink
// draft: ru
// День 9, февраль 1919. Откуда у следователя журнал, зависит от решения file в ночь на 17 июля.

=== interrogation_table
Февраль 1919 года. Белые взяли город в июле, через неделю после того, как в доме стало тихо. С тех пор они арестовывают всех, кто там стоял в карауле. #id:interrogation_table.0010
Алексея нашли у матери в январе. #id:interrogation_table.0020
Следователь — штатский, из окружного суда. Свежий воротничок, усталые глаза, а перед ним на столе — караульный журнал. #id:interrogation_table.0030
{ decision("file"):
- "hidden":
    Это нашли у вашей матери под тюфяком, вместе с портретом государя. Журнал Дома особого назначения. Она сказала, что это ваши письма. #id:interrogation_table.0430 #by:investigator
- "burned":
    Подлинника нет. Говорят, вы его сожгли. Но ваш комиссар был аккуратный человек: он снимал копии. Это лежало у него в столе. #id:interrogation_table.0440 #by:investigator
- "named":
    Ваш комиссар уезжал в спешке. Это лежало у него в столе. Журнал Дома особого назначения. Подписан полностью: Алексей Павлович Горин. #id:interrogation_table.0450 #by:investigator
    Редкая смелость. Или редкая глупость. #id:interrogation_table.0460 #by:investigator
- else:
    Ваш комиссар уезжал в спешке. Это лежало у него в столе. Журнал Дома особого назначения. Говорят, его вёл ваш почерк. #id:interrogation_table.0040 #by:investigator
}
Вы знаете, что случилось в том доме в июле. #id:interrogation_table.0050 #by:investigator
Это знает весь город. В ночь на семнадцатое семью и четырёх их людей свели в подвал и расстреляли. Тел так и не нашли. #id:interrogation_table.0060
Позвольте, я прочту вам немного. #id:interrogation_table.0070 #by:investigator #show:reading
Он закрывает книгу, заложив страницу пальцем. #id:interrogation_table.0080
{ decision("file") != "burned":
    { decision("last_log"):
    - "heard":
        А последняя строка — ваша. «В нижнем этаже стреляли». Из всего караула это записали только вы. #id:interrogation_table.0470 #by:investigator
    - "truck":
        Последняя строка: грузовик въехал, грузовик выехал. Вы были точны. Как часовщик. #id:interrogation_table.0480 #by:investigator
    - "quiet":
        А последняя строка — «происшествий нет». В ту самую ночь. #id:interrogation_table.0490 #by:investigator
    }
}
{ question():
- "TheChildren":
    Журнал поведения арестованных, который вёл аккуратный человек. А дети? Где в нём дети? #id:interrogation_table.0090 #by:investigator
- "OneChild":
    -> one_child ->
- "TheServants":
    По той лестнице спустились одиннадцать человек. Четверо из них не были Романовыми. Ваш журнал должен был касаться каждого. #id:interrogation_table.0100 #by:investigator
- "Everyone":
    Вы написали о каждом из них. Значит, вы их видели. Когда вы поняли, что будет? #id:interrogation_table.0110 #by:investigator
}
* [Перелистать страницы. #id:interrogation_table.0120]
    Алексей сам листает страницы, одну за другой. #id:interrogation_table.0130 #show:pages
* [Промолчать. #id:interrogation_table.0140]
    Следователь долго не нарушает молчания. #id:interrogation_table.0150
* [Сказать, что это не относилось к делу. #id:interrogation_table.0160]
    Это к делу не относилось. #id:interrogation_table.0170 #by:alexei_gorin
    Чьи это слова? Думаю, не ваши. #id:interrogation_table.0180 #by:investigator
- { wrote("children.card_lesson") == "Explain":
    Здесь вы пишете, что девочке было скучно и страшно. Это единственная строка в книге, которой я верю вполне. #id:interrogation_table.0190 #by:investigator
}
{ wrote("children.card_lesson") == "Accuse":
    Он ещё раз, медленно, перечитывает строку о картах. #id:interrogation_table.0200
}
{ charge("war") == "Stands":
    Из ваших записей о войне вышло бы обвинение. Я тоже потерял на ней брата. #id:interrogation_table.0210 #by:investigator
}
Буду с вами честен, Горин. Мне нужно написать доклад, и те, кто будет его читать, ждут простой истории. #id:interrogation_table.0220 #by:investigator
Горстка чудовищ, с именами. По возможности не русских. Это люди поймут. #id:interrogation_table.0230 #by:investigator
Дайте мне это, и сегодня же пойдёте домой к матери. #id:interrogation_table.0240 #by:investigator
* [Рассказать всё, включая то, что ты записал и что пропустил. #id:interrogation_table.0250 #hold]
    ~ decide("testimony", "truth")
    Всё. Хорошо. Тогда вы у нас погостите. #id:interrogation_table.0260 #by:investigator
    Он долго пишет и не поднимает глаз. #id:interrogation_table.0270
* [Дать ему чудовищ, которых он хочет. #id:interrogation_table.0280 #hold]
    ~ decide("testimony", "monsters")
    Благодарю. Это совершенно ясно. #id:interrogation_table.0290 #by:investigator
    Он просит Алексея продиктовать по буквам фамилию портного и записывает её заглавными. #id:interrogation_table.0300
* [Сказать, что это было необходимо. #id:interrogation_table.0310 #hold]
    ~ decide("testimony", "justified")
    Необходимо. #id:interrogation_table.0320 #by:investigator
    Он кладёт перо. #id:interrogation_table.0330
    Тогда нам больше не о чем говорить. #id:interrogation_table.0340 #by:investigator
* [Сказать, что ничего не видел. #id:interrogation_table.0350 #hold]
    ~ decide("testimony", "nothing")
    Ничего. Два месяца на посту в том доме, и ничего. #id:interrogation_table.0360 #by:investigator
    Он закрывает журнал, но не убирает с него руки. #id:interrogation_table.0370
- -> END

// Порядок решает автор. Следователь спрашивает о первом ребёнке, которого нет в журнале.
= one_child
{
- not names("maria"):
    Была третья дочь, Мария. О ней здесь ни слова. #id:interrogation_table.0380 #by:investigator
- not names("olga"):
    А старшая, Ольга? Ни строчки. #id:interrogation_table.0390 #by:investigator
- not names("tatiana"):
    Вы не упоминаете Татьяну. Говорят, она вела всё хозяйство. #id:interrogation_table.0400 #by:investigator
- not names("anastasia"):
    Младшая, Анастасия. Вы её ни разу не видели? #id:interrogation_table.0410 #by:investigator
- else:
    У мальчика было ваше имя. Вы ни разу его не записали. #id:interrogation_table.0420 #by:investigator
}
->->
```

## 9. Text

Every text has **one home**. Editing it anywhere else is an error the tool reports.

| Text | Home |
| --- | --- |
| Story lines in the language the scene was drafted in | The `.ink` file (`// draft: ru` or `// draft: en` at the top) |
| Story lines in the other language | `Data/Text/story.csv` |
| File entries, both languages | `Data/Text/file.csv` |
| Interface, names, places, dates, both languages | `Data/Text/ui.csv` |

The game reads only the tables. The tool copies the drafted language from Ink into `story.csv` on every run.

| Column | Notes |
| --- | --- |
| `id` | Never changes |
| `by` | Speaker, copied from `#by:` |
| `note` | For the other writer: tone, who is listening, what is not being said |
| `ru` | As shown. Modern spelling only: a letter of the old orthography (ѣ, і, ѳ, ѵ, a final ъ) is an error |
| `en` | As shown |
| `approved` | The first 8 characters of SHA-256 of `ru\|en` at the moment of approval. `text approve` writes it |

```csv
id,by,note,ru,en,approved
children_cards.0030,anastasia,"Teasing, not flirting. She is bored.","Вы играете в карты, господин часовой?","Do you play cards, Mister Sentry?",8c491102
```

All three tables have these columns, in this order. The tool writes them in UTF-8 with a byte order mark, so that spreadsheets show the Cyrillic correctly.

**Approval expires by itself.** If anyone changes either language, the code no longer matches and the line needs approval again. A release needs every line approved. Nobody has to remember to mark anything as stale.

**File entries** are evidence, and the investigator quotes them. Both languages must state the same fact with the same framing:

| ID | ru | en |
| --- | --- | --- |
| `file.children.card_lesson.accuse` | Дочь Н. Романова развлекает караул картами. Дисциплина падает. | N. Romanov's daughter entertains the sentries with cards. Discipline is slipping. |
| `file.children.card_lesson.record` | 20:00. Столовая. А. Романова учила часового карточной игре. | 20:00. Dining room. A. Romanova taught the sentry a card game. |
| `file.children.card_lesson.explain` | Ей скучно и страшно. Она зовёт играть каждого, кто не отворачивается. | She is bored and frightened. She invites anyone who does not turn away. |

### Words to look up

Some words can be opened for a short explanation, as in *Pentiment*. They are marked in the text:

`He talks about the weather at <t=headquarters>headquarters</t>.`

- The ID must exist in `terms.json`, and its text is `term.headquarters` in `ui.csv`.
- Never mark a word inside a choice. One click should not mean two things.
- The screen turns the mark into a UI Toolkit `<link>`. The journal lists the same words.

## 10. Playing a scene

`ActivityPlayer` connects Ink to the session. It knows nothing about Unity or the current language.

```csharp
public sealed record Line(string Id, string Speaker, string Pose, string Sound, string Show, string Go, string Play);
public sealed record Option(string Id, bool Hold);

public sealed class ActivityPlayer
{
    public ActivityPlayer(string storyJson, Session session);

    public GameState StartState { get; }            // the state when this activity began
    public IReadOnlyList<string> Choices { get; }   // text IDs chosen so far

    public IReadOnlyList<Line> Begin(IReadOnlyList<string> replay = null);
    public Line Next();                             // null: waiting for a choice, or finished
    public IReadOnlyList<Option> Options();         // empty: finished
    public void Choose(string id);
    public void Use(Session session);               // serve another session without reading the story again
}
```

The screen loop: `Begin`, then `Next` until it returns null, then show `Options`. If there are none, submit `FinishActivity`.

## 11. Saves

**A save is the state at the start of the current activity, plus the choices made since.** Loading starts the scene again and repeats the choices silently.

```csharp
public sealed record SaveFile
{
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;
    public string GameVersion { get; init; }
    public string Campaign { get; init; }
    public string SavedAtUtc { get; init; }
    public GameState State { get; init; }                 // at the start of the running activity
    public IReadOnlyList<string> Choices { get; init; }   // text IDs since then
}
```

```json
{
  "version": 1,
  "campaign": "prototype",
  "state": {
    "day": "children",
    "phase": 1,
    "place": "upper_floor",
    "spot": "dining_table",
    "running": "children.cards",
    "done": ["whitewash.file", "whitewash.rooms", "whitewash.agafya", "children.arrival"],
    "flags": [],
    "observed": ["whitewash.windows", "whitewash.maria_asks", "whitewash.demidova", "…"],
    "decisions": { "teacher": "priest" },
    "trust": {},
    "pages": [
      { "day": "whitewash", "sealed": true, "torn": false, "copied": false,
        "entries": [ { "observation": "whitewash.maria_asks", "framing": "Accuse" } ] }
    ]
  },
  "choices": ["children_cards.0070"]
}
```

Why not store Ink's own state?

- Ink's saved state points into the compiled script. Adding one line to a scene can break it.
- With choices stored by ID, a patch can fix and add lines freely. If a patch removes a choice the player had made, the replay stops there and the player chooses again.
- The state and the position in the scene can never disagree, because one is calculated from the other.
- A bug report is a readable file that replays the bug.

### When the game saves

| Moment | What is saved |
| --- | --- |
| Right after a choice, before the reply appears | `player.StartState` and `player.Choices` |
| When an activity ends | The current state, no choices |
| After walking through a door | Same |
| After each entry and each torn page | Same |
| When the File is closed for the night, and after every other `Advance` | Same |

A player who quits while walking comes back to the door or spot used last. A hand activity is picture only, so it starts again and changes nothing. A player who quits in the middle of a talk comes back to the last choice and sees the reply again. `Begin` returns the lines just before that choice, so the screen can show what Alexei is answering.

### Writing and loading

- Three slots, one per playthrough. No manual save.
- Write a temporary file, swap it with the real one, and keep the previous file as `.bak`. If the main file cannot be read, use the backup.
- An older `Version` is upgraded one step at a time. A newer one is refused with an explanation.
- An unknown ID in a save is an error and is never silently dropped.
- Language, volume and text options are stored separately.

JSON settings, for Newtonsoft: camelCase property names, dictionary keys left as they are, enums by name, and `ObjectCreationHandling.Replace`. `Scripts/App/SaveJson.cs` holds them. Keep one `SaveJson` and reuse it, because Newtonsoft is slow the first time it sees each type.

## 12. Checks

One command-line tool runs all of this without Unity, on every push. An error stops the build.

| # | Check | Level |
| --- | --- | --- |
| C1 | IDs are valid and unique, and every reference exists | Error |
| C2 | Ink compiles, every knot in `activities.json` exists, and no Ink uses randomness | Error |
| C3 | Every line and choice has one `#id:`, unique in the project | Error |
| C4 | Every ID and option passed to an Ink function exists | Error |
| C5 | No variables or glue in displayed text | Error |
| C6 | `decide` for a major decision follows a `#hold` choice, and a minor one does not | Error |
| C7 | Every evening leaves the player with more than 3 things to write, whatever they did that day | Error |
| C8 | Every child and every servant can be written about before the interrogation | Error |
| C9 | No observation about a child or servant has a charge, and none names more than two people | Error |
| C10 | Lidin copies at least one evening before the File's fate is decided | Error |
| C11 | Thousands of random playthroughs finish, and no command is rejected | Error |
| C12 | Every save made in C11 loads to exactly the same state | Error |
| C13 | Each of the four questions can be reached | Error in the full campaign, warning in the prototype |
| C14 | Lines that no playthrough reached | Warning |
| C15 | Every text exists and is approved in both languages, `story.csv` matches the Ink files, and no Russian text uses the old spelling | Old spelling is always an error. Missing or unapproved text is an error with `check --release`; otherwise it is counted |
| C16 | Every character in the tables exists in its font, including ё and the typographic quotes and dashes | Error |
| C17 | No ID has disappeared since the last release | Error |

| C18 | Every door has a matching door back. Every open place can be reached on foot from the start of its phase | Error |
| C19 | Every Explore phase has a main activity without needs, and every activity and cast member is in an open place | Error. Warning if there is only one main |
| C20 | Every spot used in content exists in that place's Unity scene | Error. Uses `spots.json`, see `architecture.md` |
| C21 | A `repeats` activity uses no `add_trust` and no `decide` | Error |
| C22 | Every marked word exists in `terms.json`, and none is inside a choice | Error |
| C23 | Every charge can be made to stand in some playthrough | Error in the full campaign, warning in the prototype |

C7 is tested with a hurried player who walks straight to the main activities and looks at nothing else. C7 to C9 protect the central idea. The question is fair only if the player could have written about each of these people and had a reason not to.

Text that does not fit its box can only be seen in Unity. The Editor test opens every screen with the longest line of each language.

## 13. Changing this contract

| Change | Allowed? |
| --- | --- |
| Add content, a flag, a decision, a command | Yes |
| Add an Ink function | Yes, with its fallback in `Contract.ink` |
| Add a field to the state | Yes, with a default value |
| Add or edit story lines after release | Yes |
| Rename or remove a shipped ID, enum name or state field | Only with a higher `Version` and an upgrade step |
| Change what a framing, a decision or a charge means | No. Add a new one |

## 14. Design values set here

| # | Value | Status |
| --- | --- | --- |
| A1 | The File has pages on Days 2 to 7 | My choice |
| A2 | What is not written that evening is lost | Kept from your version |
| A3 | Lidin copies at the end of Day 5 | My choice |
| A4 | A hidden File is found in full | **Confirmed by you** |
| A5 | Autosave only | **Confirmed by you** |
| A6 | The investigator asks about a missing child by name | **Confirmed by you**, now one of four questions |
| A7 | Accuse 2, record 1, explain 0. A charge stands at 3 | My guess. Tune it in the paper test |
| A8 | Trust runs from -3 to 3, with 3 bands | My choice |
| A9 | Looking around is free. Only a main activity moves time | My choice, after *Pentiment* |
| A10 | The journal lists people met, words and open places. It never hints at who is missing from the File | My choice |

## 15. What differs from the first contract

| First version | This version | Why |
| --- | --- | --- |
| Save has `Current`, `Checkpoint`, Ink state, shown lines and a content hash | One state and a list of choices | Any change to the scripts changed the hash and sent the player back to the start of the scene, even past a major decision |
| Separate `SavedState` classes copy `GameState` | `GameState` is saved as it is | The copy and its conversion code had to be kept in step by hand |
| IDs contain day numbers (`d03.cards`) | Day names | This GDD already merges days. Numbered IDs would now be wrong |
| `Id<T>` wrapper types | Plain strings, checked by the tool | The risky IDs come from Ink and JSON, where C# types cannot help |
| Four decision enums and four commands | One `Decide` command and `decisions.json` | Adding a decision no longer needs code |
| 13 event types | One `Changed(before, after)` | Screens redraw from the state |
| Trust in the "Commandant" | Trust in Lidin | The commandant changes on 4 July, and the number would pass from Avdeev to Yurovsky |
| `IsExternalInit` is internal | Public | Records in any other assembly did not compile with the internal one |
| "Stale" translations are marked by status | Approval is a fingerprint of the text | Nothing in the first version could detect the change |
| Old spelling for some voices, with a modern `ru_plain` column for accessibility | Modern spelling everywhere, one Russian column | Decided in December 2026, for readability. The check now refuses old letters |
| The prototype offers cards *or* the woodpile | Nicholas and Anastasia are still a choice, over two evenings | The GDD said both, the campaign file said one |
| `LocationDef` names a Unity scene | `PlaceDef` has doors, and its ID is the scene's name | The player walks between places |
| `PickOne` phases | `Explore` phases with main and free activities | Exploration in the style of *Pentiment* |
