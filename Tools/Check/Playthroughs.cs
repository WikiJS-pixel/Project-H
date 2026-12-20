using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Story;

namespace Game.Check
{
    /// <summary>
    /// Plays each campaign thousands of times with random players: C7, C8, C11 to C13 and C23.
    /// Every save made on the way is loaded again and must lead to exactly the same state.
    /// </summary>
    internal static class Playthroughs
    {
        public const int PerCampaign = 2000;

        /// <summary>Hurried players walk straight to a main activity. Curious ones look around first.</summary>
        private enum Pace { Hurried, Curious }

        /// <summary>How a player fills the File: at random, about the people nobody wrote about yet, or for the charges.</summary>
        private enum Pen { Random, Witness, Prosecutor }

        private sealed class Failure : Exception
        {
            public string Check { get; }
            public Failure(string check, string message) : base(message) { Check = check; }
        }

        private sealed class Tally
        {
            public readonly Dictionary<string, int> Least = new Dictionary<string, int>();      // C7, per evening
            public readonly HashSet<string> Writable = new HashSet<string>();                   // C8
            public readonly Dictionary<Question, int> Questions = new Dictionary<Question, int>(); // C13
            public readonly HashSet<string> Standing = new HashSet<string>();                   // C23
            public readonly List<Problem> Failures = new List<Problem>();                       // C11, C12
            public int Failed, Saves;
        }

        /// <summary>Returns the number of errors.</summary>
        public static int Run(IReadOnlyList<GameContent> campaigns, string story, ISet<string> reached)
        {
            var errors = 0;
            foreach (var content in campaigns)
            {
                var tally = new Tally();
                // Reading the story takes time, so two players serve every playthrough.
                var players = (Main: new ActivityPlayer(story, new Session(content)), Reload: new ActivityPlayer(story, new Session(content)));
                for (var seed = 0; seed < PerCampaign; seed++)
                {
                    var pace = seed % 2 == 0 ? Pace.Hurried : Pace.Curious;
                    var pen = (Pen)(seed / 2 % 3);
                    try { new Player(content, players, seed, pace, pen, tally, reached).Play(); }
                    catch (Exception e)
                    {
                        tally.Failed++;
                        if (tally.Failures.Count < 5)
                            tally.Failures.Add(new Problem(e is Failure f ? f.Check : "C11", true,
                                $"'{content.Campaign}', playthrough {seed} ({pace}, {pen}): {e.Message}"));
                    }
                }
                errors += Results(content, tally);
            }
            return errors;
        }

        private static int Results(GameContent c, Tally t)
        {
            var problems = new List<Problem>(t.Failures);
            var name = "'" + c.Campaign + "'";

            // The prototype cannot reach everything. The full game must.
            var strict = c.Campaign != "prototype";

            foreach (var day in c.Days.Where(d => d.Phases.Any(p => p.Kind == PhaseKind.CaseFile)))
                if (t.Least.TryGetValue(day.Id, out var least) && least <= Rules.MaxEntries)
                    problems.Add(new Problem("C7", true, $"{name}, '{day.Id}': a player who hurries can reach the evening with only {least} "
                        + $"things to write. There must always be more than {Rules.MaxEntries}"));

            if (c.Days.Any(d => d.Phases.Any(p => p.Kind == PhaseKind.CaseFile)))
                foreach (var p in c.People.Values.Where(p => p.Group == PersonGroup.Child || p.Group == PersonGroup.Servant))
                    if (!t.Writable.Contains(p.Id))
                        problems.Add(new Problem("C8", true, $"{name}: '{p.Id}' can never be written about before the interrogation"));

            foreach (Question q in Enum.GetValues(typeof(Question)))
                if (!t.Questions.ContainsKey(q))
                    problems.Add(new Problem("C13", strict, $"{name}: the investigator never asks the question '{q}'"));

            foreach (var charge in c.Charges.Keys.Where(id => !t.Standing.Contains(id)))
                problems.Add(new Problem("C23", strict, $"{name}: the charge '{charge}' never stands"));

            var errors = Report.Print(problems);
            var asked = string.Join(", ", t.Questions.OrderBy(p => p.Key).Select(p => p.Key + " " + p.Value));
            Console.WriteLine($"Playthroughs of {name}: {PerCampaign - t.Failed} of {PerCampaign} finished, {t.Saves} saves loaded again. "
                + $"Questions asked: {asked}.");
            return errors;
        }

