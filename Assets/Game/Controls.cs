using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public struct Controls
    {
        public Vector2 Move;
        /// X turns the camera, Y tilts it (up looks up).
        public Vector2 Look;
        /// Degrees the mouse has turned the view this frame, and where its pointer is on screen.
        public Vector2 MouseLook, Pointer;
        public bool Click, AltClick;
        /// Jump on foot, brake in a ground vehicle, climb in an aircraft.
        public bool Jump;
        public bool Descend;
        public bool Interact;
        /// Opens or closes the map.
        public bool Map;
        /// Jump and Descend as single presses, for stepping through choices.
        public bool Next, Previous;
        /// Uses whatever is in hand.
        public bool Use;
        public bool CycleLeft, CycleRight;

        /// Degrees of turn per pixel of mouse travel.
        public const float MouseSensitivity = 0.15f;

        public static Controls Read(Gamepad pad, bool useKeyboard)
        {
            var controls = new Controls();
            if (pad != null)
            {
                controls.Move = pad.leftStick.ReadValue();
                controls.Move.y += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                controls.Look = pad.rightStick.ReadValue();
                controls.Jump = pad.buttonSouth.isPressed;
                controls.Descend = pad.buttonEast.isPressed;
                controls.Interact = pad.buttonNorth.wasPressedThisFrame;
                controls.Map = pad.selectButton.wasPressedThisFrame;
                controls.Next = pad.buttonSouth.wasPressedThisFrame;
                controls.Previous = pad.buttonEast.wasPressedThisFrame;
                controls.Use = pad.buttonWest.wasPressedThisFrame;
                controls.CycleLeft = pad.leftShoulder.wasPressedThisFrame;
                controls.CycleRight = pad.rightShoulder.wasPressedThisFrame;
            }
            if (useKeyboard && Keyboard.current is { } keys)
            {
                controls.Move += new Vector2(Axis(keys.dKey, keys.aKey), Axis(keys.wKey, keys.sKey));
                controls.Look += new Vector2(Axis(keys.rightArrowKey, keys.leftArrowKey), Axis(keys.upArrowKey, keys.downArrowKey));
                controls.Jump |= keys.spaceKey.isPressed;
                controls.Descend |= keys.leftShiftKey.isPressed;
                controls.Interact |= keys.eKey.wasPressedThisFrame;
                controls.Map |= keys.mKey.wasPressedThisFrame;
                controls.Next |= keys.spaceKey.wasPressedThisFrame;
                controls.Previous |= keys.leftShiftKey.wasPressedThisFrame;
                controls.Use |= keys.fKey.wasPressedThisFrame;
                controls.CycleLeft |= keys.qKey.wasPressedThisFrame;
                controls.CycleRight |= keys.rKey.wasPressedThisFrame;
            }
            if (useKeyboard && Mouse.current is { } mouse)
            {
                controls.MouseLook = mouse.delta.ReadValue() * MouseSensitivity;
                controls.Pointer = mouse.position.ReadValue();
                controls.Click = mouse.leftButton.wasPressedThisFrame;
                controls.AltClick = mouse.rightButton.wasPressedThisFrame;
            }
            controls.Move = Vector2.ClampMagnitude(controls.Move, 1);
            return controls;
        }

        static float Axis(UnityEngine.InputSystem.Controls.KeyControl plus, UnityEngine.InputSystem.Controls.KeyControl minus) =>
            (plus.isPressed ? 1 : 0) - (minus.isPressed ? 1 : 0);
    }
}
