using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.World
{
    /// <summary>
    /// Walks Alexei and lets him use spots. A click walks there, a second click at once walks fast.
    /// Keys or a stick walk directly. What a spot does is not known here: Used tells whoever wants to know.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerControl : MonoBehaviour
    {
        private const float DoubleClickSeconds = 0.3f, DoubleClickPixels = 40;

        [SerializeField] private Walker _alexei;
        [SerializeField] private Camera _camera;

        private readonly Approach _approach = new Approach();
        private IReadOnlyList<SpotMarker> _spots = Array.Empty<SpotMarker>();
        private InputAction _move, _fast, _click, _use, _showAll;
        private float _clickedAt = -10;
        private Vector2 _clickedWhere;

        /// <summary>True for a point of the screen that belongs to the interface. A click there is not a click on the world.</summary>
        public Func<Vector2, bool> IsInterface { get; set; }

        /// <summary>Two presses instead of holding, for main spots.</summary>
        public bool PressTwice { get => _approach.Hold.Twice; set => _approach.Hold.Twice = value; }

        public Walker Alexei => _alexei;

        /// <summary>The number of the spot in the list given to Show.</summary>
        public event Action<int> Used;

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");
            _move.AddBinding("<Gamepad>/dpad");
            _fast = Button("Fast", "<Keyboard>/shift", "<Gamepad>/rightTrigger");
            _click = Button("Click", "<Mouse>/leftButton");
            _use = Button("Use", "<Keyboard>/e", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            _showAll = Button("ShowAll", "<Keyboard>/tab", "<Gamepad>/buttonNorth");

            _approach.Walk += target => _alexei.WalkTo(new Vector2(target.X, target.Y), IsFast());
            _approach.Used += spot =>
            {
                _alexei.Face(_spots[spot].Position.x - _alexei.transform.position.x);
                Used?.Invoke(spot);
            };
        }

        private static InputAction Button(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }

        private void OnEnable() { foreach (var a in Actions()) a.Enable(); }
        private void OnDisable()
        {
            foreach (var a in Actions()) a.Disable();
            _alexei.Stop();   // or he would go on walking the way the key was held
        }
        private InputAction[] Actions() => new[] { _move, _fast, _click, _use, _showAll };

        /// <summary>The spots that can be used now, and whether each is a main one.</summary>
        public void Show(WalkMap map, IReadOnlyList<(SpotMarker Spot, bool Main)> spots)
        {
            _spots = spots.Select(s => s.Spot).ToList();
            _approach.Show(spots.Select(s =>
            {
                var from = s.Spot.Position + s.Spot.Area.min;
                var to = s.Spot.Position + s.Spot.Area.max;
                return new Reachable(map.At(map.Nearest(Plain(s.Spot.Stand))), Plain(from), Plain(to), s.Main);
            }).ToList());
        }

        /// <summary>True if the mark over this spot should be seen: it is close, under the mouse, on the way, or all marks are asked for.</summary>
        public bool IsOpen(int spot) => spot == _approach.Hovered || spot == _approach.Near || spot == _approach.Goal || (_showAll != null && _showAll.IsPressed());

        /// <summary>How far a main spot has been held, from 0 to 1.</summary>
        public float Progress(int spot) => spot == _approach.Goal ? _approach.Hold.Progress : 0;

        private void Update()
        {
            var direction = _move.ReadValue<Vector2>();
            _alexei.Steer(direction, IsFast());

            var hands = new Hands
            {
                Steering = direction.magnitude >= 0.2f,
                UsePressed = _use.WasPressedThisFrame(),
                UseHeld = _use.IsPressed(),
                MouseHeld = _click.IsPressed()
            };
            var where = Vector2.zero;
            if (Mouse.current != null)
            {
                where = Mouse.current.position.ReadValue();
                if (IsInterface == null || !IsInterface(where))
                {
                    hands.Mouse = Plain(_camera.ScreenToWorldPoint(where));
                    hands.Clicked = _click.WasPressedThisFrame();
                }
            }

            _isDouble = false;
            if (hands.Clicked)
            {
                _isDouble = Time.unscaledTime - _clickedAt < DoubleClickSeconds && Vector2.Distance(where, _clickedWhere) < DoubleClickPixels;
                _clickedAt = Time.unscaledTime;
                _clickedWhere = where;
            }
            var forSpot = _approach.Update(Plain(_alexei.transform.position), _alexei.HasTarget, hands, Time.deltaTime);
            if (hands.Clicked && !forSpot) _alexei.WalkTo(new Vector2(hands.Mouse.Value.X, hands.Mouse.Value.Y), IsFast());
        }

        private bool _isDouble;
        private bool IsFast() => _isDouble || _fast.IsPressed();

        private static System.Numerics.Vector2 Plain(Vector2 v) => new System.Numerics.Vector2(v.x, v.y);

#if UNITY_EDITOR
        public void Link(Walker alexei, Camera view) { _alexei = alexei; _camera = view; }
#endif
    }
}
