using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OpenTown
{
    /// The kinds of place that get a symbol on the map.
    public enum MapIcon { Home, VehicleStore, FishMarket, Diner, Grocery, Clothes, AutoShop, Cafe, Marina, Post, Toys, Taxi, Board, Subway, Shop, Parked, IceCream }

    /// One player's map: a camera looking straight down on the real town, turned so the way they are
    /// looking is up, plus markers on a layer only that camera draws.
    public class MapView
    {
        public static Color IconColor(MapIcon kind) => kind switch
        {
            MapIcon.VehicleStore => new Color(0.6f, 0.35f, 0.85f),
            MapIcon.FishMarket => new Color(0.2f, 0.55f, 0.95f),
            MapIcon.Diner => new Color(0.9f, 0.25f, 0.2f),
            MapIcon.Grocery => new Color(0.25f, 0.7f, 0.35f),
            MapIcon.Clothes => new Color(0.9f, 0.45f, 0.7f),
            MapIcon.AutoShop => new Color(0.95f, 0.55f, 0.15f),
            MapIcon.Cafe => new Color(0.55f, 0.36f, 0.22f),
            MapIcon.Marina => new Color(0.1f, 0.6f, 0.7f),
            MapIcon.Post => new Color(0.75f, 0.55f, 0.3f),
            MapIcon.Toys => new Color(0.3f, 0.75f, 0.9f),
            MapIcon.Taxi => new Color(0.95f, 0.75f, 0.1f),
            MapIcon.Board => new Color(0.9f, 0.3f, 0.55f),
            MapIcon.Subway => new Color(0.85f, 0.15f, 0.15f),
            MapIcon.Shop => new Color(0.45f, 0.45f, 0.5f),
            MapIcon.IceCream => new Color(0.95f, 0.5f, 0.62f),
            _ => Color.white,
        };

        /// Layers 27 to 30 hold the four players' map markers; game cameras skip them all.
        public const int FirstLayer = 27, AllLayers = 0b1111 << FirstLayer;
        const float MiniSpan = 170, CameraHeight = 150, MarkerHeight = 100;

        readonly Game game;
        readonly Player player;
        readonly Camera camera;
        readonly Transform root, goal, cursor;
        readonly Transform[] arrows = new Transform[Game.MaxPlayers], border = new Transform[4];
        readonly List<Transform> legs = new(), parked = new();
        readonly List<(Transform icon, Vector3 at, MapIcon kind)> icons = new();

        public MapView(Game game, Player player)
        {
            this.game = game;
            this.player = player;
            var layer = FirstLayer + player.Index;
            root = Build.Group(game.transform, $"Map {player.Index + 1}", layer);

            camera = Build.Group(root, "Camera", layer).gameObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.depth = 10;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.2f, 0.33f, 0.22f);
            camera.cullingMask = ~AllLayers | 1 << layer;
            camera.farClipPlane = CameraHeight + 20;
            Picture.Plain(camera);

            for (var i = 0; i < arrows.Length; i++) arrows[i] = Arrow(Player.Colors[i]);
            goal = Build.Part(root, PrimitiveType.Cylinder, Vector3.zero, Vector3.one, new Color(1, 0.3f, 0.75f)).transform;
            cursor = Build.Part(root, PrimitiveType.Cube, Vector3.zero, Vector3.one, Color.white).transform;
            for (var i = 0; i < border.Length; i++) border[i] = Build.Part(root, PrimitiveType.Cube, Vector3.zero, Vector3.one, Color.white).transform;
            foreach (var (at, kind, color) in game.Layout.Icons) icons.Add((Icon(kind, color), at, kind));
        }

        /// A disc with a simple picture on it, drawn flat with +Z as the top of the picture.
        Transform Icon(MapIcon kind, Color color)
        {
            var icon = Build.Group(root, kind.ToString(), root.gameObject.layer);
            Color bun = new(0.9f, 0.7f, 0.35f), ink = new(0.15f, 0.15f, 0.17f);
            void Shape(PrimitiveType shape, float x, float z, float width, float depth, Color paint, float turn = 0, float lift = 0.08f) =>
                Build.Part(icon, shape, new Vector3(x, lift, z), new Vector3(width, 0.02f, depth), paint).transform.localRotation = Quaternion.Euler(0, turn, 0);

            Shape(PrimitiveType.Cylinder, 0, 0, 1.18f, 1.18f, Color.black, lift: -0.05f);
            Shape(PrimitiveType.Cylinder, 0, 0, 1, 1, color, lift: 0);
            switch (kind)
            {
                case MapIcon.Parked:
                    // A car from the side: body, cabin and two wheels.
                    Shape(PrimitiveType.Cube, 0, -0.02f, 0.7f, 0.22f, Color.white);
                    Shape(PrimitiveType.Cube, -0.04f, 0.16f, 0.36f, 0.18f, Color.white);
                    Shape(PrimitiveType.Cylinder, -0.2f, -0.17f, 0.2f, 0.2f, ink, lift: 0.1f);
                    Shape(PrimitiveType.Cylinder, 0.2f, -0.17f, 0.2f, 0.2f, ink, lift: 0.1f);
                    break;
                case MapIcon.Home:
                    Shape(PrimitiveType.Cube, 0, 0.13f, 0.34f, 0.34f, ink, turn: 45);
                    Shape(PrimitiveType.Cube, 0, -0.1f, 0.44f, 0.3f, ink);
                    break;
                case MapIcon.VehicleStore:
                    Shape(PrimitiveType.Cube, 0, -0.02f, 0.66f, 0.18f, Color.white);
                    Shape(PrimitiveType.Cube, -0.02f, 0.13f, 0.34f, 0.16f, Color.white);
                    foreach (var x in new[] { -0.2f, 0.2f }) Shape(PrimitiveType.Cylinder, x, -0.14f, 0.18f, 0.18f, ink, lift: 0.12f);
                    break;
                case MapIcon.FishMarket:
                    Shape(PrimitiveType.Sphere, 0.06f, 0, 0.52f, 0.26f, Color.white);
                    Shape(PrimitiveType.Cube, -0.27f, 0, 0.2f, 0.2f, Color.white, turn: 45);
                    break;
                case MapIcon.Diner:
                    Shape(PrimitiveType.Cube, 0, 0.17f, 0.5f, 0.14f, bun);
                    Shape(PrimitiveType.Cube, 0, 0, 0.6f, 0.12f, new Color(0.35f, 0.2f, 0.1f));
                    Shape(PrimitiveType.Cube, 0, -0.17f, 0.5f, 0.14f, bun);
                    break;
                case MapIcon.Grocery:
                    // An apple.
                    Shape(PrimitiveType.Sphere, 0, -0.04f, 0.46f, 0.44f, Color.white);
                    Shape(PrimitiveType.Cube, 0.04f, 0.24f, 0.07f, 0.16f, ink, turn: 20);
                    break;
                case MapIcon.AutoShop:
                    // A spanner.
                    Shape(PrimitiveType.Cube, 0, 0, 0.14f, 0.5f, Color.white, turn: 45);
                    Shape(PrimitiveType.Cube, 0.2f, 0.2f, 0.28f, 0.28f, Color.white, turn: 45);
                    Shape(PrimitiveType.Cube, -0.2f, -0.2f, 0.28f, 0.28f, Color.white, turn: 45);
                    break;
                case MapIcon.Post:
                    // A tied parcel.
                    Shape(PrimitiveType.Cube, 0, 0, 0.5f, 0.42f, Color.white);
                    Shape(PrimitiveType.Cube, 0, 0, 0.08f, 0.42f, ink, lift: 0.12f);
                    Shape(PrimitiveType.Cube, 0, 0, 0.5f, 0.08f, ink, lift: 0.12f);
                    break;
                case MapIcon.IceCream:
                    // A scoop on a cone.
                    Shape(PrimitiveType.Cube, 0, -0.14f, 0.22f, 0.22f, bun, turn: 45);
                    Shape(PrimitiveType.Sphere, 0, 0.12f, 0.36f, 0.36f, Color.white);
                    break;
                case MapIcon.Toys:
                    // A star, near enough: two squares.
                    Shape(PrimitiveType.Cube, 0, 0, 0.4f, 0.4f, Color.white);
                    Shape(PrimitiveType.Cube, 0, 0, 0.4f, 0.4f, Color.white, turn: 45);
                    break;
                case MapIcon.Subway:
                    // The front of a train: a body with two windows.
                    Shape(PrimitiveType.Cube, 0, 0, 0.6f, 0.7f, Color.white);
                    Shape(PrimitiveType.Cube, -0.14f, 0.12f, 0.2f, 0.2f, IconColor(MapIcon.Subway));
                    Shape(PrimitiveType.Cube, 0.14f, 0.12f, 0.2f, 0.2f, IconColor(MapIcon.Subway));
                    break;
                case MapIcon.Board:
                    // An exclamation mark.
                    Shape(PrimitiveType.Cube, 0, 0.1f, 0.14f, 0.4f, Color.white);
                    Shape(PrimitiveType.Cube, 0, -0.24f, 0.14f, 0.14f, Color.white);
                    break;
                case MapIcon.Taxi:
                    // A cab with its roof light.
                    Shape(PrimitiveType.Cube, 0, -0.06f, 0.62f, 0.2f, ink);
                    Shape(PrimitiveType.Cube, 0, 0.1f, 0.34f, 0.16f, ink);
                    Shape(PrimitiveType.Cube, 0, 0.24f, 0.14f, 0.08f, Color.white);
                    break;
                case MapIcon.Marina:
                    // A hull under a sail.
                    Shape(PrimitiveType.Cube, 0, -0.18f, 0.6f, 0.14f, Color.white);
                    Shape(PrimitiveType.Cube, 0.02f, 0.1f, 0.32f, 0.32f, Color.white, turn: 45);
                    break;
                case MapIcon.Cafe:
                    // A cup with a handle.
                    Shape(PrimitiveType.Cube, -0.04f, -0.02f, 0.4f, 0.38f, Color.white);
                    Shape(PrimitiveType.Cube, 0.23f, 0, 0.12f, 0.2f, Color.white);
                    break;
                case MapIcon.Clothes:
                    // A T-shirt.
                    Shape(PrimitiveType.Cube, 0, -0.06f, 0.34f, 0.46f, Color.white);
                    Shape(PrimitiveType.Cube, 0, 0.1f, 0.66f, 0.16f, Color.white);
                    break;
                default:
                    Shape(PrimitiveType.Cube, 0, 0, 0.4f, 0.4f, Color.white);
                    break;
            }
            return icon;
        }

        public void Destroy()
        {
            if (still != null) still.Release();
            Object.Destroy(root.gameObject);
        }

        /// The ground point under a screen position, or null if that isn't on the map.
        public Vector3? WorldAt(Vector2 screen)
        {
            var frame = player.MapFrame;
            if (!frame.Contains(screen)) return null;
            // Kept as a picture, the camera's own pixels are the picture's, not the screen's.
            var at = camera.targetTexture == null ? screen : new Vector2((screen.x - frame.x) / frame.width * still.width, (screen.y - frame.y) / frame.height * still.height);
            return Vector3.ProjectOnPlane(camera.ScreenToWorldPoint(new Vector3(at.x, at.y, CameraHeight)), Vector3.up);
        }

        public Vector2 ScreenAt(Vector3 world)
        {
            Vector2 at = camera.WorldToScreenPoint(world);
            var frame = player.MapFrame;
            return camera.targetTexture == null ? at : new Vector2(frame.x + at.x / still.width * frame.width, frame.y + at.y / still.height * frame.height);
        }

        /// Turns the map's own camera on or off.
        public void Enable(bool on)
        {
            shown = on;
            if (!on) camera.enabled = false;
        }

        /// How often the small map is drawn afresh. It is a second view of the whole town under it, and at
        /// this rate it reads the same as at sixty a second for a quarter of the work.
        public const float StillRate = 15;
        RenderTexture still;
        float nextStill;
        bool shown = true;

        /// The small map's last picture, for the HUD to draw; nothing while the map is open, when the camera
        /// draws straight to the screen every frame.
        public Texture Still => camera.targetTexture;

        public void Refresh()
        {
            var full = player.MapOpen;
            var span = full ? Town.MapSpan / player.MapZoom : MiniSpan;
            var centre = full ? Town.Center + player.MapPan : Vector3.ProjectOnPlane(player.transform.position, Vector3.up);
            var frame = player.MapFrame;
            if (full)
            {
                camera.targetTexture = null;
                (camera.pixelRect, camera.enabled) = (frame, shown);
            }
            else
            {
                int wide = Mathf.Max(16, Mathf.RoundToInt(frame.width)), high = Mathf.Max(16, Mathf.RoundToInt(frame.height));
                if (still == null || still.width != wide || still.height != high)
                {
                    if (still != null) still.Release();
                    (still, nextStill) = (new RenderTexture(wide, high, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Map" }, 0);
                }
                camera.targetTexture = still;
                // The whole picture, not the part of it the open map's frame last covered.
                camera.rect = new Rect(0, 0, 1, 1);
                // On for this frame only when a fresh picture is due.
                camera.enabled = shown && Time.unscaledTime >= nextStill;
                if (camera.enabled) nextStill = Time.unscaledTime + 1 / StillRate;
            }
            camera.orthographicSize = span / 2;
            camera.transform.SetPositionAndRotation(centre + Vector3.up * CameraHeight, Quaternion.Euler(90, player.Yaw, 0));

            // Markers grow with the span so they stay the same size on screen.
            var mark = span / (full ? 22 : 13);
            var line = span / 90;
            // An arrow per home, so someone keeps their colour whichever device or order they joined in.
            foreach (var arrow in arrows) arrow.gameObject.SetActive(false);
            foreach (var other in game.Players)
            {
                var arrow = arrows[other.Index];
                var at = Mark(other);
                var away = Vector3.ProjectOnPlane(other.transform.position - at, Vector3.up);
                // Off the small map, the arrow waits on the rim and points the way to them.
                var facing = away.sqrMagnitude > 1 ? away : Vector3.ProjectOnPlane(other.Facing, Vector3.up);
                arrow.gameObject.SetActive(true);
                Put(arrow, at, other == player ? 7 : 6, Vector3.one * (mark * (other == player ? 1 : 0.85f)));
                if (facing.sqrMagnitude > 0.01f) arrow.rotation = Quaternion.LookRotation(facing);
            }

            // Icons turn with the map so their pictures stay upright; plain shops are drawn as small dots.
            foreach (var (icon, at, kind) in icons)
            {
                // Small enough that neighbours don't cover each other: about a building's width on the full map.
                var size = span * (full ? 0.03f : 0.075f);
                Put(icon, at, 0, Vector3.one * (kind == MapIcon.Shop ? size * 0.5f : size));
                icon.rotation = Quaternion.Euler(0, player.Yaw, 0);
            }

            // Each vehicle the player owns and has left somewhere, in their colour; off the small map it waits on the rim.
            var left = player.Left;
            while (parked.Count < left.Count) parked.Add(Icon(MapIcon.Parked, Player.Colors[player.Index]));
            for (var i = 0; i < parked.Count; i++)
            {
                parked[i].gameObject.SetActive(i < left.Count);
                if (i >= left.Count) continue;
                Put(parked[i], Mark(left[i].transform.position), 5, Vector3.one * (span * (full ? 0.035f : 0.085f)));
                parked[i].rotation = Quaternion.Euler(0, player.Yaw, 0);
            }

            goal.gameObject.SetActive(player.Destination != null);
            if (player.Destination is { } destination) Put(goal, destination, 3, new Vector3(mark * 0.6f, 0.1f, mark * 0.6f));
            cursor.gameObject.SetActive(full);
            Put(cursor, player.MapCursor, 4, new Vector3(mark * 0.35f, 0.1f, mark * 0.35f));

            // A white frame round the player's own home.
            var home = player.Home.Center;
            var half = Home.Size / 2 + Vector2.one * line;
            for (var i = 0; i < border.Length; i++)
            {
                var alongX = i < 2;
                var side = i % 2 == 0 ? 1 : -1;
                var offset = alongX ? Vector3.forward * (half.y * side) : Vector3.right * (half.x * side);
                Put(border[i], home + offset, 0, alongX ? new Vector3(half.x * 2 + line, 0.1f, line) : new Vector3(line, 0.1f, half.y * 2 + line));
            }

            var count = player.Route == null ? 0 : player.Route.Count - 1;
            while (legs.Count < count) legs.Add(Build.Part(root, PrimitiveType.Cube, Vector3.zero, Vector3.one, new Color(0.2f, 0.85f, 1)).transform);
            for (var i = 0; i < legs.Count; i++)
            {
                legs[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                var leg = Vector3.ProjectOnPlane(player.Route[i + 1] - player.Route[i], Vector3.up);
                Put(legs[i], (player.Route[i] + player.Route[i + 1]) / 2, 1, new Vector3(line, 0.1f, leg.magnitude + line));
                if (leg.sqrMagnitude > 0.01f) legs[i].rotation = Quaternion.LookRotation(leg);
            }
        }

        /// Where someone's arrow is drawn: where they are, or on the small map's rim when they are beyond it.
        public Vector3 Mark(Player other) => other == player ? Vector3.ProjectOnPlane(other.transform.position, Vector3.up) : Mark(other.transform.position);

        /// Where a marker for that point is drawn: there, or on the small map's rim when it is beyond it.
        public Vector3 Mark(Vector3 point)
        {
            var place = Vector3.ProjectOnPlane(point, Vector3.up);
            if (player.MapOpen) return place;
            var turn = Quaternion.Euler(0, player.Yaw, 0);
            var offset = Quaternion.Inverse(turn) * (place - Vector3.ProjectOnPlane(player.transform.position, Vector3.up));
            var reach = MiniSpan / 2 * 0.9f;
            var beyond = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.z)) / reach;
            return beyond <= 1 ? place : place - turn * (offset * (1 - 1 / beyond));
        }

        static void Put(Transform marker, Vector3 at, float lift, Vector3 size)
        {
            marker.position = new Vector3(at.x, MarkerHeight + lift, at.z);
            marker.localScale = size;
        }

        /// A coloured arrowhead with a black rim underneath it.
        Transform Arrow(Color color)
        {
            var arrow = Build.Group(root, "Arrow", root.gameObject.layer);
            foreach (var (paint, grow, drop) in new[] { (color, 1f, 0f), (Color.black, 1.5f, -1f) })
            {
                var face = Build.Group(arrow, "Face", root.gameObject.layer);
                face.localPosition = Vector3.up * drop;
                face.localScale = Vector3.one * grow;
                face.gameObject.AddComponent<MeshFilter>().sharedMesh = Build.ArrowMesh;
                face.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Build.Paint(paint);
            }
            return arrow;
        }
    }
}
