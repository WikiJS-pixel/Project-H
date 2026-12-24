using System;
using System.Collections.Generic;
using System.Numerics;
using Game.Screens;

namespace Game.World
{
    /// <summary>A spot that can be used: where one stands to use it, and the part of the picture that belongs to it.</summary>
    public readonly struct Reachable
    {
        public readonly Vector2 Stand, AreaFrom, AreaTo;
        public readonly bool Main;
        public Reachable(Vector2 stand, Vector2 areaFrom, Vector2 areaTo, bool main) { Stand = stand; AreaFrom = areaFrom; AreaTo = areaTo; Main = main; }
        public bool Contains(Vector2 p) => p.X >= AreaFrom.X && p.X <= AreaTo.X && p.Y >= AreaFrom.Y && p.Y <= AreaTo.Y;
    }

    /// <summary>What the hands did in one frame.</summary>
    public struct Hands
    {
        /// <summary>The mouse in the world, or null if it is over the interface.</summary>
        public Vector2? Mouse;
        public bool Clicked, MouseHeld;
        public bool UsePressed, UseHeld;
        public bool Steering;
    }

    /// <summary>
    /// Walks to a spot and uses it. Pressing it goes there first. An ordinary one is used on arrival.
    /// A main one, which takes the rest of the time, must be held. Going elsewhere forgets it. Uses no Unity types.
    /// </summary>
    public sealed class Approach
    {
        public const float Reach = 1.6f;
        private const float There = 0.06f;

        private IReadOnlyList<Reachable> _spots = Array.Empty<Reachable>();
        private int _goal = -1, _mouseOn = -1, _keyOn = -1;

        public HoldGesture Hold { get; } = new HoldGesture();

        /// <summary>The spot under the mouse, and the one close enough for the use key. -1 if there is none.</summary>
        public int Hovered { get; private set; } = -1;
        public int Near { get; private set; } = -1;
        public int Goal => _goal;

        /// <summary>Alexei should walk here.</summary>
        public event Action<Vector2> Walk;
        public event Action<int> Used;

        public void Show(IReadOnlyList<Reachable> spots)
        {
            _spots = spots;
            _goal = _mouseOn = _keyOn = Hovered = Near = -1;
            Hold.Reset();
        }

        /// <summary>Call once a frame. Returns true if a click was meant for a spot.</summary>
        public bool Update(Vector2 alexei, bool walking, Hands hands, float seconds)
        {
            Hovered = hands.Mouse.HasValue ? At(hands.Mouse.Value) : -1;
            Near = Closest(alexei);
            if (hands.Steering) Forget();
            if (!hands.MouseHeld) _mouseOn = -1;
            if (!hands.UseHeld) _keyOn = -1;
            if (!hands.MouseHeld && !hands.UseHeld) Hold.Release();

            var taken = false;
            if (hands.Clicked)
            {
                if (Hovered >= 0) { taken = true; _mouseOn = Hovered; GoTo(Hovered, alexei); }
                else Forget();
            }
            if (hands.UsePressed && Near >= 0) { _keyOn = Near; GoTo(Near, alexei); }

            if (_goal < 0 || walking || Vector2.Distance(alexei, _spots[_goal].Stand) > There) { Hold.Reset(); return taken; }
            if (!_spots[_goal].Main) Use();
            else if (Hold.Update(_mouseOn == _goal || _keyOn == _goal, seconds)) Use();
            return taken;
        }

        private void GoTo(int spot, Vector2 alexei)
        {
            if (_goal != spot) Hold.Reset();
            _goal = spot;
            if (Vector2.Distance(alexei, _spots[spot].Stand) > There) Walk?.Invoke(_spots[spot].Stand);
        }

        private void Forget() { _goal = -1; Hold.Reset(); }

        private void Use()
        {
            var used = _goal;
            _goal = -1;
            Used?.Invoke(used);
        }

        /// <summary>Of several spots under the mouse, the one whose middle is closest.</summary>
        private int At(Vector2 p)
        {
            var best = -1;
            var least = float.MaxValue;
            for (var i = 0; i < _spots.Count; i++)
            {
                if (!_spots[i].Contains(p)) continue;
                var d = Vector2.DistanceSquared((_spots[i].AreaFrom + _spots[i].AreaTo) / 2, p);
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        private int Closest(Vector2 alexei)
        {
            var best = -1;
            var least = Reach;
            for (var i = 0; i < _spots.Count; i++)
            {
                var d = Vector2.Distance(_spots[i].Stand, alexei);
                if (d < least) { least = d; best = i; }
            }
            return best;
        }
    }
}
