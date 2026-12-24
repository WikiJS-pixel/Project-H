using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>Shown instead of the game when its files are broken. It cannot use the text tables, because they may be what is broken.</summary>
    public static class ProblemView
    {
        public static VisualElement Build(string message, GameLanguage language)
        {
            var ru = language == GameLanguage.Ru;
            var view = new ScrollView();
            view.AddToClassList("problem");

            var title = new Label(ru ? "Игра не может начаться" : "The game cannot start");
            title.AddToClassList("problem-title");
            view.Add(title);

            foreach (var text in message.Split('\n'))
            {
                var line = new Label(text) { enableRichText = false };
                line.AddToClassList("problem-line");
                view.Add(line);
            }

            var hint = new Label(ru ? "Исправьте файл и запустите игру снова. Этот же текст есть в консоли." : "Fix the file and start the game again. The same text is in the console.");
            hint.AddToClassList("problem-hint");
            view.Add(hint);
            return view;
        }
    }
}
