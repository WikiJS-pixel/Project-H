using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Game.Screens;
using Game.World;

namespace Game.Check
{
    /// <summary>Tests for walking: lines join where they should, and a figure arrives, turns and stops as it should.</summary>
    internal static class WalkTests
    {
        // A floor from 0 to 10, stairs that leave it at 4 and end on an upper floor, and an island nobody can reach.
        private static readonly Vector2[] Floor = { V(0, 0), V(6, 0), V(10, 0) };
        private static readonly Vector2[] Stairs = { V(4, 0.05f), V(7, 3) };
        private static readonly Vector2[] Upper = { V(7, 3), V(12, 3) };
        private static readonly Vector2[] Island = { V(20, 0), V(22, 0) };

        public static void Run()
        {
            Joining();
            Steering();
            Moving();
            Holding();
            Approaching();
            Choosing();
        }

        private static void Choosing()
        {
            ChoiceList list = null;
            int Do(ChoiceInput input, int frames = 1)
            {
                var given = -1;
                for (var i = 0; i < frames && given < 0; i++)
                {
                    given = list.Update(input, 1 / 60f);
                    input.Clicked = input.UsePressed = false;
                    input.Move = 0;
                    input.Digit = -1;
                }
                return given;
            }
            ChoiceInput With(Func<ChoiceInput, ChoiceInput> change) => change(ChoiceInput.Nothing);
            ChoiceInput Over(int row, bool click = false) => With(i => { i.Hovered = row; i.Clicked = click; i.MouseHeld = click; return i; });
            ChoiceInput Down(int by) => With(i => { i.Move = by; return i; });
            ChoiceInput Digit(int d) => With(i => { i.Digit = d; return i; });
            var use = With(i => { i.UsePressed = i.UseHeld = true; return i; });
            var stillHeld = With(i => { i.UseHeld = true; return i; });
            void Begin(params bool[] mustHold) { list = new ChoiceList(); list.Show(mustHold); }

            Begin(false, false, false);
            Test.Is(Do(use) == -1 && Do(stillHeld, 60) == -1 && list.Marked == -1, "a key that was held before the choices came does nothing");
            Do(ChoiceInput.Nothing);
            Test.Is(Do(use) == -1 && list.Marked == 0, "its next press only marks the first answer");
            Do(ChoiceInput.Nothing);
            Test.Is(Do(use) == 0, "and the one after gives it");

            Begin(false, false, false);
            Do(ChoiceInput.Nothing);
            Do(Down(-1));
            Test.Is(list.Marked == 2, "up begins at the bottom");
            Do(Down(1));
            Test.Is(list.Marked == 0 && Do(use) == 0, "down goes round to the top, and the key gives the answer");

            Begin(false, false);
            Do(Over(1));
            Do(With(i => { i.Hovered = 1; i.Move = -1; return i; }));
            Do(Over(1), 10);
            Test.Is(list.Marked == 0, "a mouse that lies still does not fight with the keys");
            Test.Is(Do(Over(1, true)) == 1, "a click gives the answer under the mouse");
            Begin(false, true);
            Do(ChoiceInput.Nothing);
            Test.Is(Do(Digit(5)) == -1 && Do(Digit(0)) == 0, "a number gives its answer, a number too high does nothing");

            Begin(false, true);
            Do(ChoiceInput.Nothing);
            Test.Is(Do(Digit(1)) == -1 && list.Marked == 1, "a number only marks an important answer");
            Test.Is(Do(use, 20) == -1 && list.Progress(1) > 0.3f && list.Progress(0) == 0, "a short press is not enough for it");
            Do(ChoiceInput.Nothing);
            Test.Is(list.Progress(1) == 0 && Do(use, 60) == 1, "holding the key gives it");
            Begin(false, true);
            Do(Over(1));
            Test.Is(Do(Over(1, true), 60) == 1, "so does holding the mouse");
            Begin(false, true, true);
            Do(Over(1));
            Do(Over(1, true), 20);
            Do(With(i => { i.Hovered = 2; i.MouseHeld = true; return i; }), 60);
            Test.Is(list.Marked == 2 && list.Progress(2) == 0, "sliding to another answer while holding gives neither");
            Begin(true);
            list.Hold.Twice = true;
            Do(ChoiceInput.Nothing);
            Do(Down(1));
            Test.Is(Do(use) == -1 && list.Progress(0) == 0.5f && Do(ChoiceInput.Nothing) == -1 && Do(use) == 0, "with two presses the second one gives it");
        }

