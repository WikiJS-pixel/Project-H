using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Check
{
    /// <summary>Breaks a correct script in one way at a time, and expects the right check at the right line.</summary>
    internal static class InkScanTests
    {
        private const string Good = @"// draft: en
=== cards
/* a note
   over two lines */
She shuffles. #id:cards.1
Do you play <t=durak>durak</t>? #id:cards.2 #by:maria #go:maria@table
* [Sit down. #id:cards.3]
    ~ add_trust(""Family"", 1)
    ~ observe(""one.cards"")
* (stay) {seen(""one.cards"") and trust(""Family"") == WARM} [Stay. #id:cards.4] -> END
* [Tell her. #id:cards.5 #hold]
    ~ decide(""name"", ""grief"")
* ->
- (after) The floor creaks. #id:cards.6 #sfx:floor
{ question():
- ""TheChildren"":
    And the children? #id:cards.7
- ""OneChild"":
    -> cards_end
- else:
    Then you saw them. #id:cards.8
}
{
- not names(""maria""):
    And Maria? #id:cards.9
- else: You knew her. #id:cards.10
}
{ wrote(""one.cards"") == ""Accuse"": -> cards_end | -> END }
-> cards_end
=== cards_end
{ decision(""name"") == ""anger"" and marked(""maria"") and suspicion() > 0 and flag(""key""):
    He nods. #id:cards_end.1 -> END
}
~ set_flag(""key"")
-> END
=== remark
Again? #id:remark.1 #show:pages
* [Yes. #id:remark.2]
    ~ decide(""teacher"", ""mother"")
- -> END
";

        private static readonly GameContent World = new GameContent(
            "test",
            new[]
            {
                new DayDef("one", new[] { new PhaseDef(PhaseKind.Scenes) { Activities = new[] { "one.cards", "one.remark" } } }),
                new DayDef("two", new PhaseDef[0])
            },
            new Dictionary<string, PersonDef> { ["maria"] = new PersonDef("maria", PersonGroup.Child, VoiceStyle.Plain, true, 2) },
            new Dictionary<string, FlagDef> { ["key"] = new FlagDef("key", "") },
            new Dictionary<string, DecisionDef>
            {
                ["name"] = new DecisionDef("name", new[] { "anger", "grief" }, true),
                ["teacher"] = new DecisionDef("teacher", new[] { "priest", "mother" })
            },
            new Dictionary<string, ObservationDef>
            {
                ["one.cards"] = new ObservationDef("one.cards", "one", new[] { "maria" }),
                ["two.late"] = new ObservationDef("two.late", "two", new[] { "maria" })
            },
            new Dictionary<string, ActivityDef>
            {
                ["one.cards"] = new ActivityDef("one.cards", "hall", "table", "cards") { With = new[] { "maria" } },
                ["one.remark"] = new ActivityDef("one.remark", "hall", "corner", "remark")
            },
            new Dictionary<string, PlaceDef>(),
            new Dictionary<string, TermDef> { ["durak"] = new TermDef("durak", "one") });

        public static void Run()
        {
            var problems = Scan(World, Good);
            Test.Is(problems.Count == 0, "a correct script has no problems. Found: " + string.Join(" | ", problems.Select(p => p.Text)));

            Broken("a knot that does not exist", "=== cards\n", "=== crads\n", "C2", "one.cards");
            Broken("a random number", "~ set_flag(\"key\")", "~ temp x = RANDOM(1, 2)", "C2", "line 34");
            Broken("a shuffle", "{ wrote", "{ shuffle:", "C2", "line 28");

            Broken("a line without an id", "She shuffles. #id:cards.1", "She shuffles.", "C3", "line 5", "no #id:");
            Broken("a choice without an id", "[Sit down. #id:cards.3]", "[Sit down.]", "C3", "line 7", "no #id:");
            Broken("the same id twice", "#id:cards.6", "#id:cards.1", "C3", "line 14", "line 5");
            Broken("two ids on one line", "#id:cards.1", "#id:cards.1 #id:cards.x", "C3", "line 5", "more than one");
            Broken("a capital letter in an id", "#id:cards.1", "#id:Cards.1", "C3", "line 5");
            Broken("a misspelled tag", "#by:maria", "#bye:maria", "C3", "line 6", "bye");
            Broken("a choice outside the brackets", "[Sit down. #id:cards.3]", "Sit down. #id:cards.3", "C3", "line 7", "[ ]");

            Broken("an unknown speaker", "#by:maria", "#by:marya", "C4", "line 6", "marya");
            Broken("an unknown view", "#show:pages", "#show:page", "C4", "page");
            Broken("a walk without a spot", "#go:maria@table", "#go:maria", "C4", "line 6");
            Broken("an unknown observation", "~ observe(\"one.cards\")", "~ observe(\"one.crads\")", "C4", "line 9", "one.crads");
            Broken("an observation from another day", "~ observe(\"one.cards\")", "~ observe(\"two.late\")", "C4", "line 9", "another day");
            Broken("an unknown flag", "~ set_flag(\"key\")", "~ set_flag(\"kye\")", "C4", "line 34", "kye");
            Broken("an unknown group", "~ add_trust(\"Family\", 1)", "~ add_trust(\"family\", 1)", "C4", "line 8", "family");
            Broken("a jump in trust", "(\"Family\", 1)", "(\"Family\", 2)", "C4", "line 8");
            Broken("an unknown option", "\"name\", \"grief\"", "\"name\", \"greif\"", "C4", "line 12", "greif");
            Broken("an id without quotes", "observe(\"one.cards\")", "observe(cards)", "C4", "line 9", "quotes");
            Broken("a mistake in a choice's condition", "{seen(\"one.cards\")", "{seen(\"one.card\")", "C4", "line 10", "one.card");
            Broken("a question that never has this answer", "- \"OneChild\":", "- \"OnChild\":", "C4", "line 18", "OnChild");
            Broken("a comparison with an unknown framing", "\"Accuse\"", "\"Accused\"", "C4", "line 28", "Accused");
            Broken("a comparison with an unknown option", "\"anger\"", "\"angry\"", "C4", "line 31", "angry");
            Broken("a person the journal cannot harm", "marked(\"maria\")", "marked(\"nobody\")", "C4", "line 31", "nobody");

            Broken("a variable in a text", "She shuffles.", "She shuffles {visits} times.", "C5", "line 5");
            Broken("glue in a text", "She shuffles.", "She shuffles.<>", "C5", "line 5");
            Broken("variations in a text", "She shuffles.", "She {smiles|nods}.", "C5", "line 5");
            Broken("text in a condition on one line", "-> cards_end | -> END }", "He nods. | He waits. }", "C5", "line 28");

            Broken("a major decision without a hold", "#id:cards.5 #hold", "#id:cards.5", "C6", "line 12", "name");
            Broken("a major decision after a line", "    ~ decide(\"name\"", "    Wait. #id:cards.x\n    ~ decide(\"name\"", "C6", "line 13");
            Broken("a hold for a small decision", "#id:remark.2", "#id:remark.2 #hold", "C6", "teacher");

            Broken("an unknown word to look up", "<t=durak>", "<t=duark>", "C22", "line 6", "duark");
            Broken("a word to look up that is not closed", "</t>", "", "C22", "line 6");
            Broken("a word to look up in a choice", "[Sit down.", "[Play <t=durak>durak</t>.", "C22", "line 7");

            // The same script, but Maria is not listed in the scene, and then only as somebody who may be there.
            IReadOnlyList<Problem> Cards(ActivityDef cards) =>
                Scan(World with { Activities = new Dictionary<string, ActivityDef> { [cards.Id] = cards, ["one.remark"] = World.Activities["one.remark"] } }, Good);
            var nobody = new ActivityDef("one.cards", "hall", "table", "cards");
            Test.Is(Cards(nobody).Any(p => p.Check == "C26" && p.Text.Contains("maria") && p.Text.Contains("line 6")), "should be found: somebody who speaks in a scene without being listed");
            Test.Is(Cards(nobody with { Maybe = new[] { "maria" } }).Count == 0, "somebody who is there only sometimes is listed in maybe");

            // The same script, but the remark may be repeated.
            var activities = new Dictionary<string, ActivityDef>();
            foreach (var a in World.Activities) activities[a.Key] = a.Key == "one.remark" ? a.Value with { Repeats = true } : a.Value;
            Test.Is(Scan(World with { Activities = activities }, Good).Any(p => p.Check == "C21"), "should be found: a decision in a scene that repeats");
        }

        private static void Broken(string what, string old, string changed, string check, params string[] expected)
        {
            var good = Good.Replace("\r", "");
            Test.Is(good.Contains(old), "the test text is in the script: " + old);
            var problems = Scan(World, good.Replace(old, changed));
            Test.Is(problems.Any(p => p.Check == check && expected.All(p.Text.Contains)), "should be found: " + what
                + ". Found instead: " + (problems.Count == 0 ? "nothing" : string.Join(" | ", problems.Select(p => p.Check + " " + p.Text))));
        }

        private static IReadOnlyList<Problem> Scan(GameContent world, string script) => InkScan.Run(new[] { world }, new[] { ("Test.ink", script) });
    }
}
