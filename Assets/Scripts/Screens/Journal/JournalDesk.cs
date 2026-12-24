using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;

namespace Game.Screens
{
    public enum DeskAct { Look, Write, Back, Earlier, Later, Tear, Close }

    /// <summary>One thing that can be done with the journal now.</summary>
    /// <param name="Hold">It cannot be undone, so it must be held.</param>
    public sealed record DeskItem(DeskAct Act, string TextId, bool Hold = false)
    {
        public string Observation { get; init; }
        public Framing Framing { get; init; }
    }

    /// <summary>
    /// Alexei at the table with the open journal: which page he looks at, and what he can do there.
    /// It changes nothing by itself, it only says which command the player asked for. Uses no Unity types.
    /// </summary>
    public sealed class JournalDesk
    {
        private readonly GameContent _content;
        private GameState _state;
        private IReadOnlyList<FilePage> _pages;
        private int _page;

        /// <summary>The observation the player is choosing words for, or null.</summary>
        public string Looked { get; private set; }

        public bool IsClosed { get; private set; }

        public FilePage Page => _pages[_page];
        /// <summary>The same page as it looks.</summary>
        public Sheet Sheet => RecordPlan.SheetOf(Page, _state, _content);

        public bool IsToday => Page.Day == _state.Day;
        public IReadOnlyList<DeskItem> Items { get; private set; }

        /// <summary>The words above the items.</summary>
        public string TitleId =>
            Looked != null ? JournalPlan.ReminderId(Looked)
            : !IsToday ? (Page.Torn ? UiText.JournalTorn : null)
            : JournalPlan.IsFull(_state) ? UiText.JournalFull
            : JournalPlan.Unwritten(_state, _content).Count == 0 ? UiText.JournalNothing
            : UiText.JournalToday;

        public JournalDesk(GameState state, GameContent content)
        {
            _content = content;
            _state = state;
            _pages = JournalPlan.Pages(state);
            _page = _pages.Count - 1;
            Items = List();
        }

        /// <summary>Something has been written or torn out. The same page stays open.</summary>
        public void Follow(GameState state)
        {
            _state = state;
            _pages = JournalPlan.Pages(state);
            Looked = null;
            Items = List();
        }

        /// <summary>Does what was chosen. Returns a command for the rules, or null if only the view has changed.</summary>
        public GameCommand Do(DeskItem item)
        {
            switch (item.Act)
            {
                case DeskAct.Write: return new WriteEntry(item.Observation, item.Framing);
                case DeskAct.Tear: return new TearPage(Page.Day);
                case DeskAct.Look: Looked = item.Observation; break;
                case DeskAct.Back: Looked = null; break;
                case DeskAct.Earlier: Turn(-1); break;
                case DeskAct.Later: Turn(1); break;
                case DeskAct.Close: IsClosed = true; break;
            }
            Items = List();
            return null;
        }

        /// <summary>-1 for an earlier page, 1 for a later one. Returns whether there was such a page.</summary>
        public bool Turn(int step)
        {
            if (_page + step < 0 || _page + step >= _pages.Count) return false;
            _page += step;
            Looked = null;
            Items = List();
            return true;
        }

        private IReadOnlyList<DeskItem> List()
        {
            var items = new List<DeskItem>();
            if (Looked != null)
            {
                items.AddRange(JournalPlan.Order(Looked).Select(f =>
                    new DeskItem(DeskAct.Write, JournalPlan.SentenceId(Looked, f), true) { Observation = Looked, Framing = f }));
                items.Add(new DeskItem(DeskAct.Back, UiText.JournalBack));
                return items;
            }
            if (IsToday && !JournalPlan.IsFull(_state))
                items.AddRange(JournalPlan.Unwritten(_state, _content).Select(o => new DeskItem(DeskAct.Look, JournalPlan.ReminderId(o)) { Observation = o }));
            if (_page > 0) items.Add(new DeskItem(DeskAct.Earlier, UiText.JournalEarlier));
            if (!IsToday) items.Add(new DeskItem(DeskAct.Later, UiText.JournalLater));
            if (JournalPlan.CanTear(Page, _state)) items.Add(new DeskItem(DeskAct.Tear, UiText.JournalTear, true));
            if (IsToday) items.Add(new DeskItem(DeskAct.Close, UiText.JournalClose, true));
            return items;
        }
    }
}