        private static void Holding()
        {
            var hold = new HoldGesture();
            bool For(bool held, float seconds) { var done = false; for (var t = 0f; t < seconds; t += 0.01f) done |= hold.Update(held, 0.01f); return done; }
            Test.Is(!For(true, 0.5f) && hold.Progress > 0.8f && !For(false, 0.1f) && hold.Progress == 0, "letting go too early confirms nothing");
            Test.Is(For(true, 0.7f), "holding long enough confirms");
            Test.Is(!For(true, 2f), "holding on does not confirm again");
            For(false, 0.1f);
            Test.Is(For(true, 0.7f), "after letting go it can be confirmed again");

            hold = new HoldGesture { Twice = true };
            Test.Is(!For(true, 2f) && !For(false, 0.2f) && For(true, 0.05f), "with two presses the second one confirms, and holding does nothing");
            For(false, 0.1f);
            Test.Is(!For(true, 0.1f) && !For(false, 4f) && !For(true, 0.1f), "a second press that comes too late is a first one");
        }

        private static void Approaching()
        {
            // A door at 0, a girl at 5 whose talk takes the time, and a chest at 9.
            Reachable At(float stand, float x, bool main) => new Reachable(V(stand, 0), V(x - 0.5f, 0), V(x + 0.5f, 2), main);
            var map = new WalkMap(new IReadOnlyList<Vector2>[] { Floor });
            WalkMotion m = null;
            var used = new List<int>();
            Approach a = null;
            void Begin(float x, bool twice = false)
            {
                used.Clear();
                m = new WalkMotion(map, new Gait(), V(x, 0));
                a = new Approach();
                a.Hold.Twice = twice;
                a.Walk += to => m.WalkTo(to, false);
                a.Used += used.Add;
                a.Show(new[] { At(0.5f, 0, false), At(4, 5, true), At(8, 9, false) });
            }
            void Frames(int n, Hands hands) { for (var i = 0; i < n; i++) { if (i > 0) { hands.Clicked = false; hands.UsePressed = false; } a.Update(m.Position, m.HasTarget, hands, 1 / 60f); m.Update(1 / 60f); } }
            Hands Click(float x, bool held = false) => new Hands { Mouse = V(x, 1), Clicked = true, MouseHeld = held };
            var nothing = new Hands { Mouse = V(7, 5) };

            Begin(6);
            Frames(1, Click(9));
            Frames(30, nothing);
            Test.Is(used.Count == 0 && a.Goal == 2, "it goes there first");
            Frames(120, nothing);
            Test.Is(used.SequenceEqual(new[] { 2 }) && Near(m.Position, V(8, 0)), "an ordinary spot is used on arrival, once");

            Begin(6);
            Frames(1, Click(9));
            Frames(5, nothing);
            Frames(5, new Hands { Steering = true });
            m.Stop();
            Frames(200, nothing);
            Test.Is(used.Count == 0 && a.Goal == -1, "walking away with the keys forgets it");
            Begin(6);
            Frames(1, Click(9));
            Test.Is(!a.Update(m.Position, m.HasTarget, new Hands { Mouse = V(7, 1), Clicked = true }, 1 / 60f) && a.Goal == -1, "so does a click on the floor");

            Begin(6);
            Frames(1, Click(5));
            Frames(200, nothing);
            Test.Is(used.Count == 0 && a.Goal == 1, "a main spot is not used by arriving");
            Frames(20, Click(5, true));
            Test.Is(used.Count == 0 && a.Hold.Progress > 0.3f, "nor by a short press");
            Frames(1, nothing);
            Frames(60, Click(5, true));
            Test.Is(used.SequenceEqual(new[] { 1 }), "it must be held");
            Begin(6);
            Frames(240, Click(5, true));
            Test.Is(used.SequenceEqual(new[] { 1 }), "one long press walks there and confirms");

            Begin(3.5f);
            Frames(1, nothing);
            Test.Is(a.Near == 1, "the closest spot is ready for the use key");
            Frames(90, new Hands { UsePressed = true, UseHeld = true });
            Test.Is(used.SequenceEqual(new[] { 1 }), "holding the use key works the same way");
            Begin(6);
            Frames(1, nothing);
            Frames(30, new Hands { UsePressed = true, UseHeld = true });
            Test.Is(a.Near == -1 && used.Count == 0, "the use key does nothing far from everything");

            Begin(4, true);
            Frames(3, Click(5, true));
            Frames(10, nothing);
            Test.Is(used.Count == 0 && a.Hold.Progress == 0.5f, "with two presses the first one only asks");
            Frames(3, Click(5, true));
            Test.Is(used.SequenceEqual(new[] { 1 }), "and the second one confirms");
        }

