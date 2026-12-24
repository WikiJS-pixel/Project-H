using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Check
{
    /// <summary>
    /// Tests for Rules and Session. They use a tiny invented world instead of the real content,
    /// so that changing the story never breaks them.
    /// </summary>
    internal static class RulesTests
    {
        // ---- The tiny world ----
        // Day "one": a scene, a shift in the house, an hour in town, the File. Lidin copies at the end.
        // Day "two": one scene, and the File again.
        // The shop is open on no day. The cellar needs a key.

        private static readonly GameContent World = new GameContent(
            "test",
            new[]
            {
                new DayDef("one", new[]
                {
                    new PhaseDef(PhaseKind.Scenes) { Activities = new[] { "orders", "secret", "speech" } },
                    new PhaseDef(PhaseKind.Explore)
                    {
                        Place = "hall", Spot = "chair",
                        Places = new[] { "hall", "yard", "cellar" },
                        Activities = new[] { "cards", "wood", "look", "remark" },
                        Cast = new[]
                        {
                            new CastDef("trupp", "hall", "corner"),
                            new CastDef("maria", "hall", "window", null, new Needs { Flags = new[] { "key" } })
                        }
                    },
                    new PhaseDef(PhaseKind.Explore)
                    {
                        Place = "street", Spot = "corner",
                        Places = new[] { "street" },
                        Activities = new[] { "talk" }
                    },
                    new PhaseDef(PhaseKind.CaseFile)
                }) { LidinCopies = true },
                new DayDef("two", new[]
                {
                    new PhaseDef(PhaseKind.Scenes) { Activities = new[] { "morning" } },
                    new PhaseDef(PhaseKind.CaseFile)
                })
            },
            new Dictionary<string, PersonDef>(),
            Map(new[] { new FlagDef("key", ""), new FlagDef("rude", "") }, x => x.Id),
            Map(new[]
            {
                new DecisionDef("name", new[] { "anger", "grief" }, true),
                new DecisionDef("file", new[] { "hidden", "burned" }, true)
            }, x => x.Id),
            Map(new[]
            {
                new ObservationDef("a", "one", new[] { "maria" }),
                new ObservationDef("b", "one", new[] { "maria" }),
                new ObservationDef("c", "one", new[] { "maria" }),
                new ObservationDef("d", "one", new[] { "maria" }),
                new ObservationDef("later", "two", new[] { "maria" })
            }, x => x.Id),
            Map(new[]
            {
                new ActivityDef("orders", "hall", "table", "k"),
                new ActivityDef("secret", "hall", "table", "k") { Needs = new Needs { Flags = new[] { "key" } } },
                new ActivityDef("speech", "hall", "table", "k") { Needs = new Needs { NotFlags = new[] { "rude" } } },
                new ActivityDef("cards", "hall", "table", "k") { Main = true },
                new ActivityDef("wood", "yard", "woodpile", "k") { Main = true },
                new ActivityDef("look", "hall", "window", "k"),
                new ActivityDef("remark", "hall", "corner", "k") { Repeats = true },
                new ActivityDef("talk", "street", "corner", "k") { Main = true },
                new ActivityDef("morning", "hall", "table", "k")
            }, x => x.Id),
            Map(new[]
            {
                new PlaceDef("hall", new[]
                {
                    new ExitDef("yard", "door", "steps"),
                    new ExitDef("cellar", "hatch", "ladder", new Needs { Flags = new[] { "key" } }),
                    new ExitDef("shop", "arch", "counter")
                }),
                new PlaceDef("yard", new[] { new ExitDef("hall", "steps", "door"), new ExitDef("street", "gate", "corner") }),
                new PlaceDef("cellar", new[] { new ExitDef("hall", "ladder", "hatch") }),
                new PlaceDef("shop", new[] { new ExitDef("hall", "counter", "arch") }),
                new PlaceDef("street", new[] { new ExitDef("yard", "corner", "gate") })
            }, x => x.Id),
            new Dictionary<string, TermDef>());

        private static readonly Rules Rules = new Rules(World);

        // Four useful moments to start a test from
        private static readonly GameState Start = Rules.NewGame();
        private static readonly GameState Shift = Start with { Phase = 1, Place = "hall", Spot = "chair", Done = new[] { "orders", "speech" } };
        private static readonly GameState Evening = Start with { Phase = 3, Observed = new[] { "a", "b", "c", "d" } };
        private static readonly GameState SecondEvening = After(Evening, new Advance()) with { Phase = 1, Observed = new[] { "a", "later" } };

        public static void Run()
        {
            Facts();
            Activities();
            ScenesInOrder();
            Exploring();
            WritingTheFile();
            MovingOn();
            SessionKeepsTheState();
        }

        // 1. SetFlag, AddTrust, Observe, Decide
        private static void Facts()
        {
            Refused(Start, new SetFlag("nonsense"), "an unknown flag");
            var flagged = After(Start, new SetFlag("key"));
            Test.Is(flagged.Flags.Single() == "key", "a flag is remembered");
            Test.Is(After(flagged, new SetFlag("key")).Flags.Count == 1, "setting a flag twice changes nothing");

            Refused(Start, new AddTrust(TrustGroup.Family, 2), "a jump in trust");
            Refused(Start, new AddTrust(TrustGroup.Family, 0), "a change in trust of nothing");
            Test.Is(Rules.Band(Start, TrustGroup.Family) == TrustBand.Neutral, "trust starts neutral");
            var up = Start;
            for (var i = 0; i < 5; i++) up = After(up, new AddTrust(TrustGroup.Family, 1));
            Test.Is(up.Trust[TrustGroup.Family] == 3, "trust stops at 3");
            Test.Is(Rules.Band(up, TrustGroup.Family) == TrustBand.Warm, "high trust is warm");
            Test.Is(Rules.Band(up, TrustGroup.Town) == TrustBand.Neutral, "one group does not change another");
            var down = Start;
            for (var i = 0; i < 5; i++) down = After(down, new AddTrust(TrustGroup.Lidin, -1));
            Test.Is(down.Trust[TrustGroup.Lidin] == -3, "trust stops at -3");
            Test.Is(Rules.Band(down, TrustGroup.Lidin) == TrustBand.Cold, "low trust is cold");

            Refused(Start, new Observe("nonsense"), "an unknown observation");
            Refused(Start, new Observe("later"), "an observation from another day");
            var seen = After(Start, new Observe("a"));
            Test.Is(seen.Observed.Single() == "a", "an observation is remembered");
            Test.Is(After(seen, new Observe("a")).Observed.Count == 1, "observing twice changes nothing");

            Refused(Start, new Decide("nonsense", "anger"), "an unknown decision");
            Refused(Start, new Decide("name", "nonsense"), "an unknown option");
            var decided = After(Start, new Decide("name", "grief"));
            Test.Is(decided.Decisions["name"] == "grief", "a decision is remembered");
            Refused(decided, new Decide("name", "anger"), "changing a decision");
        }

        // 2. StartActivity, FinishActivity
        private static void Activities()
        {
            Refused(Start, new FinishActivity(), "finishing when nothing is running");
            var running = After(Start, new StartActivity("orders"));
            Test.Is(running.Running == "orders" && running.Place == "hall" && running.Spot == "table", "an activity moves Alexei to its spot");
            Refused(running, new StartActivity("speech"), "two activities at once");
            Refused(running, new Advance(), "moving on in the middle of an activity");
            var next = Rules.GetNext(running);
            Test.Is(next.Kind == NextKind.Play && next.Activities.Single() == "orders", "a running activity is the one to show");

            var done = After(running, new FinishActivity());
            Test.Is(done.Running == null && done.Done.Single() == "orders", "a finished activity is done");
            Refused(done, new StartActivity("orders"), "playing a finished activity again");

            var remark = After(After(Shift, new StartActivity("remark")), new FinishActivity());
            Test.Is(!remark.Done.Contains("remark"), "a repeating remark is never done");
            Test.Is(Rules.GetNext(remark).Activities.Contains("remark"), "a repeating remark can be heard again");
        }

        // 3. GetNext for scenes
        private static void ScenesInOrder()
        {
            Test.Is(Rules.GetNext(Start).Activities.Single() == "orders", "the first scene comes first");
            Refused(Start, new StartActivity("speech"), "skipping ahead to a later scene");
            Refused(Start, new Advance(), "moving on before the scenes are over");

            var first = Start with { Done = new[] { "orders" } };
            Test.Is(Rules.GetNext(first).Activities.Single() == "speech", "a scene whose flag is missing is skipped");
            Test.Is(Rules.GetNext(first with { Flags = new[] { "key" } }).Activities.Single() == "secret", "a scene whose flag is set is played");
            Test.Is(Rules.GetNext(first with { Flags = new[] { "rude" } }).Kind == NextKind.Advance, "a scene blocked by a flag is skipped");
            Test.Is(Rules.GetNext(Start with { Done = new[] { "orders", "speech" } }).Kind == NextKind.Advance, "when the scenes are over, time moves on");
        }

        // 4. GetNext for exploration, Enter
        private static void Exploring()
        {
            var next = Rules.GetNext(Shift);
            Test.Is(next.Kind == NextKind.Explore, "the shift can be explored");
            Test.Is(next.Exits.Single().To == "yard", "only the open door is offered");
            Test.Is(next.Cast.Single().Person == "trupp", "only people who are there are shown");

            Refused(Shift, new Enter("street"), "walking to a place with no door here");
            Refused(Shift, new Enter("shop"), "a door to a place that is closed now");
            Refused(Shift, new Enter("cellar"), "a locked door");
            var withKey = Shift with { Flags = new[] { "key" } };
            Test.Is(After(withKey, new Enter("cellar")).Place == "cellar", "the key opens the cellar");
            Test.Is(Rules.GetNext(withKey).Cast.Count == 2, "a person can depend on a flag");

            var yard = After(Shift, new Enter("yard"));
            Test.Is(yard.Place == "yard" && yard.Spot == "steps", "a door leads to its other side");
            Refused(yard, new Enter("street"), "leaving through the gate during the shift");
            Refused(Shift, new StartActivity("wood"), "an activity in another place");
            Test.Is(After(yard, new StartActivity("wood")).Running == "wood", "an activity in this place");
            Refused(After(yard, new StartActivity("wood")), new Enter("hall"), "walking out in the middle of an activity");

            Refused(Shift, new Advance(), "ending the shift without a main activity");
            var looked = After(After(Shift, new StartActivity("look")), new FinishActivity());
            Test.Is(Rules.GetNext(looked).Kind == NextKind.Explore, "looking around costs no time");
            var played = After(After(looked, new StartActivity("cards")), new FinishActivity());
            Test.Is(Rules.GetNext(played).Kind == NextKind.Advance, "a main activity ends the shift");
            Refused(played, new Enter("yard"), "walking on after the shift has ended");
        }

        // 5. WriteEntry, TearPage
        private static void WritingTheFile()
        {
            Test.Is(Rules.GetNext(Evening).Kind == NextKind.WriteFile, "in the evening the File is open");
            Refused(Shift with { Observed = new[] { "a" } }, new WriteEntry("a", Framing.Record), "writing before evening");
            Refused(Evening with { Observed = new string[0] }, new WriteEntry("a", Framing.Record), "writing something he did not see");

            var one = After(Evening, new WriteEntry("a", Framing.Accuse));
            Test.Is(one.Pages.Single().Entries.Single() == new FileEntry("a", Framing.Accuse), "an entry is written as chosen");
            Refused(one, new WriteEntry("a", Framing.Explain), "writing the same thing twice");
            var full = After(After(one, new WriteEntry("b", Framing.Record)), new WriteEntry("c", Framing.Record));
            Test.Is(full.Pages.Single().Entries.Count == 3, "three entries fit on a page");
            Refused(full, new WriteEntry("d", Framing.Record), "a fourth entry");

            Refused(one, new TearPage("one"), "tearing out today's page");
            Refused(SecondEvening, new WriteEntry("a", Framing.Record), "writing about yesterday");
            var torn = After(SecondEvening, new TearPage("one"));
            Test.Is(torn.Pages.Single().Torn, "an earlier page can be torn out");
            Refused(torn, new TearPage("one"), "tearing the same page twice");
            Refused(SecondEvening with { Phase = 0 }, new TearPage("one"), "tearing a page before evening");

            var closed = new Dictionary<string, string> { ["file"] = "hidden" };
            Refused(Evening with { Decisions = closed }, new WriteEntry("a", Framing.Record), "writing after the File's fate is decided");
            Refused(SecondEvening with { Decisions = closed }, new TearPage("one"), "tearing after the File's fate is decided");
        }

        // 6. Advance
        private static void MovingOn()
        {
            var shift = After(Start with { Done = new[] { "orders", "speech" } }, new Advance());
            Test.Is(shift.Phase == 1 && shift.Place == "hall" && shift.Spot == "chair", "a phase begins at its starting spot");

            var empty = After(Evening, new Advance());
            Test.Is(empty.Day == "two" && empty.Phase == 0, "after the File comes the next day");
            Test.Is(empty.Pages.Single().Entries.Count == 0 && empty.Pages.Single().Sealed, "an empty evening leaves an empty, sealed page");
            Test.Is(empty.Pages.Single().Copied, "Lidin copies at the end of his day");
            Test.Is(empty.Pages.Single().Read, "a page is read the next day");
            Test.Is(After(After(Evening, new WriteEntry("a", Framing.Record)), new Advance()).Pages.Single().Entries.Count == 1, "what was written stays on the page");

            var end = After(After(SecondEvening, new TearPage("one")), new Advance());
            Test.Is(end.Over && Rules.GetNext(end).Kind == NextKind.End, "after the last day the game is over");
            Test.Is(end.Pages.Count == 2 && !end.Pages[1].Copied, "Lidin does not copy on other days");
            Test.Is(end.Pages[0].Torn && end.Pages[0].Read, "tearing out a page that was read does not take it back");
            Refused(end, new SetFlag("key"), "any change after the end");

            // A page that is already torn when Lidin comes is not copied.
            var tornEarlier = Evening with { Pages = new[] { new FilePage("zero", new FileEntry[0]) { Sealed = true, Torn = true } } };
            var copied = After(tornEarlier, new Advance());
            Test.Is(!copied.Pages[0].Copied && copied.Pages[1].Copied, "Lidin copies only untorn pages");
        }

        // 7. Session
        private static void SessionKeepsTheState()
        {
            var session = new Session(World);
            GameState before = null, after = null;
            string refused = null;
            session.Changed += (b, a) => { before = b; after = a; };
            session.Rejected += why => refused = why;
            var start = session.State;

            Test.Is(session.Submit(new SetFlag("key")), "an accepted command returns true");
            Test.Is(ReferenceEquals(before, start) && ReferenceEquals(after, session.State), "Changed gets the state before and after");
            Test.Is(start.Flags.Count == 0 && session.State.Flags.Count == 1, "the old state is never changed");

            var kept = session.State;
            after = null;
            Test.Is(!session.Submit(new Enter("nowhere")), "a refused command returns false");
            Test.Is(refused != null && after == null && ReferenceEquals(kept, session.State), "a refused command only reports itself");

            Test.Is(ReferenceEquals(new Session(World, kept).State, kept), "a session can continue from a saved state");
        }

        // ---- Helpers ----

        private static GameState After(GameState state, GameCommand command)
        {
            var result = Rules.Apply(state, command);
            if (!result.Ok) Test.Is(false, "should have been accepted: " + result.Error);
            return result.State;
        }

        private static void Refused(GameState state, GameCommand command, string what)
        {
            var result = Rules.Apply(state, command);
            Test.Is(!result.Ok && ReferenceEquals(result.State, state), "should be refused: " + what);
        }

        private static Dictionary<string, T> Map<T>(IEnumerable<T> items, System.Func<T, string> id) => items.ToDictionary(id);
    }
}
