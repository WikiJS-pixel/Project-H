using System;

namespace Game.Screens
{
    /// <summary>
    /// A saw for two. Hold to pull it to yourself, then let go, and Nicholas pulls it back.
    /// Whoever pulls against the other only stops the saw. It cannot be done alone, and it cannot be done wrong.
    /// Two short parts, with a talk between them: the point is who stands at the other end.
    /// </summary>
    public sealed class SawWork : HandWork
    {
        public const int Parts = 2;
        private const float StrokesInPart = 2, SecondsAcross = 0.85f, Jam = 0.35f, Rest = 0.15f, LookAtIt = 0.5f;

        private bool _ready, _wasHeld, _auto, _hisTurn;
        private float _wait, _speed, _after;

        /// <summary>For hands that cannot hold: a press pulls the saw all the way.</summary>
        public bool PressOnce { get; set; }

        /// <summary>0 at the end of Nicholas, 1 at the end of Alexei.</summary>
        public float Place { get; private set; }

        /// <summary>From 0 to 1, when the log is sawn through.</summary>
        public float Depth { get; private set; }

        /// <summary>Both are pulling.</summary>
        public bool IsJammed { get; private set; }

        /// <summary>The saw is at the other end, and Alexei is expected to pull.</summary>
        public bool IsMyTurn => !IsDone && !_hisTurn && Place <= 0 && Depth < Target;

        /// <summary>How deep the saw is at the end of this part.</summary>
        private float Target => Part / (float)Parts;

        protected override void Start()
        {
            _ready = _wasHeld = _auto = _hisTurn = false;
            _wait = _speed = _after = 0;
        }

        protected override void Complete()
        {
            Depth = Target;
            Place = 0;
            IsJammed = false;
        }

        public override void Update(HandInput input, float seconds)
        {
            // The button that chose the answer in the talk does not saw yet.
            if (!input.Held) _ready = true;
            var held = _ready && input.Held;
            if (PressOnce && held && !_wasHeld && !_hisTurn) _auto = true;
            var pulls = PressOnce ? _auto : held;
            var hasPressed = held && !_wasHeld;
            _wasHeld = held;
            IsJammed = false;

            if (Depth >= Target && Place <= 0)
            {
                IsDone = (_after += seconds) >= LookAtIt;
                return;
            }

            if (pulls && _hisTurn)
            {
                if (hasPressed) _wait = Jam;
                if ((_wait -= seconds) > 0)
                {
                    IsJammed = true;
                    _speed = 0;
                    return;
                }
                _hisTurn = false;   // he gives way
            }
            if (!pulls && !_hisTurn && Place > 0)
            {
                _hisTurn = true;
                _wait = Rest;
            }
            if (_hisTurn && (_wait -= seconds) > 0) return;

            // Heavy at the start of each pull, then even
            var wanted = pulls ? 1 / SecondsAcross : _hisTurn ? -1 / SecondsAcross : 0;
            _speed += (wanted - _speed) * Math.Min(1, seconds * 9);
            var before = Place;
            Place = Math.Max(0, Math.Min(1, Place + _speed * seconds));
            Depth = Math.Min(Target, Depth + Math.Abs(Place - before) / (2 * StrokesInPart * Parts));

            if (Place >= 1) { _speed = Math.Min(0, _speed); _auto = false; }
            if (Place <= 0) { _speed = Math.Max(0, _speed); _hisTurn = false; }
        }
    }
}
