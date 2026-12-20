using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.App;
using Game.Core;
using Game.Story;

namespace Game.Check
{
    /// <summary>
    /// The game as text in the terminal, for writers and the paper test.
    /// It follows the same rules as Unity will: GetNext decides what comes next.
    /// </summary>
    internal sealed class TextPlay
    {
        private readonly GameContent _c;
        private readonly string _story;
        private readonly TextTable _text;
        private readonly string _savePath;
        private readonly SaveJson _json = new SaveJson();
        private GameLanguage _language;
        private bool _plain;
        private Session _session;
        private ActivityPlayer _player;
        private bool _inScene;
        private string _shownDay;

        private sealed class Quit : Exception { }

        private TextPlay(GameContent c, string story, TextTable text, string savePath, GameLanguage language, bool plain)
        {
            _c = c;
            _story = story;
            _text = text;
            _savePath = savePath;
            _language = language;
            _plain = plain;
        }

        public static int Run(string[] args, IReadOnlyList<GameContent> campaigns, string story)
        {
            string Option(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
            var name = "prototype";
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "--lang" || args[i] == "--save") i++;
                else if (!args[i].StartsWith("--")) name = args[i];
            }
            var content = campaigns.FirstOrDefault(c => c.Campaign == name);
            if (content == null) { Console.WriteLine($"There is no campaign '{name}'."); return 2; }

            var save = Option("--save");
            var path = save == null ? null : Path.Combine(ContentFiles.FindProject(), "Saves", save + ".json");
            var language = Option("--lang") == "en" ? GameLanguage.En : GameLanguage.Ru;

            TextTable text;
            try { text = TextFiles.Load(); }
            catch (ContentException e) { Console.WriteLine(e.Message); return 1; }

            var play = new TextPlay(content, story, text, path, language, args.Contains("--plain"));
            try { play.Start(); }
            catch (Quit) { Console.WriteLine(path == null ? "Stopped. Nothing was saved." : "Stopped. Saved to " + path); }
            catch (SaveException e) { Console.WriteLine(e.Message); return 1; }
            return 0;
        }

        private void Start()
        {
            Console.WriteLine("Type the number of your choice. Type ru or en to change the language, q to stop.");
            if (_savePath != null && File.Exists(_savePath))
            {
                var save = _json.Read(File.ReadAllText(_savePath));
                _session = Begin(save.State);
                Console.WriteLine("Continuing " + Path.GetFileNameWithoutExtension(_savePath) + ".");
                if (_session.State.Running != null)
                {
                    Console.WriteLine("(Where you stopped:)");
                    foreach (var line in _player.Begin(save.Choices)) Show(line);
                    _inScene = true;
                    Scene();
                }
            }
            else _session = Begin(null);
            if (_savePath != null) Console.WriteLine("Saving to " + _savePath);

            while (true)
            {
                var next = _session.Rules.GetNext(_session.State);
                ShowDay();
                switch (next.Kind)
                {
                    case NextKind.End:
                        Console.WriteLine("\nThe end.");
                        return;
                    case NextKind.Advance:
                        Submit(new Advance());
                        break;
                    case NextKind.Play:
                        if (_session.State.Running == null) Submit(new StartActivity(next.Activities[0]));
                        _player.Begin();
                        _inScene = true;
                        Save();
                        Scene();
                        break;
                    case NextKind.Explore:
                        Explore(next);
                        break;
                    case NextKind.WriteFile:
                        Evening();
                        break;
                }
            }
        }

        private Session Begin(GameState state)
        {
            var session = new Session(_c, state);
            session.Rejected += why => Console.WriteLine("(The rules refused this: " + why + ")");
            _player = new ActivityPlayer(_story, session);
            return session;
        }

        // ---- Exploring ----

        private void Explore(Next next)
        {
            var s = _session.State;
            Console.WriteLine("\n" + Name("place." + s.Place, s.Place) + ".");
            var people = next.Cast.Where(c => c.Place == s.Place).Select(c => Name("person." + c.Person, c.Person)).ToList();
            if (people.Count > 0) Console.WriteLine("Here: " + string.Join(", ", people) + ".");

            var options = new List<(string Label, Action Act)>();
            foreach (var id in next.Activities.Where(a => _c.Activities[a].Place == s.Place))
            {
                var a = _c.Activities[id];
                var who = a.With.Select(p => Name("person." + p, p)).ToList();
                var label = (who.Count > 0 ? string.Join(", ", who) : a.Spot.Replace('_', ' ')) + (a.Main ? "   [takes the rest of the time]" : "");
                options.Add((label, () =>
                {
                    if (a.Main && !Confirm("This takes the rest of the time. Go ahead?")) return;
                    Submit(new StartActivity(id));
                }));
            }
            foreach (var exit in next.Exits) options.Add(("Go to: " + Name("place." + exit.To, exit.To), () => Submit(new Enter(exit.To))));
            options.Add(("Journal", Journal));
            Choose(options);
        }

