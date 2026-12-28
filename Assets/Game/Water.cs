using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// A pier out over the water: where its deck is, and where boats tie up beside it.
    public class Dock
    {
        public const float Height = 0.25f, HalfWidth = 1.5f;

        /// The middle of the deck's landward and seaward ends, at deck height.
        public Vector3 Shore, End;
        public Vector3 Out => (End - Shore).normalized;

        /// The nearest point on the deck to somewhere, for stepping off a boat.
        public Vector3 Nearest(Vector3 point)
        {
            var along = Mathf.Clamp(Vector3.Dot(point - Shore, Out), 0.5f, Vector3.Distance(Shore, End) - 0.5f);
            return Shore + Out * along;
        }

        /// A mooring a boat's length off one side of the deck, a given way along it.
        public Vector3 Mooring(float along, float side, float halfLength) =>
            Shore + Out * along + Vector3.Cross(Vector3.up, Out) * (side * (HalfWidth + 0.4f + halfLength)) + Vector3.up * (Town.WaterLevel - Height - Water.Draught);
    }

    /// All the water in the world: the sea to the east, the river, and the lake in the north-west. There is
    /// no swimming: anyone in over their neck drowns unless they walk back out.
    public static class Water
    {
        /// The lake, as X and Z limits. Its banks slope down over LakeBank to LakeDepth.
        public static readonly Rect Lake = Rect.MinMaxRect(-400, 210, -290, 350);
        public const float LakeDepth = 3, LakeBank = 10;
        /// How far a boat's keel sits below the surface, and the least water one needs under it.
        public const float Draught = 0.3f, Navigable = 0.45f;

        static readonly Color mud = new(0.5f, 0.45f, 0.34f), water = new(0.22f, 0.5f, 0.74f, 0.6f), plank = new(0.6f, 0.45f, 0.28f),
            post = new(0.36f, 0.27f, 0.18f), reed = new(0.35f, 0.5f, 0.22f), rock = new(0.55f, 0.55f, 0.56f);

        /// How deep the bed lies below the ground at a point: zero on land.
        static float Bed(Vector3 point)
        {
            if (point.z < -Town.HalfSize || point.z > Town.North) return 0;
            if (point.x > Town.Shore && point.x < Town.HalfSize) return (point.x - Town.Shore) * Town.SeaDepth / (Town.HalfSize - Town.Shore);
            if (point.x > West.RiverWest && point.x < West.RiverEast)
                return West.RiverDepth * Mathf.Clamp01(Mathf.Min(point.x - West.RiverWest, West.RiverEast - point.x) / West.BankWidth);
            if (!Lake.Contains(new Vector2(point.x, point.z))) return 0;
            var inside = Mathf.Min(Mathf.Min(point.x - Lake.xMin, Lake.xMax - point.x), Mathf.Min(point.z - Lake.yMin, Lake.yMax - point.z));
            return LakeDepth * Mathf.Clamp01(inside / LakeBank);
        }

        /// How much water stands over a point; zero on land and at the water's edge.
        public static float Depth(Vector3 point) => Mathf.Max(0, Bed(point) + Town.WaterLevel);

        /// Where the fish are away from the sea: off each river dock and in the lake.
        public static IEnumerable<Vector3> FishingSpots()
        {
            foreach (var z in RiverDocks) yield return new Vector3(West.RiverEast - 9, Town.WaterLevel, z + 12);
            yield return new Vector3(Lake.center.x + 6, Town.WaterLevel, Lake.yMin + 16);
            yield return new Vector3(Lake.xMax - 14, Town.WaterLevel, Lake.center.y);
        }

        /// One dock in each stretch of river between the bridges, which are too low to pass under.
        public static readonly float[] RiverDocks = { -160, -60, 60, 200 };
        public const float MarinaZ = 15;

        /// Digs the lake, and builds every dock with a rowboat's mooring beside it.
        public static void Create(Transform town, TownLayout layout)
        {
            float bank = LakeBank, deep = LakeDepth;
            var middle = new Vector3(Lake.center.x, 0, Lake.center.y);
            Build.Part(town, PrimitiveType.Cube, middle + Vector3.down * (deep + 0.5f), new Vector3(Lake.width - bank * 2, 1, Lake.height - bank * 2), mud, solid: true);
            // Four banks, each a slab tilted from the grass down to the bed and set a little low, as the river's are.
            var length = Mathf.Sqrt(bank * bank + deep * deep);
            var slope = Mathf.Atan2(deep, bank) * Mathf.Rad2Deg;
            foreach (var side in new[] { -1f, 1f })
            {
                var east = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(length, 1, Lake.height), mud, solid: true).transform;
                east.localRotation = Quaternion.Euler(0, 0, side * slope);
                east.localPosition = middle + new Vector3(side * (Lake.width - bank) / 2, -deep / 2 - 0.06f, 0) - east.up * 0.5f;
                var north = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(Lake.width, 1, length), mud, solid: true).transform;
                north.localRotation = Quaternion.Euler(-side * slope, 0, 0);
                north.localPosition = middle + new Vector3(0, -deep / 2 - 0.06f, side * (Lake.height - bank) / 2) - north.up * 0.5f;
            }
            Build.Part(town, PrimitiveType.Plane, middle + Vector3.up * Town.WaterLevel, new Vector3(Lake.width / 10, 1, Lake.height / 10), water);
            for (var clump = 0; clump < 14; clump++)
            {
                // Reeds and rocks round the edge, so it reads as a lake and not a tank.
                var turn = clump * 137.5f * Mathf.Deg2Rad;
                var at = middle + new Vector3(Mathf.Cos(turn) * (Lake.width / 2 - 3), 0, Mathf.Sin(turn) * (Lake.height / 2 - 3));
                if (clump % 3 == 0) Build.Part(town, PrimitiveType.Sphere, at + Vector3.down * 0.2f, new Vector3(2.2f, 1.2f, 1.8f), rock, solid: true);
                else
                    for (var stalk = 0; stalk < 5; stalk++)
                        Build.Part(town, PrimitiveType.Cylinder, at + new Vector3(stalk * 0.3f - 0.6f, 0.3f, stalk % 2 * 0.4f), new Vector3(0.08f, 1 + stalk % 3 * 0.25f, 0.08f), reed);
            }

            // The marina on the sea front: a long pier with a slip for each home's boat.
            var marina = Pier(town, layout, new Vector3(Town.Shore - 2, 0, MarinaZ), Vector3.right, 28);
            for (var slip = 0; slip < Game.MaxPlayers; slip++) layout.Slips.Add(marina.Mooring(10 + slip * 4, 1, 2.6f));
            layout.Marina = marina;
            layout.Icons.Add((marina.Shore, MapIcon.Marina, MapView.IconColor(MapIcon.Marina)));
            layout.Landmarks.Add(marina.Shore + Vector3.left * 4);

            foreach (var z in RiverDocks) layout.Moorings.Add(Pier(town, layout, new Vector3(West.RiverEast + 2, 0, z), Vector3.left, 16).Mooring(12, 1, 1.7f));
            var lake = Pier(town, layout, new Vector3(Lake.center.x, 0, Lake.yMin - 2), Vector3.forward, 24);
            layout.Moorings.Add(lake.Mooring(18, -1, 1.7f));
            Furniture.Bench(town, layout, new Vector3(Lake.center.x + 8, 0, Lake.yMin - 4), 0);
            Furniture.Bench(town, layout, new Vector3(Lake.center.x - 8, 0, Lake.yMin - 4), 0);
            // A footpath up to the lake from the top of the west district.
            Build.Part(town, PrimitiveType.Cube, new Vector3(Lake.center.x, 0.02f, (Lake.yMin + 120) / 2), new Vector3(3, 0.04f, Lake.yMin - 120), new Color(0.72f, 0.68f, 0.58f));
        }

        /// A plank deck on posts from the shore out over the water, a step above the ground.
        static Dock Pier(Transform town, TownLayout layout, Vector3 shore, Vector3 outward, float length)
        {
            var dock = new Dock { Shore = shore + Vector3.up * Dock.Height, End = shore + outward * length + Vector3.up * Dock.Height };
            var turn = Quaternion.LookRotation(outward);
            var aside = turn * Vector3.right;
            Build.Part(town, PrimitiveType.Cube, shore + outward * (length / 2) + Vector3.up * (Dock.Height - 0.1f), new Vector3(Dock.HalfWidth * 2, 0.2f, length), plank, solid: true).transform.localRotation = turn;
            for (var along = 1f; along < length; along += 3)
            {
                Build.Part(town, PrimitiveType.Cube, shore + outward * along + Vector3.up * (Dock.Height + 0.005f), new Vector3(Dock.HalfWidth * 2, 0.01f, 0.06f), post).transform.localRotation = turn;
                foreach (var side in new[] { -1f, 1f })
                    Build.Part(town, PrimitiveType.Cylinder, shore + outward * along + aside * (side * (Dock.HalfWidth - 0.1f)) + Vector3.down * 1.4f, new Vector3(0.28f, 2, 0.28f), post);
            }
            // Bollards at the end to tie up to.
            foreach (var side in new[] { -1f, 1f })
                Build.Part(town, PrimitiveType.Cylinder, dock.End - outward * 0.6f + aside * (side * (Dock.HalfWidth - 0.3f)) + Vector3.up * 0.25f, new Vector3(0.3f, 0.25f, 0.3f), post, solid: true);
            layout.Docks.Add(dock);
            return dock;
        }
    }
}
