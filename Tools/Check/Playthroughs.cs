using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Story;

namespace Game.Check
{
    /// <summary>
    /// Plays each campaign thousands of times with random players: C7, C8, C11 to C13, C23 to C25.
    /// Every save made on the way is loaded again and must lead to exactly the same state.
    /// </summary>
    internal static class Playthroughs
    {
        public const int PerCampaign = 3000;

        /// <summary>Hurried players walk straight to a main activity. Curious ones look around first.</summary>
        private enum Pace { Hurried, Curious }

        /// <summary>
        /// How a player fills the journal. Random. Witness: about people nobody wrote about yet. Prosecutor: against those the journal can harm.
        /// Then those who look for a safe way: always dry, dry and never about those it can harm, hostile but never about them, dry but humane about them, always humane, nothing at all.
        /// Balanced weighs every line: dry about a person until one more line would harm him, then humane.
        /// Regretful informs on people and then tears the earlier pages out.
        /// </summary>
        private enum Pen { Random, Witness, Prosecutor, Dry, Cautious, Flatterer, Shield, Humane, Silent, Balanced, Regretful }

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
            public readonly Dictionary<string, int> Marked = new Dictionary<string, int>();                     // C23
            public readonly Dictionary<Suspicion, int> Suspicions = new Dictionary<Suspicion, int>();       // C24
            public readonly Dictionary<Pen, int[]> Styles = new Dictionary<Pen, int[]>();                  // C25: played, somebody harmed, danger, neither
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
                    var pen = (Pen)(seed / 2 % Enum.GetValues(typeof(Pen)).Length);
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

            foreach (var p in c.People.Values.Where(p => p.Limit > 0))
            {
                t.Marked.TryGetValue(p.Id, out var harmed);
                if (harmed == 0) problems.Add(new Problem("C23", strict, $"{name}: the journal can never harm '{p.Id}'"));
                if (harmed == PerCampaign - t.Failed) problems.Add(new Problem("C23", strict, $"{name}: the journal always harms '{p.Id}'"));
            }

            foreach (Suspicion x in Enum.GetValues(typeof(Suspicion)))
                if (!t.Suspicions.ContainsKey(x))
                    problems.Add(new Problem("C24", strict, $"{name}: Alexei never ends as '{x}'"));

            // C25: no single way of writing may be safe for everybody. The limit is half of the games, and a little more,
            // because each style is played only some 270 times and the share swings by 3 in a hundred.
            foreach (var style in t.Styles.Where(x => x.Key != Pen.Balanced && x.Value[3] * 100 > x.Value[0] * 55))
                problems.Add(new Problem("C25", strict, $"{name}: a player who writes as '{style.Key}' harms nobody and is in no danger in {Percent(style.Value[3], style.Value[0])} of the games"));

            // But somebody who weighs every line must have a way through.
            if (t.Styles.TryGetValue(Pen.Balanced, out var balanced) && balanced[3] == 0)
                problems.Add(new Problem("C25", strict, $"{name}: even a player who weighs every line always harms somebody or is in danger"));

