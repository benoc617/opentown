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
        /// Set while the player is at a vehicle's controls: the stick then steers across and drives up and down
        /// as two separate things, so full lock and full throttle can be had together.
        public static bool Driving;
        /// Accelerate and reverse from the stick while driving.
        public static float Throttle { get; private set; }
        /// Where the thumb is from where it landed, in stick radii, for drawing the knob.
        public static Vector2 Thumb { get; private set; }
        /// A thumb at rest wanders; nothing is read until it is this far out.
        const float Dead = 0.12f, SteerCurve = 1.5f;

        static float Past(float value) => Mathf.Abs(value) <= Dead ? 0 : Mathf.Sign(value) * Mathf.Clamp01((Mathf.Abs(value) - Dead) / (1 - Dead));
        /// Degrees to turn the view by this frame.
        public static Vector2 Look { get; private set; }
        /// Where a finger came down this frame away from the buttons, for menus and the map.
        public static Vector2? Tap { get; private set; }
        /// Where the stick's thumb first landed, while it is down.
        public static Vector2? StickOrigin { get; private set; }
        /// Set while the map is open: the map is dragged and pinched, so a tap on it counts only when a finger
        /// comes up again without having moved.
        public static bool Mapping;
        /// Where the small map is on screen while the map is shut. A tap there opens the map; a finger that
        /// comes down there and slides is the stick, as anywhere on that side.
        public static Rect Mini;
        /// Set while a fish is on the line: a finger away from the buttons winds, and does not walk or look.
        public static bool Reeling;
        /// Turns of the reel wound by circling this frame.
        public static float Wind { get; private set; }
        /// Each winding finger: where it was last counted, which way it was going and which way it was curving.
        static readonly Dictionary<int, (Vector2 at, Vector2 heading, float curve)> circling = new();
        /// How much two fingers away from the buttons have spread this frame: over 1 apart, under 1 together.
        public static float Pinch { get; private set; } = 1;
        /// How far one finger away from the buttons has slid this frame, in pixels.
        public static Vector2 Drag { get; private set; }

        /// Each finger away from the buttons: where and when it came down, and whether it has since done more than tap.
        static readonly Dictionary<int, (Vector2 start, float at, bool strayed)> loose = new();

        static readonly Dictionary<int, int> roles = new();
        static readonly bool[] held = new bool[8], pressed = new bool[8];
        static int frame = -1;

        static float Unit => Mathf.Max(14f, Screen.height / 36f);
        public static float StickRadius => Unit * 4;

        /// Each button's place on screen, in pixels from the bottom left. Up sits over down, the two hands
        /// side by side above them, and the bag, map and menu are the top bar's own buttons.
        public static Rect Area(Button button)
        {
            if (button >= Button.Bag)
            {
                var box = Player.BarBox(button, Screen.width, false);
                // A finger aimed at a button by the screen's edge lands past the button as often as on it, so
                // each one's touch runs up to the top edge, and the last one's out to the side.
                return Rect.MinMaxRect(box.x, Screen.height - box.yMax, button == Button.Menu ? Screen.width : box.xMax, Screen.height);
            }
            var unit = Unit;
            var (across, up) = button switch
            {
                Button.Jump => (3.6f, 10.4f),
                Button.Down => (3.6f, 4.6f),
                Button.Use => (10.2f, 7.5f),
                Button.Right => (3.6f, 16.4f),
                _ => (9.2f, 16.4f),
            };
            var half = unit * (button == Button.Use ? 2.7f : 2.4f);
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
            (Move, Look, Tap, StickOrigin, Pinch, Drag, Wind, Throttle, Thumb) = (default, default, null, null, 1, default, 0, 0, default);
            var fingers = new List<(int id, Vector2 at, Vector2 slid)>();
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
                else if (landed && !Mapping && !Reeling) Tap = start;
                if (role < 0)
                {
                    if (landed) loose[id] = (start, Time.unscaledTime, false);
                    fingers.Add((id, at, touch.delta.ReadValue()));
                    if (loose.TryGetValue(id, out var finger) && (at - start).magnitude > Unit * 0.6f) loose[id] = (finger.start, finger.at, true);
                }
                // A finger that has been winding stays a winding one until it lifts: it must not walk off with the catch.
                if (role < 0 && (Reeling || circling.ContainsKey(id))) Wind = Mathf.Max(Wind, Circled(id, at) * Winder.TurnsPerCircle / 360);
                else if (role == Stick)
                {
                    var pushed = (at - start) / StickRadius;
                    (Thumb, StickOrigin) = (Driving ? new Vector2(Mathf.Clamp(pushed.x, -1, 1), Mathf.Clamp(pushed.y, -1, 1)) : Vector2.ClampMagnitude(pushed, 1), start);
                    // A gentle start to the steering, so small corrections at speed are small.
                    var steer = Past(Thumb.x);
                    if (Driving) (Move, Throttle) = (new Vector2(Mathf.Sign(steer) * Mathf.Pow(Mathf.Abs(steer), SteerCurve), 0), Past(Thumb.y));
                    else Move = Thumb.normalized * Past(Thumb.magnitude);
                }
                else if (role == View) Look += touch.delta.ReadValue() * (LookTurn / Screen.height);
            }
            if (fingers.Count == 1) Drag = fingers[0].slid;
            if (fingers.Count >= 2)
            {
                var (one, other) = (fingers[0], fingers[1]);
                var before = ((one.at - one.slid) - (other.at - other.slid)).magnitude;
                if (before > 1) Pinch = (one.at - other.at).magnitude / before;
                // Two fingers are a pinch, however little they moved: neither is a tap when it lifts.
                foreach (var id in new[] { one.id, other.id })
                    if (loose.TryGetValue(id, out var finger)) loose[id] = (finger.start, finger.at, true);
            }
            foreach (var id in new List<int>(roles.Keys))
            {
                if (live.Contains(id)) continue;
                var tapped = loose.TryGetValue(id, out var lifted) && !lifted.strayed && Time.unscaledTime - lifted.at < 0.6f;
                if (tapped && Mapping) Tap = lifted.start;
                else if (tapped && !Modal && Mini.Contains(lifted.start)) pressed[(int)Button.Map] = true;
                roles.Remove(id);
                circling.Remove(id);
                loose.Remove(id);
            }
            Touching = live.Count > 0;
            return true;
        }

        /// Degrees a finger has gone round since it was last counted: how much its path has bent, which is the
        /// angle swept round the middle of its own circle, whatever the circle's size. A straight swipe bends
        /// nowhere, and a path that wavers or doubles back is not counted.
        static float Circled(int id, Vector2 at)
        {
            if (!circling.TryGetValue(id, out var last))
            {
                circling[id] = (at, default, 0);
                return 0;
            }
            var step = at - last.at;
            if (step.magnitude < Unit * 0.35f) return 0;
            var bend = last.heading == default ? 0 : Vector2.SignedAngle(last.heading, step);
            circling[id] = (at, step, bend);
            return bend * last.curve > 0 && Mathf.Abs(bend) < 120 ? Mathf.Abs(bend) : 0;
        }

        static int RoleAt(Vector2 point)
        {
            // A panel's rows take the taps in place of the thumb's buttons; the bar's stay, above every panel.
            for (var button = Modal ? (int)Button.Bag : 0; button < held.Length; button++)
                if (Area((Button)button).Contains(point)) return button;
            return point.x < Screen.width * 0.4f && point.y < Screen.height * 0.75f ? Stick : View;
        }
    }
}
