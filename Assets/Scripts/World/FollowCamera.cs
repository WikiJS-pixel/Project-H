using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Follows somebody with a small delay, and never looks past the edges of the place.
    /// During a talk it comes closer and looks between the people who talk.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private float _delay = 0.25f;

        [Tooltip("How far above the feet the camera looks.")]
        [SerializeField] private float _above = 1.6f;

        [Tooltip("Half the height of the picture, in metres: while walking, and during a talk.")]
        [SerializeField] private float _far = 3.4f, _near = 2.75f;

        [Tooltip("The delay during a talk. Slower, so that the picture does not rock.")]
        [SerializeField] private float _talkDelay = 0.55f;

        private Camera _camera;
        private float? _between;
        private float _speedSize;
        private Transform _who;
        private Rect _limits;
        private float _speedX, _speedY;

        /// <summary>Starts following, and looks there at once.</summary>
        public void Follow(Transform who, Rect limits)
        {
            _camera = GetComponent<Camera>();
            _who = who;
            _limits = limits;
            _speedX = _speedY = _speedSize = 0;
            _between = null;
            _camera.orthographicSize = _far;
            Look(Goal());
        }

        /// <summary>Comes closer and looks at this point of the line. Call again when somebody else speaks.</summary>
        public void LookBetween(float x) => _between = x;

        /// <summary>The talk is over.</summary>
        public void Release() => _between = null;

        private void LateUpdate()
        {
            if (_who == null) return;
            var delay = _between.HasValue ? _talkDelay : _delay;
            _camera.orthographicSize = Mathf.SmoothDamp(_camera.orthographicSize, _between.HasValue ? _near : _far, ref _speedSize, delay);
            var goal = Goal();
            var now = transform.position;
            Look(new Vector2(Mathf.SmoothDamp(now.x, goal.x, ref _speedX, delay), Mathf.SmoothDamp(now.y, goal.y, ref _speedY, delay)));
        }

        private Vector2 Goal()
        {
            var high = _camera.orthographicSize;
            var wide = high * _camera.aspect;
            var at = _who.position;
            return new Vector2(Within(_between ?? at.x, _limits.xMin + wide, _limits.xMax - wide), Within(at.y + _above, _limits.yMin + high, _limits.yMax - high));
        }

        /// <summary>A place smaller than the screen is shown from its middle.</summary>
        private static float Within(float value, float least, float most) => least > most ? (least + most) / 2 : Mathf.Clamp(value, least, most);

        private void Look(Vector2 at) => transform.position = new Vector3(at.x, at.y, transform.position.z);
    }
}
