using System;

namespace Game.Screens
{
    /// <summary>
    /// Press and hold to confirm. It protects big choices from a slip of the finger.
    /// With Twice the player presses two times instead, for hands that cannot hold.
    /// The same for mouse, keyboard and gamepad. Uses no Unity types.
    /// </summary>
    public sealed class HoldGesture
    {
        public const float HoldSeconds = 0.6f, SecondPressWithin = 3f;

        private bool _wasHeld, _armed, _spent;
        private float _time;

        public bool Twice { get; set; }

        /// <summary>From 0 to 1, for the picture.</summary>
        public float Progress => _spent ? 0 : Twice ? (_armed ? 0.5f : 0) : Math.Min(1, _time / HoldSeconds);

        /// <summary>Call once a frame. Returns true once, when the choice is confirmed.</summary>
        public bool Update(bool held, float seconds)
        {
            var pressed = held && !_wasHeld;
            _wasHeld = held;
            if (!held) _spent = false;
            if (_spent) return false;

            if (Twice)
            {
                if (_armed && (_time += seconds) > SecondPressWithin) _armed = false;
                if (!pressed) return false;
                if (_armed) return Confirm();
                _armed = true;
                _time = 0;
                return false;
            }

            _time = held ? _time + seconds : 0;
            return _time >= HoldSeconds && Confirm();
        }

        /// <summary>Forgets a half-finished gesture. A press that is still held goes on counting from now.</summary>
        public void Reset()
        {
            _armed = false;
            _wasHeld = false;
            _time = 0;
        }

        /// <summary>Nothing is pressed any more, so the next press may confirm again.</summary>
        public void Release() => _spent = false;

        private bool Confirm()
        {
            _armed = false;
            _time = 0;
            _spent = true;   // it must be let go before it can confirm again
            return true;
        }
    }
}
