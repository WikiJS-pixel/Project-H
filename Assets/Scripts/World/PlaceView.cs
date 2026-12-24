using System.Linq;
using UnityEngine;

namespace Game.World
{
    /// <summary>The root of a place scene: where one can walk, and how far the camera may look. It knows nothing about the story.</summary>
    public sealed class PlaceView : MonoBehaviour
    {
        [SerializeField] private Rect _cameraLimits = new Rect(-1, -1, 20, 6);

        [Tooltip("Where Alexei appears if the state names no spot.")]
        [SerializeField] private Vector2 _entrance;

        private WalkMap _map;

        /// <summary>A place is known by the name of its scene.</summary>
        public string Id => gameObject.scene.name;

        public Rect CameraLimits { get => _cameraLimits; set => _cameraLimits = value; }
        public Vector2 Entrance { get => _entrance; set => _entrance = value; }
        public WalkMap Map => _map ?? (_map = new WalkMap(GetComponentsInChildren<WalkLine>(true).Select(l => l.InWorld())));

        /// <summary>The spot with this name, or null.</summary>
        public SpotMarker Spot(string id) => GetComponentsInChildren<SpotMarker>(true).FirstOrDefault(s => s.Id == id);

        /// <summary>
        /// A place that has just been loaded is hidden until PlaceLoader shows it, so a neighbour is never seen by accident.
        /// Everything in the scene must therefore be under this object.
        /// </summary>
        private void Awake() => gameObject.SetActive(false);

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.7f, 1f);
            Gizmos.DrawWireCube(_cameraLimits.center, _cameraLimits.size);
            Gizmos.color = new Color(0.4f, 1f, 0.5f);
            Gizmos.DrawWireSphere(_entrance, 0.2f);
        }
    }
}
