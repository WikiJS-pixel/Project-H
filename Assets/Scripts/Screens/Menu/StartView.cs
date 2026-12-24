using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Game.App;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The first screen: going on, a new game, erasing one, and the language. A stand-in for the menu.</summary>
    public sealed class StartView
    {
        private readonly VisualElement _root;
        private readonly Button _ru, _en;
        private readonly Label _question, _problems;
        private readonly GameText _text;
        private readonly ChoiceRows _rows;
        private MenuDesk _desk;

        public bool PressTwice { get => _rows.PressTwice; set => _rows.PressTwice = value; }

        public bool IsOpen => _root.style.display != DisplayStyle.None;

        public StartView(VisualElement layer, VisualTreeAsset layout, VisualTreeAsset rowLayout, GameText text, bool isDeveloper)
        {
            _text = text;
            _root = layout.Instantiate().Q<VisualElement>("start");
            Localizer.Bind(_root, _text);
            _rows = new ChoiceRows(_root.Q<VisualElement>("items"), rowLayout);
            _question = _root.Q<Label>("question");
            _problems = _root.Q<Label>("problems");
            _ru = _root.Q<Button>("ru");
            _en = _root.Q<Button>("en");
            _ru.clicked += () => _text.Use(GameLanguage.Ru);
            _en.clicked += () => _text.Use(GameLanguage.En);
            _root.Q<Label>("developer-hint").style.display = isDeveloper ? DisplayStyle.Flex : DisplayStyle.None;
            _text.Changed += Refresh;
            layer.Add(_root);
            Hide();
        }

        public void Show(IReadOnlyList<SaveSlot> slots, bool canQuit)
        {
            _desk = new MenuDesk(slots, canQuit);
            _root.style.display = DisplayStyle.Flex;
            Ask();
        }

        public void Hide() => _root.style.display = DisplayStyle.None;

        /// <summary>Call once a frame while it is open. Returns what the game has to do, or null.</summary>
        public MenuItem Tick(TalkInput input, float seconds)
        {
            var chosen = _rows.Tick(input, seconds);
            if (chosen < 0) return null;
            var item = _desk.Items[chosen];
            if (_desk.Do(item)) return item;
            Ask();
            return null;
        }

        private void Ask()
        {
            _rows.Ask(_desk.Items.Select(i => i.Hold).ToList());
            Refresh();
        }

        private void Refresh()
        {
            _ru.EnableInClassList("chosen", _text.Language == GameLanguage.Ru);
            _en.EnableInClassList("chosen", _text.Language == GameLanguage.En);
            if (_desk == null) return;
            _question.text = _desk.IsFull ? _text.Get(UiText.StartFull) : _desk.IsErasing ? _text.Get(UiText.StartWhich) : "";
            _question.style.display = _desk.IsErasing ? DisplayStyle.Flex : DisplayStyle.None;
            _problems.text = string.Join("\n", _desk.Problems.Select(NameOf));
            _problems.style.display = _desk.Problems.Count > 0 && !_desk.IsErasing ? DisplayStyle.Flex : DisplayStyle.None;
            _rows.Draw(_desk.Items.Select(Words).ToList(), _text.Get(PressTwice ? "prompt.twice" : "prompt.hold"));
        }

        private string Words(MenuItem item)
        {
            switch (item.Act)
            {
                case MenuAct.GoOn: return _text.Get(UiText.StartResume) + ": " + NameOf(item.Slot);
                case MenuAct.Erase: return NameOf(item.Slot);
                case MenuAct.New: return _text.Get(UiText.StartNew);
                case MenuAct.EraseOne: return _text.Get(UiText.StartErase);
                case MenuAct.Folder: return _text.Get(UiText.StartFolder);
                case MenuAct.Quit: return _text.Get(UiText.StartQuit);
                default: return _text.Get(UiText.StartBack);
            }
        }

        private string NameOf(SaveSlot slot)
        {
            var name = slot.Number == SaveStore.Developer ? _text.Get(UiText.StartDeveloperGame) : _text.Get(UiText.StartGame) + " " + slot.Number;
            switch (slot.Problem)
            {
                case SaveProblem.Broken: return name + ": " + _text.Get(UiText.SaveBroken);
                case SaveProblem.Older: return name + ": " + _text.Get(UiText.SaveOlder);
                case SaveProblem.Newer: return name + ": " + _text.Get(UiText.SaveNewer);
            }
            return name + ", " + (slot.Save.State.Over ? _text.Get(UiText.StartFinished) : DayOf(slot.Save)) + TimeOf(slot.Save);
        }

        /// <summary>The date without the Old Style one in brackets.</summary>
        private string DayOf(SaveFile save) => _text.Get("day." + save.State.Day).Split(new[] { " (" }, StringSplitOptions.None)[0];

        private string TimeOf(SaveFile save) =>
            DateTime.TryParse(save.SavedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
                ? " | " + _text.Get(UiText.StartSaved) + " " + time.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : "";
    }
}