            var errors = Report.Print(problems);
            var asked = string.Join(", ", t.Questions.OrderBy(p => p.Key).Select(p => p.Key + " " + p.Value));
            Console.WriteLine($"Playthroughs of {name}: {PerCampaign - t.Failed} of {PerCampaign} finished, {t.Saves} saves loaded again. "
                + $"Questions asked: {asked}. Suspicion of Alexei: " + string.Join(", ", t.Suspicions.OrderBy(p => p.Key).Select(p => p.Key + " " + p.Value))
                + ". Harmed by the journal: " + string.Join(", ", t.Marked.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + " " + p.Value)) + ".");
            Console.WriteLine("Ways of writing (somebody harmed / Alexei in danger / neither): " + string.Join(", ", t.Styles.OrderBy(x => x.Key)
                .Select(x => $"{x.Key} {Percent(x.Value[1], x.Value[0])}/{Percent(x.Value[2], x.Value[0])}/{Percent(x.Value[3], x.Value[0])}")) + ".");
            return errors;
        }

        private static string Percent(int part, int all) => (all == 0 ? 0 : 100 * part / all) + "%";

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

                if (_pen == Pen.Silent) return;
                if (_pen == Pen.Regretful)
                    foreach (var p in S.Pages.Where(p => p.Sealed && !p.Torn).ToList()) _session.Submit(new TearPage(p.Day));
                if (_pen == Pen.Cautious || _pen == Pen.Flatterer) today = today.Where(o => !CanHarm(o)).ToList();

                for (var i = 0; i < Rules.MaxEntries; i++)
                {
                    var written = S.Pages.Where(p => p.Day == S.Day).SelectMany(p => p.Entries).Select(e => e.Observation).ToList();
                    var named = new HashSet<string>(Reader.InFile(S).SelectMany(e => _c.Observations[e.Observation].About));
                    var left = today.Where(o => !written.Contains(o.Id)).ToList();
                    if (left.Count == 0) return;

                    if (_pen == Pen.Witness)
                    {
                        var best = left.OrderByDescending(o => o.About.Count(p => Matters(p) && !named.Contains(p))).ThenBy(_ => _rnd.Next()).First();
                        _session.Submit(new WriteEntry(best.Id, _rnd.Next(2) == 0 ? Framing.Record : Framing.Explain));
                    }
                    else if (_pen == Pen.Prosecutor || _pen == Pen.Regretful)
                    {
                        var best = left.OrderByDescending(CanHarm).ThenBy(_ => _rnd.Next()).First();
                        _session.Submit(new WriteEntry(best.Id, Framing.Accuse));
                    }
                    else
                    {
                        // These players know that silence about what others saw is noticed.
                        var best = left.OrderByDescending(o => o.Known).ThenBy(_ => _rnd.Next()).First();
                        _session.Submit(new WriteEntry(best.Id, _pen == Pen.Humane || (_pen == Pen.Shield && CanHarm(best)) || (_pen == Pen.Balanced && WouldHarm(best)) ? Framing.Explain : _pen == Pen.Flatterer ? Framing.Accuse : Framing.Record));
                    }
                }
            }

            private void End()
            {
                var record = new SurvivingRecord(S, _c);
                _t.Questions[record.Question] = _t.Questions.TryGetValue(record.Question, out var n) ? n + 1 : 1;
                foreach (var p in _c.People.Values.Where(p => p.Limit > 0 && Reader.Marked(S, p.Id, _c)))
                    _t.Marked[p.Id] = _t.Marked.TryGetValue(p.Id, out var k) ? k + 1 : 1;
                var suspicion = Reader.Of(S, _c);
                var style = _t.Styles.TryGetValue(_pen, out var known) ? known : _t.Styles[_pen] = new int[4];
                var harmed = _c.People.Values.Any(p => Reader.Marked(S, p.Id, _c));
                style[0]++;
                if (harmed) style[1]++;
                if (suspicion == Suspicion.Danger) style[2]++;
                if (!harmed && suspicion != Suspicion.Danger) style[3]++;
                _t.Suspicions[suspicion] = _t.Suspicions.TryGetValue(suspicion, out var m) ? m + 1 : 1;
            }

            /// <summary>Whether a dry line about this, added to all that is already in the journal, would be enough to harm somebody.</summary>
            private bool WouldHarm(ObservationDef o)
            {
                var pages = S.Pages.Where(p => p.Day != S.Day).Append(new FilePage(S.Day, (S.Pages.FirstOrDefault(p => p.Day == S.Day)?.Entries ?? new FileEntry[0])
                    .Append(new FileEntry(o.Id, Framing.Record)).ToList()));
                var later = S with { Day = _c.Days[_c.Days.Count - 1].Id, Pages = pages.Select(p => p with { Read = true }).ToList() };
                return o.About.Any(p => Reader.Marked(later, p, _c));
            }

            private bool CanHarm(ObservationDef o) => o.About.Any(p => _c.People[p].Limit > 0);

            private bool Matters(string person) =>
                _c.People[person].Group == PersonGroup.Child || _c.People[person].Group == PersonGroup.Servant;

            private T Pick<T>(IReadOnlyList<T> list) => list[_rnd.Next(list.Count)];
        }
    }
}
