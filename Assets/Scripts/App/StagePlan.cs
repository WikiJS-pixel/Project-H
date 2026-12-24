using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{
    /// <summary>One thing that can be done at a spot: walk through a door, or start an activity. Names are text ids.</summary>
    public sealed record SpotUse(string Spot, string Exit, string Activity, bool Main, IReadOnlyList<string> Names);

    /// <summary>Somebody who stands at a spot.</summary>
    public sealed record Presence(string Person, string Spot, string Pose);

    /// <summary>
    /// Turns what the rules allow into what is to be seen in the place where Alexei stands.
    /// Uses no Unity types, so the check tool can test it with every day of the game.
    /// </summary>
    public static class StagePlan
    {
        /// <summary>A line or two about somebody Alexei has met: only what he knows from the first meeting.</summary>
        public static string NoteOf(string person) => "person." + person + ".note";

        /// <summary>Everything that can be used here. A spot has one use: a door, or else the first activity on it.</summary>
        public static IReadOnlyList<SpotUse> Uses(GameState state, Next next, GameContent content)
        {
            if (next.Kind != NextKind.Explore) return Array.Empty<SpotUse>();
            var doors = next.Exits.Select(e => new SpotUse(e.Spot, e.To, null, false, new[] { "place." + e.To }));
            var activities = next.Activities.Select(a => content.Activities[a]).Where(a => a.Place == state.Place)
                .Select(a => new SpotUse(a.Spot, null, a.Id, a.Main, NamesOf(a)));
            return doors.Concat(activities).GroupBy(u => u.Spot).Select(g => g.First()).ToList();
        }

        /// <summary>
        /// Everybody who is here: the cast of the phase, and whoever an activity needs but the cast does not mention.
        /// Someone who is there only sometimes never appears, so that nobody learns too early who is gone.
        /// </summary>
        public static IReadOnlyList<Presence> People(GameState state, Next next, GameContent content)
        {
            if (next.Kind != NextKind.Explore) return Array.Empty<Presence>();
            var phase = content.Days.First(d => d.Id == state.Day).Phases[state.Phase];
            var people = next.Cast.Where(c => c.Place == state.Place).Select(c => new Presence(c.Person, c.Spot, c.Pose)).ToList();
            var known = new HashSet<string>(phase.Cast.Select(c => c.Person));
            foreach (var a in phase.Activities.Where(id => next.Activities.Contains(id) || state.Done.Contains(id)).Select(id => content.Activities[id]))
                foreach (var person in a.With.Where(p => a.Place == state.Place && known.Add(p)))
                    people.Add(new Presence(person, a.Spot, null));
            return people;
        }

        /// <summary>
        /// Everybody who is to be seen while an activity runs: whoever stood here already, and whoever it needs.
        /// Ask once, when it begins. The talk itself may change who should be here, but nobody vanishes in the middle of it.
        /// </summary>
        public static IReadOnlyList<Presence> PeopleIn(GameState state, Rules rules, GameContent content)
        {
            if (state.Running == null) return People(state, rules.GetNext(state), content);
            var activity = content.Activities[state.Running];
            var before = state with { Running = null };
            var people = People(before, rules.GetNext(before), content).ToList();
            people.AddRange(activity.With.Where(p => people.All(x => x.Person != p)).Select(p => new Presence(p, activity.Spot, null)));
            return people;
        }

        /// <summary>
        /// The first moment of the story in which Alexei can be in this place: a day, a part of it, and the spot where he comes in.
        /// The spot is null if that part begins there by itself. For the developer.
        /// </summary>
        public static (string Day, int Phase, string Spot)? FirstVisit(string place, GameContent content)
        {
            var parts = content.Days.SelectMany(d => d.Phases.Select((p, i) => (Day: d.Id, Phase: p, Index: i))).ToList();
            foreach (var x in parts)
                if (x.Phase.Place == place) return (x.Day, x.Index, null);
            var door = content.Places.Values.SelectMany(p => p.Exits).FirstOrDefault(e => e.To == place);
            foreach (var x in parts)
                if (x.Phase.Kind == PhaseKind.Explore && x.Phase.Places.Contains(place) && door != null) return (x.Day, x.Index, door.Arrive);
            foreach (var x in parts)
                if (x.Phase.Kind == PhaseKind.Scenes && x.Phase.Activities.Any(a => content.Activities[a].Place == place)) return (x.Day, x.Index, null);
            return null;
        }

        /// <summary>Who one goes to. An activity that names nobody is called after its spot.</summary>
        private static IReadOnlyList<string> NamesOf(ActivityDef a) =>
            a.With.Count > 0 ? a.With.Select(p => "person." + p).ToList() : new List<string> { SpotName(a) };

        private static string SpotName(ActivityDef a) => "spot." + a.Place + "." + a.Spot;

        /// <summary>The names of spots that the interface needs, because nobody can be named there.</summary>
        public static IEnumerable<string> SpotNames(GameContent content) =>
            content.Days.SelectMany(d => d.Phases).Where(p => p.Kind == PhaseKind.Explore).SelectMany(p => p.Activities)
                .Where(content.Activities.ContainsKey).Select(a => content.Activities[a]).Where(a => a.With.Count == 0).Select(SpotName).Distinct();
    }
}
