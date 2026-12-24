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
        private readonly GameText _text;
        private readonly VisualElement _root;
        private readonly Label _title, _question;
        private readonly PageView _page;
        private readonly ChoiceRows _rows;
        private JournalDesk _desk;

        public bool PressTwice { get => _rows.PressTwice; set => _rows.PressTwice = value; }

        /// <summary>The player has closed the journal for tonight.</summary>
        public bool IsClosed => _desk == null || _desk.IsClosed;

        public JournalView(VisualElement layer, VisualTreeAsset layout, VisualTreeAsset pageLayout, VisualTreeAsset rowLayout, GameText text)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("journal");
            Localizer.Bind(_root, text);
            _title = _root.Q<Label>("title");
            _question = _root.Q<Label>("question");
            _page = new PageView(_root.Q<VisualElement>("place-for-page"), pageLayout, text);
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
            if (_desk.Page.Entries.Count > before) _page.Wet(_desk.Page.Entries.Count - 1);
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

            _question.text = _desk.Looked != null ? _text.Get(UiText.JournalWords) : _desk.Page.Torn ? _text.Get("day." + _desk.Page.Day) : "";
            _page.Show(_desk.Sheet);
        }
    }
}
