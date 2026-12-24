using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.World
{
    /// <summary>How a figure moves. One unit is about a metre.</summary>
    [Serializable]
    public sealed class Gait
    {
        public float Walk = 2.4f, Fast = 4.6f;

        /// <summary>Units per second, per second. High enough that nothing slides, low enough that nothing jerks.</summary>
        public float Quicken = 16, Slow = 22;

        /// <summary>Seconds to turn round. A figure turns before it walks the other way.</summary>
        public float Turn = 0.12f;
    }

    /// <summary>
    /// Moves one figure along a WalkMap, to a target or the way a key or stick points. Uses no Unity types.
    /// Call Update once a frame. The result does not depend on the length of a frame.
    /// </summary>
    public sealed class WalkMotion
    {
        private const float Slowest = 0.35f, LongestStep = 0.02f;

        private readonly WalkMap _map;
        private readonly Gait _gait;
        private IReadOnlyList<WalkLeg> _legs = Array.Empty<WalkLeg>();
        private int _leg;
        private Vector2 _direction;
        private float _push;          // how far the stick is pressed, from 0 to 1
        private bool _fast;
        private float _side = 1;      // the way it wants to face

        public WalkPoint Point { get; private set; }
        public Vector2 Position => _map.At(Point);
        public float Speed { get; private set; }

        /// <summary>From -1, left, to 1, right. In between it is turning.</summary>
        public float Facing { get; private set; } = 1;

        /// <summary>How far it has walked in all, for steps and sounds.</summary>
        public float Walked { get; private set; }

        public bool HasTarget => _leg < _legs.Count;
        public bool IsMoving => Speed > 0;

        /// <summary>The target was reached. Not raised if something else happened first.</summary>
        public event Action Arrived;

        public WalkMotion(WalkMap map, Gait gait, Vector2 start)
        {
            _map = map;
            _gait = gait;
            Point = map.Nearest(start);
        }

        /// <summary>Walks to the point of the lines that is closest to the target. A new target replaces the old one at once.</summary>
        public void WalkTo(Vector2 target, bool fast)
        {
            _legs = _map.Route(Point, _map.Nearest(target, Point)) ?? Array.Empty<WalkLeg>();
            _leg = 0;
            _fast = fast;
            _push = 0;
            if (_legs.Count == 0) Arrived?.Invoke();
        }

        /// <summary>Walks while a key or stick is held. Zero lets go.</summary>
        public void Steer(Vector2 direction, bool fast)
        {
            var push = Math.Min(1, direction.Length());
            if (push < 0.2f)
            {
                _push = 0;
                return;
            }
            _legs = Array.Empty<WalkLeg>();
            _leg = 0;
            _direction = direction;
            _push = push;
            _fast = fast;
        }

        public void Stop()
        {
            _legs = Array.Empty<WalkLeg>();
            _leg = 0;
            _push = 0;
        }

        public void Face(float side) => _side = side < 0 ? -1 : 1;

        public void Update(float seconds)
        {
            // Long frames are cut into short ones, so that a slow computer walks the same way as a fast one.
            while (seconds > 0)
            {
                var step = Math.Min(seconds, LongestStep);
                seconds -= step;
                Advance(step);
            }
        }

        private void Advance(float seconds)
        {
            var full = _fast ? _gait.Fast : _gait.Walk;
            if (HasTarget) Follow(full, seconds);
            else if (_push > 0) Obey(full * _push, seconds);
            else if (Speed > 0)
            {
                Speed = Math.Max(0, Speed - _gait.Slow * seconds);
                Go(_direction, Speed * seconds);
            }
            Facing = Toward(Facing, _side, 2 / _gait.Turn * seconds);
        }

        private void Obey(float full, float seconds)
        {
            Look(_direction.X);
            if (IsTurning) { Speed = 0; return; }
            Speed = Toward(Speed, full, (Speed < full ? _gait.Quicken : _gait.Slow) * seconds);
            if (!Go(_direction, Speed * seconds)) Speed = 0;   // the end of the line
        }

        private bool Go(Vector2 direction, float distance)
        {
            var before = Position;
            Point = _map.Step(Point, direction, distance, out var walked);
            Walked += walked;
            if (walked <= 0) return false;
            Look((Position - before).X);
            return true;
        }

        private void Follow(float full, float seconds)
        {
            Look(LegDirection().X);
            if (IsTurning) { Speed = 0; return; }

            // Slows down in time to stop exactly at the target.
            var left = Left();
            var braking = (float)Math.Sqrt(2 * _gait.Slow * left);
            Speed = Math.Max(Slowest, Math.Min(braking, Toward(Speed, full, (Speed < full ? _gait.Quicken : _gait.Slow) * seconds)));

            var distance = Math.Min(Speed * seconds, left);
            _direction = LegDirection();
            Walked += distance;
            while (HasTarget)
            {
                var leg = _legs[_leg];
                var rest = Math.Abs(leg.To - Point.Along);
                if (Point.Segment != leg.Segment) { Point = new WalkPoint(leg.Segment, leg.From); rest = leg.Length; }
                if (distance < rest)
                {
                    Point = new WalkPoint(leg.Segment, Point.Along + Math.Sign(leg.To - leg.From) * distance);
                    return;
                }
                Point = new WalkPoint(leg.Segment, leg.To);
                distance -= rest;
                _leg++;
            }
            Speed = 0;
            Arrived?.Invoke();
        }

        private float Left()
        {
            var left = 0f;
            for (var i = _leg; i < _legs.Count; i++)
                left += i == _leg && Point.Segment == _legs[i].Segment ? Math.Abs(_legs[i].To - Point.Along) : _legs[i].Length;
            return left;
        }

        private Vector2 LegDirection()
        {
            var leg = _legs[_leg];
            return _map.At(new WalkPoint(leg.Segment, leg.To)) - _map.At(new WalkPoint(leg.Segment, leg.From));
        }

        private void Look(float x) { if (Math.Abs(x) > 0.001f) _side = x < 0 ? -1 : 1; }

        /// <summary>Still more turned the old way than the new one.</summary>
        private bool IsTurning => Facing * _side <= 0;

        private static float Toward(float value, float goal, float step) =>
            Math.Abs(goal - value) <= step ? goal : value + Math.Sign(goal - value) * step;
    }
}
