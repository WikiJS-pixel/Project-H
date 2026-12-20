using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>What the journal shows. Calculated, never stored. It never says who is missing from the File.</summary>
    public static class Journal
    {
        public static IReadOnlyList<string> PeopleMet(GameState state, GameContent content) =>
            state.Done.SelectMany(a => content.Activities[a].With).Distinct().ToList();

        public static IReadOnlyList<string> Terms(GameState state, GameContent content)
        {
            var days = content.Days.Select(d => d.Id).ToList();
            return content.Terms.Values.Where(t => days.IndexOf(t.Day) <= days.IndexOf(state.Day)).Select(t => t.Id).ToList();
        }
    }
}
