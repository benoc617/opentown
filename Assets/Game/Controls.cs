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
        /// Degrees a finger dragged across the screen has turned the view this frame.
        public Vector2 Swipe;
        /// Opens the game menu.
        public bool Menu;
        /// The ground point under the pointer on the map, when a device has worked that out for itself.
        public Vector3? Aim;
        /// A panel row that was tapped, and where along it: -1 the left end, 1 the right end, 0 the middle.
        public (int row, int side)? RowTap;
        public bool Click, AltClick;
        /// Jump on foot, brake in a ground vehicle, climb in an aircraft.
        public bool Jump;
        public bool Descend;
        public bool Interact;
        /// Opens or closes the map.
        public bool Map;
        /// Jump and Descend as single presses, for stepping through choices.
        public bool Next, Previous;
        /// Uses whatever is in that hand; opens the inventory.
        public bool UseLeft, UseRight, Inventory;
        /// The triggers as accelerate and reverse, for whoever is driving.
        public float Throttle;
        /// Turns of the reel's handle wound this frame, whatever they were wound with.
        public float Wind;

        /// Degrees of turn per pixel of mouse travel.
        public const float MouseSensitivity = 0.15f;

        public static Controls Read(Gamepad pad, bool useKeyboard, Winder winder = null)
        {
            var controls = new Controls();
            if (pad != null)
            {
                controls.Move = pad.leftStick.ReadValue();
                controls.Throttle = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                controls.Look = pad.rightStick.ReadValue();
                controls.Jump = pad.buttonSouth.isPressed;
                controls.Descend = pad.buttonEast.isPressed;
                controls.Interact = pad.buttonNorth.wasPressedThisFrame;
                controls.Map = pad.selectButton.wasPressedThisFrame;
                controls.Next = pad.buttonSouth.wasPressedThisFrame;
                controls.Previous = pad.buttonEast.wasPressedThisFrame;
                controls.UseLeft = pad.leftTrigger.wasPressedThisFrame;
                controls.UseRight = pad.rightTrigger.wasPressedThisFrame;
                controls.Inventory = pad.dpad.up.wasPressedThisFrame;
                controls.Menu = pad.startButton.wasPressedThisFrame;
                if (winder != null) controls.Wind = winder.Sticks(pad);
            }
            if (useKeyboard && Keyboard.current is { } keys)
            {
                controls.Move += new Vector2(Axis(keys.dKey, keys.aKey), Axis(keys.wKey, keys.sKey));
                controls.Look += new Vector2(Axis(keys.rightArrowKey, keys.leftArrowKey), Axis(keys.upArrowKey, keys.downArrowKey));
                controls.Jump |= keys.spaceKey.isPressed;
                controls.Descend |= keys.leftShiftKey.isPressed;
                controls.Interact |= keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
                controls.Map |= keys.mKey.wasPressedThisFrame;
                controls.Next |= keys.spaceKey.wasPressedThisFrame;
                controls.Previous |= keys.leftShiftKey.wasPressedThisFrame;
                controls.UseLeft |= keys.qKey.wasPressedThisFrame;
                controls.UseRight |= keys.rKey.wasPressedThisFrame;
                controls.Inventory |= keys.iKey.wasPressedThisFrame;
                controls.Menu |= keys.tabKey.wasPressedThisFrame;
                // A tap of the pole's own key is a turn; a key held down is only the one.
                if (winder?.PoleRight is { } right && (right ? keys.rKey : keys.qKey).wasPressedThisFrame) controls.Wind++;
            }
            if (useKeyboard && Mouse.current is { } mouse)
            {
                controls.MouseLook = mouse.delta.ReadValue() * MouseSensitivity;
                controls.Pointer = mouse.position.ReadValue();
                controls.Click = mouse.leftButton.wasPressedThisFrame;
                controls.AltClick = mouse.rightButton.wasPressedThisFrame;
            }
            if (useKeyboard && TouchPad.Read())
            {
                controls.Move += TouchPad.Move;
                controls.Throttle = Mathf.Clamp(controls.Throttle + TouchPad.Throttle, -1, 1);
                controls.Wind += TouchPad.Wind;
                controls.Swipe = TouchPad.Look;
                controls.Jump |= TouchPad.Held(TouchPad.Button.Jump);
                controls.Descend |= TouchPad.Held(TouchPad.Button.Down);
                controls.Next |= TouchPad.Pressed(TouchPad.Button.Jump);
                controls.Previous |= TouchPad.Pressed(TouchPad.Button.Down);
                controls.Interact |= TouchPad.Pressed(TouchPad.Button.Use);
                controls.UseLeft |= TouchPad.Pressed(TouchPad.Button.Left);
                controls.UseRight |= TouchPad.Pressed(TouchPad.Button.Right);
                controls.Inventory |= TouchPad.Pressed(TouchPad.Button.Bag);
                controls.Map |= TouchPad.Pressed(TouchPad.Button.Map);
                controls.Menu |= TouchPad.Pressed(TouchPad.Button.Menu);
                // A tap stands in for a mouse click, which is how the map takes a destination.
                if (TouchPad.Tap is { } tap) (controls.Pointer, controls.Click) = (tap, true);
            }
            controls.Move = Vector2.ClampMagnitude(controls.Move, 1);
            return controls;
        }

        static float Axis(UnityEngine.InputSystem.Controls.KeyControl plus, UnityEngine.InputSystem.Controls.KeyControl minus) =>
            (plus.isPressed ? 1 : 0) - (minus.isPressed ? 1 : 0);
    }

    /// What one player's winding is read from: which hand has the pole, and where each stick was last.
    public class Winder
    {
        /// Two, so that easy circling winds as fast as easy tapping.
        public const float TurnsPerCircle = 2;
        /// Counted in notches, so a stick held still and trembling winds nothing.
        const float Out = 0.7f, Notch = 12;

        public bool? PoleRight;
        Vector2 left, right;

        public float Sticks(Gamepad pad) => Mathf.Max(Swept(ref left, pad.leftStick.ReadValue()), Swept(ref right, pad.rightStick.ReadValue())) * TurnsPerCircle / 360;

        static float Swept(ref Vector2 from, Vector2 stick)
        {
            if (stick.magnitude < Out)
            {
                from = default;
                return 0;
            }
            var angle = Vector2.Angle(from, stick);
            if (from != default && angle < Notch) return 0;
            var swept = from == default ? 0 : angle;
            from = stick;
            // Nearly straight across is a flick from side to side, not a circle.
            return swept < 150 ? swept : 0;
        }
    }
}
