using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The first screen: a new game, going on, and the language. A stand-in for the menu.</summary>
    public sealed class StartView
    {
        private readonly VisualElement _root;
        private readonly Button _resume, _ru, _en;
        private readonly GameText _text;

        public StartView(VisualElement layer, VisualTreeAsset layout, GameApp app)
        {
            _text = app.Text;
            _root = layout.Instantiate().Q<VisualElement>("start");
            Localizer.Bind(_root, _text);
            _resume = _root.Q<Button>("resume");
            _ru = _root.Q<Button>("ru");
            _en = _root.Q<Button>("en");
            _resume.clicked += app.Resume;
            _root.Q<Button>("new-game").clicked += app.NewGame;
            _ru.clicked += () => _text.Use(GameLanguage.Ru);
            _en.clicked += () => _text.Use(GameLanguage.En);
            _root.Q<Label>("developer-hint").style.display = app.IsDeveloper ? DisplayStyle.Flex : DisplayStyle.None;
            _text.Changed += ShowLanguage;
            ShowLanguage();
            layer.Add(_root);
        }

        public void Show(bool canResume)
        {
            _resume.style.display = canResume ? DisplayStyle.Flex : DisplayStyle.None;
            _root.style.display = DisplayStyle.Flex;
        }

        public void Hide() => _root.style.display = DisplayStyle.None;

        private void ShowLanguage()
        {
            _ru.EnableInClassList("chosen", _text.Language == GameLanguage.Ru);
            _en.EnableInClassList("chosen", _text.Language == GameLanguage.En);
        }
    }
}
