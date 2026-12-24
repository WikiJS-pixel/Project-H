using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Story;

namespace Game.Check
{
    /// <summary>Tests for ActivityPlayer: Ink reaches the rules, and any talk can be saved and loaded.</summary>
    internal static class PlayerTests
    {
        private const string Script = @"
EXTERNAL flag(id)
EXTERNAL seen(id)
EXTERNAL trust(group)
EXTERNAL decision(id)
EXTERNAL question()
EXTERNAL names(person)
EXTERNAL wrote(id)
EXTERNAL marked(person)
EXTERNAL suspicion()
EXTERNAL empty_pages()
EXTERNAL set_flag(id)
EXTERNAL add_trust(group, delta)
EXTERNAL observe(id)
EXTERNAL decide(id, option)
VAR visits = 0

=== talk
First. #id:t.1 #by:maria #pose:smile #sfx:door #show:log #go:maria@door #play:cards
~ set_flag(""key"")
Second. #id:t.2
* [Sit. #id:t.3]
    ~ add_trust(""Family"", 1)
    ~ observe(""cards"")
    You sit. #id:t.4
* [Leave. #id:t.5]
    You stand. #id:t.6
- She looks up. #id:t.7
* [Tell her. #id:t.8 #hold]
    ~ decide(""name"", ""grief"")
* [Say nothing. #id:t.9]
- The end. #id:t.10
-> END

=== ask
~ visits = visits + 1
{ visits > 1: -> broken }
{ flag(""key""): -> one | -> broken }
= one
{ not seen(""cards""): -> broken }
{ trust(""Family"") != 2: -> broken }
{ decision(""name"") != ""grief"": -> broken }
{ decision(""file"") != """": -> broken }
{ question() != ""OneChild"": -> broken }
{ not names(""maria""): -> broken }
{ wrote(""cards"") != ""Explain"": -> broken }
{ not marked(""nicholas""): -> broken }
{ marked(""maria""): -> broken }
{ suspicion() != 0: -> broken }
{ empty_pages() != 1: -> broken }
All true. #id:a.1
-> END
= broken
Broken. #id:a.2
-> END
";

        private static readonly GameContent World = new GameContent(
            "test",
            new[] { new DayDef("one", new[] { new PhaseDef(PhaseKind.Scenes) { Activities = new[] { "talk", "ask" } } }), new DayDef("two", new[] { new PhaseDef(PhaseKind.Scenes) { Activities = new[] { "ask" } } }) },
            new Dictionary<string, PersonDef>
            {
                ["nicholas"] = new PersonDef("nicholas", PersonGroup.Nicholas, VoiceStyle.Plain, true, 1),
                ["maria"] = new PersonDef("maria", PersonGroup.Child, VoiceStyle.Plain, true, 1),
                ["olga"] = new PersonDef("olga", PersonGroup.Child, VoiceStyle.Plain, true)
            },
            new Dictionary<string, FlagDef> { ["key"] = new FlagDef("key", "") },
            new Dictionary<string, DecisionDef> { ["name"] = new DecisionDef("name", new[] { "anger", "grief" }, true) },
            new Dictionary<string, ObservationDef>
            {
                ["cards"] = new ObservationDef("cards", "one", new[] { "maria" }),
                ["wood"] = new ObservationDef("wood", "one", new[] { "nicholas" })
            },
            new Dictionary<string, ActivityDef>
            {
                ["talk"] = new ActivityDef("talk", "hall", "table", "talk"),
                ["ask"] = new ActivityDef("ask", "hall", "table", "ask")
            },
            new Dictionary<string, PlaceDef>(),
            new Dictionary<string, TermDef>());

        private static string _json;

        public static void Run()
        {
            var problems = new List<Problem>();
            _json = InkFiles.Compile(Script, null, problems);
            Test.Is(_json != null, "the test script compiles: " + string.Join(" | ", problems.Select(p => p.Text)));
            if (_json == null) return;

            LinesAndChoices();
            CommandsWaitTheirTurn();
            QuestionsSeeTheState();
            SavingAnywhere();
            ARemovedChoice();
        }

        private static void LinesAndChoices()
        {
            var (session, player) = Start("talk");
            Test.Is(player.Next() == new Line("t.1", "maria", "smile", "door", "log", "maria@door", "cards"), "a line carries all its tags");
            Test.Is(player.Next() == new Line("t.2", null, null, null, null, null, null), "a line without a speaker is narration");
            Test.Is(player.Next() == null, "then the scene waits for a choice");
            Test.Is(Ids(player) == "t.3 t.5", "the choices are offered by id");
            player.Choose("t.3");
            Test.Is(player.Next().Id == "t.4" && player.Next().Id == "t.7" && player.Next() == null, "the reply follows, then the next choice");
            Test.Is(player.Options()[0].Hold && !player.Options()[1].Hold, "only a major choice needs a hold");
            player.Choose("t.8");
            Test.Is(player.Next().Id == "t.10" && player.Next() == null && player.Options().Count == 0, "the scene ends");

            var s = session.State;
            Test.Is(s.Flags.Single() == "key" && s.Trust[TrustGroup.Family] == 1 && s.Observed.Single() == "cards" && s.Decisions["name"] == "grief",
                "all four commands reach the state");
        }

        // Ink reads ahead. Without care, the flag would be set while the first line is still on screen.
        private static void CommandsWaitTheirTurn()
        {
            var (session, player) = Start("talk");
            player.Next();
            Test.Is(session.State.Flags.Count == 0, "a command does not run before its line is reached");
            player.Next();
            Test.Is(session.State.Flags.Count == 1, "a command runs when its line is reached");
        }

        private static void QuestionsSeeTheState()
        {
            var state = new GameState
            {
                Day = "two", Running = "ask",
                Flags = new[] { "key" }, Observed = new[] { "cards", "wood" },
                Trust = new Dictionary<TrustGroup, int> { [TrustGroup.Family] = 2 },
                Decisions = new Dictionary<string, string> { ["name"] = "grief" },
                Pages = new[] { new FilePage("one", new[] { new FileEntry("cards", Framing.Explain), new FileEntry("wood", Framing.Accuse) }) { Sealed = true, Read = true }, new FilePage("two", new FileEntry[0]) { Sealed = true } }
            };
            var player = new ActivityPlayer(_json, new Session(World, state));
            player.Begin();
            Test.Is(player.Next().Id == "a.1", "all eight questions answer from the state");
            player.Begin();
            Test.Is(player.Next().Id == "a.1", "every scene starts with clean Ink variables");
        }

        private static void SavingAnywhere()
        {
            foreach (var path in new[] { "", "t.3", "t.5", "t.3 t.8", "t.3 t.9", "t.5 t.8", "t.5 t.9" })
            {
                var choices = path.Split(' ').Where(c => c != "").ToList();
                var (session, player) = Start("talk");
                foreach (var c in choices) { while (player.Next() != null) { } player.Choose(c); }

                // Save, load, then play both to the end.
                var loadedSession = new Session(World, player.StartState);
                var loaded = new ActivityPlayer(_json, loadedSession);
                loaded.Begin(player.Choices.ToList());
                Test.Is(Same(session.State, loadedSession.State), "loading gives the same state after: " + path);
                Test.Is(Rest(player) == Rest(loaded), "loading continues with the same lines after: " + path);
                Test.Is(Same(session.State, loadedSession.State), "and ends in the same state after: " + path);
            }

            var again = new ActivityPlayer(_json, new Session(World, new GameState { Day = "one", Running = "talk" }));
            var before = again.Begin(new[] { "t.3", "t.9" });
            Test.Is(string.Join(" ", before.Select(l => l.Id)) == "t.4 t.7", "a returning player sees what Alexei is answering");
            Test.Is(again.Next().Id == "t.10", "and then the reply again");
        }

        private static void ARemovedChoice()
        {
            var player = new ActivityPlayer(_json, new Session(World, new GameState { Day = "one", Running = "talk" }));
            var before = player.Begin(new[] { "t.3", "gone", "t.9" });
            Test.Is(player.Choices.Single() == "t.3" && Ids(player) == "t.8 t.9", "if a patch removed a choice, the player chooses again there");
            Test.Is(before.Last().Id == "t.7", "and sees the lines that lead to it");
        }

        // ---- Helpers ----

        private static (Session, ActivityPlayer) Start(string activity)
        {
            var session = new Session(World, new GameState { Day = "one", Running = activity });
            var player = new ActivityPlayer(_json, session);
            player.Begin();
            return (session, player);
        }

        private static string Ids(ActivityPlayer player) => string.Join(" ", player.Options().Select(o => o.Id));

        /// <summary>Plays to the end, always taking the last choice, and lists what was shown.</summary>
        private static string Rest(ActivityPlayer player)
        {
            var shown = new List<string>();
            while (true)
            {
                for (var line = player.Next(); line != null; line = player.Next()) shown.Add(line.Id);
                if (player.Options().Count == 0) return string.Join(" ", shown);
                player.Choose(player.Options().Last().Id);
            }
        }

        private static bool Same(GameState a, GameState b) => Describe(a) == Describe(b);

        private static string Describe(GameState s) => string.Join("|", s.Day, s.Running, string.Join(",", s.Flags), string.Join(",", s.Observed),
            string.Join(",", s.Trust.Select(p => p.Key + "=" + p.Value)), string.Join(",", s.Decisions.Select(p => p.Key + "=" + p.Value)));
    }
}
