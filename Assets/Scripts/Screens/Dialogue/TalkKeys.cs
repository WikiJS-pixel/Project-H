using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Screens
{
    /// <summary>What keys and a gamepad say during a talk, in one frame. The mouse speaks through the interface.</summary>
    public struct TalkInput
    {
        public bool Next, UseHeld, MouseHeld, Past, Note;
        public int Move, Digit;

        /// <summary>-1 to turn a page back, 1 to turn it forward.</summary>
        public int Turn;
    }

    /// <summary>Reads the keys and the gamepad for talks, cards and pages.</summary>
    public sealed class TalkKeys : IDisposable
    {
        private readonly InputAction _next = Make("Next", "<Keyboard>/space", "<Keyboard>/e", "<Keyboard>/enter", "<Gamepad>/buttonSouth");
        private readonly InputAction _up = Make("Up", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/dpad/up", "<Gamepad>/leftStick/up");
        private readonly InputAction _down = Make("Down", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/dpad/down", "<Gamepad>/leftStick/down");
        private readonly InputAction _left = Make("Left", "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left", "<Gamepad>/leftShoulder");
        private readonly InputAction _right = Make("Right", "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right", "<Gamepad>/rightShoulder");
        private readonly InputAction _past = Make("Past", "<Keyboard>/tab", "<Gamepad>/buttonNorth");
        private readonly InputAction _note = Make("Note", "<Keyboard>/q", "<Gamepad>/buttonWest");

        private static InputAction Make(string name, params string[] paths)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            action.Enable();
            return action;
        }

        public TalkInput Read()
        {
            var input = new TalkInput
            {
                Next = _next.WasPressedThisFrame(),
                UseHeld = _next.IsPressed(),
                MouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed,
                Past = _past.WasPressedThisFrame(),
                Note = _note.WasPressedThisFrame(),
                Move = (_down.WasPressedThisFrame() ? 1 : 0) - (_up.WasPressedThisFrame() ? 1 : 0),
                Turn = (_right.WasPressedThisFrame() ? 1 : 0) - (_left.WasPressedThisFrame() ? 1 : 0),
                Digit = -1
            };
            for (var i = 0; Keyboard.current != null && i < 9; i++)
                if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) input.Digit = i;
            return input;
        }

        /// <summary>A key, a button or a click anywhere but on the interface: turn the page.</summary>
        public bool IsNext(Func<Vector2, bool> isInterface)
        {
            if (_next.WasPressedThisFrame()) return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame && (isInterface == null || !isInterface(mouse.position.ReadValue()));
        }

        public void Dispose()
        {
            foreach (var a in new[] { _next, _up, _down, _left, _right, _past, _note }) a.Dispose();
        }
    }
}
