using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;

namespace Game.Screens
{
    public enum MenuAct { GoOn, New, EraseOne, Erase, Back, Folder, Quit }

    /// <summary>One row of the first screen.</summary>
    /// <param name="Slot">The playthrough it is about, or null.</param>
    /// <param name="Hold">It cannot be undone, so it must be held.</param>
    public sealed record MenuItem(MenuAct Act, SaveSlot Slot = null, bool Hold = false);

    /// <summary>
    /// What the first screen offers. A new game always goes to a free place, so it can never write over another one.
    /// When there is no free place, the player must erase one himself. Uses no Unity types.
    /// </summary>
    public sealed class MenuDesk
    {
        private readonly bool _canQuit;
        private IReadOnlyList<SaveSlot> _slots;

        /// <summary>The player is choosing a playthrough to erase.</summary>
        public bool IsErasing { get; private set; }

        /// <summary>He wanted a new game, and there is no place for it.</summary>
        public bool IsFull { get; private set; }

        public IReadOnlyList<MenuItem> Items { get; private set; }

        /// <summary>Playthroughs that are there and cannot be continued.</summary>
        public IReadOnlyList<SaveSlot> Problems => _slots.Where(s => s.Problem != null).ToList();

        public MenuDesk(IReadOnlyList<SaveSlot> slots, bool canQuit)
        {
            _canQuit = canQuit;
            Follow(slots);
        }

        /// <summary>The files have changed. The first list is shown.</summary>
        public void Follow(IReadOnlyList<SaveSlot> slots)
        {
            _slots = slots;
            IsErasing = IsFull = false;
            Items = List();
        }

        /// <summary>Returns true if the game has to do something. Otherwise only the list has changed.</summary>
        public bool Do(MenuItem item)
        {
            switch (item.Act)
            {
                case MenuAct.New when item.Slot == null: IsErasing = IsFull = true; break;
                case MenuAct.EraseOne: IsErasing = true; break;
                case MenuAct.Back: IsErasing = IsFull = false; break;
                default: return true;
            }
            Items = List();
            return false;
        }

        private IReadOnlyList<MenuItem> List()
        {
            var taken = _slots.Where(s => !s.IsFree).ToList();
            var items = new List<MenuItem>();
            if (IsErasing)
            {
                items.AddRange(taken.Select(s => new MenuItem(MenuAct.Erase, s, true)));
                items.Add(new MenuItem(MenuAct.Back));
                return items;
            }
            // The one played last comes first. The time is written so that it sorts as text.
            items.AddRange(taken.Where(s => s.CanGoOn).OrderByDescending(s => s.Save.SavedAtUtc, StringComparer.Ordinal).Select(s => new MenuItem(MenuAct.GoOn, s)));
            items.Add(new MenuItem(MenuAct.New, _slots.FirstOrDefault(s => s.IsFree && s.Number != SaveStore.Developer)));
            if (taken.Count > 0) items.Add(new MenuItem(MenuAct.EraseOne));
            if (taken.Count > 0) items.Add(new MenuItem(MenuAct.Folder));
            if (_canQuit) items.Add(new MenuItem(MenuAct.Quit));
            return items;
        }
    }
}