        private static void Joining()
        {
            var map = new WalkMap(new IReadOnlyList<Vector2>[] { Floor, Stairs, Upper, Island });
            Test.Is(Near(map.At(map.Nearest(V(3, 2))), V(3, 0)), "a click on the wall goes to the floor under it");
            Test.Is(Near(map.At(map.Nearest(V(-5, 0))), V(0, 0)), "a click outside goes to the end of the floor");
            Test.Is(Near(map.At(map.Nearest(V(21, 1), map.Nearest(V(0, 0)))), V(12, 3)), "a click on an island goes to the nearest place that can be reached");

            var up = map.Route(map.Nearest(V(1, 0)), map.Nearest(V(11, 3)));
            var stairs = Vector2.Distance(V(4, 0), V(7, 3));
            Test.Is(up != null && Math.Abs(up.Sum(l => l.Length) - (3 + stairs + 4)) < 0.02f, "the way leads up the stairs, from the middle of the floor");
            Test.Is(map.Route(map.Nearest(V(1, 0)), map.Nearest(V(21, 0))) == null, "there is no way to the island");
            Test.Is(map.Route(map.Nearest(V(1, 0)), map.Nearest(V(1, 0))).Sum(l => l.Length) == 0, "the way to where one stands is empty");

            var crossing = new WalkMap(new IReadOnlyList<Vector2>[] { Floor, new[] { V(5, -3), V(5, 3) } });
            Test.Is(crossing.Route(crossing.Nearest(V(1, 0)), crossing.Nearest(V(5, 3))) == null, "lines that only cross are not joined");

            var ring = new WalkMap(new IReadOnlyList<Vector2>[] { new[] { V(0, 0), V(10, 0) }, new[] { V(0, 0), V(0, 1), V(10, 1), V(10, 0) } });
            Test.Is(ring.Route(ring.Nearest(V(1, 0)), ring.Nearest(V(0.5f, 1))).Sum(l => l.Length) < 3, "of two ways the shorter one is taken");
            Test.Is(new WalkMap(new IReadOnlyList<Vector2>[] { new[] { V(1, 1) } }).IsEmpty, "a line with one point is no line");
        }

        private static void Steering()
        {
            var map = new WalkMap(new IReadOnlyList<Vector2>[] { Floor, Stairs, Upper });
            var right = map.Step(map.Nearest(V(1, 0)), V(1, 0), 8, out _);
            Test.Is(Near(map.At(right), V(9, 0)), "holding right walks past the stairs");
            var up = map.Step(map.Nearest(V(1, 0)), V(1, 1), 3 + Vector2.Distance(V(4, 0), V(7, 3)), out _);
            Test.Is(Near(map.At(up), V(7, 3)), "holding right and up takes the stairs");
            map.Step(map.Nearest(V(10, 0)), V(1, 0), 1, out var walked);
            Test.Is(walked == 0, "nobody walks through the end of the floor");
            map.Step(map.Nearest(V(2, 0)), V(0, 1), 1, out walked);
            Test.Is(walked == 0, "up does nothing on a flat floor");
        }

