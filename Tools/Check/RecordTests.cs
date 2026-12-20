using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Check
{
    /// <summary>Tests for what reaches 1919: the pages, the question, the reading, the charges and the journal.</summary>
    internal static class RecordTests
    {
        // ---- The tiny world ----
        // Two children and two servants are enough to test every question.

        private static readonly GameContent World = new GameContent(
            "test",
            new[] { Day("one"), Day("two"), Day("three") },
            Map(new[]
            {
                Person("nicholas", PersonGroup.Nicholas),
                Person("maria", PersonGroup.Child),
                Person("olga", PersonGroup.Child),
                Person("trupp", PersonGroup.Servant),
                Person("demidova", PersonGroup.Servant),
                Person("senka", PersonGroup.Other),
                Person("lidin", PersonGroup.Other)
            }, x => x.Id),
            new Dictionary<string, FlagDef>(),
            new Dictionary<string, DecisionDef>(),
            Map(new[] { new ChargeDef("war"), new ChargeDef("escape", true) }, x => x.Id),
            Map(new[]
            {
                new ObservationDef("maria_asks", "one", new[] { "maria" }),
                new ObservationDef("olga_reads", "one", new[] { "olga" }),
                new ObservationDef("trupp_waits", "one", new[] { "trupp" }),
                new ObservationDef("demidova_works", "one", new[] { "demidova" }),
                new ObservationDef("senka_jokes", "one", new[] { "senka" }),
                new ObservationDef("war_1", "one", new[] { "nicholas" }, "war"),
                new ObservationDef("war_2", "one", new[] { "nicholas" }, "war"),
                new ObservationDef("war_3", "one", new[] { "nicholas" }, "war"),
                new ObservationDef("letter", "one", new[] { "nicholas" }, "escape")
            }, x => x.Id),
            Map(new[]
            {
                new ActivityDef("orders", "hall", "table", "k") { With = new[] { "lidin" } },
                new ActivityDef("cards", "hall", "table", "k") { With = new[] { "maria", "lidin" } },
                new ActivityDef("window", "hall", "window", "k")
            }, x => x.Id),
            new Dictionary<string, PlaceDef>(),
            Map(new[] { new TermDef("cheka", "one"), new TermDef("headquarters", "two") }, x => x.Id));

        private static readonly FileEntry[] Entries = { E("maria_asks", Framing.Record) };

        public static void Run()
        {
            WhichPagesSurvive();
            WhichQuestion();
            WhatHeReads();
            WhatWasWritten();
            TheCharges();
            TheJournal();
        }

        // The six cases of the first table in section 7 of the data model
        private static void WhichPagesSurvive()
        {
            // The File was not burned
            foreach (var fate in new[] { null, "delivered", "hidden", "named" })
            {
                var name = fate ?? "undecided";
                var kept = Record(fate, Page()).Pages.Single();
                Test.Is(kept.Source == PageSource.Original && !kept.WasTorn && kept.Entries.Count == 1, name + ": an untorn page survives");
                var copy = Record(fate, Page(torn: true, copied: true)).Pages.Single();
                Test.Is(copy.Source == PageSource.LidinCopy && copy.WasTorn && copy.Entries.Count == 1, name + ": Lidin's copy of a torn page survives");
                var stub = Record(fate, Page(torn: true)).Pages.Single();
                Test.Is(stub.Source == PageSource.TornStub && stub.WasTorn && stub.Entries.Count == 0, name + ": a torn page with no copy is an empty stub");
            }
            Test.Is(Record(null, Page(copied: true)).Pages.Single().Source == PageSource.Original, "the original is used even when there is a copy");

            // The File was burned
            var saved = Record("burned", Page(copied: true)).Pages.Single();
            Test.Is(saved.Source == PageSource.LidinCopy && !saved.WasTorn, "burned: Lidin's copy survives");
            Test.Is(Record("burned", Page(torn: true, copied: true)).Pages.Single().WasTorn, "burned: Lidin's copy of a torn page survives, marked as torn");
            Test.Is(Record("burned", Page(), Page(torn: true)).Pages.Count == 0, "burned: pages with no copy are gone");
        }

        private static void WhichQuestion()
        {
            Test.Is(Asks() == Question.TheChildren, "an empty File: he asks about the children");
            Test.Is(Asks("war_1", "trupp_waits", "senka_jokes") == Question.TheChildren, "no child: he asks about the children");
            Test.Is(Asks("maria_asks") == Question.OneChild, "one child missing: he asks about that child");
            Test.Is(Asks("maria_asks", "trupp_waits", "demidova_works") == Question.OneChild, "a missing child comes before a missing servant");
            Test.Is(Asks("maria_asks", "olga_reads") == Question.TheServants, "all children: he asks about the servants");
            Test.Is(Asks("maria_asks", "olga_reads", "trupp_waits") == Question.TheServants, "one servant missing: he still asks about the servants");
            Test.Is(Asks("maria_asks", "olga_reads", "trupp_waits", "demidova_works") == Question.Everyone, "everyone is there");

            Test.Is(Record(null, Page(torn: true)).Question == Question.TheChildren, "a child on a lost page was never mentioned");
            Test.Is(Record("named").Question == Question.TheChildren, "adding the names at the end does not count");
        }

        private static void WhatHeReads()
        {
            var none = Written().Reading;
            Test.Is(none.Harsh == null && none.Child == null && none.Third == null, "an empty File: nothing to read");

            var all = Written(E("letter", Framing.Record), E("war_1", Framing.Accuse), E("war_2", Framing.Accuse),
                E("maria_asks", Framing.Record), E("olga_reads", Framing.Explain), E("senka_jokes", Framing.Record)).Reading;
            Test.Is(all.Harsh.Observation == "war_1", "he reads the first accusation of Nicholas");
            Test.Is(all.Child.Observation == "olga_reads", "he reads the last entry about a child");
            Test.Is(all.Third.Observation == "letter", "he reads what rests on the forged letters");

            Test.Is(Written(E("maria_asks", Framing.Explain), E("olga_reads", Framing.Accuse)).Reading.Child.Observation == "maria_asks",
                "he prefers an entry that does not accuse the child");
            Test.Is(Written(E("olga_reads", Framing.Accuse)).Reading.Child.Observation == "olga_reads", "if children were only accused, he reads that");

            var noChild = Written(E("war_1", Framing.Accuse), E("war_2", Framing.Record), E("senka_jokes", Framing.Record)).Reading;
            Test.Is(noChild.Child == null, "no child: he turns to an empty line");
            Test.Is(noChild.Third.Observation == "senka_jokes", "without forged evidence, the third is the last one left");

            Test.Is(Written(E("war_1", Framing.Explain)).Reading.Harsh == null, "an explanation is not harsh");
            var forgedHarsh = Written(E("letter", Framing.Accuse)).Reading;
            Test.Is(forgedHarsh.Harsh.Observation == "letter" && forgedHarsh.Third == null, "he never reads the same entry twice");
        }

        private static void WhatWasWritten()
        {
            var record = Written(E("maria_asks", Framing.Explain), E("war_1", Framing.Accuse));
            Test.Is(record.Names("maria") && !record.Names("olga"), "Names knows who is in the File");
            Test.Is(record.Wrote("war_1") == Framing.Accuse && record.Wrote("maria_asks") == Framing.Explain, "Wrote knows how it was put");
            Test.Is(record.Wrote("war_2") == null, "Wrote knows what is not there");
        }

        private static void TheCharges()
        {
            Test.Is(War() == ChargeStrength.Empty, "no evidence");
            Test.Is(War(E("war_1", Framing.Explain), E("war_2", Framing.Explain), E("war_3", Framing.Explain)) == ChargeStrength.Empty, "explanations prove nothing");
            Test.Is(War(E("war_1", Framing.Record)) == ChargeStrength.Weak, "one fact is weak");
            Test.Is(War(E("war_1", Framing.Accuse)) == ChargeStrength.Weak, "one accusation is weak");
            Test.Is(War(E("war_1", Framing.Record), E("war_2", Framing.Record)) == ChargeStrength.Weak, "two facts are weak");
            Test.Is(War(E("war_1", Framing.Record), E("war_2", Framing.Record), E("war_3", Framing.Record)) == ChargeStrength.Stands, "three facts stand");
            Test.Is(War(E("war_1", Framing.Accuse), E("war_2", Framing.Record)) == ChargeStrength.Stands, "an accusation and a fact stand");
            Test.Is(War(E("letter", Framing.Accuse), E("maria_asks", Framing.Accuse)) == ChargeStrength.Empty, "other entries do not count");

            var quoted = Charges.Quoted(new[] { E("war_1", Framing.Explain), E("war_2", Framing.Record), E("letter", Framing.Accuse), E("war_3", Framing.Accuse) }, "war", World);
            Test.Is(string.Join(" ", quoted.Select(e => e.Observation)) == "war_2 war_3", "the indictment quotes what supports the charge, in order");

            var state = State(null, Page(), Page(torn: true, copied: true));
            Test.Is(Charges.InFile(state).Count == 1, "a torn page no longer supports a charge while the File is written");
        }

        private static void TheJournal()
        {
            var state = new GameState { Day = "one", Done = new[] { "orders", "cards", "window" } };
            Test.Is(string.Join(" ", Journal.PeopleMet(state, World)) == "lidin maria", "the journal lists each person once, in the order met");
            Test.Is(Journal.Terms(state, World).Single() == "cheka", "words from later days are not listed yet");
            Test.Is(Journal.Terms(state with { Day = "three" }, World).Count == 2, "words from earlier days stay");
        }

        // ---- Helpers ----

        private static FileEntry E(string observation, Framing framing) => new FileEntry(observation, framing);

        private static FilePage Page(bool torn = false, bool copied = false) =>
            new FilePage("one", Entries) { Sealed = true, Torn = torn, Copied = copied };

        private static GameState State(string fate, params FilePage[] pages) => new GameState
        {
            Day = "three",
            Pages = pages,
            Decisions = fate == null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["file"] = fate }
        };

        private static SurvivingRecord Record(string fate, params FilePage[] pages) => new SurvivingRecord(State(fate, pages), World);

        private static SurvivingRecord Written(params FileEntry[] entries) => Record(null, new FilePage("one", entries) { Sealed = true });

        private static Question Asks(params string[] observations) =>
            Written(observations.Select(o => E(o, Framing.Record)).ToArray()).Question;

        private static ChargeStrength War(params FileEntry[] entries) => Charges.Strength(entries, "war", World);

        private static DayDef Day(string id) => new DayDef(id, new[] { new PhaseDef(PhaseKind.CaseFile) });

        private static PersonDef Person(string id, PersonGroup group) => new PersonDef(id, group, VoiceStyle.Plain, false);

        private static Dictionary<string, T> Map<T>(IEnumerable<T> items, System.Func<T, string> id) => items.ToDictionary(id);
    }
}
