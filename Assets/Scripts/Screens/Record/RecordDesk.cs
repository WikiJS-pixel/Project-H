using System;
using System.Collections.Generic;
using Game.App;
using Game.Core;

namespace Game.Screens
{
    public enum RecordAct { Earlier, Later, PutAway }

    /// <summary>
    /// The pages on a table. Either somebody else turns them and points at a line, or the player turns them himself
    /// for as long as he likes. Uses no Unity types.
    /// </summary>
    public sealed class RecordDesk
    {
        /// <summary>At an empty line he waits, and nobody can hurry him.</summary>
        public const float LookAtLine = 0.6f, LookAtNothing = 2.5f;

        private readonly IReadOnlyList<SheetMark> _marks;   // null if the player turns the pages
        private int _mark, _sheet;
        private float _time;

        public IReadOnlyList<Sheet> Sheets { get; }
        public bool IsReading => _marks != null;
        public bool IsDone { get; private set; }

        /// <summary>The page on top, or null if nothing has survived.</summary>
        public Sheet Sheet => _sheet < Sheets.Count ? Sheets[_sheet] : null;

        /// <summary>The line that is pointed at, or null.</summary>
        public int? Line => IsReading ? _marks[_mark].Line : (int?)null;

        /// <summary>The player may go on now.</summary>
        public bool IsWaiting => IsReading && _time >= (IsEmptyLine ? LookAtNothing : LookAtLine);

        public IReadOnlyList<RecordAct> Acts { get; private set; }

        private bool IsEmptyLine => Sheet == null || Line >= Sheet.Lines.Count;

        /// <param name="view">What stands after #show: in the scene: reading or pages.</param>
        public RecordDesk(string view, GameState state, GameContent content)
        {
            Sheets = RecordPlan.Sheets(state, content);
            if (view == "reading")
            {
                _marks = RecordPlan.Reading(state, content);
                _sheet = _marks[0].Sheet;
            }
            else _sheet = RecordPlan.FirstSheet(state, content);
            Acts = List();
        }

        /// <summary>For the reading. Call once a frame.</summary>
        public void Update(bool next, float seconds)
        {
            if (!IsReading || IsDone) return;
            _time += seconds;
            if (!next || !IsWaiting) return;
            _time = 0;
            if (_mark + 1 == _marks.Count) { IsDone = true; return; }
            _sheet = _marks[++_mark].Sheet;
        }

        /// <summary>For the player. Returns whether anything has changed.</summary>
        public bool Do(RecordAct act)
        {
            if (act == RecordAct.PutAway) { IsDone = true; return true; }
            var to = _sheet + (act == RecordAct.Later ? 1 : -1);
            if (IsReading || to < 0 || to >= Sheets.Count) return false;
            _sheet = to;
            Acts = List();
            return true;
        }

        private IReadOnlyList<RecordAct> List()
        {
            if (IsReading) return Array.Empty<RecordAct>();
            var acts = new List<RecordAct>();
            if (_sheet > 0) acts.Add(RecordAct.Earlier);
            if (_sheet + 1 < Sheets.Count) acts.Add(RecordAct.Later);
            acts.Add(RecordAct.PutAway);
            return acts;
        }
    }
}
