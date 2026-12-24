using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

namespace Game.Check
{
    /// <summary>Tests for what the game does before the first scene: reading its files, the settings, the language, jumping to a day.</summary>
    internal static class ShellTests
    {
        private const string Header = "id,by,note,ru,en,approved\n";

        public static void Run()
        {
            Words();
            KeepingSettings();
        }

        private static void Words()
        {
            var table = TextTable.Load(new[] { ("ui.csv", Header + "person.anastasia,,,Анастасия,Anastasia,\nplace.yard,,,Двор,,\n") });
            var text = new GameText(table, GameLanguage.Ru);
            var changes = 0;
            text.Changed += () => changes++;
            Test.Is(text.Get("person.anastasia") == "Анастасия", "a name in Russian");
            text.Use(GameLanguage.En);
            Test.Is(text.Get("person.anastasia") == "Anastasia" && changes == 1, "the same name after the language has changed");
            text.Use(GameLanguage.En);
            Test.Is(changes == 1, "choosing the same language again changes nothing");
            Test.Is(text.Get("place.yard") == "Двор [ru]", "a text without a translation is shown in the other language, with a mark");
            var marked = new GameText(TextTable.Load(new[] { ("ui.csv", Header + "a,,,\"Он <t=sovdep>из Совдепа</t>, <b>этот</b>\",,\n") }), GameLanguage.Ru);
            Test.Is(marked.Plain("a") == "Он из Совдепа, <b>этот</b>", "the marks around glossary words are left out, other marks stay");
            Test.Is(marked.WithLinks("a") == "Он <link=\"sovdep\"><color=#9E2A22><u>из Совдепа</u></color></link>, <b>этот</b>", "for a label the word becomes a link");
            Test.Is(marked.TermsIn("a").SequenceEqual(new[] { "sovdep" }) && text.TermsIn("person.anastasia").Count == 0, "the terms of a text are known");
            Test.Is(text.Get("place.moon") == "[place.moon]", "a text that does not exist shows its id");
        }

