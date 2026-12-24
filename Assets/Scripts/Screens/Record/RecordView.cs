using System.Linq;
using Game.App;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The journal on somebody's table, called by #show: in a scene. The line that asks for it is read first.</summary>
    public sealed class RecordView
    {
        private readonly GameText _text;
        private readonly VisualElement _root;
        private readonly Label _title, _day, _keysRead, _keysTurn;
        private readonly PageView _page;
        private readonly ChoiceRows _rows;
        private RecordDesk _desk;
        private bool _clicked;

        public bool IsDone => _desk == null || _desk.IsDone;

        public RecordView(VisualElement layer, VisualTreeAsset layout, VisualTreeAsset pageLayout, VisualTreeAsset rowLayout, GameText text)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("record");
            Localizer.Bind(_root, text);
            _title = _root.Q<Label>("title");
            _day = _root.Q<Label>("day");
            _keysRead = _root.Q<Label>("keys-read");
            _keysTurn = _root.Q<Label>("keys-turn");
            _page = new PageView(_root.Q<VisualElement>("place-for-page"), pageLayout, text);
            _rows = new ChoiceRows(_root.Q<VisualElement>("items"), rowLayout);
            _root.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) _clicked = true; });
            _text.Changed += Refresh;
            layer.Add(_root);
            Close();
        }

        public void Open(string view, GameState state, GameContent content)
        {
            _desk = new RecordDesk(view, state, content);
            _clicked = false;
            _root.style.display = DisplayStyle.Flex;
            Ask();
        }

        public void Close()
        {
            _desk = null;
            _root.style.display = DisplayStyle.None;
        }

        /// <summary>Call once a frame until IsDone.</summary>
        public void Tick(TalkInput input, float seconds)
        {
            if (_desk.IsReading)
            {
                var sheet = _desk.Sheet;
                var line = _desk.Line;
                var waited = _desk.IsWaiting;
                _desk.Update(input.Next || _clicked, seconds);
                _clicked = false;
                if (sheet != _desk.Sheet || line != _desk.Line || waited != _desk.IsWaiting) Refresh();
                return;
            }
            _clicked = false;
            var act = input.Turn != 0 ? (input.Turn < 0 ? RecordAct.Earlier : RecordAct.Later) : (RecordAct?)null;
            if (act != null) _rows.ForgetClick();
            else
            {
                var chosen = _rows.Tick(input, seconds);
                if (chosen >= 0) act = _desk.Acts[chosen];
            }
            if (act != null && _desk.Do(act.Value) && !_desk.IsDone) Ask();
        }

        private void Ask()
        {
            _rows.Ask(_desk.Acts.Select(a => false).ToList());
            Refresh();
        }

        private void Refresh()
        {
            if (_desk == null) return;
            var sheet = _desk.Sheet;
            var isStub = sheet != null && sheet.Kind == SheetKind.Stub;
            _title.text = sheet == null ? _text.Get(UiText.RecordNothing) : isStub ? _text.Get(UiText.JournalTorn) : "";
            _day.text = isStub ? _text.Get("day." + sheet.Day) : "";
            _page.Show(sheet, _desk.Line);
            _rows.Draw(_desk.Acts.Select(a => _text.Get(a == RecordAct.Earlier ? UiText.JournalEarlier : a == RecordAct.Later ? UiText.JournalLater : UiText.RecordPutAway)).ToList(), "");
            _keysRead.style.display = _desk.IsWaiting ? DisplayStyle.Flex : DisplayStyle.None;
            _keysTurn.style.display = _desk.IsReading ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
