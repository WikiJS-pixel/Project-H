using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Story;

namespace Game.App
{
    /// <summary>
    /// Plays the game by itself, with random choices, up to a part of a day. For the developer panel:
    /// the state it returns could have come from a real player, with pages, trust and people already gone.
    /// The same seed always plays the same game.
    /// </summary>
    public sealed class AutoPlayer
    {
        private const int MostSteps = 20000;

        private readonly GameContent _content;
        private readonly ActivityPlayer _player;

        public AutoPlayer(GameContent content, string storyJson)
        {
            _content = content;
            _player = new ActivityPlayer(storyJson, new Session(content));
        }

        /// <param name="phase">The part of the day, counted from 0. 0 is the morning.</param>
        public GameState PlayTo(string day, int seed, int phase = 0)
        {
            if (_content.Days.All(d => d.Id != day || d.Phases.Count <= phase)) throw new ArgumentException("There is no day '" + day + "' with a part " + phase);
            var random = new Random(seed);
            var session = new Session(_content);
            session.Rejected += why => throw new InvalidOperationException(why);
            _player.Use(session);

            for (var step = 0; step < MostSteps; step++)
            {
                var s = session.State;
                if (s.Day == day && s.Phase == phase) return s;
                var next = session.Rules.GetNext(s);
                switch (next.Kind)
                {
                    case NextKind.Play: Play(session, next.Activities[0], random); break;
                    case NextKind.Explore: Explore(session, next, random); break;
                    case NextKind.WriteFile: Write(session, random); session.Submit(new Advance()); break;
                    case NextKind.Advance: session.Submit(new Advance()); break;
                    default: throw new InvalidOperationException("The game ended before '" + day + "'");
                }
            }
            throw new InvalidOperationException("'" + day + "' was never reached");
        }

        private void Play(Session session, string activity, Random random)
        {
            if (session.State.Running == null) session.Submit(new StartActivity(activity));
            _player.Begin();
            while (true)
            {
                while (_player.Next() != null) { }
                var options = _player.Options();
                if (options.Count == 0) break;
                _player.Choose(Any(options, random).Id);
            }
            session.Submit(new FinishActivity());
        }

        /// <summary>One step: something to do here, or a walk through a door.</summary>
        private void Explore(Session session, Next next, Random random)
        {
            var here = next.Activities.Where(a => _content.Activities[a].Place == session.State.Place).ToList();
            if (here.Count > 0 && (next.Exits.Count == 0 || random.Next(2) == 0)) Play(session, Any(here, random), random);
            else if (next.Exits.Count > 0) session.Submit(new Enter(Any(next.Exits, random).To));
        }

        private void Write(Session session, Random random)
        {
            var today = session.State.Observed.Where(o => _content.Observations[o].Day == session.State.Day)
                .OrderBy(_ => random.Next()).Take(random.Next(Rules.MaxEntries + 1)).ToList();
            foreach (var o in today) session.Submit(new WriteEntry(o, (Framing)random.Next(3)));
        }

        private static T Any<T>(IReadOnlyList<T> list, Random random) => list[random.Next(list.Count)];
    }
}
