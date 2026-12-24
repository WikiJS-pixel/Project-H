using System;
using System.Collections.Generic;
using System.Linq;
using Game.Screens;

namespace Game.Check
{
    /// <summary>Tests for what is done with the hands: it always ends, at any frame rate, and never in a defeat.</summary>
    internal static class HandTests
    {
        public static void Run()
        {
            Saw();
            Cards();
        }

        private static void Saw()
        {
            foreach (var fps in new[] { 30, 60, 144, 2000 })
            {
                var saw = new SawWork();
                for (var part = 1; part <= SawWork.Parts; part++)
                {
                    saw.Begin(part);
                    saw.Update(HandInput.Nothing, 1f / fps);
                    var pulling = false;
                    var time = Play(saw, fps, 60, () => new HandInput { Digit = -1, Clicked = -1, Held = pulling = saw.IsMyTurn || pulling && saw.Place < 1 }, null);
                    Test.Is(saw.IsDone && saw.Place == 0 && Math.Abs(saw.Depth - part / (float)SawWork.Parts) < 0.001f && time > 2 && time < 7,
                        "part " + part + " of the sawing at " + fps + " fps takes " + time.ToString("0.0") + " s");
                }

                var twice = new SawWork { PressOnce = true };
                var odd = false;
                twice.Begin(1);
                Play(twice, fps, 60, () => new HandInput { Digit = -1, Clicked = -1, Held = twice.IsMyTurn && (odd = !odd) }, null);
                Test.Is(twice.IsDone, "short presses are enough for hands that cannot hold, at " + fps + " fps");
            }

            var idle = Begun(1);
            Play(idle, 60, 20, () => HandInput.Nothing, null);
            Test.Is(idle.Depth == 0 && idle.IsMyTurn, "Nicholas waits for as long as he has to");

            var early = Begun(1);
            for (var i = 0; i < 60; i++) early.Update(new HandInput { Held = true }, 1 / 60f);
            Test.Is(early.Place == 0, "the button that turned the line does not saw yet");

            var wild = Begun(1);
            var jams = 0;
            var held = false;
            Play(wild, 60, 200, () => new HandInput { Digit = -1, Clicked = -1, Held = _hands.Next(12) > 0 ? held : held = !held }, () => jams += wild.IsJammed ? 1 : 0);
            Test.Is(wild.IsDone && jams > 0, "wild hands only stop the saw now and then");

            var back = Begun(2);
            Test.Is(back.Depth == 0.5f && !back.IsDone, "somebody who comes back later finds the first part done");
        }

        private static SawWork Begun(int part)
        {
            var saw = new SawWork();
            saw.Begin(part);
            return saw;
        }

        private static readonly Random _hands = new Random(5);

        /// <summary>Every order in which Alexei can play his four cards.</summary>
        private static void Cards()
        {
            var results = new List<int>();
            for (var a = 0; a < 4; a++)
                for (var b = 0; b < 3; b++)
                    for (var d = 0; d < 2; d++)
                    {
                        var order = new[] { a, b, d, 0 };
                        var game = new CardWork();
                        for (var part = 1; part <= CardWork.Tricks; part++)
                        {
                            game.Begin(part);
                            var beats = false;
                            Play(game, 30, 60, () => game.IsMyTurn ? new HandInput { Clicked = -1, Digit = order[part - 1] } : HandInput.Nothing, () =>
                            {
                                if (game.Moment == CardMoment.Beat) beats = game.Cards.Any(game.CanBeat);
                                if (game.Moment == CardMoment.Beat && !beats) Test.Is(false, "a card is lit if it can beat hers");
                            });
                            Test.Is(game.IsDone, "each part ends");
                        }
                        Test.Is(game.Moment == CardMoment.ITake && game.MyTricks + game.HerTricks == 3, "Alexei wins the last trick with any card");
                        results.Add(game.MyTricks);
                        Test.Is(game.Cards.All(x => x.Rank != Rank.Queen || x.Suit != Suit.Hearts || x.Place == CardPlace.Sleeve), "until then nobody has seen the queen");
                        game.Begin(CardWork.Parts);
                        Play(game, 30, 60, () => HandInput.Nothing, null);
                        Test.Is(game.IsDone && game.Moment == CardMoment.SheTakes && game.Cards.Single(x => x.Place == CardPlace.HerTable).ToString() == "Queen of Hearts", "and then she puts down the queen of hearts");
                    }
            Test.Is(results.Max() == 3 && results.Min() == 0, "the honest tricks can all be won, and all be lost");

            var back = new CardWork();
            back.Begin(CardWork.Parts);
            back.Finish();
            Test.Is(back.Moment == CardMoment.SheTakes, "somebody who comes back after the game finds the queen on the table");
        }

        /// <summary>Returns the seconds it took.</summary>
        private static float Play(HandWork work, int fps, float limit, Func<HandInput> hands, Action after)
        {
            var frames = 0;
            for (; !work.IsDone && frames < limit * fps; frames++)
            {
                work.Update(hands(), 1f / fps);
                after?.Invoke();
            }
            return frames / (float)fps;
        }
    }
}