        private static void KeepingSettings()
        {
            var folder = Path.Combine(Path.GetTempPath(), "nrc-settings-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(folder, "settings.json");
            try
            {
                var file = new SettingsFile(path);
                Test.Is(file.Read() == new Settings() && new Settings().Language == GameLanguage.Ru, "without a file the game starts in Russian");
                file.Write(new Settings { Language = GameLanguage.En });
                Test.Is(file.Read().Language == GameLanguage.En && File.ReadAllText(path).Contains("\"En\""), "the language is remembered by name");
                foreach (var broken in new[] { "{ \"Language\":", "{ \"Language\": \"Klingon\" }", "null", "" })
                {
                    File.WriteAllText(path, broken);
                    Test.Is(file.Read() == new Settings(), "damaged settings are replaced by the usual ones: " + broken);
                }
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        /// <summary>The same with the real files.</summary>
        public static void RunOnTheGame(IReadOnlyList<GameContent> campaigns, string story)
        {
            var failed = Test.Failed;
            var data = Path.Combine(ContentFiles.FindProject(), "Assets", "Data");
            var content = Files(Path.Combine(data, "Content"), "*.json");
            var text = Files(Path.Combine(data, "Text"), "*.csv");

            foreach (var c in campaigns)
            {
                var loaded = Startup.Load(c.Campaign, content, text);
                Test.Is(loaded.Content.Days.Count == c.Days.Count && loaded.Text.Get("person.anastasia", GameLanguage.Ru) == "Анастасия", "the game starts from its files: " + c.Campaign);

                var auto = new AutoPlayer(loaded.Content, story);
                var rules = new Rules(loaded.Content);
                for (var seed = 1; seed <= 5; seed++)
                    foreach (var day in loaded.Content.Days)
                    {
                        var state = auto.PlayTo(day.Id, seed);
                        var report = StateReport.Write(state, loaded.Content, rules, seed % 2 == 0);
                        Test.Is(state.Day == day.Id && state.Phase == 0 && state.Running == null && report.Contains(day.Id), "the developer panel can jump to " + day.Id);
                    }
                foreach (var day in loaded.Content.Days)
                    for (var phase = 0; phase < day.Phases.Count; phase++)
                        for (var seed = 1; seed <= 5; seed++)
                        {
                            var state = auto.PlayTo(day.Id, seed, phase);
                            foreach (var place in day.Phases[phase].Kind == PhaseKind.Explore ? day.Phases[phase].Places : new[] { state.Place }) Talks(state with { Place = place }, loaded.Content, rules);
                            if (day.Phases[phase].Kind == PhaseKind.Explore) Stage(state, loaded.Content, rules, loaded.Text);
                        }
                foreach (var place in loaded.Content.Places.Keys)
                {
                    var visit = StagePlan.FirstVisit(place, loaded.Content);
                    Test.Is(visit != null, "the developer can visit " + place);
                    if (visit == null) continue;
                    var phase = loaded.Content.Days.First(d => d.Id == visit.Value.Day).Phases[visit.Value.Phase];
                    Test.Is(phase.Place == place || (visit.Value.Spot != null && phase.Places.Contains(place)) || phase.Activities.Any(a => loaded.Content.Activities[a].Place == place), "the visit really leads to " + place);
                }
                JournalTests.RunOnTheGame(loaded.Content, auto, loaded.Text);
                SaveTests.RunOnTheGame(loaded.Content, auto);
                ShowTests.RunOnTheGame(loaded.Content, auto, loaded.Text);
                Test.Is(new SaveJson().Same(auto.PlayTo(loaded.Content.Days[6].Id, 7), auto.PlayTo(loaded.Content.Days[6].Id, 7)), "the same seed plays the same game");
            }

            var campaign = campaigns[0].Campaign;
            Refused("a file nobody linked", () => Startup.Load(campaign, content.Where(f => f.Name != "people.json").ToList(), text), "people.json", "Set Up Project");
            Refused("no text tables", () => Startup.Load(campaign, content, new GameFile[0]), "text tables");
            Refused("a misspelled person", () => Startup.Load(campaign, Changed(content, "activities.json", "\"anastasia\"", "\"anastasya\""), text), "activities.json", "anastasya");
            Refused("a missing bracket", () => Startup.Load(campaign, Changed(content, "flags.json", "[", ""), text), "flags.json");
            Refused("a table with a missing column", () => Startup.Load(campaign, content, Changed(text, "ui.csv", "id,by,", "id,")), "ui.csv", "first line");
            Console.WriteLine(Test.Failed == failed ? "Startup: the game starts from its files and can jump to every day." : "Startup: something is wrong, see above.");
        }

        /// <summary>While somebody talks: he is there, nobody who stood there has gone, and nothing can be used.</summary>
        private static void Talks(GameState start, GameContent c, Rules rules)
        {
            var next = rules.GetNext(start);
            foreach (var a in next.Activities.Select(id => c.Activities[id]).Where(a => next.Kind == NextKind.Play || a.Place == start.Place))
            {
                var begun = rules.Apply(start, new StartActivity(a.Id)).State;
                var people = StagePlan.PeopleIn(begun, rules, c);
                var before = next.Kind == NextKind.Explore ? StagePlan.People(start, next, c) : new Presence[0];
                Test.Is(a.With.All(p => people.Any(x => x.Person == p)), a.Id + ": everybody who talks is there");
                Test.Is(before.All(p => people.Any(x => x.Person == p.Person)), a.Id + ": nobody vanishes when the talk begins");
                Test.Is(people.Select(p => p.Person).Distinct().Count() == people.Count, a.Id + ": nobody is there twice");
                Test.Is(StagePlan.Uses(begun, rules.GetNext(begun), c).Count == 0, a.Id + ": nothing can be used during the talk");
            }
        }

        /// <summary>In every open place: each open activity has a mark with a name, and the people it needs are there.</summary>
        private static void Stage(GameState start, GameContent c, Rules rules, TextTable text)
        {
            var where = start.Day + ", part " + (start.Phase + 1);
            foreach (var place in c.Days.First(d => d.Id == start.Day).Phases[start.Phase].Places)
            {
                var state = start with { Place = place };
                var next = rules.GetNext(state);
                var uses = StagePlan.Uses(state, next, c);
                var people = StagePlan.People(state, next, c);
                foreach (var a in next.Activities.Select(id => c.Activities[id]).Where(a => a.Place == place))
                {
                    Test.Is(uses.Any(u => u.Spot == a.Spot && u.Activity != null), where + ": there is a mark for " + a.Id);
                    Test.Is(a.With.All(p => people.Any(x => x.Person == p) || start.Day != null && c.Days.First(d => d.Id == start.Day).Phases[start.Phase].Cast.Any(x => x.Person == p)), where + ": everybody in " + a.Id + " is somewhere");
                }
                Test.Is(next.Exits.All(e => uses.Any(u => u.Exit == e.To)), where + ": every open door of " + place + " has a mark");
                Test.Is(people.Select(p => p.Person).Distinct().Count() == people.Count, where + ": nobody is in " + place + " twice");
                foreach (var name in uses.SelectMany(u => u.Names)) Test.Is(text.Get(name, GameLanguage.Ru) != null, where + ": '" + name + "' has a text");
                foreach (var gone in new[] { ("matvei", "matvei_gone"), ("darya", "mother_taken"), ("varvara", "nuns_banned"), ("senka", "senka_shot") })
                    if (state.Flags.Contains(gone.Item2) && !(gone.Item1 == "darya" && state.Flags.Contains("mother_freed")))
                        Test.Is(people.All(p => p.Person != gone.Item1) && uses.All(u => u.Names.All(n => n != "person." + gone.Item1)), where + ": " + gone.Item1 + " is gone and is not shown in " + place);
            }
        }

        private static List<GameFile> Files(string folder, string pattern) =>
            Directory.GetFiles(folder, pattern).OrderBy(f => f, StringComparer.Ordinal).Select(f => new GameFile(Path.GetFileName(f), File.ReadAllText(f))).ToList();

        private static List<GameFile> Changed(IEnumerable<GameFile> files, string name, string old, string changed) =>
            files.Select(f => f.Name == name ? f with { Text = f.Text.Replace(old, changed) } : f).ToList();

        private static void Refused(string what, Action load, params string[] expected)
        {
            try { load(); Test.Is(false, "should be refused: " + what); }
            catch (ContentException e) { Test.Is(expected.All(e.Message.Contains), "should be refused: " + what + ". Message: " + e.Message); }
        }
    }
}