        private sealed class Player
        {
            private readonly GameContent _c;
            private readonly ActivityPlayer _player, _reload;
            private static readonly SaveJson _json = new SaveJson();
            private readonly Random _rnd;
            private readonly Pace _pace;
            private readonly Pen _pen;
            private readonly Tally _t;
            private readonly ISet<string> _reached;
            private readonly bool _checkSaves;
            private readonly Session _session;
            private int _wandered, _patience;

            public Player(GameContent c, (ActivityPlayer Main, ActivityPlayer Reload) players, int seed, Pace pace, Pen pen, Tally tally, ISet<string> reached)
            {
                _c = c;
                _player = players.Main;
                _reload = players.Reload;
                _rnd = new Random(seed);
                _pace = pace;
                _pen = pen;
                _t = tally;
                _reached = reached;
                _checkSaves = seed < 400 || seed % 10 == 0;
                _patience = _rnd.Next(2, 14);
                _session = new Session(c);
                _session.Rejected += why => throw new Failure("C11", "a command was refused. " + why);
                _player.Use(_session);
            }

            private GameState S => _session.State;

            public void Play()
            {
                for (var steps = 0; ; steps++)
                {
                    if (steps > 20000) throw new Failure("C11", "the game never ended");
                    var next = _session.Rules.GetNext(S);
                    switch (next.Kind)
                    {
                        case NextKind.End:
                            End();
                            return;
                        case NextKind.Advance:
                            _session.Submit(new Advance());
                            break;
                        case NextKind.WriteFile:
                            Evening();
                            _session.Submit(new Advance());
                            SaveAndLoad();
                            break;
                        case NextKind.Play:
                            if (S.Running == null) _session.Submit(new StartActivity(next.Activities[0]));
                            Scene();
                            break;
                        case NextKind.Explore:
                            Explore(next);
                            break;
                    }
                }
            }

            private void Explore(Next next)
            {
                if (_pace == Pace.Curious && _wandered < _patience)
                {
                    _wandered++;
                    var free = next.Activities.Where(a => !_c.Activities[a].Main && _c.Activities[a].Place == S.Place).ToList();
                    if (free.Count > 0 && _rnd.Next(2) == 0) { _session.Submit(new StartActivity(Pick(free))); return; }
                    if (next.Exits.Count > 0) { _session.Submit(new Enter(Pick(next.Exits).To)); return; }
                }

                // Walk to a main activity and start it.
                var routes = next.Activities.Where(a => _c.Activities[a].Main)
                    .Select(a => (Activity: a, Path: Route(_c.Activities[a].Place))).Where(r => r.Path != null).ToList();
                if (routes.Count == 0) throw new Failure("C11", $"in '{S.Day}', phase {S.Phase + 1}, no main activity can be reached from '{S.Place}'");
                var (activity, path) = Pick(routes);
                foreach (var place in path) _session.Submit(new Enter(place));
                _session.Submit(new StartActivity(activity));
                _wandered = 0;
                _patience = _rnd.Next(2, 14);
            }

            /// <summary>The places to walk through to reach a place, or null if it cannot be reached now.</summary>
            private List<string> Route(string goal)
            {
                var from = new Dictionary<string, string> { [S.Place] = null };
                var queue = new Queue<string>(from.Keys);
                while (queue.Count > 0 && !from.ContainsKey(goal))
                {
                    var place = queue.Dequeue();
                    foreach (var exit in _session.Rules.GetNext(S with { Place = place }).Exits)
                        if (!from.ContainsKey(exit.To)) { from[exit.To] = place; queue.Enqueue(exit.To); }
                }
                if (!from.ContainsKey(goal)) return null;
                var path = new List<string>();
                for (var p = goal; from[p] != null; p = from[p]) path.Insert(0, p);
                return path;
            }

