using System.Collections.Generic;
using Game.App;
using Game.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>
    /// Whom Alexei has met, and the words that need a note. Opened while he walks. It is not the journal,
    /// and it never says who is missing from the journal: it lists everybody he has met, in the order he met them.
    /// </summary>
    public sealed class NotebookView
    {
        private const float Step = 140;

        private readonly GameText _text;
        private readonly VisualElement _root;
        private readonly Label _people, _words;
        private readonly ScrollView _list;
        private IReadOnlyList<string> _met = new string[0], _terms = new string[0];
        private bool _showsWords, _closed;

        public bool IsOpen => _root.style.display != DisplayStyle.None;

        public NotebookView(VisualElement layer, VisualTreeAsset layout, GameText text)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("notebook");
            Localizer.Bind(_root, text);
            _people = _root.Q<Label>("people");
            _words = _root.Q<Label>("words");
            _list = _root.Q<ScrollView>("list");
            _people.RegisterCallback<PointerDownEvent>(e => Turn(false));
            _words.RegisterCallback<PointerDownEvent>(e => Turn(true));
            _root.Q<Label>("close").RegisterCallback<PointerDownEvent>(e => _closed = true);
            _text.Changed += Refresh;
            layer.Add(_root);
            Close();
        }

        public void Open(GameState state, GameContent content)
        {
            _met = Journal.PeopleMet(state, content);
            _terms = Journal.Terms(state, content);
            _closed = false;
            _root.style.display = DisplayStyle.Flex;
            Refresh();
        }

        public void Close() => _root.style.display = DisplayStyle.None;

        /// <summary>Call once a frame while it is open.</summary>
        public void Tick(TalkInput input)
        {
            if (_closed || input.Note) { Close(); return; }
            if (input.Turn != 0) Turn(input.Turn > 0);
            if (input.Move != 0) _list.scrollOffset += new Vector2(0, input.Move * Step);
        }

        private void Turn(bool words)
        {
            _showsWords = words;
            Refresh();
        }

        private void Refresh()
        {
            _people.EnableInClassList("chosen", !_showsWords);
            _words.EnableInClassList("chosen", _showsWords);
            _list.Clear();
            _list.scrollOffset = Vector2.zero;
            if (_showsWords) foreach (var term in _terms) Add(null, _text.Get("term." + term));
            else foreach (var person in _met) Add(_text.Get("person." + person), _text.Get(StagePlan.NoteOf(person)));
            if (_showsWords ? _terms.Count == 0 : _met.Count == 0) Add(null, _text.Get(UiText.NotebookEmpty));
        }

        private void Add(string name, string note)
        {
            if (name != null)
            {
                var head = new Label(name);
                head.AddToClassList("notebook-name");
                _list.Add(head);
            }
            var words = new Label(note);
            words.AddToClassList("notebook-note");
            _list.Add(words);
        }
    }
}
