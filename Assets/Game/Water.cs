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

    /// All the water in the world: the sea round three sides and the river down the west. There is no
    /// swimming: anyone in over their neck drowns unless they walk back out.
    public static class Water
    {
        /// How far a boat's keel sits below the surface, and the least water one needs under it.
        public const float Draught = 0.3f, Navigable = 0.45f;

        static readonly Color plank = new(0.6f, 0.45f, 0.28f), post = new(0.36f, 0.27f, 0.18f);

        /// How deep the bed lies below the ground at a point: zero on land.
        static float Bed(Vector3 point)
        {
            if (point.z < Town.South || point.z > Town.North || point.x < Town.WestEdge || point.x > Town.East) return 0;
            return Town.SeaDepth * Mathf.Clamp01(Town.Offshore(point) / Town.Beach);
        }

        /// How much water stands over a point; zero on land and at the water's edge.
        public static float Depth(Vector3 point) => Mathf.Max(0, Bed(point) + Town.WaterLevel);

        /// Where the fish are away from the sea front, and which water each is: 1 off a river dock, 2 off the north shore.
        public static IEnumerable<(Vector3 at, int water)> FishingSpots()
        {
            foreach (var z in RiverDocks) yield return (new Vector3(West.RiverEast - 9, Town.WaterLevel, z + 12), 1);
            foreach (var x in NorthSpots) yield return (new Vector3(x, Town.WaterLevel, Town.NorthShore + 9), 2);
        }

        /// A dock on each stretch of the river's bank, and where the north shore's fish are, either side of its pier.
        public static readonly float[] RiverDocks = { -160, -60, 60 }, NorthSpots = { -30, 40 };
        public const float MarinaZ = 15, NorthPier = 0;

        /// Builds every dock with a rowboat's mooring beside it.
        public static void Create(Transform town, TownLayout layout)
        {
            // The marina on the sea front: a long pier with a slip for each home's boat.
            var marina = Pier(town, layout, new Vector3(Town.Shore - 2, 0, MarinaZ), Vector3.right, 28);
            for (var slip = 0; slip < Game.MaxPlayers; slip++) layout.Slips.Add(marina.Mooring(10 + slip * 4, 1, 2.6f));
            layout.Marina = marina;
            layout.Icons.Add((marina.Shore, MapIcon.Marina, MapView.IconColor(MapIcon.Marina)));
            layout.Landmarks.Add(marina.Shore + Vector3.left * 4);

            foreach (var z in RiverDocks) layout.Moorings.Add(Pier(town, layout, new Vector3(West.RiverEast + 2, 0, z), Vector3.left, 16).Mooring(12, 1, 1.7f));
            var north = Pier(town, layout, new Vector3(NorthPier, 0, Town.NorthShore - 2), Vector3.forward, 24);
            layout.Moorings.Add(north.Mooring(18, -1, 1.7f));
            foreach (var side in new[] { -8f, 8f }) Furniture.Bench(town, layout, new Vector3(NorthPier + side, 0, Town.NorthShore - 4), 0);
        }

        /// A plank deck on posts from the shore out over the water, a step above the ground.
        static Dock Pier(Transform town, TownLayout layout, Vector3 shore, Vector3 outward, float length)
        {
            var dock = new Dock { Shore = shore + Vector3.up * Dock.Height, End = shore + outward * length + Vector3.up * Dock.Height };
            var turn = Quaternion.LookRotation(outward);
            var aside = turn * Vector3.right;
            Build.Surface(Build.Part(town, PrimitiveType.Cube, shore + outward * (length / 2) + Vector3.up * (Dock.Height - 0.1f), new Vector3(Dock.HalfWidth * 2, 0.2f, length), plank, solid: true), Walls.Surface.Planks, plank).transform.localRotation = turn;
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