        private static void Moving()
        {
            var map = new WalkMap(new IReadOnlyList<Vector2>[] { Floor, Stairs, Upper });
            var gait = new Gait();
            WalkMotion At(float x) => new WalkMotion(map, gait, V(x, 0));

            foreach (var frame in new[] { 1 / 20f, 1 / 60f, 1 / 144f })
            {
                var m = At(1);
                var arrived = 0;
                m.Arrived += () => arrived++;
                m.WalkTo(V(11, 3), false);
                var farthest = 0f;
                var time = 0f;
                var last = m.Position;
                while (m.HasTarget && time < 20) { m.Update(frame); time += frame; farthest = Math.Max(farthest, Vector2.Distance(last, m.Position) / frame); last = m.Position; }
                Test.Is(arrived == 1 && Near(m.Position, V(11, 3)) && m.Speed == 0, "it arrives exactly, once, and stands still");
                Test.Is(time > 4.6f && time < 5.0f, "the walk takes the same time at any frame rate, here " + time);
                Test.Is(farthest < gait.Walk * 1.02f, "it never jumps ahead");
            }

            var back = At(5);
            back.WalkTo(V(9, 0), false);
            Run(back, 0.5f);
            var before = back.Position.X;
            back.WalkTo(V(1, 0), true);
            back.Update(1 / 60f);
            Test.Is(back.Position.X == before && back.Facing < 1, "it turns before it walks back");
            Run(back, 0.3f);
            Test.Is(back.Position.X < before && back.Facing == -1 && back.Speed > gait.Walk, "then it walks back, faster after a double click");

            var held = At(5);
            for (var i = 0; i < 60; i++) { held.Steer(V(1, 0), false); held.Update(1 / 60f); }
            Test.Is(Math.Abs(held.Speed - gait.Walk) < 0.01f, "a held key walks at full speed");
            var released = held.Position.X;
            held.Steer(V(0, 0), false);
            Run(held, 0.5f);
            Test.Is(held.Speed == 0 && held.Position.X - released < 0.2f, "after the key is released it stops within a hand's breadth of a step, here " + (held.Position.X - released));

            // The editor may draw thousands of frames a second. The first steps are then very short, but they are steps.
            foreach (var rate in new[] { 30, 60, 144, 500, 1000, 3000, 10000 })
            {
                var m = At(0);
                for (var i = 0; i < rate * 3; i++) { m.Steer(V(1, 0), false); m.Update(1f / rate); }
                Test.Is(Math.Abs(m.Position.X - 7) < 0.15f, "three seconds of a held key are seven metres at " + rate + " frames a second, here " + m.Position.X);
                for (var i = 0; i < rate; i++) { m.Steer(V(0, 0), false); m.Update(1f / rate); }
                Test.Is(m.Speed == 0, "and it stops at " + rate);
                for (var i = 0; i < rate * 5; i++) { m.Steer(V(1, 1), false); m.Update(1f / rate); }
                Test.Is(Near(m.Position, V(10, 0)), "at the end of the floor it stands at " + rate);

                var climber = At(3.5f);
                for (var i = 0; i < rate * 2; i++) { climber.Steer(V(1, 1), false); climber.Update(1f / rate); }
                Test.Is(climber.Position.Y > 1, "it takes the stairs at " + rate + ", here " + climber.Position);

                var clicked = At(1);
                clicked.WalkTo(V(11, 3), false);
                for (var i = 0; i < rate * 5; i++) clicked.Update(1f / rate);
                Test.Is(!clicked.HasTarget && Near(clicked.Position, V(11, 3)), "a click arrives at " + rate + " frames a second, here " + clicked.Position);
            }

            held.WalkTo(V(9, 0), false);
            Run(held, 0.2f);
            held.Steer(V(-1, 0), false);
            Test.Is(!held.HasTarget, "a key takes over from a click");
            var wall = At(9.9f);
            for (var i = 0; i < 60; i++) { wall.Steer(V(1, 0), false); wall.Update(1 / 60f); }
            Test.Is(wall.Speed == 0 && Near(wall.Position, V(10, 0)), "at the end of the floor it stands, and does not walk on the spot");

            var here = At(3);
            var done = false;
            here.Arrived += () => done = true;
            here.WalkTo(V(3, 0), false);
            Run(here, 0.1f);
            Test.Is(done, "a click on where it stands counts as arriving");
        }

        private static void Run(WalkMotion m, float seconds) { for (var t = 0f; t < seconds; t += 1 / 60f) m.Update(1 / 60f); }
        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static bool Near(Vector2 a, Vector2 b) => Vector2.Distance(a, b) < 0.03f;
    }
}
