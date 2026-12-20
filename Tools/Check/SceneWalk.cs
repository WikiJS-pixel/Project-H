using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Story;

namespace Game.Check
{
    /// <summary>Plays every real scene once down every path, on an otherwise empty playthrough.</summary>
    internal static class SceneWalk
    {
        private const int MaxPaths = 2000, MaxLines = 2000;

        /// <summary>Returns the number of errors.</summary>
        public static int Run(IReadOnlyList<GameContent> campaigns, string story, ISet<string> reached)
        {
            int errors = 0, scenes = 0, paths = 0;
            var done = new HashSet<string>();
            foreach (var content in campaigns)
                foreach (var day in content.Days)
                    foreach (var id in day.Phases.SelectMany(p => p.Activities).Where(done.Add))
                    {
                        scenes++;
                        try { paths += Walk(content, day.Id, id, story, reached); }
                        catch (Exception e)
                        {
                            errors += Report.Error("C11", "'" + id + "': " + e.Message);
                        }
                    }
            Console.WriteLine($"Scenes: {scenes} played down {paths} paths. {errors} errors.");
            return errors;
        }

        private static int Walk(GameContent content, string day, string activity, string story, ISet<string> reached)
        {
            var start = new GameState { Day = day, Running = activity };
            var waiting = new Stack<List<string>>();
            waiting.Push(new List<string>());
            var paths = 0;

            // Every path is reached by repeating its choices, exactly as loading a save does.
            while (waiting.Count > 0)
            {
                if (++paths > MaxPaths) throw new InvalidOperationException("there are too many paths. Is there a loop?");
                var choices = waiting.Pop();
                var session = new Session(content, start);
                session.Rejected += why => throw new InvalidOperationException("a command was refused. " + why);
                var player = new ActivityPlayer(story, session);
                player.Begin(choices);

                var lines = 0;
                for (var line = player.Next(); line != null; line = player.Next())
                {
                    if (line.Id == null) throw new InvalidOperationException("a line was shown without an #id:");
                    reached.Add(line.Id);
                    if (++lines > MaxLines) throw new InvalidOperationException("the scene never stops");
                }
                foreach (var option in player.Options().Reverse())
                {
                    reached.Add(option.Id);
                    waiting.Push(new List<string>(choices) { option.Id });
                }
            }
            return paths;
        }
    }
}
