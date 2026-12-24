using UnityEngine;

namespace Game.World
{
    /// <summary>One person on screen. Every person has a prefab named after their id in Assets/Art/People.</summary>
    public sealed class Actor : MonoBehaviour
    {
        [Tooltip("The picture. It is drawn looking to the right.")]
        [SerializeField] private Transform _figure;

        [Tooltip("How tall the person is. Marks and speech bubbles hang above this.")]
        [SerializeField] private float _height = 1.7f;

        public Transform Figure { get => _figure; set => _figure = value; }
        public float Height { get => _height; set => _height = value; }

        private WalkMotion _motion;

        /// <summary>The point above the head where words hang.</summary>
        public Vector2 Head => (Vector2)transform.position + new Vector2(0, _height + 0.12f);

        public string Person { get; private set; }
        public string Pose { get; private set; }

        /// <summary>The pose has no picture yet. Step 21 adds them.</summary>
        public void Appear(string person, string pose)
        {
            Person = person;
            Pose = pose;
            name = person;
        }

        /// <summary>Walks along the lines of the place, for #go: in a script.</summary>
        public void WalkTo(WalkMap map, Vector2 target)
        {
            var from = transform.position;
            _motion = new WalkMotion(map, new Gait(), new System.Numerics.Vector2(from.x, from.y));
            _motion.WalkTo(new System.Numerics.Vector2(target.x, target.y), false);
        }

        private void Update()
        {
            if (_motion == null) return;
            _motion.Update(Time.deltaTime);
            transform.position = new Vector3(_motion.Position.X, _motion.Position.Y, transform.position.z);
            Face(_motion.Facing);
            if (!_motion.HasTarget) _motion = null;
        }

        /// <summary>Stops a walk where it is, for example because the scene is set up again.</summary>
        public void Stop() => _motion = null;

        public void Face(float side)
        {
            if (_figure != null) _figure.localScale = new Vector3(side < 0 ? -1 : 1, 1, 1);
        }
    }
}
