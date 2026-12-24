using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

namespace Game.Check
{
    /// <summary>Tests for the text tables, the text command and the save format.</summary>
    internal static class TextTests
    {
        private static readonly SaveJson _json = new SaveJson();
        public static void Run()
        {
            Csv();
            Tables();
            Approval();
            Spelling();
            Ids();
            Saves();
        }

        private static void Csv()
        {
            var rows = new[]
            {
                new TextRow("a.1", "maria", "Teasing, not \"flirting\".", "Вы играете?", "Do you, \"Mister\"?", ""),
                new TextRow("a.2", "", "two\nlines", " spaced ", "", "")
            };
            var csv = TextTable.Write(rows);
            Test.Is(TextTable.Read("t.csv", csv).SequenceEqual(rows), "commas, quotes, line breaks and spaces survive a round trip");
            Test.Is(TextTable.Read("t.csv", "\uFEFF" + csv.Replace("\n", "\r\n")).SequenceEqual(rows), "a byte order mark and Windows line ends are read");
            Test.Is(TextTable.Read("t.csv", csv + "\n,,,,,,\n").Count == 2, "empty rows are skipped");

            Bad("a wrong header", "id,ru,en\na,b,c\n", "first line");
            Bad("a missing column", Header + "a.1,,,ru,en\n", "line 2", "6 columns");
            Bad("an id twice", Header + "a.1,,,x,y,\na.1,,,x,y,\n", "line 3", "twice");
            Bad("an empty id", Header + ",,,x,y,\n", "line 2", "empty");
            Bad("an open quote", Header + "a.1,,\"oops,x,y,\n", "line 2", "quote");
        }

        private static void Tables()
        {
            var table = TextTable.Load(new[]
            {
                ("story.csv", Header + "a.1,maria,,Да,Yes,\na.2,,,В,,\n"),
                ("ui.csv", Header + "person.maria,,,Мария,Maria,\n")
            });
            Test.Is(table.Get("a.1", GameLanguage.En) == "Yes" && table.Get("a.1", GameLanguage.Ru) == "Да", "text is found in both languages");
            Test.Is(table.Get("a.2", GameLanguage.En) == null && table.Get("nothing", GameLanguage.Ru) == null, "missing text is null");
            Test.Is(table.Get("person.maria", GameLanguage.Ru) == "Мария", "all tables are searched");

            try
            {
                TextTable.Load(new[] { ("story.csv", Header + "a.1,,,x,y,\n"), ("ui.csv", Header + "a.1,,,x,y,\n") });
                Test.Is(false, "should be refused: the same id in two tables");
            }
            catch (ContentException e) { Test.Is(e.Message.Contains("ui.csv") && e.Message.Contains("story.csv"), "the same id in two tables names both"); }
        }

        private static void Approval()
        {
            // The example from section 9 of the data model
            const string ru = "Вы играете в карты, господин часовой?", en = "Do you play cards, Mister Sentry?";
            var print = TextTable.Fingerprint(ru, en);
            Test.Is(print == "8c491102", "the fingerprint matches the data model");
            var row = new TextRow("a", "", "", ru, en, print);
            Test.Is(row.IsApproved, "an approved line is approved");
            Test.Is(!(row with { En = en + " " }).IsApproved, "changing English ends the approval");
            Test.Is(!(row with { Ru = ru + " " }).IsApproved, "changing Russian ends the approval");
            Test.Is(!(row with { Approved = "" }).IsApproved, "an empty fingerprint is not approved");
        }

        private static void Spelling()
        {
            Test.Is(TextTable.HasOldSpelling("Вы играете въ карты?") && TextTable.HasOldSpelling("Подъѣздъ") && TextTable.HasOldSpelling("міръ"), "old letters are found");
            Test.Is(!TextTable.HasOldSpelling("Подъезд. Объявление, СЪЕЗД, Ъ"), "a ъ inside a word or alone is modern");
            Test.Is(!TextTable.HasOldSpelling("Plain text."), "other text is fine");
        }