        private void Journal()
        {
            var s = _session.State;
            Console.WriteLine("People: " + string.Join(", ", Game.Core.Journal.PeopleMet(s, _c).Select(p => Name("person." + p, p))));
            foreach (var term in Game.Core.Journal.Terms(s, _c)) Console.WriteLine("  " + term + ": " + (Text("term." + term) ?? "(not written yet)"));
        }

        // ---- Scenes ----

        private void Scene()
        {
            while (true)
            {
                for (var line = _player.Next(); line != null; line = _player.Next()) Show(line);
                var options = _player.Options();
                if (options.Count == 0) break;

                Choose(options.Select(o => (Story(o.Id) + (o.Hold ? "   [hold]" : ""), (Action)(() =>
                {
                    if (o.Hold && !Confirm("This cannot be undone. Are you sure?")) return;
                    _player.Choose(o.Id);
                    Save();
                }))).ToList(), allowJournal: false, untilChanged: () => _player.Choices.Count);
            }
            _inScene = false;
            Submit(new FinishActivity());
        }

        private void Show(Line line)
        {
            if (line.Play != null) Console.WriteLine("   (" + line.Play + ")");
            var text = Story(line.Id);
            Console.WriteLine(line.Speaker == null ? text : Name("person." + line.Speaker, line.Speaker) + ": " + text);
            if (line.Show != null) ShowView(line.Show);
        }

        private void ShowView(string view)
        {
            var s = _session.State;
            var record = new SurvivingRecord(s, _c);
            switch (view)
            {
                case "reading":
                    foreach (var e in new[] { record.Reading.Harsh, record.Reading.Child, record.Reading.Third })
                        Console.WriteLine(e == null ? "      (He turns to an empty line, and waits.)" : "      \"" + Entry(e) + "\"");
                    break;
                case "pages":
                    foreach (var p in record.Pages)
                    {
                        var kind = p.Source == PageSource.TornStub ? "a torn-out page" : p.Source == PageSource.LidinCopy ? "Lidin's copy" : "the page";
                        Console.WriteLine($"      {Name("day." + p.Day, p.Day)}, {kind}:" + (p.Entries.Count == 0 ? " empty" : ""));
                        foreach (var e in p.Entries) Console.WriteLine("        \"" + Entry(e) + "\"");
                    }
                    if (record.Pages.Count == 0) Console.WriteLine("      (Nothing survived.)");
                    break;
                case "charges":
                case "indictment":
                    foreach (var charge in _c.Charges.Keys)
                        Console.WriteLine("      " + Name("charge." + charge, charge) + ": " + InkOf(record.Strength(charge)));
                    break;
                case "log":
                    foreach (var key in new[] { "first_log", "last_log" })
                        if (s.Decisions.TryGetValue(key, out var v)) Console.WriteLine("      Log: " + v);
                    break;
            }
        }

        // ---- The File ----

        private void Evening()
        {
            var s = _session.State;
            Console.WriteLine("\n--- The File. Evening of " + Name("day." + s.Day, s.Day) + " ---");
            foreach (var charge in _c.Charges.Keys)
                Console.WriteLine("  " + Name("charge." + charge, charge) + ": " + InkOf(Charges.Strength(Charges.InFile(s), charge, _c)));

            var page = s.Pages.LastOrDefault(p => p.Day == s.Day)?.Entries ?? (IReadOnlyList<FileEntry>)new FileEntry[0];
            Console.WriteLine("Tonight's page:" + (page.Count == 0 ? " empty" : ""));
            foreach (var e in page) Console.WriteLine("  \"" + Entry(e) + "\"");

            var options = new List<(string, Action)>();
            if (page.Count < Rules.MaxEntries)
                foreach (var o in _c.Observations.Values.Where(o => o.Day == s.Day && s.Observed.Contains(o.Id) && page.All(e => e.Observation != o.Id)))
                    options.Add((Text("file." + o.Id + ".record") ?? o.Id, () => Write(o.Id)));
            var earlier = s.Pages.Where(p => p.Sealed && !p.Torn).ToList();
            if (earlier.Count > 0) options.Add(("Tear out an earlier page", () => Tear(earlier)));
            options.Add(("Close the File for tonight", () => Submit(new Advance())));
            Choose(options);
        }

