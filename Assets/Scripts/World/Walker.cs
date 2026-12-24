using System;
using UnityEngine;

namespace Game.World
{
    /// <summary>Puts a figure where its WalkMotion says. Used by Alexei, and later by everyone who walks.</summary>
    public sealed class Walker : MonoBehaviour
    {
        [SerializeField] private Gait _gait = new Gait();

        [Tooltip("The picture. It turns and moves up and down with the steps, while this object stays on the line.")]
        [SerializeField] private Transform _figure;
        [SerializeField] private float _stepLength = 0.75f, _stepHeight = 0.045f;

        private WalkMotion _motion;

        public event Action Arrived;
        public bool HasTarget => _motion != null && _motion.HasTarget;
        public bool IsMoving => _motion != null && _motion.IsMoving;
        public Transform Figure { get => _figure; set => _figure = value; }

        /// <summary>Stands on the lines of a place, at the point closest to where.</summary>
        public void Enter(WalkMap map, Vector2 where)
        {
            _motion = new WalkMotion(map, _gait, Plain(where));
            _motion.Arrived += () => Arrived?.Invoke();
            Show();
        }

        public void WalkTo(Vector2 target, bool fast) => _motion?.WalkTo(Plain(target), fast);
        public void Steer(Vector2 direction, bool fast) => _motion?.Steer(Plain(direction), fast);
        public void Stop() => _motion?.Stop();
        public void Face(float side) => _motion?.Face(side);

        private void Update()
        {
            if (_motion == null) return;
            _motion.Update(Time.deltaTime);
            Show();
        }

        private void Show()
        {
            var at = _motion.Position;
            transform.position = new Vector3(at.X, at.Y, transform.position.z);
            if (_figure == null) return;

            // Never thinner than a line, or the figure would vanish for a moment while it turns.
            var side = _motion.Facing < 0 ? Mathf.Min(_motion.Facing, -0.15f) : Mathf.Max(_motion.Facing, 0.15f);
            _figure.localScale = new Vector3(side, 1, 1);
            var step = _motion.IsMoving ? Mathf.Abs(Mathf.Sin(_motion.Walked / _stepLength * Mathf.PI)) * _stepHeight : 0;
            _figure.localPosition = new Vector3(0, step, 0);
        }

        private static System.Numerics.Vector2 Plain(Vector2 v) => new System.Numerics.Vector2(v.x, v.y);
    }
}
