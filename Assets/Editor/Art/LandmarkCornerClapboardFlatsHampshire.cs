using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Four floors of boards over a corner cafe: a canted bay on the corner, upright boards on the top floor and
    /// an open ground floor at the back. Paint is the plain wall at street level, Dark the awning.
    public static partial class LandmarkArt
    {
        const float FlatsGround = 3.8f, FlatsTop = 10.3f, FlatsRoof = 13.6f;

        static void CornerClapboardFlatsHampshire(Maker m, Vector2[] outline)
        {
            var ring = CornerBRing(outline);
            var north = CornerBEdge(outline, 7);
            var chamfer = CornerBEdge(outline, 8);
            var east = CornerBEdge(outline, 9);
            var south = CornerBEdge(outline, 10);

            for (var i = 0; i < 7; i++)
            {
                var wall = CornerBEdge(outline, i);
                CornerBFill(m, wall, Siding, 0, wall.Length, 0, FlatsRoof);
            }
            foreach (var wall in new[] { north, chamfer, east, south }) CornerBFill(m, wall, Siding, 0, wall.Length, FlatsGround, FlatsRoof);

            const float Proud = 0.45f;
            var bay = new[]
            {
                east.P(east.Length - 1.9f, 0), east.P(east.Length - 1.3f, 0, Proud), chamfer.P(0, 0, Proud + 0.1f),
                chamfer.P(chamfer.Length, 0, Proud + 0.1f), north.P(1.3f, 0, Proud), north.P(1.9f, 0),
            };
            for (var i = 0; i + 1 < bay.Length; i++)
            {
                var wall = CornerBLine(bay[i], bay[i + 1]);
                CornerBFill(m, wall, Siding, 0, wall.Length, FlatsGround, FlatsRoof);
                if (wall.Length > 0.7f)
                    for (var floor = 0; floor < 3; floor++)
                        CornerBWindow(m, wall, wall.Length / 2, 4.55f + floor * 3.1f, Mathf.Min(0.75f, wall.Length - 0.2f), 1.85f, Dark, White, 1, 0.12f, false);
            }
            CornerBCap(m, White, FlatsGround, bay);

            void Windows(Wall wall, params float[] at)
            {
                foreach (var part in at)
                    for (var floor = 0; floor < 3; floor++)
                    {
                        // A negative place marks the small square window of a bathroom.
                        var small = part < 0;
                        CornerBWindow(m, wall, Mathf.Abs(part) * wall.Length, 4.55f + floor * 3.1f + (small ? 0.65f : 0), small ? 0.85f : 0.8f, small ? 1.15f : 1.85f, Dark, White, 1, 0.12f, false);
                    }
            }
            Windows(north, 0.09f, 0.22f, -0.31f, 0.4f, 0.49f, 0.62f, 0.72f, 0.88f);
            // The same face carries on past a step in the outline.
            var step = CornerBEdge(outline, 5);
            CornerBFill(m, step, Siding, 0, step.Length, FlatsGround, FlatsRoof);
            Windows(step, 0.3f, 0.72f);
            Windows(east, 0.12f, 0.29f, 0.46f, 0.64f);
            Windows(south, 0.1f, 0.24f, 0.42f, -0.54f, 0.68f, 0.86f);

            foreach (var wall in new[] { north, chamfer, east, south, step, CornerBEdge(outline, 0) })
            {
                m.Band(wall, White, FlatsTop, 0.14f, 0.14f);
                m.Band(wall, Trim, FlatsRoof - 0.22f, 0.44f, 0.7f);
                m.Band(wall, White, FlatsRoof - 0.5f, 0.14f, 0.3f);
                if (!m.Far)
                    for (var along = 0.3f; along < wall.Length; along += 0.75f) m.Block(wall, Paint, along, (FlatsTop + FlatsRoof) / 2, 0.08f, FlatsRoof - FlatsTop - 0.4f, 0.06f);
            }
            foreach (var (wall, at) in new[] { (north, 0.35f), (north, 0.7f), (east, 0.5f) })
                m.Block(wall, Trim, at * wall.Length, FlatsRoof + 0.05f, wall.Length * 0.22f, 0.42f, 0.75f, -0.05f);
            CornerBCap(m, Dark, FlatsRoof - 0.1f, ring);
            m.Shape.Box(north.P(6, FlatsRoof + 0.6f, -5), V(4, 1.4f, 3), 0, Paint, 0, north.Turn);

            CornerBFill(m, north, Paint, 0, north.Length, 0, FlatsGround);
            CornerBFill(m, chamfer, Paint, 0, chamfer.Length, 0, FlatsGround);
            var cafe = east.Length - 6.4f;
            CornerBFill(m, east, Paint, cafe, east.Length, 0, FlatsGround);
            CornerBShop(m, north, 0.2f, 5.2f, 0.35f, 3.1f, Dark);
            CornerBShop(m, chamfer, 0.15f, chamfer.Length - 0.15f, 0.35f, 3.1f, Dark);
            CornerBShop(m, east, cafe + 0.2f, east.Length - 0.2f, 0.35f, 3.1f, Dark);
            CornerBDoor(m, east, east.Length - 2.2f, 0.05f, 1, Dark, Dark);
            CornerBAwning(m, north, Dark, 0, 5.6f, 3.95f, 0.5f, 1.3f);
            CornerBAwning(m, chamfer, Dark, -0.5f, chamfer.Length + 0.5f, 3.95f, 0.5f, 1.3f);
            CornerBAwning(m, east, Dark, cafe, east.Length, 3.95f, 0.5f, 1.3f);
            m.Shape.Lathe(east.P(east.Length - 0.9f, 2.6f, 0.15f), east.Out, new[] { (0f, 0f), (0f, 0.55f), (0.08f, 0.55f), (0.08f, 0f) }, m.Far ? 8 : 16, White);
            if (!m.Far) m.Band(new Wall(north.P(5.6f, 0), north.P(north.Length, 0), north.Out), White, FlatsGround, 0.16f, 0.12f);

            CornerBDoor(m, north, north.Length * 0.27f, 0.15f, 1.2f, Dark, White);
            foreach (var at in new[] { 0.57f, 0.65f }) CornerBWindow(m, north, at * north.Length, 0.9f, 0.9f, 1.9f, Dark, White, 1, 0.12f, false);
            CornerBDoor(m, north, north.Length * 0.82f, 0.15f, 1.3f, Dark, White);
            CornerBWindow(m, north, north.Length * 0.93f, 0.9f, 0.9f, 2, Dark, White, 1, 0.12f);
            if (!m.Far)
                foreach (var up in new[] { 0.8f, 1.7f }) m.Block(north, White, north.Length * 0.4f, up, 1.1f, 0.75f, 0.4f, 0.05f);

            // Behind and at the far end of Hampshire Street the upper floors stand on posts.
            const float Deep = -1.8f;
            foreach (var (wall, from, to) in new[] { (east, 0f, cafe), (south, 3f, south.Length - 3.5f) })
            {
                if (from > 0) CornerBFill(m, wall, Paint, 0, from, 0, FlatsGround);
                CornerBFill(m, wall, Paint, from, to, 0, FlatsGround, Deep);
                m.Panel(Paint, Vector3.down, wall.P(from, 3.1f), wall.P(to, 3.1f), wall.P(to, 3.1f, Deep), wall.P(from, 3.1f, Deep));
                CornerBFill(m, wall, Paint, from, to, 3.1f, FlatsGround);
                foreach (var (end, side) in new[] { (from, 1f), (to, -1f) })
                    m.Panel(Paint, wall.Along * side, wall.P(end, 0), wall.P(end, 3.1f), wall.P(end, 3.1f, Deep), wall.P(end, 0, Deep));
                CornerBDoor(m, new Wall(wall.P(0, 0, Deep), wall.P(wall.Length, 0, Deep), wall.Out), (from + to) / 2, 0.1f, 1.1f, Dark, White);
                foreach (var along in new[] { from + 0.15f, (from * 2 + to) / 3 + 0.8f, to - 0.15f }) m.Block(wall, White, along, 1.55f, 0.25f, 3.1f, 0.25f, -0.25f);
            }
            CornerBFill(m, south, Paint, south.Length - 3.5f, south.Length, 0, FlatsGround);
            CornerBShop(m, south, south.Length - 3.2f, south.Length - 0.2f, 0.35f, 3.1f, Dark);
        }
    }
}
