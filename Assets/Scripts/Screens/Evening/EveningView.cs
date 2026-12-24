using System.Collections.Generic;
using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>Shows what Alexei has written tonight. A stand-in for the journal of step 16.</summary>
    public sealed class EveningView
    {
        private readonly VisualElement _root, _lines;
        private readonly Label _date;
        private readonly GameText _text;
        private string _day;
        private IReadOnlyList<string> _written = new string[0];

        public EveningView(VisualElement layer, VisualTreeAsset layout, GameText text)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("evening");
            _lines = _root.Q<VisualElement>("lines");
            _date = _root.Q<Label>("date");
            Localizer.Bind(_root, text);
            _text.Changed += Refresh;
            layer.Add(_root);
            Close();
        }

        /// <param name="written">Text ids.</param>
        public void Show(string day, IReadOnlyList<string> written)
        {
            _day = day;
            _written = written;
            _root.style.display = DisplayStyle.Flex;
            Refresh();
        }

        public void Close() => _root.style.display = DisplayStyle.None;

        private void Refresh()
        {
            _date.text = _day == null ? "" : _text.Get("day." + _day);
            _lines.Clear();
            foreach (var id in _written)
            {
                var line = new Label(_text.Plain(id));
                line.AddToClassList("evening-line");
                _lines.Add(line);
            }
        }
    }
}
