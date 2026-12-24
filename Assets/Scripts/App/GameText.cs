using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Game.App
{
    /// <summary>
    /// The words of the game in the language that is on. Everything on screen keeps ids and asks here for the words,
    /// and asks again when Changed is raised.
    /// </summary>
    public sealed class GameText
    {
        private readonly TextTable _table;

        public GameLanguage Language { get; private set; }
        public event Action Changed;

        public GameText(TextTable table, GameLanguage language)
        {
            _table = table;
            Language = language;
        }

        public void Use(GameLanguage language)
        {
            if (language == Language) return;
            Language = language;
            Changed?.Invoke();
        }

        /// <summary>The same without the marks around the words that have a note.</summary>
        public string Plain(string id) => Regex.Replace(Get(id), "</?t(=[^>]*)?>", "");

        /// <summary>For a label that shows notes: every word that has one becomes a link with the id of its term.</summary>
        public string WithLinks(string id) =>
            Regex.Replace(Get(id), "<t=([^>]*)>", "<link=\"$1\"><color=#9E2A22><u>").Replace("</t>", "</u></color></link>");

        /// <summary>The terms whose words are in this text, in order, each once.</summary>
        public IReadOnlyList<string> TermsIn(string id) =>
            Regex.Matches(Get(id), "<t=([^>]*)>").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();

        /// <summary>A text that is not translated yet is shown in the other language, with a mark. One that does not exist shows its id.</summary>
        public string Get(string id)
        {
            var text = _table.Get(id, Language);
            if (text != null) return text;
            var other = Language == GameLanguage.Ru ? GameLanguage.En : GameLanguage.Ru;
            text = _table.Get(id, other);
            return text != null ? text + " [" + other.ToString().ToLowerInvariant() + "]" : "[" + id + "]";
        }
    }
}
