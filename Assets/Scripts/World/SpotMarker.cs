using System.Linq;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A named point of a place. The story knows only the name. This object stands where the person or the thing is.
    /// Everything else is measured from here.
    /// </summary>
    public sealed class SpotMarker : MonoBehaviour
    {
        [Tooltip("The name the content uses, for example dining_table.")]
        [SerializeField] private string _id;

        [Tooltip("Where Alexei stands to use it. He looks towards this object.")]
        [SerializeField] private Vector2 _stand = new Vector2(-1.1f, 0);

        [Tooltip("Where the mark points. Over people it hangs above the tallest head instead.")]
        [SerializeField] private Vector2 _mark = new Vector2(0, 2.05f);

        [Tooltip("The part of the picture that can be clicked.")]
        [SerializeField] private Rect _area = new Rect(-0.6f, -0.1f, 1.2f, 2.9f);

        [Tooltip("A way out. Whoever comes in here looks away from it, not at it.")]
        [SerializeField] private bool _isDoor;

        public string Id { get => _id; set => _id = value; }
        public Vector2 StandOffset { get => _stand; set => _stand = value; }
        public Vector2 MarkOffset { get => _mark; set => _mark = value; }
        public bool IsDoor { get => _isDoor; set => _isDoor = value; }
        public Rect Area { get => _area; set => _area = value; }

        public Vector2 Position => transform.position;
        public Vector2 Stand => Position + _stand;
        public Vector2 Mark => Position + _mark;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.45f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, 0.08f);
            Gizmos.DrawLine(transform.position, Stand);
            Gizmos.DrawWireSphere(Stand, 0.15f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(Mark, _id);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.45f, 0.4f, 0.6f);
            Gizmos.DrawWireCube(Position + _area.center, _area.size);
        }
    }
}
