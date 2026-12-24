using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>
    /// The journal in the evening: what Alexei can do on the left, a page of three ruled lines on the right.
    /// It never says what a sentence will do, and never warns: it shows the words and nothing else.
    /// </summary>
    public sealed class JournalView
    {
        private const long DryAfter = 60;   // ms. The wet line must be drawn once before it can appear.

        private readonly GameText _text;
        private readonly VisualElement _root, _page;
        private readonly Label _title, _question, _date;
        private readonly List<(Label Words, VisualElement Tick)> _lines;
        private readonly ChoiceRows _rows;
        private JournalDesk _desk;

        public bool PressTwice { get => _rows.PressTwice; set => _rows.PressTwice = value; }

        /// <summary>The player has closed the journal for tonight.</summary>
        public bool IsClosed => _desk == null || _desk.IsClosed;

        public JournalView(VisualElement layer, VisualTreeAsset layout, VisualTreeAsset rowLayout, GameText text)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("journal");
            Localizer.Bind(_root, text);
            _title = _root.Q<Label>("title");
            _question = _root.Q<Label>("question");
            _page = _root.Q<VisualElement>("page");
            _date = _root.Q<Label>("date");
            _lines = _root.Query<VisualElement>(className: "journal-line").ToList().Select(l => (l.Q<Label>("words"), l.Q<VisualElement>("tick"))).ToList();
            _rows = new ChoiceRows(_root.Q<VisualElement>("items"), rowLayout);
            _text.Changed += Refresh;
            layer.Add(_root);
            Close();
        }

        public void Open(GameState state, GameContent content)
        {
            _desk = new JournalDesk(state, content);
            _root.style.display = DisplayStyle.Flex;
            Ask();
        }

        public void Close()
        {
            _desk = null;
            _root.style.display = DisplayStyle.None;
        }

        /// <summary>Call once a frame. Returns what the player wants to be done with the journal, or null.</summary>
        public GameCommand Tick(TalkInput input, float seconds)
        {
            if (input.Turn != 0)
            {
                _rows.ForgetClick();
                if (_desk.Turn(input.Turn)) Ask();
                return null;
            }
            var chosen = _rows.Tick(input, seconds);
            if (chosen < 0) return null;
            var command = _desk.Do(_desk.Items[chosen]);
            if (command == null) Ask();
            return command;
        }

        /// <summary>The command has been carried out.</summary>
        public void Follow(GameState state)
        {
            var before = _desk.Page.Entries.Count;
            _desk.Follow(state);
            Ask();
            if (_desk.Page.Entries.Count <= before) return;
            var line = _lines[_desk.Page.Entries.Count - 1].Words;
            line.AddToClassList("wet");
            line.schedule.Execute(() => line.RemoveFromClassList("wet")).StartingIn(DryAfter);
        }

        private void Ask()
        {
            _rows.Ask(_desk.Items.Select(i => i.Hold).ToList());
            Refresh();
        }

        private void Refresh()
        {
            if (_desk == null) return;
            var title = _desk.TitleId;
            _title.text = title == null ? "" : _text.Plain(title);
            _rows.Draw(_desk.Items.Select(i => _text.Plain(i.TextId)).ToList(), _text.Get(PressTwice ? "prompt.twice" : "prompt.hold"));

            var page = _desk.Page;
            _date.text = _text.Get("day." + page.Day);
            _question.text = _desk.Looked != null ? _text.Get(UiText.JournalWords) : page.Torn ? _date.text : "";
            _page.EnableInClassList("torn", page.Torn);
            for (var i = 0; i < _lines.Count; i++)
            {
                var entry = !page.Torn && i < page.Entries.Count ? page.Entries[i] : null;
                _lines[i].Words.text = entry == null ? "" : _text.Plain(JournalPlan.SentenceId(entry.Observation, entry.Framing));
                _lines[i].Tick.style.display = entry != null && _desk.IsTicked(entry) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }
}
