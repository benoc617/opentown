using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    /// On-screen controls for a touchscreen: a stick wherever the left thumb lands, look by dragging on the
    /// right, and buttons named for what they do.
    [AutoStaticsCleanup]
    public static partial class TouchPad
    {
        public enum Button { Jump, Down, Use, Left, Right, Bag, Map, Menu }

        const int Stick = -1, View = -2;
        /// Degrees of look per pixel dragged, scaled to the screen so it feels the same on any device.
        const float LookTurn = 220;

        /// True once the screen has been touched; the buttons are drawn from then on.
        public static bool Active { get; private set; }
        /// True in a frame where a finger is on the screen.
        public static bool Touching { get; private set; }
        /// Set while a panel is open: its rows take the taps, so the buttons are put away.
        public static bool Modal;
        public static Vector2 Move { get; private set; }
        /// Degrees to turn the view by this frame.
        public static Vector2 Look { get; private set; }
        /// Where a finger came down this frame away from the buttons, for menus and the map.
        public static Vector2? Tap { get; private set; }
        /// Where the stick's thumb first landed, while it is down.
        public static Vector2? StickOrigin { get; private set; }

        static readonly Dictionary<int, int> roles = new();
        static readonly bool[] held = new bool[8], pressed = new bool[8];
        static int frame = -1;

        static float Unit => Mathf.Max(14f, Screen.height / 36f);
        public static float StickRadius => Unit * 4;

        /// Each button's place on screen, in pixels from the bottom left.
        public static Rect Area(Button button)
        {
            var unit = Unit;
            var (across, up) = button switch
            {
                Button.Jump => (6f, 5.5f),
                Button.Use => (12, 4),
                Button.Down => (3.6f, 11),
                Button.Right => (3.6f, 17),
                Button.Left => (9.2f, 15),
                Button.Bag => (3.6f, 25),
                Button.Map => (9.2f, 25),
                _ => (14.8f, 25),
            };
            var half = unit * (button is Button.Jump or Button.Use ? 2.6f : 2.1f);
            return new Rect(Screen.width - across * unit - half, up * unit - half, half * 2, half * 2);
        }

        public static bool Held(Button button) => held[(int)button];
        public static bool Pressed(Button button) => pressed[(int)button];

        /// Reads the touches once a frame. False when there is no touchscreen.
        public static bool Read()
        {
            var screen = Touchscreen.current;
            if (screen == null) return Active = Touching = false;
            if (frame == Time.frameCount) return true;
            frame = Time.frameCount;
            (Move, Look, Tap, StickOrigin) = (default, default, null, null);
            System.Array.Clear(held, 0, held.Length);
            System.Array.Clear(pressed, 0, pressed.Length);

            var live = new HashSet<int>();
            foreach (var touch in screen.touches)
            {
                var phase = touch.phase.ReadValue();
                if (phase is not (UnityEngine.InputSystem.TouchPhase.Began or UnityEngine.InputSystem.TouchPhase.Moved or UnityEngine.InputSystem.TouchPhase.Stationary)) continue;
                Active = true;
                var id = touch.touchId.ReadValue();
                Vector2 at = touch.position.ReadValue(), start = touch.startPosition.ReadValue();
                live.Add(id);
                // What a finger does is settled by where it first came down, however far it then slides.
                var landed = !roles.ContainsKey(id);
                if (landed) roles[id] = RoleAt(start);
                var role = roles[id];
                if (role >= 0) (held[role], pressed[role]) = (true, pressed[role] || landed);
                else if (landed) Tap = start;
                if (role == Stick) (Move, StickOrigin) = (Vector2.ClampMagnitude((at - start) / StickRadius, 1), start);
                if (role == View) Look += touch.delta.ReadValue() * (LookTurn / Screen.height);
            }
            foreach (var id in new List<int>(roles.Keys))
                if (!live.Contains(id)) roles.Remove(id);
            Touching = live.Count > 0;
            return true;
        }

        static int RoleAt(Vector2 point)
        {
            for (var button = 0; button < held.Length && !Modal; button++)
                if (Area((Button)button).Contains(point)) return button;
            return point.x < Screen.width * 0.4f && point.y < Screen.height * 0.75f ? Stick : View;
        }
    }
}
