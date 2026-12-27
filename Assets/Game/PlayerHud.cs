using UnityEngine;

namespace OpenTown
{
    /// The player's on-screen display: health, cash, prompts, health bars, minimap and full map.
    public partial class Player
    {
        const float VehicleBarRange = 40, CharacterBarRange = 30, MinimapSpan = 170;

        static readonly Color mapGround = new(0.2f, 0.33f, 0.22f, 0.9f), mapRoad = new(0.6f, 0.6f, 0.62f),
            mapRoute = new(0.2f, 0.85f, 1), mapGoal = new(1, 0.3f, 0.75f);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var area = View.pixelRect;
            var unit = Mathf.Max(14f, Screen.height / 36f);
            var text = new GUIStyle(GUI.skin.box) { fontSize = (int)unit, alignment = TextAnchor.MiddleCenter };
            // GUI space runs top-down; camera rects run bottom-up.
            GUI.BeginGroup(new Rect(area.x, Screen.height - area.yMax, area.width, area.height));

            foreach (var vehicle in game.Vehicles)
                if (vehicle.Destructible)
                    WorldBar(vehicle.transform.position + Vector3.up * (vehicle.Height + 0.8f), vehicle.Health / Vehicle.MaxHealth, VehicleBarRange, unit);
            // Townspeople show their health by flashing instead.
            foreach (var other in game.Players)
                if (other != this && !other.Riding && other.Health < MaxHealth)
                    WorldBar(other.transform.position + Vector3.up * 2.3f, other.Health / MaxHealth, CharacterBarRange, unit);

            Bar(new Rect(unit, unit, unit * 8, unit * 0.8f), Health / MaxHealth);
            GUI.Box(new Rect(unit * 9.5f, unit * 0.6f, unit * 4.5f, unit * 1.6f), $"${Cash}", text);
            if (Prompt != null) Caption($"{(Pad != null ? "Y" : "E")}   {Prompt}", area.height - unit * 3.5f, area.width, text);
            if (Tip != null) Caption(Tip, area.height - unit * 5.8f, area.width, text);

            var side = unit * 9;
            DrawMap(new Rect(unit, area.height - side - unit, side, side), transform.position, MinimapSpan);
            if (MapOpen)
            {
                var size = Mathf.Min(area.width, area.height) - unit * 5;
                DrawMap(new Rect((area.width - size) / 2, unit * 1.5f, size, size), Vector3.zero, Town.HalfSize * 2);
                var keys = Pad != null ? "Stick: move   A: next place   Y: go there   B: clear   Select: close"
                    : "WASD: move   Space: next place   E: go there   Shift: clear   M: close";
                Caption(keys, unit * 1.8f + size, area.width, text);
            }
            GUI.EndGroup();
        }

        /// A north-up map of the given span of town, clipped to its frame.
        void DrawMap(Rect frame, Vector3 centre, float span)
        {
            var scale = frame.width / span;
            void Fill(Vector3 at, float width, float depth, Color color, float least = 0)
            {
                var half = new Vector2(Mathf.Max(width * scale, least), Mathf.Max(depth * scale, least)) / 2;
                var middle = new Vector2(frame.center.x + (at.x - centre.x) * scale, frame.center.y - (at.z - centre.z) * scale);
                var clipped = Rect.MinMaxRect(
                    Mathf.Max(middle.x - half.x, frame.xMin), Mathf.Max(middle.y - half.y, frame.yMin),
                    Mathf.Min(middle.x + half.x, frame.xMax), Mathf.Min(middle.y + half.y, frame.yMax));
                if (clipped.width <= 0 || clipped.height <= 0) return;
                GUI.color = color;
                GUI.DrawTexture(clipped, Texture2D.whiteTexture);
            }

            Fill(centre, span, span, mapGround);
            foreach (var line in Town.RoadLines)
            {
                Fill(new Vector3(line, 0, 0), Town.RoadWidth, Town.RoadReach * 2, mapRoad);
                Fill(new Vector3(0, 0, line), Town.RoadReach * 2, Town.RoadWidth, mapRoad);
            }
            foreach (var (at, size, color) in game.Layout.Footprints) Fill(at, size.x, size.y, color);

            if (Route != null)
                for (var i = 1; i < Route.Count; i++)
                {
                    var leg = Route[i] - Route[i - 1];
                    Fill((Route[i] + Route[i - 1]) / 2, Mathf.Abs(leg.x), Mathf.Abs(leg.z), mapRoute, least: 3);
                }
            if (Destination is { } destination) Fill(destination, 0, 0, mapGoal, least: 9);

            foreach (var player in game.Players)
            {
                Fill(player.transform.position, 0, 0, Color.black, least: 9);
                Fill(player.transform.position, 0, 0, Colors[player.Index], least: 7);
                Fill(player.transform.position + player.Facing * (7 / scale), 0, 0, Color.white, least: 3);
            }
            if (MapOpen && span > MinimapSpan)
            {
                Fill(MapCursor, 0, 0, Color.white, least: 13);
                Fill(MapCursor, 0, 0, mapGoal, least: 7);
            }
            GUI.color = Color.white;
        }

        void WorldBar(Vector3 point, float fraction, float range, float unit)
        {
            var screen = View.WorldToScreenPoint(point);
            if (screen.z < 0.5f || screen.z > range) return;
            var area = View.pixelRect;
            var width = unit * 4 * Mathf.Clamp(12 / screen.z, 0.4f, 1.4f);
            Bar(new Rect(screen.x - area.x - width / 2, area.yMax - screen.y, width, unit * 0.35f), fraction);
        }

        static void Bar(Rect rect, float fraction)
        {
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(Color.red, Color.green, fraction);
            GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * fraction, rect.height - 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Caption(string caption, float top, float width, GUIStyle text)
        {
            var size = text.CalcSize(new GUIContent($"  {caption}  "));
            GUI.Box(new Rect(width / 2 - size.x / 2, top, size.x, size.y * 1.4f), caption, text);
        }
    }
}
