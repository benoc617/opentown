using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Somewhere a player on foot can press Interact.
    public class Spot
    {
        public Vector3 Position;
        public System.Func<Player, string> Label;
        public System.Action<Player> Use;
    }

    public class TownLayout
    {
        /// Ground-floor centres of the buildings that can be walked into.
        public readonly List<Vector3> Shops = new();
        public readonly List<Vector3> CashSpots = new();
        public readonly List<Home> Homes = new();
        public readonly List<Bounds> Ladders = new();
        public readonly List<Spot> Spots = new();
        public readonly List<(Vector3 center, Vector2 size, Color color)> Footprints = new();
        public readonly List<(VehicleKind kind, Vector3 position)> Displays = new();
        public Vector3 Store;

        public bool OnLadder(Vector3 position)
        {
            foreach (var ladder in Ladders)
                if (ladder.Contains(position + Vector3.up * 0.5f)) return true;
            return false;
        }

        public Spot SpotNear(Vector3 position, float reach)
        {
            Spot nearest = null;
            foreach (var spot in Spots)
                if (Vector3.Distance(spot.Position, position) < reach) (nearest, reach) = (spot, Vector3.Distance(spot.Position, position));
            return nearest;
        }
    }

    /// A player's two-storey house with a garage. Nothing takes damage on its lot.
    public class Home
    {
        public const float StoreyHeight = 3, RoofHeight = 6.2f;
        const float LotHalf = 11.5f, HouseOffset = 2.75f, Wall = 0.25f, GarageHeight = 3.4f;

        /// Footprint of the house and garage together, for the map.
        public static readonly Vector2 Size = new(15.5f, 8);

        public int Index { get; private set; }
        public float Yaw => root.eulerAngles.y;
        public Vector3 Center => At(HouseOffset, 0, 0);
        public Vector3 Spawn => At(-0.4f, 0, 8);
        public Vector3 Garage => At(7.75f, 0, 0);
        public Vector3 Driveway => At(7.75f, 0, 8.5f);
        public Vector3 BikeStand => At(-3.2f, 0, 7.2f);
        public Vector3 Roof => At(0, RoofHeight, 0);
        public Vector3 Fridge => At(-2.8f, 0, -2.4f);
        public Vector3 Bed => At(-1.5f, StoreyHeight, -0.9f);
        public Vector3 StairFoot => At(-4.2f, 0, 2.6f);

        Transform root;

        public Vector3 At(float x, float y, float z) => root.TransformPoint(x, y, z);

        public bool Contains(Vector3 point)
        {
            var local = root.InverseTransformPoint(point);
            return Mathf.Abs(local.x - HouseOffset) < LotHalf && Mathf.Abs(local.z) < LotHalf && local.y < 12;
        }

        public bool InGarage(Vector3 point)
        {
            var local = root.InverseTransformPoint(point);
            return local.x > 5.3f && local.x < 10.2f && Mathf.Abs(local.z) < 3.7f && local.y < GarageHeight;
        }

        public static Home Create(Transform town, TownLayout layout, int index, Vector3 lot, float yaw)
        {
            var home = new Home { Index = index, root = Build.Group(town, $"Home {index + 1}") };
            var rotation = Quaternion.Euler(0, yaw, 0);
            home.root.SetLocalPositionAndRotation(lot + rotation * Vector3.left * HouseOffset, rotation);
            home.Construct(town, layout, Player.Colors[index]);
            layout.Homes.Add(home);
            layout.Footprints.Add((home.Center, Size, Player.Colors[index]));
            layout.Spots.Add(new Spot { Position = home.Fridge, Label = _ => "Eat", Use = player => player.Heal() });
            layout.Spots.Add(new Spot { Position = home.Bed, Label = _ => "Sleep", Use = player => player.Heal() });
            return home;
        }

        void Box(float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = true) =>
            Build.Part(root, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);

        void Lamp(float x, float y, float z)
        {
            var lamp = Build.Group(root, "Lamp").gameObject.AddComponent<Light>();
            lamp.transform.localPosition = new Vector3(x, y, z);
            lamp.type = LightType.Point;
            lamp.range = 9;
            lamp.intensity = 4;
        }

        void Construct(Transform town, TownLayout layout, Color trim)
        {
            Color walls = new(0.93f, 0.9f, 0.82f), inner = new(0.86f, 0.84f, 0.8f), wood = new(0.55f, 0.4f, 0.25f),
                white = new(0.95f, 0.95f, 0.95f), glass = new(0.45f, 0.62f, 0.78f), concrete = new(0.62f, 0.62f, 0.6f),
                fabric = new(0.35f, 0.45f, 0.6f);
            var full = StoreyHeight * 2;
            var edge = 4 - Wall / 2;
            var side = 5 - Wall / 2;

            // Shell: four walls with a front door, the upper floor around the stairwell, and a flat roof.
            Box(0, full / 2, -edge, 10, full, Wall, walls);
            Box(-side, full / 2, 0, Wall, full, 8, walls);
            Box(side, full / 2, 0, Wall, full, 8, walls);
            Box(-3, full / 2, edge, 4, full, Wall, walls);
            Box(2.6f, full / 2, edge, 4.8f, full, Wall, walls);
            Box(-0.4f, 4.1f, edge, 1.2f, 3.8f, Wall, walls);
            // Floors and inner walls stop at the inside face of the shell, or they show through outside.
            Box(0.625f, 2.9f, 0, 8.25f, 0.2f, 7.5f, wood);
            Box(-4.125f, 2.9f, -3.225f, 1.25f, 0.2f, 1.05f, wood);
            Box(-4.125f, 2.9f, 2.825f, 1.25f, 0.2f, 1.85f, wood);
            // No overhang: an eave would block the top of the ladder.
            Box(0, RoofHeight - 0.1f, 0, 10, 0.2f, 8, concrete);
            Box(0, 0.03f, 0, 9.5f, 0.04f, 7.5f, wood, solid: false);

            // Stairs: steps to look at, one smooth ramp to walk on, and a wall that doubles as the upstairs rail.
            for (var step = 0; step < 12; step++)
                Box(-4.25f, 0.125f * (step + 1), 1.5f - 0.35f * (step + 0.5f), 1.2f, 0.25f * (step + 1), 0.35f, wood, solid: false);
            var ramp = Build.Group(root, "Stairs").gameObject.AddComponent<BoxCollider>();
            ramp.transform.SetLocalPositionAndRotation(new Vector3(-4.25f, 1.42f, -0.6f), Quaternion.Euler(35.5f, 0, 0));
            ramp.size = new Vector3(1.3f, 0.2f, 5.2f);
            Box(-3.5f, 2, -0.6f, 0.15f, 4, 4.2f, inner);
            Box(-4.125f, 3.5f, 1.9f, 1.25f, 1, 0.1f, inner);

            // Downstairs: living room in front, kitchen and half bathroom behind.
            Box(-2.25f, 1.4f, -0.5f, 2.5f, 2.8f, 0.2f, inner);
            Box(1.5f, 1.4f, -0.5f, 3, 2.8f, 0.2f, inner);
            Box(4.35f, 1.4f, -0.5f, 0.9f, 2.8f, 0.2f, inner);
            Box(2.2f, 1.4f, -2.125f, 0.2f, 2.8f, 3.25f, inner);
            Box(2, 0.4f, 3, 2.4f, 0.8f, 0.9f, fabric);
            Box(2, 0.25f, 1.2f, 1.2f, 0.5f, 0.7f, wood);
            Box(-2.8f, 0.95f, -3.4f, 0.9f, 1.9f, 0.8f, white);
            Box(0, 0.45f, -3.5f, 3, 0.9f, 0.7f, wood);
            Box(4.2f, 0.25f, -3.3f, 0.5f, 0.5f, 0.7f, white);
            Box(2.8f, 0.45f, -3.6f, 0.6f, 0.9f, 0.5f, white);

            // Upstairs: bedroom and bathroom.
            Box(1.5f, 4.4f, -1.875f, 0.2f, 2.8f, 3.75f, inner);
            Box(1.5f, 4.4f, 2.375f, 0.2f, 2.8f, 2.75f, inner);
            Box(-1.5f, 3.3f, -2.6f, 1.8f, 0.6f, 2.2f, fabric);
            Box(-1.5f, 3.7f, -3.4f, 1.4f, 0.2f, 0.5f, white);
            Box(3.4f, 3.3f, -3.2f, 2.6f, 0.6f, 1.1f, white);
            Box(4.2f, 3.25f, 1, 0.5f, 0.5f, 0.7f, white);
            Box(2.2f, 3.45f, 3.4f, 0.6f, 0.9f, 0.5f, white);
            Lamp(0.5f, 2.4f, 1.5f);
            Lamp(-0.5f, 5.3f, 0.5f);

            // Outside: windows, a door frame in the player's colour, a path, and a helipad on the roof.
            foreach (var y in new[] { 1.5f, 4.5f })
            {
                Box(2.6f, y, 4.03f, 2, 1.2f, 0.1f, glass, solid: false);
                Box(0, y, -4.03f, 3, 1.2f, 0.1f, glass, solid: false);
            }
            Box(-0.4f, 2.3f, 4.1f, 1.6f, 0.15f, 0.2f, trim, solid: false);
            Box(-0.4f, 0.03f, 7.5f, 1.4f, 0.04f, 7, concrete, solid: false);
            Build.Part(root, PrimitiveType.Cylinder, new Vector3(0, RoofHeight + 0.01f, 0), new Vector3(5, 0.01f, 5), trim);
            Town.Ladder(town, layout, At(-5, 0, -2.5f), root.TransformDirection(Vector3.left), RoofHeight);

            // Garage on the side, open at the front, tall enough for the truck.
            Box(7.75f, GarageHeight / 2, -edge, 5.5f, GarageHeight, Wall, walls);
            Box(10.5f - Wall / 2, GarageHeight / 2, 0, Wall, GarageHeight, 8, walls);
            Box(5.375f, GarageHeight / 2, edge, 0.75f, GarageHeight, Wall, walls);
            Box(10.125f, GarageHeight / 2, edge, 0.75f, GarageHeight, Wall, walls);
            Box(7.75f, GarageHeight - 0.15f, edge, 4, 0.3f, Wall, trim);
            Box(7.75f, GarageHeight + 0.1f, 0, 5.5f, 0.2f, 8, concrete);
            Box(7.75f, 0.03f, 0, 5, 0.04f, 7.5f, concrete, solid: false);
            Box(7.75f, 0.03f, 7.6f, 4, 0.04f, 7.5f, concrete, solid: false);

            // Bicycle stand by the front path.
            foreach (var x in new[] { -3.9f, -2.5f })
                Box(x, 0.45f, 6.4f, 0.08f, 0.9f, 0.08f, concrete);
            Box(-3.2f, 0.9f, 6.4f, 1.5f, 0.08f, 0.08f, concrete, solid: false);
        }
    }
}
