using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Check
{
    /// <summary>Tests for what reaches 1919: the pages, the question, the reading, what the readers gather and the journal.</summary>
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
                new PersonDef("senka", PersonGroup.Other, VoiceStyle.Plain, false, 2),
                Person("lidin", PersonGroup.Other)
            }, x => x.Id),
            new Dictionary<string, FlagDef>(),
            new Dictionary<string, DecisionDef>(),
            Map(new[]
            {
                new ObservationDef("maria_asks", "one", new[] { "maria" }),
                new ObservationDef("olga_reads", "one", new[] { "olga" }),
                new ObservationDef("trupp_waits", "one", new[] { "trupp" }),
                new ObservationDef("demidova_works", "one", new[] { "demidova" }),
                new ObservationDef("senka_jokes", "one", new[] { "senka" }),
                new ObservationDef("war_1", "one", new[] { "nicholas" }),
                new ObservationDef("war_2", "one", new[] { "nicholas" }),
                new ObservationDef("war_3", "one", new[] { "nicholas" }),
                new ObservationDef("letter", "one", new[] { "nicholas" }, true)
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
            WhatTheReadersGather();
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
            Test.Is(all.Third.Observation == "senka_jokes", "then he reads about somebody outside the family");

            Test.Is(Written(E("maria_asks", Framing.Explain), E("olga_reads", Framing.Accuse)).Reading.Child.Observation == "maria_asks",
                "he prefers an entry that does not accuse the child");
            Test.Is(Written(E("olga_reads", Framing.Accuse)).Reading.Child.Observation == "olga_reads", "if children were only accused, he reads that");

            var noChild = Written(E("war_1", Framing.Accuse), E("war_2", Framing.Record), E("senka_jokes", Framing.Record)).Reading;
            Test.Is(noChild.Child == null, "no child: he turns to an empty line");
            Test.Is(noChild.Third.Observation == "senka_jokes", "a guard comes before what is left about the family");

            Test.Is(Written(E("war_1", Framing.Explain)).Reading.Harsh == null, "an explanation is not harsh");
            var onlyOne = Written(E("letter", Framing.Accuse)).Reading;
            Test.Is(onlyOne.Harsh.Observation == "letter" && onlyOne.Third == null, "he never reads the same entry twice");
        }

        private static void WhatWasWritten()
        {
            var record = Written(E("maria_asks", Framing.Explain), E("war_1", Framing.Accuse));
            Test.Is(record.Names("maria") && !record.Names("olga"), "Names knows who is in the File");
            Test.Is(record.Wrote("war_1") == Framing.Accuse && record.Wrote("maria_asks") == Framing.Explain, "Wrote knows how it was put");
            Test.Is(record.Wrote("war_2") == null, "Wrote knows what is not there");
        }

        private static void WhatTheReadersGather()
        {
            Test.Is(Senka(Framing.Accuse) == 2 && Senka(Framing.Record) == 1 && Senka(Framing.Explain) == -1, "a hostile entry counts 2, a dry one 1, a humane one takes 1 away");
            var hostile = Seen(E("senka_jokes", Framing.Accuse));
            Test.Is(Reader.Marked(hostile, "senka", World), "enough has been read about Senka");
            Test.Is(!Reader.Marked(Unread(E("senka_jokes", Framing.Accuse)), "senka", World), "a page nobody has read yet harms nobody");
            Test.Is(Reader.Marked(hostile with { Pages = hostile.Pages.Select(p => p with { Torn = true }).ToList() }, "senka", World), "tearing out a page that was read is too late");
            Test.Is(!Reader.Marked(Seen(E("maria_asks", Framing.Accuse)), "maria", World), "a person without a limit is never marked");

            Test.Is(Reader.Doubt(Seen(E("maria_asks", Framing.Explain)), World) == 1, "a humane entry makes Alexei a little suspect");
            Test.Is(Reader.Doubt(Seen(E("maria_asks", Framing.Accuse)), World) == 0, "hostile words about somebody the journal cannot harm earn nothing");
            Test.Is(Reader.Doubt(hostile, World) == -1, "informing on somebody it can harm makes him look reliable");
            Test.Is(Reader.Doubt(Seen(), World) == 4, "an empty page is noticed");
            Test.Is(!Reader.Marked(hostile with { Day = "one" }, "senka", World), "words have no consequences on the day they are written");
            var silent = Seen(E("maria_asks", Framing.Record)) with { Observed = new[] { "maria_asks", "letter" } };
            Test.Is(Reader.Doubt(silent, World) == 2, "silence about something everybody knows is noticed more than a kind word");
            Test.Is(Reader.Doubt(silent with { Pages = silent.Pages.Select(p => p with { Read = false }).ToList() }, World) == 0, "but only when the page is read");
            Test.Is(Reader.Doubt(State(null, Page(torn: true)), World) == 2, "a torn page is noticed at once");
            Test.Is(Reader.Doubt(silent with { Trust = new Dictionary<TrustGroup, int> { [TrustGroup.Lidin] = 1 } }, World) == 1, "Lidin's trust protects him");
            Test.Is(Reader.Of(State(null, Page(torn: true)), World) == Suspicion.Calm, "one torn page is not enough");
            Test.Is(Reader.Of(State(null, Page(torn: true), Page(torn: true), Page(torn: true)), World) == Suspicion.Watched, "three are");
            Test.Is(Reader.Of(State(null, Enumerable.Repeat(Page(torn: true), 7).ToArray()), World) == Suspicion.Danger, "seven are dangerous");

            var state = State(null, Page(), Page(torn: true, copied: true));
            Test.Is(Reader.InFile(state).Count == 1, "a torn page is no longer in the journal while it is written");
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

        private static GameState Unread(params FileEntry[] entries) => State(null, new FilePage("one", entries) { Sealed = true });
        private static GameState Seen(params FileEntry[] entries) => State(null, new FilePage("one", entries) { Sealed = true, Read = true });
        private static int Senka(Framing framing) => Reader.Weight(Seen(E("senka_jokes", framing)), "senka", World);

        private static DayDef Day(string id) => new DayDef(id, new[] { new PhaseDef(PhaseKind.CaseFile) });

        private static PersonDef Person(string id, PersonGroup group) => new PersonDef(id, group, VoiceStyle.Plain, false);

        private static Dictionary<string, T> Map<T>(IEnumerable<T> items, System.Func<T, string> id) => items.ToDictionary(id);
    }
}
