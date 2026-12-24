using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A line Alexei can walk on. Drag its points in the Scene view.
    /// Another line joins it where one of its ends touches this one: that is how stairs are made.
    /// </summary>
    public sealed class WalkLine : MonoBehaviour
    {
        [SerializeField] private Vector2[] _points = { new Vector2(0, 0), new Vector2(5, 0) };

        /// <summary>The points of the line, measured from this object.</summary>
        public Vector2[] Points { get => _points; set => _points = value; }

        public IReadOnlyList<System.Numerics.Vector2> InWorld()
        {
            return _points.Select(p => transform.TransformPoint(p)).Select(p => new System.Numerics.Vector2(p.x, p.y)).ToList();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f);
            for (var i = 0; i + 1 < _points.Length; i++) Gizmos.DrawLine(transform.TransformPoint(_points[i]), transform.TransformPoint(_points[i + 1]));
        }
    }
}
