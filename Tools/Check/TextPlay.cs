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
        private Session _session;
        private ActivityPlayer _player;
        private bool _inScene;
        private string _shownDay;

        private sealed class Quit : Exception { }

        private TextPlay(GameContent c, string story, TextTable text, string savePath, GameLanguage language)
        {
            _c = c;
            _story = story;
            _text = text;
            _savePath = savePath;
            _language = language;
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

            var play = new TextPlay(content, story, text, path, language);
            try { play.Start(); }
            catch (Quit) { var ru = language == GameLanguage.Ru; Console.WriteLine(path == null ? (ru ? "Остановлено. Ничего не сохранено." : "Stopped. Nothing was saved.") : (ru ? "Остановлено. Сохранено в " : "Stopped. Saved to ") + path); }
            catch (SaveException e) { Console.WriteLine(Explain(e, language)); return 1; }
            return 0;
        }

        private static string Explain(SaveException e, GameLanguage language)
        {
            var ru = language == GameLanguage.Ru;
            switch (e.Problem)
            {
                case SaveProblem.Older:
                    return ru ? "Это сохранение от прежней версии игры, с другим сюжетом. Продолжить его нельзя. Начните новую игру с другим именем после --save."
                        : "This save is from an earlier version of the game, with a different story. It cannot be continued. Start a new game with another name after --save.";
                case SaveProblem.Newer:
                    return ru ? "Это сохранение от более новой версии игры. Обновите игру, чтобы продолжить."
                        : "This save is from a newer version of the game. Update the game to continue it.";
                default:
                    return (ru ? "Сохранение повреждено, прочитать его нельзя. " : "The save is damaged and cannot be read. ") + e.Message;
            }
        }

        private void Start()
        {
            Console.WriteLine(L("Type the number of your choice. Type ru or en to change the language, q to stop.", "Введите номер варианта. ru или en меняет язык, q — выход."));
            if (_savePath != null && File.Exists(_savePath))
            {
                var save = _json.Read(File.ReadAllText(_savePath));
                _session = Begin(save.State);
                Console.WriteLine(L("Continuing ", "Продолжаем ") + Path.GetFileNameWithoutExtension(_savePath) + ".");
                if (_session.State.Running != null)
                {
                    Console.WriteLine(L("(Where you stopped:)", "(Где вы остановились:)"));
                    foreach (var line in _player.Begin(save.Choices)) Show(line);
                    _inScene = true;
                    Scene();
                }
            }
            else _session = Begin(null);
            if (_savePath != null) Console.WriteLine(L("Saving to ", "Сохраняем в ") + _savePath);

            while (true)
            {
                var next = _session.Rules.GetNext(_session.State);
                ShowDay();
                switch (next.Kind)
                {
                    case NextKind.End:
                        Console.WriteLine(L("\nThe end.", "\nКонец."));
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
            if (people.Count > 0) Console.WriteLine(L("Here: ", "Здесь: ") + string.Join(", ", people) + ".");

            var options = new List<(string Label, Action Act)>();
            foreach (var id in next.Activities.Where(a => _c.Activities[a].Place == s.Place))
            {
                var a = _c.Activities[id];
                var who = a.With.Select(p => Name("person." + p, p)).ToList();
                var label = (who.Count > 0 ? string.Join(", ", who) : a.Spot.Replace('_', ' ')) + (a.Main ? L("   [takes the rest of the time]", "   [займёт всё оставшееся время]") : "");
                options.Add((label, () =>
                {
                    if (a.Main && !Confirm(L("This takes the rest of the time. Go ahead?", "Это займёт всё оставшееся время. Идти?"))) return;
                    Submit(new StartActivity(id));
                }));
            }
            foreach (var exit in next.Exits) options.Add((L("Go to: ", "Пойти: ") + Name("place." + exit.To, exit.To), () => Submit(new Enter(exit.To))));
            options.Add((L("Journal", "Дневник"), Journal));
            Choose(options);
        }

        private void Journal()
        {
            var s = _session.State;
            Console.WriteLine(L("People: ", "Люди: ") + string.Join(", ", Game.Core.Journal.PeopleMet(s, _c).Select(p => Name("person." + p, p))));
            foreach (var term in Game.Core.Journal.Terms(s, _c)) Console.WriteLine("  " + term + ": " + (Text("term." + term) ?? L("(not written yet)", "(ещё не написано)")));
        }

        // ---- Scenes ----

        private void Scene()
        {
            while (true)
            {
                for (var line = _player.Next(); line != null; line = _player.Next()) Show(line);
                var options = _player.Options();
                if (options.Count == 0) break;

                Choose(options.Select(o => (Story(o.Id) + (o.Hold ? L("   [hold]", "   [удерживать]") : ""), (Action)(() =>
                {
                    if (o.Hold && !Confirm(L("This cannot be undone. Are you sure?", "Это нельзя будет изменить. Уверены?"))) return;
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
                    // Only a missing entry about a child is shown, as an empty line. The others are simply not read.
                    if (record.Reading.Harsh != null) Console.WriteLine("      \"" + Entry(record.Reading.Harsh) + "\"");
                    Console.WriteLine(record.Reading.Child == null
                        ? L("      (He turns to an empty line, and waits.)", "      (Он открывает пустую строку и ждёт.)")
                        : "      \"" + Entry(record.Reading.Child) + "\"");
                    if (record.Reading.Third != null) Console.WriteLine("      \"" + Entry(record.Reading.Third) + "\"");
                    break;
                case "pages":
                    foreach (var p in record.Pages)
                    {
                        var kind = p.Source == PageSource.TornStub ? L("a torn-out page", "вырванная страница") : p.Source == PageSource.LidinCopy ? L("Lidin's copy", "копия Лидина") : L("the page", "страница");
                        Console.WriteLine($"      {Name("day." + p.Day, p.Day)}, {kind}:" + (p.Entries.Count == 0 ? L(" empty", " пусто") : ""));
                        foreach (var e in p.Entries) Console.WriteLine("        \"" + Entry(e) + "\"");
                    }
                    if (record.Pages.Count == 0) Console.WriteLine(L("      (Nothing survived.)", "      (Ничего не сохранилось.)"));
                    break;
                case "log":
                    foreach (var key in new[] { "first_log", "last_log" })
                        if (s.Decisions.TryGetValue(key, out var v)) Console.WriteLine(L("      Log: ", "      Журнал: ") + v);
                    break;
            }
        }

        // ---- The File ----

        private void Evening()
        {
            var s = _session.State;
            Console.WriteLine(L("\n--- The log. Evening of ", "\n--- Журнал. Вечер, ") + Name("day." + s.Day, s.Day) + " ---");

            var page = s.Pages.LastOrDefault(p => p.Day == s.Day)?.Entries ?? (IReadOnlyList<FileEntry>)new FileEntry[0];
            Console.WriteLine(L("Tonight's page:", "Страница этого вечера:") + (page.Count == 0 ? L(" empty", " пусто") : ""));
            foreach (var e in page) Console.WriteLine("  \"" + Entry(e) + "\"");

            var options = new List<(string, Action)>();
            if (page.Count < Rules.MaxEntries)
                foreach (var o in _c.Observations.Values.Where(o => o.Day == s.Day && s.Observed.Contains(o.Id) && page.All(e => e.Observation != o.Id)))
                    options.Add((Text("file." + o.Id + ".record") ?? o.Id, () => Write(o.Id)));
            var earlier = s.Pages.Where(p => p.Sealed && !p.Torn).ToList();
            if (earlier.Count > 0) options.Add((L("Tear out an earlier page", "Вырвать прежнюю страницу"), () => Tear(earlier)));
            options.Add((L("Close the log for tonight", "Закрыть журнал до завтра"), () => Submit(new Advance())));
            Choose(options);
        }

        private void Write(string observation)
        {
            // The three sentences carry no labels, and their order differs from one observation to the next.
            var turn = observation.Sum(ch => ch) % 3;
            var framings = Enumerable.Range(0, 3).Select(i => (Framing)((i + turn) % 3)).ToList();
            var options = framings.Select(f => (Entry(new FileEntry(observation, f)), (Action)(() =>
            {
                if (Confirm(L("Write it? It can never be changed.", "Записать? Изменить будет нельзя."))) Submit(new WriteEntry(observation, f));
            }))).ToList();
            options.Add((L("Back", "Назад"), () => { }));
            Choose(options);
        }

        private void Tear(List<FilePage> pages)
        {
            var options = pages.Select(p => (Name("day." + p.Day, p.Day), (Action)(() =>
            {
                if (Confirm(L("Tear it out? The stub will stay.", "Вырвать? Корешок останется."))) Submit(new TearPage(p.Day));
            }))).ToList();
            options.Add((L("Back", "Назад"), () => { }));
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
                    Console.WriteLine(L("Language: ", "Язык: ") + input + L(". The next lines use it.", ". Дальше текст на нём."));
                    continue;
                }
                if (int.TryParse(input, out var n) && n >= 1 && n <= options.Count)
                {
                    var before = untilChanged?.Invoke();
                    options[n - 1].Act();
                    if (untilChanged != null && untilChanged() == before) { for (var i = 0; i < options.Count; i++) Console.WriteLine($"  {i + 1}. {options[i].Label}"); continue; }
                    return;
                }
                Console.WriteLine(L("Type a number from 1 to ", "Введите число от 1 до ") + options.Count + ".");
            }
        }

        private bool Confirm(string question) { var a = Ask(question + L(" (y/n) ", " (д/н) ")); return a.StartsWith("y") || a.StartsWith("д"); }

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

        private string Text(string id) => _text.Get(id, _language);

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

        /// <summary>The terminal's own words. The game's words are in the text tables.</summary>
        private string L(string en, string ru) => _language == GameLanguage.En ? en : ru;
    }
}
