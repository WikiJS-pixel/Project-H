using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public enum NextKind { Play, Explore, WriteFile, Advance, End }

    /// <summary>What the game shows now. Unity and the test player both follow it.</summary>
    public sealed record Next(NextKind Kind)
    {
        /// <summary>Play: the one to play. Explore: everything that can be started now, in every open place.</summary>
        public IReadOnlyList<string> Activities { get; init; } = Array.Empty<string>();

        /// <summary>Explore: doors that open from where Alexei stands.</summary>
        public IReadOnlyList<ExitDef> Exits { get; init; } = Array.Empty<ExitDef>();
        public IReadOnlyList<CastDef> Cast { get; init; } = Array.Empty<CastDef>();
    }

    /// <summary>Pure rules: the same state and command always give the same result.</summary>
    public sealed class Rules
    {
        public const int MaxEntries = 3, TrustLimit = 3;
        public const string FileDecision = "file", Burned = "burned";

        private readonly GameContent _content;

        public Rules(GameContent content) { _content = content; }

        public GameState NewGame() => Arrive(new GameState { Day = _content.Days[0].Id });

        public static TrustBand Band(GameState state, TrustGroup group)
        {
            state.Trust.TryGetValue(group, out var value);
            return value <= -2 ? TrustBand.Cold : value >= 2 ? TrustBand.Warm : TrustBand.Neutral;
        }

        public Next GetNext(GameState s)
        {
            if (s.Over) return new Next(NextKind.End);
            if (s.Running != null) return new Next(NextKind.Play) { Activities = new[] { s.Running } };

            var phase = CurrentPhase(s);
            if (phase.Kind == PhaseKind.CaseFile) return new Next(NextKind.WriteFile);

            var open = phase.Activities
                .Where(a => !s.Done.Contains(a) && IsMet(_content.Activities[a].Needs, s)).ToList();

            if (phase.Kind == PhaseKind.Scenes)
                return open.Count == 0 ? new Next(NextKind.Advance) : new Next(NextKind.Play) { Activities = new[] { open[0] } };

            if (phase.Activities.Any(a => _content.Activities[a].Main && s.Done.Contains(a))) return new Next(NextKind.Advance);

            return new Next(NextKind.Explore)
            {
                Activities = open,
                Exits = _content.Places[s.Place].Exits.Where(e => phase.Places.Contains(e.To) && IsMet(e.Needs, s)).ToList(),
                Cast = phase.Cast.Where(c => IsMet(c.Needs, s)).ToList()
            };
        }

        public Result Apply(GameState s, GameCommand command)
        {
            Result Ok(GameState next) => new Result(next, null);
            Result No(string why) => new Result(s, command.GetType().Name + ": " + why);

            if (s.Over) return No("the campaign is over");
            var fileClosed = s.Decisions.ContainsKey(FileDecision);

            switch (command)
            {
                case StartActivity c:
                    if (s.Running != null) return No("another activity is running");
                    var next = GetNext(s);
                    if (!next.Activities.Contains(c.Activity)) return No("not available: " + c.Activity);
                    var activity = _content.Activities[c.Activity];
                    if (next.Kind == NextKind.Explore && activity.Place != s.Place) return No("not here: " + c.Activity);
                    return Ok(s with { Running = c.Activity, Place = activity.Place, Spot = activity.Spot });

                case Enter c:
                    var exit = GetNext(s).Exits.FirstOrDefault(e => e.To == c.Place);
                    if (exit == null) return No("no open door to " + c.Place);
                    return Ok(s with { Place = exit.To, Spot = exit.Arrive });

                case FinishActivity _:
                    if (s.Running == null) return No("nothing is running");
                    return Ok(_content.Activities[s.Running].Repeats
                        ? s with { Running = null }
                        : s with { Done = Plus(s.Done, s.Running), Running = null });

                case SetFlag c:
                    if (!_content.Flags.ContainsKey(c.Flag)) return No("unknown flag " + c.Flag);
                    return Ok(s.Flags.Contains(c.Flag) ? s : s with { Flags = Plus(s.Flags, c.Flag) });

                case AddTrust c:
                    if (Math.Abs(c.Delta) != 1) return No("trust moves by one step");
                    s.Trust.TryGetValue(c.Group, out var old);
                    var value = Math.Max(-TrustLimit, Math.Min(TrustLimit, old + c.Delta));
                    return Ok(s with { Trust = new Dictionary<TrustGroup, int>(Copy(s.Trust)) { [c.Group] = value } });

                case Observe c:
                    if (!_content.Observations.TryGetValue(c.Observation, out var seen)) return No("unknown observation " + c.Observation);
                    if (seen.Day != s.Day) return No(c.Observation + " belongs to another day");
                    return Ok(s.Observed.Contains(c.Observation) ? s : s with { Observed = Plus(s.Observed, c.Observation) });

                case Decide c:
                    if (!_content.Decisions.TryGetValue(c.Decision, out var decision)) return No("unknown decision " + c.Decision);
                    if (!decision.Options.Contains(c.Option)) return No("unknown option " + c.Option);
                    if (s.Decisions.ContainsKey(c.Decision)) return No("already decided: " + c.Decision);
                    return Ok(s with { Decisions = new Dictionary<string, string>(Copy(s.Decisions)) { [c.Decision] = c.Option } });

                case WriteEntry c:
                    if (fileClosed) return No("the File is closed");
                    if (CurrentPhase(s).Kind != PhaseKind.CaseFile) return No("not evening yet");
                    if (!s.Observed.Contains(c.Observation)) return No("not observed");
                    if (_content.Observations[c.Observation].Day != s.Day) return No("that day is over");
                    var today = s.Pages.LastOrDefault(p => p.Day == s.Day) ?? new FilePage(s.Day, Array.Empty<FileEntry>());
                    if (today.Entries.Count >= MaxEntries) return No("the page is full");
                    if (today.Entries.Any(e => e.Observation == c.Observation)) return No("already written");
                    var written = today with { Entries = Plus(today.Entries, new FileEntry(c.Observation, c.Framing)) };
                    return Ok(s with { Pages = Plus(s.Pages.Where(p => p.Day != s.Day), written) });

                case TearPage c:
                    if (fileClosed) return No("the File is closed");
                    if (CurrentPhase(s).Kind != PhaseKind.CaseFile) return No("not evening yet");
                    if (!s.Pages.Any(p => p.Day == c.Day && p.Sealed && !p.Torn)) return No("no such page");
                    return Ok(s with { Pages = s.Pages.Select(p => p.Day == c.Day ? p with { Torn = true } : p).ToList() });

                case Advance _:
                    return DoAdvance(s);

                default:
                    return No("unknown command");
            }
        }

        private Result DoAdvance(GameState s)
        {
            var kind = GetNext(s).Kind;
            if (kind != NextKind.Advance && kind != NextKind.WriteFile) return new Result(s, "Advance: the phase is not finished");

            var day = _content.Days.First(d => d.Id == s.Day);
            var pages = s.Pages.ToList();

            if (kind == NextKind.WriteFile)
            {
                if (!pages.Any(p => p.Day == s.Day)) pages.Add(new FilePage(s.Day, Array.Empty<FileEntry>()));
                pages = pages.Select(p => p with { Sealed = true }).ToList();
            }

            if (s.Phase + 1 < day.Phases.Count)
                return new Result(Arrive(s with { Pages = pages, Phase = s.Phase + 1 }), null);

            if (day.LidinCopies) pages = pages.Select(p => p.Torn ? p : p with { Copied = true }).ToList();

            // By the next day the page has been read. Tearing it out after that does not take the words back.
            pages = pages.Select(p => p.Torn ? p : p with { Read = true }).ToList();

            var index = _content.Days.ToList().IndexOf(day);
            return new Result(index + 1 < _content.Days.Count
                ? Arrive(s with { Pages = pages, Day = _content.Days[index + 1].Id, Phase = 0 })
                : s with { Pages = pages, Over = true }, null);
        }

        private GameState Arrive(GameState s)
        {
            var phase = CurrentPhase(s);
            return phase.Place == null ? s : s with { Place = phase.Place, Spot = phase.Spot };
        }

        private PhaseDef CurrentPhase(GameState s) => _content.Days.First(d => d.Id == s.Day).Phases[s.Phase];

        private static bool IsMet(Needs needs, GameState s) =>
            needs == null
            || (needs.Flags.All(s.Flags.Contains)
                && !needs.NotFlags.Any(s.Flags.Contains)
                && needs.Warm.All(g => Band(s, g) == TrustBand.Warm));

        private static List<T> Plus<T>(IEnumerable<T> list, T item) => new List<T>(list) { item };

        private static Dictionary<TKey, TValue> Copy<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> source) =>
            source.ToDictionary(p => p.Key, p => p.Value);
    }
}
