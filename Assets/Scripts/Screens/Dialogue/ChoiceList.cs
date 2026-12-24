using System.Collections.Generic;

namespace Game.Screens
{
    /// <summary>What the hands did in one frame while choices are on screen.</summary>
    public struct ChoiceInput
    {
        /// <summary>The choice under the mouse, or -1.</summary>
        public int Hovered;
        public bool Clicked, MouseHeld;

        /// <summary>-1 for up, 1 for down.</summary>
        public int Move;
        public bool UsePressed, UseHeld;

        /// <summary>The number that was pressed, counted from 0, or -1.</summary>
        public int Digit;

        public static ChoiceInput Nothing => new ChoiceInput { Hovered = -1, Digit = -1 };
    }

    /// <summary>
    /// Chooses one of several answers with the mouse, keys or a gamepad. An important one must be held.
    /// Somebody who hurries through the lines with the use key never picks an answer by accident:
    /// the key must be let go first, and then its first press only marks an answer. Uses no Unity types.
    /// </summary>
    public sealed class ChoiceList
    {
        private IReadOnlyList<bool> _mustHold = new bool[0];
        private int _hovered = -1, _mouseOn = -1, _keyOn = -1;
        private bool _ready;

        public HoldGesture Hold { get; } = new HoldGesture();

        /// <summary>The marked answer, or -1.</summary>
        public int Marked { get; private set; } = -1;

        public float Progress(int choice) => choice == Marked ? Hold.Progress : 0;

        /// <param name="mustHold">One for each answer: whether it must be held.</param>
        public void Show(IReadOnlyList<bool> mustHold)
        {
            _mustHold = mustHold;
            Marked = _hovered = _mouseOn = _keyOn = -1;
            _ready = false;
            Hold.Reset();
        }

        /// <summary>Call once a frame. Returns the answer that was given, or -1.</summary>
        public int Update(ChoiceInput input, float seconds)
        {
            if (_mustHold.Count == 0) return -1;
            if (!input.UseHeld && !input.MouseHeld) { _ready = true; Hold.Release(); }
            if (!input.MouseHeld) _mouseOn = -1;
            if (!input.UseHeld) _keyOn = -1;

            // The mouse marks only when it moves to another answer, so that it does not fight with the keys.
            if (input.Hovered != _hovered)
            {
                _hovered = input.Hovered;
                if (_hovered >= 0) Mark(_hovered);
            }
            if (input.Move != 0) Mark(Marked < 0 ? (input.Move > 0 ? 0 : _mustHold.Count - 1) : (Marked + input.Move + _mustHold.Count) % _mustHold.Count);

            if (input.Digit >= 0 && input.Digit < _mustHold.Count)
            {
                Mark(input.Digit);
                if (!_mustHold[input.Digit]) return input.Digit;
            }
            if (!_ready) return -1;

            if (input.Clicked && input.Hovered >= 0)
            {
                Mark(input.Hovered);
                if (!_mustHold[Marked]) return Marked;
                _mouseOn = Marked;
            }
            if (input.UsePressed)
            {
                if (Marked < 0) Mark(0);
                else if (!_mustHold[Marked]) return Marked;
                else _keyOn = Marked;
            }

            var held = Marked >= 0 && _mustHold[Marked] && (_mouseOn == Marked || _keyOn == Marked);
            return Marked >= 0 && _mustHold[Marked] && Hold.Update(held, seconds) ? Marked : -1;
        }

        private void Mark(int choice)
        {
            if (choice == Marked) return;
            Marked = choice;
            Hold.Reset();
        }
    }
}
