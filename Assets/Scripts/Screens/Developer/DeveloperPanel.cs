using System.Linq;
using Game.App;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>
    /// The whole state, and a jump to any day. The only place where hidden numbers may be shown.
    /// It exists in the editor and in development builds, never in the released game.
    /// </summary>
    public sealed class DeveloperPanel : VisualElement
    {
        private readonly GameApp _app;
        private readonly Label _title, _hint;
        private readonly ScrollView _report;
        private readonly VisualElement _parts;
        private readonly Button _confirm, _skip;

        public DeveloperPanel(GameApp app)
        {
            _app = app;
            AddToClassList("developer");

            _title = new Label();
            _title.AddToClassList("developer-title");
            Add(_title);

            var days = new VisualElement();
            days.AddToClassList("developer-days");
            Add(days);
            var number = 1;
            foreach (var day in app.Content.Days)
            {
                var id = day.Id;
                days.Add(new Button(() => _app.JumpTo(id)) { text = number++ + " " + id, focusable = false });
            }

            // The parts of the current day
            _parts = new VisualElement();
            _parts.AddToClassList("developer-days");
            Add(_parts);
            _confirm = new Button(() => { _app.PressTwice = !_app.PressTwice; Refresh(); }) { focusable = false };
            _confirm.AddToClassList("developer-option");
            Add(_confirm);
            _skip = new Button(() => _app.SkipTalk()) { focusable = false };
            _skip.AddToClassList("developer-option");
            Add(_skip);

            _hint = new Label();
            _hint.AddToClassList("developer-hint");
            Add(_hint);

            _report = new ScrollView();
            _report.AddToClassList("developer-report");
            Add(_report);

            style.display = DisplayStyle.None;
            _app.Text.Changed += Refresh;
            _app.StateChanged += Refresh;
        }

        public void Toggle()
        {
            style.display = IsOpen ? DisplayStyle.None : DisplayStyle.Flex;
            Refresh();
        }

        private bool IsOpen => style.display != DisplayStyle.None;

        private void Refresh()
        {
            if (!IsOpen) return;
            var ru = _app.Text.Language == GameLanguage.Ru;
            _title.text = ru ? "Панель разработчика" : "Developer panel";
            _hint.text = ru ? "Кнопка дня или части: игра сама доходит до неё со случайными выборами. Ещё нажатие — другая партия."
                : "A day or a part: the game plays itself up to it with random choices. Press again for another game.";

            _skip.text = ru ? "Промотать разговор (выборы случайные)" : "Skip the talk (random choices)";
            _confirm.text = (ru ? "Подтверждение: " : "Confirm: ") + (_app.PressTwice ? (ru ? "два нажатия" : "two presses") : (ru ? "удержание" : "holding"));

            _parts.Clear();
            var id = _app.Session.State.Day;
            var phases = _app.Content.Days.First(d => d.Id == id).Phases;
            for (var i = 0; i < phases.Count; i++)
            {
                var part = i;
                var label = (i + 1) + " " + (phases[i].Kind == PhaseKind.Explore ? phases[i].Place : phases[i].Kind == PhaseKind.CaseFile ? (ru ? "вечер" : "evening") : phases[i].Activities[0]);
                _parts.Add(new Button(() => _app.JumpTo(id, part)) { text = label, focusable = false });
            }

            _report.Clear();
            var text = StateReport.Write(_app.Session.State, _app.Content, _app.Session.Rules, ru);
            foreach (var row in text.Split('\n'))
            {
                var line = new Label(row) { enableRichText = false };
                line.AddToClassList("developer-line");
                _report.Add(line);
            }
        }
    }
}
