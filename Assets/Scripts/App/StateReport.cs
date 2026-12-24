using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Core;

namespace Game.App
{
    /// <summary>The whole state as text, hidden numbers included. Only for the developer panel, never for the player.</summary>
    public static class StateReport
    {
        public static string Write(GameState s, GameContent c, Rules rules, bool ru)
        {
            string L(string en, string russian) => ru ? russian : en;
            string List(IEnumerable<string> items) { var all = items.ToList(); return all.Count == 0 ? "-" : string.Join(", ", all); }
            var text = new StringBuilder();
            void Line(string name, string value) => text.Append(name).Append(": ").Append(value).Append('\n');
            void Head(string name) => text.Append('\n').Append(name.ToUpperInvariant()).Append('\n');

            var day = c.Days.First(d => d.Id == s.Day);
            var next = rules.GetNext(s);
            Line(L("Day", "День"), s.Day + ", " + L("phase ", "часть ") + (s.Phase + 1) + L(" of ", " из ") + day.Phases.Count + " (" + day.Phases[s.Phase].Kind + ")");
            Line(L("Place", "Место"), s.Place == null ? "-" : s.Place + " @ " + s.Spot);
            Line(L("Running", "Идёт сцена"), s.Running ?? "-");
            Line(L("Next", "Дальше"), next.Kind.ToString());
            Line(L("Can be started", "Можно начать"), List(next.Activities));
            Line(L("Doors", "Двери"), List(next.Exits.Select(e => e.To)));
            Line(L("Here", "Рядом"), List(next.Cast.Where(p => p.Place == s.Place).Select(p => p.Person)));

            Head(L("Trust", "Доверие"));
            foreach (TrustGroup g in Enum.GetValues(typeof(TrustGroup)))
            {
                s.Trust.TryGetValue(g, out var value);
                Line(g.ToString(), value + " (" + Rules.Band(s, g) + ")");
            }

            Head(L("What the journal has done", "Что сделал журнал"));
            Line(L("Suspicion of Alexei", "Подозрение к Алексею"), Reader.Doubt(s, c) + " (" + Reader.Of(s, c) + "; " + Reader.WatchedAt + ", " + Reader.DangerAt + ")");
            foreach (var p in c.People.Values.Where(p => p.Limit > 0))
                Line(p.Id, Reader.Weight(s, p.Id, c) + L(" of ", " из ") + p.Limit + (Reader.Marked(s, p.Id, c) ? L("  <- harmed", "  <- задет") : ""));

            Head(L("Decisions and flags", "Решения и отметки"));
            foreach (var d in s.Decisions) Line(d.Key, d.Value);
            Line(L("Flags", "Отметки"), List(s.Flags));

            Head(L("Journal", "Журнал"));
            foreach (var p in s.Pages)
            {
                var marks = new[] { p.Sealed ? null : L("open", "открыта"), p.Torn ? L("torn", "вырвана") : null, p.Copied ? L("copied", "есть копия") : null, p.Read ? L("read", "прочитана") : null };
                Line(p.Day + " [" + string.Join(", ", marks.Where(m => m != null)) + "]", List(p.Entries.Select(e => e.Observation + " " + e.Framing)));
            }
            Line(L("Observed", "Замечено"), List(s.Observed));

            Head(L("In 1919", "В 1919 году"));
            var record = new SurvivingRecord(s, c);
            Line(L("Question", "Вопрос"), record.Question.ToString());
            Line(L("Children and servants never named", "Не названы из детей и прислуги"),
                List(c.People.Values.Where(p => (p.Group == PersonGroup.Child || p.Group == PersonGroup.Servant) && !record.Names(p.Id)).Select(p => p.Id)));
            return text.ToString();
        }
    }
}