        private void Write(string observation)
        {
            // The three sentences carry no labels, and their order differs from one observation to the next.
            var turn = observation.Sum(ch => ch) % 3;
            var framings = Enumerable.Range(0, 3).Select(i => (Framing)((i + turn) % 3)).ToList();
            var options = framings.Select(f => (Entry(new FileEntry(observation, f)), (Action)(() =>
            {
                if (Confirm("Write it? It can never be changed.")) Submit(new WriteEntry(observation, f));
            }))).ToList();
            options.Add(("Back", () => { }));
            Choose(options);
        }

        private void Tear(List<FilePage> pages)
        {
            var options = pages.Select(p => (Name("day." + p.Day, p.Day), (Action)(() =>
            {
                if (Confirm("Tear it out? The stub will stay.")) Submit(new TearPage(p.Day));
            }))).ToList();
            options.Add(("Back", () => { }));
            Choose(options);
        }

        // ---- Input ----

        /// <summary>Shows numbered options and runs the one chosen. Language changes and q work at any time.</summary>
        private void Choose(List<(string Label, Action Act)> options, bool allowJournal = true, Func<int> untilChanged = null)
        {
            for (var i = 0; i < options.Count; i++) Console.WriteLine($"  {i + 1}. {options[i].Label}");
            while (true)
            {
                var input = Ask("> ");
                if (input == "ru" || input == "en")
                {
                    _language = input == "en" ? GameLanguage.En : GameLanguage.Ru;
                    Console.WriteLine("Language: " + input + ". The next lines use it.");
                    continue;
                }
                if (int.TryParse(input, out var n) && n >= 1 && n <= options.Count)
                {
                    var before = untilChanged?.Invoke();
                    options[n - 1].Act();
                    if (untilChanged != null && untilChanged() == before) { for (var i = 0; i < options.Count; i++) Console.WriteLine($"  {i + 1}. {options[i].Label}"); continue; }
                    return;
                }
                Console.WriteLine("Type a number from 1 to " + options.Count + ".");
            }
        }

        private bool Confirm(string question) => Ask(question + " (y/n) ").StartsWith("y");

        private static string Ask(string prompt)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (input == null || input.Trim() == "q") throw new Quit();
            return input.Trim().ToLowerInvariant();
        }

        // ---- State ----

        private void Submit(GameCommand command)
        {
            if (_session.Submit(command)) Save();
        }

        /// <summary>The same two kinds of save the game makes: in a scene, its start and the choices; otherwise the state.</summary>
        private void Save()
        {
            if (_savePath == null) return;
            var save = _inScene
                ? new SaveFile { Campaign = _c.Campaign, GameVersion = "terminal", SavedAtUtc = DateTime.UtcNow.ToString("o"), State = _player.StartState, Choices = _player.Choices.ToList() }
                : new SaveFile { Campaign = _c.Campaign, GameVersion = "terminal", SavedAtUtc = DateTime.UtcNow.ToString("o"), State = _session.State };

            Directory.CreateDirectory(Path.GetDirectoryName(_savePath));
            var temp = _savePath + ".tmp";
            File.WriteAllText(temp, _json.Write(save));
            if (File.Exists(_savePath)) File.Copy(_savePath, _savePath + ".bak", true);
            File.Move(temp, _savePath, true);
        }

        private void ShowDay()
        {
            if (_session.State.Day == _shownDay) return;
            _shownDay = _session.State.Day;
            Console.WriteLine("\n========== " + Name("day." + _shownDay, _shownDay) + " ==========");
        }

        // ---- Text ----

        private string Text(string id) => _text.Get(id, _language, _plain);

        /// <summary>A story line. If it is not written in this language yet, the other language is shown, marked.</summary>
        private string Story(string id)
        {
            var text = Text(id);
            if (text == null)
            {
                var other = _text.Get(id, _language == GameLanguage.Ru ? GameLanguage.En : GameLanguage.Ru);
                text = other == null ? "(" + id + ")" : other + (_language == GameLanguage.Ru ? "  [en]" : "  [ru]");
            }
            return Regex.Replace(text, @"<t=[^>]*>(.*?)</t>", "$1*");
        }

        private string Entry(FileEntry e) => Text("file." + e.Observation + "." + e.Framing.ToString().ToLowerInvariant())
            ?? "(" + e.Framing.ToString().ToLowerInvariant() + ": " + e.Observation + ")";

        private string Name(string id, string fallback) => Text(id) ?? fallback;

        private static string InkOf(ChargeStrength strength) =>
            strength == ChargeStrength.Stands ? "dark ink" : strength == ChargeStrength.Weak ? "faint ink" : "only the heading";
    }
}
