using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Story;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Game.Screens
{
    /// <summary>
    /// The talk inside the place: words over the head of whoever speaks, narration at the bottom, and the answers.
    /// A word with a note is a link. The lines of this scene can be read again.
    /// It keeps ids and never words, so the language can change in the middle of a sentence.
    /// </summary>
    public sealed class DialogueView
    {
        private const float Margin = 24;

        private sealed class Row
        {
            public VisualElement Root, Bar;
            public Label Words;
        }

        private readonly GameText _text;
        private readonly VisualTreeAsset _rowLayout;
        private readonly VisualElement _root, _bubble, _tail, _strip, _choices, _past;
        private readonly Label _bubbleName, _bubbleWords, _bubbleNote, _stripName, _stripWords, _stripNote;
        private readonly ScrollView _pastLines;

        private readonly ChoiceList _list = new ChoiceList();
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<(string Speaker, string Id, bool IsAnswer)> _said = new List<(string, string, bool)>();
        private IReadOnlyList<Option> _options = new Option[0];
        private Line _line;
        private Vector2? _head;
        private string _link, _note;
        private bool _isOverHead, _clicked, _clickedRow, _wheelUp;
        private int _hovered = -1;

        /// <summary>Two presses instead of holding, for important answers.</summary>
        public bool PressTwice { get => _list.Hold.Twice; set => _list.Hold.Twice = value; }

        public string Speaker => _line?.Speaker;

        /// <summary>The player wants to go on from the line that is shown.</summary>
        public bool IsRead { get; private set; }

        /// <summary>The answer that was given, or null.</summary>
        public string Chosen { get; private set; }

        public DialogueView(VisualElement layer, VisualTreeAsset layout, VisualTreeAsset rowLayout, GameText text)
        {
            _text = text;
            _rowLayout = rowLayout;
            _root = layout.Instantiate().Q<VisualElement>("dialogue");
            Localizer.Bind(_root, text);
            _bubble = _root.Q<VisualElement>("bubble");
            _bubbleName = _root.Q<Label>("bubble-name");
            _bubbleWords = _root.Q<Label>("bubble-words");
            _bubbleNote = _root.Q<Label>("bubble-note");
            _tail = _root.Q<VisualElement>("bubble-tail");
            _strip = _root.Q<VisualElement>("strip");
            _stripName = _root.Q<Label>("strip-name");
            _stripWords = _root.Q<Label>("strip-words");
            _stripNote = _root.Q<Label>("strip-note");
            _choices = _root.Q<VisualElement>("choices");
            _past = _root.Q<VisualElement>("past");
            _pastLines = _root.Q<ScrollView>("past-lines");

            _root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) _clicked = true; });
            _root.RegisterCallback<WheelEvent>(e => { if (e.delta.y < 0) _wheelUp = true; });
            foreach (var words in new[] { _bubbleWords, _stripWords })
            {
                words.RegisterCallback<PointerOverLinkTagEvent>(e => _link = e.linkID);
                words.RegisterCallback<PointerOutLinkTagEvent>(e => _link = null);
            }
            // The size of the bubble is known only after its words have been laid out.
            _bubble.RegisterCallback<GeometryChangedEvent>(e => Fit());

            _text.Changed += Refresh;
            layer.Add(_root);
            Close();
        }

        /// <param name="before">Lines to begin with, for somebody who comes back to the middle of a talk.</param>
        public void Open(IReadOnlyList<Line> before)
        {
            _said.Clear();
            _said.AddRange(before.Where(l => l.Id != null).Select(l => (l.Speaker, l.Id, false)));
            _root.style.display = DisplayStyle.Flex;
        }

        public void Close()
        {
            _line = null;
            _options = new Option[0];
            _list.Show(new bool[0]);
            Forget();
            ShowPast(false);
            _root.style.display = DisplayStyle.None;
            Refresh();
        }

        /// <param name="isSeen">Whether the speaker is on screen. If not, his words go to the bottom, with his name.</param>
        public void Say(Line line, bool isSeen)
        {
            _line = line;
            _head = null;
            _isOverHead = line.Speaker != null && isSeen;
            _options = new Option[0];
            _list.Show(new bool[0]);
            _said.Add((line.Speaker, line.Id, false));
            Forget();
            Refresh();
        }

        /// <summary>Shows the answers. The last line stays where it is.</summary>
        public void Ask(IReadOnlyList<Option> options)
        {
            _options = options;
            _list.Show(options.Select(o => o.Hold).ToList());
            Forget();
            Refresh();
        }

        private void Forget()
        {
            IsRead = false;
            Chosen = null;
            _link = _note = null;
            _clicked = _clickedRow = _wheelUp = false;
            _hovered = -1;
        }

        /// <summary>Call once a frame while the talk goes on. Then IsRead or Chosen may have an answer.</summary>
        public void Tick(TalkInput input, float seconds)
        {
            var isPastOpen = _past.style.display == DisplayStyle.Flex;
            if (isPastOpen)
            {
                if (input.Next || input.Past || _clicked) ShowPast(false);
                else if (input.Move != 0) _pastLines.scrollOffset += new Vector2(0, input.Move * 160);
            }
            else if (input.Past || _wheelUp) ShowPast(true);
            else if (input.Note || (_clicked && _link != null)) ShowNote(input.Note ? NextNote() : _link == _note ? null : _link);
            else if (_options.Count == 0)
            {
                if (input.Next || _clicked) IsRead = true;
            }
            else
            {
                var given = _list.Update(new ChoiceInput
                {
                    Hovered = _hovered, Clicked = _clickedRow, MouseHeld = input.MouseHeld,
                    Move = input.Move, UsePressed = input.Next, UseHeld = input.UseHeld, Digit = input.Digit
                }, seconds);
                if (given >= 0)
                {
                    Chosen = _options[given].Id;
                    _said.Add((null, Chosen, true));
                }
                for (var i = 0; i < _rows.Count; i++)
                {
                    _rows[i].Root.EnableInClassList("marked", i == _list.Marked);
                    _rows[i].Bar.style.width = Length.Percent(_list.Progress(i) * 100);
                }
            }
            _clicked = _clickedRow = _wheelUp = false;
        }

        // ---- Notes and past lines ----

        /// <summary>The key goes through the notes of the line one by one, and then closes the last one.</summary>
        private string NextNote()
        {
            var terms = _line == null ? new List<string>() : _text.TermsIn(_line.Id).ToList();
            var next = _note == null ? 0 : terms.IndexOf(_note) + 1;
            return next < terms.Count ? terms[next] : null;
        }

        private void ShowNote(string term)
        {
            _note = term;
            foreach (var label in new[] { _bubbleNote, _stripNote })
            {
                label.style.display = term == null ? DisplayStyle.None : DisplayStyle.Flex;
                label.text = term == null ? "" : _text.Get("term." + term);
            }
        }

        private void ShowPast(bool show)
        {
            _past.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            _pastLines.Clear();
            if (!show) return;
            VisualElement last = null;
            foreach (var (speaker, id, isAnswer) in _said)
            {
                var words = _text.Plain(id);
                last = new Label(isAnswer ? "> " + words : speaker == null ? words : _text.Get("person." + speaker) + ": " + words);
                last.AddToClassList("past-line");
                last.EnableInClassList("past-answer", isAnswer);
                _pastLines.Add(last);
            }
            // The newest line is at the bottom, and can be scrolled to only after everything has been laid out.
            if (last != null) _pastLines.schedule.Execute(() => { if (last.panel != null) _pastLines.ScrollTo(last); });
        }

        // ---- Showing ----

        private void Refresh()
        {
            var words = _line == null ? "" : _text.WithLinks(_line.Id);
            var name = _line?.Speaker == null ? "" : _text.Get("person." + _line.Speaker);
            _bubble.style.display = _isOverHead && _line != null ? DisplayStyle.Flex : DisplayStyle.None;
            _bubbleName.text = name;
            _bubbleWords.text = words;

            var inStrip = _line != null && !_isOverHead;
            _strip.style.display = inStrip || _options.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _stripWords.style.display = inStrip ? DisplayStyle.Flex : DisplayStyle.None;
            _stripWords.text = words;
            _stripName.style.display = inStrip && name != "" ? DisplayStyle.Flex : DisplayStyle.None;
            _stripName.text = name;
            ShowNote(_note);
            if (_past.style.display == DisplayStyle.Flex) ShowPast(true);

            _choices.Clear();
            _rows.Clear();
            for (var i = 0; i < _options.Count; i++) AddRow(i);
        }

        private void AddRow(int number)
        {
            var root = _rowLayout.Instantiate().Q<VisualElement>("choice");
            var row = new Row { Root = root, Bar = root.Q<VisualElement>("bar"), Words = root.Q<Label>("words") };
            row.Words.text = (number + 1) + ". " + _text.Plain(_options[number].Id);
            root.Q<VisualElement>("track").style.display = _options[number].Hold ? DisplayStyle.Flex : DisplayStyle.None;
            var hint = root.Q<Label>("hold");
            hint.style.display = _options[number].Hold ? DisplayStyle.Flex : DisplayStyle.None;
            hint.text = _text.Get(PressTwice ? "prompt.twice" : "prompt.hold");
            root.RegisterCallback<PointerEnterEvent>(e => _hovered = number);
            root.RegisterCallback<PointerLeaveEvent>(e => { if (_hovered == number) _hovered = -1; });
            root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) { _hovered = number; _clickedRow = true; } });
            _rows.Add(row);
            _choices.Add(root);
        }

        /// <summary>Call once a frame, after the camera has moved.</summary>
        /// <param name="head">The point above the head of the speaker, in the world.</param>
        public void Place(Camera camera, Vector2? head)
        {
            if (!_isOverHead || head == null || _root.panel == null) return;
            _head = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, head.Value, camera);
            Fit();
        }

        /// <summary>Keeps the whole bubble on the screen, with its tail at the speaker.</summary>
        private void Fit()
        {
            if (!_head.HasValue) return;
            var at = _head.Value;
            float width = _bubble.resolvedStyle.width, height = _bubble.resolvedStyle.height, screen = _root.resolvedStyle.width;
            var x = at.x;
            var y = at.y;
            if (width > 0 && height > 0 && screen > 0)   // not before the first layout
            {
                x = Mathf.Clamp(x, Margin + width / 2, Mathf.Max(Margin + width / 2, screen - Margin - width / 2));
                y = Mathf.Max(y, Margin + height);
                _tail.style.left = Mathf.Clamp(at.x - x + width / 2, 24, width - 24);
            }
            _bubble.style.left = x;
            _bubble.style.top = y;
        }
    }
}
