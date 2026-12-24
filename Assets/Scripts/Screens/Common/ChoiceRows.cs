using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>Rows to choose from, with the mouse, keys or a gamepad. The rules of choosing are in ChoiceList; this is their picture.</summary>
    public sealed class ChoiceRows
    {
        private readonly VisualElement _parent;
        private readonly VisualTreeAsset _layout;
        private readonly ChoiceList _list = new ChoiceList();
        private readonly List<(VisualElement Root, VisualElement Bar)> _rows = new List<(VisualElement, VisualElement)>();
        private IReadOnlyList<bool> _mustHold = new bool[0];
        private int _hovered = -1;
        private bool _clicked;

        /// <summary>Two presses instead of holding.</summary>
        public bool PressTwice { get => _list.Hold.Twice; set => _list.Hold.Twice = value; }

        public int Count => _mustHold.Count;

        public ChoiceRows(VisualElement parent, VisualTreeAsset layout)
        {
            _parent = parent;
            _layout = layout;
        }

        /// <summary>A new question. Nothing is marked, and a key that is still held does not count.</summary>
        /// <param name="mustHold">One for each row: whether it must be held.</param>
        public void Ask(IReadOnlyList<bool> mustHold)
        {
            _mustHold = mustHold;
            _list.Show(mustHold);
            _hovered = -1;
            _clicked = false;
        }

        /// <summary>Writes the rows. It can be done again at any time, because the language may change.</summary>
        public void Draw(IReadOnlyList<string> words, string holdHint)
        {
            _parent.Clear();
            _rows.Clear();
            for (var i = 0; i < words.Count; i++) Add(i, words[i], holdHint);
        }

        /// <summary>Call once a frame. Returns the row that was chosen, or -1.</summary>
        public int Tick(TalkInput input, float seconds)
        {
            var chosen = _list.Update(new ChoiceInput
            {
                Hovered = _hovered, Clicked = _clicked, MouseHeld = input.MouseHeld,
                Move = input.Move, UsePressed = input.Next, UseHeld = input.UseHeld, Digit = input.Digit
            }, seconds);
            _clicked = false;
            for (var i = 0; i < _rows.Count; i++)
            {
                _rows[i].Root.EnableInClassList("marked", i == _list.Marked);
                _rows[i].Bar.style.width = Length.Percent(_list.Progress(i) * 100);
            }
            return chosen;
        }

        /// <summary>A click of this frame was meant for something else.</summary>
        public void ForgetClick() => _clicked = false;

        private void Add(int number, string words, string holdHint)
        {
            var root = _layout.Instantiate().Q<VisualElement>("choice");
            // Only nine rows have a key of their own.
            root.Q<Label>("words").text = number < 9 ? (number + 1) + ". " + words : words;
            root.Q<VisualElement>("track").style.display = _mustHold[number] ? DisplayStyle.Flex : DisplayStyle.None;
            var hint = root.Q<Label>("hold");
            hint.style.display = _mustHold[number] ? DisplayStyle.Flex : DisplayStyle.None;
            hint.text = holdHint;
            root.RegisterCallback<PointerEnterEvent>(e => _hovered = number);
            root.RegisterCallback<PointerLeaveEvent>(e => { if (_hovered == number) _hovered = -1; });
            root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _hovered = number; _clicked = true; } });
            _rows.Add((root, root.Q<VisualElement>("bar")));
            _parent.Add(root);
        }
    }
}