        private static void Ids()
        {
            Test.Is(TextTool.InsertId("Hello.", "k.0010", false) == "Hello. #id:k.0010", "an id goes at the end of a line");
            Test.Is(TextTool.InsertId("Hello. #by:maria", "k.0010", false) == "Hello. #id:k.0010 #by:maria", "an id goes before other tags");
            Test.Is(TextTool.InsertId("    Hello. -> knot", "k.0010", false) == "    Hello. #id:k.0010 -> knot", "an id goes before a divert");
            Test.Is(TextTool.InsertId("Hello. // note", "k.0010", false) == "Hello. #id:k.0010 // note", "an id goes before a comment");
            Test.Is(TextTool.InsertId("- (after) Hello.", "k.0010", false) == "- (after) Hello. #id:k.0010", "an id goes after a gather");
            Test.Is(TextTool.InsertId("* [Sit.]", "k.0010", true) == "* [Sit. #id:k.0010]", "an id goes inside a choice");
            Test.Is(TextTool.InsertId("* {seen(\"x\")} [Sit. #hold] -> END", "k.0010", true) == "* {seen(\"x\")} [Sit. #id:k.0010 #hold] -> END", "an id goes before a choice's tags");
            Test.Is(TextTool.InsertId("* Sit.", "k.0010", true) == null, "a choice without brackets is left for a person");

            var scan = InkScan.Scan(new[] { World() }, new[] { ("A.ink", "// draft: ru\n=== a\nОдин. #id:a.0010 #by:maria\nДва.\n* [Три.]\n-> END\n"), ("B.ink", "=== b\nOne. #id:b.1\n-> END\n") });
            Test.Is(scan.Texts.Count == 2 && scan.Texts[0] == new InkText("a.0010", "Один.", "maria", "A.ink", "ru"), "the scan collects each text with its speaker and language");
            Test.Is(scan.Texts[1].Draft == null, "a file without a draft line has no language");
            Test.Is(string.Join(" ", scan.Missing.Select(m => m.Line + (m.IsChoice ? "c" : "") + m.Knot)) == "4a 5ca", "the scan finds lines without ids");
        }

        private static void Saves()
        {
            var state = new GameState
            {
                Day = "one", Phase = 2, Place = "yard", Spot = "gate", Running = "x",
                Done = new[] { "a" }, Flags = new[] { "f" }, Observed = new[] { "o" },
                Decisions = new Dictionary<string, string> { ["name"] = "grief" },
                Trust = new Dictionary<TrustGroup, int> { [TrustGroup.Family] = 2, [TrustGroup.Lidin] = -1 },
                Pages = new[] { new FilePage("one", new[] { new FileEntry("o", Framing.Explain) }) { Sealed = true, Torn = true, Copied = true } }
            };
            var json = _json.Write(new SaveFile { Campaign = "test", State = state, Choices = new[] { "k.0010" } });
            var back = _json.Read(json);
            Test.Is(_json.Same(back.State, state) && back.Choices.Single() == "k.0010" && back.Campaign == "test", "a save survives a round trip");
            Test.Is(json.Contains("\"Family\": 2") && json.Contains("\"framing\": \"Explain\""), "enums are saved by name");
            Test.Is(!_json.Same(state, state with { Spot = "door" }), "a different state saves differently");

            var version = "\"version\": " + SaveFile.CurrentVersion;
            Test.Is(json.Contains(version), "a save names its version");
            Refused("a newer save", json.Replace(version, "\"version\": " + (SaveFile.CurrentVersion + 1)), SaveProblem.Newer);
            Refused("a save of the first story", json.Replace(version, "\"version\": 1"), SaveProblem.Older);
            Refused("an old save with things that no longer exist", json.Replace(version, "\"version\": 1").Replace("\"Explain\"", "\"Charge\""), SaveProblem.Older);
            Refused("a broken save", json.Substring(0, json.Length / 2), SaveProblem.Broken);
            Refused("an empty save", "{}", SaveProblem.Broken);
            Refused("an unknown framing", json.Replace("\"Explain\"", "\"Pity\""), SaveProblem.Broken);
        }

        // ---- Helpers ----

        private const string Header = "id,by,note,ru,en,approved\n";

        private static void Bad(string what, string csv, params string[] expected)
        {
            try { TextTable.Read("t.csv", csv); Test.Is(false, "should be refused: " + what); }
            catch (ContentException e) { Test.Is(expected.All(e.Message.Contains), "should be refused: " + what + ". Message: " + e.Message); }
        }

        private static void Refused(string what, string json, SaveProblem expected)
        {
            try { _json.Read(json); Test.Is(false, "should be refused: " + what); }
            catch (SaveException e) { Test.Is(e.Problem == expected, "should be refused: " + what + ". Message: " + e.Message); }
        }

        private static GameContent World() => new GameContent("test", new DayDef[0],
            new Dictionary<string, PersonDef> { ["maria"] = new PersonDef("maria", PersonGroup.Child, VoiceStyle.Plain, true) },
            new Dictionary<string, FlagDef>(), new Dictionary<string, DecisionDef>(), 
            new Dictionary<string, ObservationDef>(), new Dictionary<string, ActivityDef>(), new Dictionary<string, PlaceDef>(), new Dictionary<string, TermDef>());
    }
}