            private void Scene()
            {
                _player.Begin();
                while (true)
                {
                    for (var line = _player.Next(); line != null; line = _player.Next())
                    {
                        if (line.Id == null) throw new Failure("C11", $"'{S.Running}' showed a line without an #id:");
                        _reached.Add(line.Id);
                    }
                    var options = _player.Options();
                    if (options.Count == 0) break;
                    foreach (var o in options) _reached.Add(o.Id);
                    _player.Choose(Pick(options).Id);
                    if (_checkSaves) LoadAfterChoice();
                }
                _session.Submit(new FinishActivity());
            }

            // C12: a save made right after a choice, loaded into a new game, gives the same state.
            private void LoadAfterChoice()
            {
                var json = _json.Write(new SaveFile { Campaign = _c.Campaign, State = _player.StartState, Choices = _player.Choices.ToList() });
                var save = _json.Read(json);
                var again = new Session(_c, save.State);
                again.Rejected += why => throw new Failure("C12", "a save could not be loaded. " + why);
                _reload.Use(again);
                _reload.Begin(save.Choices);
                if (!_json.Same(again.State, S))
                    throw new Failure("C12", $"a save made in '{S.Running}' after the choice '{_player.Choices.Last()}' loads to a different state");
                _t.Saves++;
            }

            private void SaveAndLoad()
            {
                if (!_json.Same(_json.Read(_json.Write(new SaveFile { State = S })).State, S))
                    throw new Failure("C12", $"a save made after the evening of '{S.Day}' loads to a different state");
                _t.Saves++;
            }

            private void Evening()
            {
                var today = _c.Observations.Values.Where(o => o.Day == S.Day && S.Observed.Contains(o.Id)).ToList();
                if (_pace == Pace.Hurried)
                    _t.Least[S.Day] = Math.Min(today.Count, _t.Least.TryGetValue(S.Day, out var least) ? least : int.MaxValue);
                foreach (var person in today.SelectMany(o => o.About)) _t.Writable.Add(person);

                if (_pen == Pen.Random)
                {
                    var earlier = S.Pages.Where(p => p.Sealed && !p.Torn).ToList();
                    if (earlier.Count > 0 && _rnd.Next(8) == 0) _session.Submit(new TearPage(Pick(earlier).Day));
                    foreach (var o in today.OrderBy(_ => _rnd.Next()).Take(_rnd.Next(Rules.MaxEntries + 1)).ToList())
                        _session.Submit(new WriteEntry(o.Id, (Framing)_rnd.Next(3)));
                    return;
                }

                for (var i = 0; i < Rules.MaxEntries; i++)
                {
                    var written = S.Pages.Where(p => p.Day == S.Day).SelectMany(p => p.Entries).Select(e => e.Observation).ToList();
                    var named = new HashSet<string>(Charges.InFile(S).SelectMany(e => _c.Observations[e.Observation].About));
                    var left = today.Where(o => !written.Contains(o.Id)).ToList();
                    if (left.Count == 0) return;

                    if (_pen == Pen.Witness)
                    {
                        var best = left.OrderByDescending(o => o.About.Count(p => Matters(p) && !named.Contains(p))).ThenBy(_ => _rnd.Next()).First();
                        _session.Submit(new WriteEntry(best.Id, _rnd.Next(2) == 0 ? Framing.Record : Framing.Explain));
                    }
                    else
                    {
                        var best = left.OrderByDescending(o => o.Charge != null).ThenBy(_ => _rnd.Next()).First();
                        _session.Submit(new WriteEntry(best.Id, Framing.Accuse));
                    }
                }
            }

            private void End()
            {
                var record = new SurvivingRecord(S, _c);
                _t.Questions[record.Question] = _t.Questions.TryGetValue(record.Question, out var n) ? n + 1 : 1;
                foreach (var charge in _c.Charges.Keys)
                    if (Charges.Strength(Charges.InFile(S), charge, _c) == ChargeStrength.Stands) _t.Standing.Add(charge);
            }

            private bool Matters(string person) =>
                _c.People[person].Group == PersonGroup.Child || _c.People[person].Group == PersonGroup.Servant;

            private T Pick<T>(IReadOnlyList<T> list) => list[_rnd.Next(list.Count)];
        }
    }
}
