using System.Collections.Generic;
using System.Linq;
using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>One page of the journal: a date, three ruled lines, pencil ticks. The same page in the evening and on the table of the investigator.</summary>
    public sealed class PageView
    {
        private const long DryAfter = 60;   // ms. The wet line must be drawn once before it can appear.

        private readonly GameText _text;
        private readonly VisualElement _page;
        private readonly Label _date, _note, _signature;
        private readonly List<(VisualElement Root, Label Words, VisualElement Tick)> _lines;   // three of the evening, and one more under them

        public PageView(VisualElement parent, VisualTreeAsset layout, GameText text)
        {
            _text = text;
            _page = layout.Instantiate().Q<VisualElement>("page");
            _date = _page.Q<Label>("date");
            _note = _page.Q<Label>("note");
            _signature = _page.Q<Label>("signature");
            _lines = _page.Query<VisualElement>(className: "journal-line").ToList().Select(l => (l, l.Q<Label>("words"), l.Q<VisualElement>("tick"))).ToList();
            parent.Add(_page);
        }

        /// <param name="marked">The line somebody points at, or null.</param>
        public void Show(Sheet sheet, int? marked = null)
        {
            var kind = sheet?.Kind ?? SheetKind.Book;
            _date.text = sheet == null ? "" : _text.Get("day." + sheet.Day);
            _note.text = kind == SheetKind.Copy ? _text.Get(UiText.RecordCopy) : kind == SheetKind.CopyOfTorn ? _text.Get(UiText.RecordCopyOfTorn) : "";
            _note.style.display = _note.text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            _signature.text = sheet != null && sheet.IsSigned ? _text.Get(UiText.RecordSignature) : "";
            _page.EnableInClassList("torn", kind == SheetKind.Stub);
            _page.EnableInClassList("copy", kind == SheetKind.Copy || kind == SheetKind.CopyOfTorn);
            _page.EnableInClassList("read-aloud", marked != null);
            for (var i = 0; i < _lines.Count; i++)
            {
                var line = sheet != null && i < sheet.Lines.Count ? sheet.Lines[i] : null;
                var isLast = i == _lines.Count - 1;
                _lines[i].Words.text = line != null ? _text.Plain(line.TextId) : isLast && sheet?.LastLineId != null ? WithoutQuotes(_text.Plain(sheet.LastLineId)) : "";
                _lines[i].Tick.style.display = line != null && line.IsTicked ? DisplayStyle.Flex : DisplayStyle.None;
                _lines[i].Root.EnableInClassList("marked", marked == i);
            }
        }

        /// <summary>This line has just been written: the ink appears slowly.</summary>
        public void Wet(int line)
        {
            var words = _lines[line].Words;
            words.AddToClassList("wet");
            words.schedule.Execute(() => words.RemoveFromClassList("wet")).StartingIn(DryAfter);
        }

        /// <summary>In the scene the line stands in quotation marks. On the page itself it needs none.</summary>
        private static string WithoutQuotes(string words) => words.Replace("«", "").Replace("»", "").Trim('"');
    }
}
