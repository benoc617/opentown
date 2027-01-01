using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Saint Paul AME: white boards over a buff brick ground storey, a steep gable to each street and a square
    /// tower in the corner between them. The front here is Bishop Allen Drive; +X is the Columbia Street side.
    public static partial class LandmarkArt
    {
        const float PaulBrick = 3.5f, PaulEave = 8.4f, PaulRidge = 13.6f;
        // The planes of the two street gables, and the tower that stands forward of both.
        const float PaulFront = -7.6f, PaulSide = 6.15f, TowerLeft = 2.4f, TowerRight = 6.7f, TowerNear = -8.3f, TowerFar = -4.1f;

        static void SaintPaul(Maker m, Vector2[] outline)
        {
            var edge = (outline[1] - outline[0]).normalized;
            // The first edge is the Bishop Allen front, walked right to left.
            ChurchFrame(m, new Vector2(edge.y, -edge.x));

            var front = ChurchWall(Vector3.back, PaulFront);
            PaulWall(m, front, -6.45f, TowerLeft);
            var side = ChurchWall(Vector3.right, PaulSide);
            PaulWall(m, side, -2.5f, 9.4f);
            // The narrow bay set back beside the tower.
            var bay = ChurchWall(Vector3.right, 5.7f);
            PaulWall(m, bay, TowerFar, -2.5f);
            m.Face(ChurchWall(Vector3.forward, -2.5f), Paint, 5.7f, PaulSide, 0, PaulEave);

            PaulGables(m, front, side);
            PaulFrontDetails(m, front);
            PaulSideDetails(m, side, bay);
            PaulPorch(m);
            PaulRearAndLeft(m);
            PaulTower(m);
            PaulCorner(m);
        }

        /// A stretch of wall: the dark footing, the brick storey and the boards above.
        static void PaulWall(Maker m, Wall wall, float from, float to)
        {
            m.Face(wall, Brick, from, to, 0, PaulBrick);
            m.Face(wall, Paint, from, to, PaulBrick, PaulEave);
            m.Block(wall, Brownstone, (from + to) / 2, 0.3f, to - from, 0.6f, 0.12f);
            m.Block(wall, Trim, (from + to) / 2, PaulBrick, to - from, 0.18f, 0.18f);
        }

        static void PaulGables(Maker m, Wall front, Wall side)
        {
            // Bishop Allen's ridge runs the whole way back; Columbia's runs in to meet it.
            var rear = ChurchWall(Vector3.forward, 9.4f);
            foreach (var wall in new[] { front, rear }) ChurchGable(m, wall, Paint, -6.45f, TowerLeft, PaulEave, PaulRidge);
            ChurchGable(m, side, Paint, -2.5f, 8.5f, PaulEave, PaulRidge);
            ChurchRoof(m, true, -6.75f, 2.7f, PaulFront - 0.25f, 9.65f, PaulEave - 0.25f, PaulRidge + 0.08f);
            ChurchRoof(m, false, -2.8f, 8.8f, -2.03f, PaulSide + 0.4f, PaulEave - 0.25f, PaulRidge + 0.08f);
            // Brown verge boards, kicked out at the eaves.
            foreach (var (wall, from, to) in new[] { (front, -6.45f, TowerLeft), (side, -2.5f, 8.5f), (rear, -6.45f, TowerLeft) })
            {
                var mid = (from + to) / 2;
                foreach (var end in new[] { from, to })
                {
                    var out_ = Mathf.Sign(end - mid);
                    var proud = 0.26f;
                    ChurchRail(m, Trim, wall.P(end + out_ * 0.05f, PaulEave - 0.05f, proud), wall.P(mid, PaulRidge, proud), 0.18f, 0.42f);
                    ChurchRail(m, Trim, wall.P(end + out_ * 0.7f, PaulEave - 0.35f, proud), wall.P(end + out_ * 0.02f, PaulEave - 0.03f, proud), 0.18f, 0.36f);
                }
            }
            // Flat roofs in the corners the two pitched ones leave.
            foreach (var (x0, x1, z0, z1) in new[] { (TowerLeft, 5.7f, TowerFar, -2.5f), (TowerLeft, PaulSide, 8.5f, 9.4f) })
                m.Panel(Slate, Vector3.up, V(x0, PaulEave, z0), V(x1, PaulEave, z0), V(x1, PaulEave, z1), V(x0, PaulEave, z1));
        }

        /// A pointed window in brown, its tracery in the same.
        static void PaulWindow(Maker m, Wall wall, float along, float sill, float spring, float half, int bars = 1) =>
            ChurchLancet(m, wall, along, sill, spring, half, Trim, 0.18f, bars, Trim, 1.5f);

        /// A dark red door under a small pointed hood.
        static void PaulDoor(Maker m, Wall wall, float along, float half)
        {
            m.Face(wall, ArtSlot.Door, along - half, along + half, 0.05f, 2.5f, 0.06f);
            ChurchGable(m, wall, Trim, along - half - 0.25f, along + half + 0.25f, 2.55f, 3.35f, 0.3f);
            foreach (var side in new[] { -1f, 1f })
            {
                ChurchRail(m, Slate, wall.P(along + side * (half + 0.35f), 2.55f, 0.22f), wall.P(along, 3.45f, 0.22f), 0.42f, 0.12f);
                m.Block(wall, Trim, along + side * (half + 0.08f), 1.25f, 0.16f, 2.5f, 0.14f);
            }
            if (!m.Far) m.Block(wall, Dark, along, 1.25f, 0.04f, 2.4f, 0.03f, 0.06f);
        }

        /// A squat arched window in the brick storey.
        static void PaulLow(Maker m, Wall wall, float along, float half) => ChurchLancet(m, wall, along, 1.2f, 2.35f, half, Brownstone, 0.16f, 1, Trim, 1.05f);

        static void PaulCross(Maker m, Wall wall, float along, float up, float height, float thick)
        {
            m.Block(wall, Trim, along, up, thick, height, 0.1f);
            m.Block(wall, Trim, along, up + height * 0.18f, height * 0.5f, thick, 0.11f);
        }

        static void PaulFrontDetails(Maker m, Wall front)
        {
            const float mid = (-6.45f + TowerLeft) / 2;
            // Three stepped windows, the middle one tallest.
            PaulWindow(m, front, mid, 5.4f, 9.9f, 0.55f);
            foreach (var side in new[] { -1f, 1f }) PaulWindow(m, front, mid + side * 1.5f, 5.4f, 8.6f, 0.45f);
            foreach (var at in new[] { -1.1f, 1.1f }) PaulDoor(m, front, mid + at, 0.65f);
            PaulLow(m, front, -5.6f, 0.42f);
            PaulLow(m, front, 1.6f, 0.42f);
        }

        static void PaulSideDetails(Maker m, Wall side, Wall bay)
        {
            PaulCross(m, side, 3, 10.6f, 3, 0.22f);
            PaulWindow(m, side, 0.4f, 4.4f, 7.5f, 0.42f, 0);
            // The paired window: two lights under one head.
            PaulWindow(m, side, 4.6f, 4.4f, 7, 0.9f);
            PaulWindow(m, bay, -3.3f, 4.4f, 7.2f, 0.34f, 0);
            PaulDoor(m, side, 0.6f, 0.55f);
            PaulDoor(m, side, 5, 0.55f);
            PaulLow(m, side, 2.8f, 0.4f);
            PaulLow(m, side, 7.6f, 0.4f);
        }

        /// The porch on Bishop Allen Drive: a tiled lean-to on four columns, with a little gable over the way in.
        static void PaulPorch(Maker m)
        {
            const float mid = (-6.45f + TowerLeft) / 2, half = 2.9f, out_ = -9.45f;
            m.Shape.Box(V(mid, 0.15f, (out_ + PaulFront) / 2), V(half * 2, 0.3f, PaulFront - out_), 0, Brownstone, 0, unit: new Vector2(Walls.Bay, Walls.Storey));
            foreach (var at in new[] { -2.7f, -1.05f, 1.05f, 2.7f })
            {
                m.Shape.Tube(0.12f, Trim, m.Far ? 4 : 8, V(mid + at, 0.3f, out_ + 0.2f), V(mid + at, 3.45f, out_ + 0.2f));
                if (!m.Far)
                {
                    m.Shape.Box(V(mid + at, 0.6f, out_ + 0.2f), V(0.34f, 0.6f, 0.34f), 0, Trim, 0);
                    m.Shape.Box(V(mid + at, 3.35f, out_ + 0.2f), V(0.38f, 0.2f, 0.38f), 0, Trim, 0);
                }
            }
            m.Shape.Box(V(mid, 3.6f, out_ + 0.2f), V(half * 2, 0.3f, 0.24f), 0, Trim, 0);
            m.Panel(Slate, V(0, 1.75f, -1.3f), V(mid - half - 0.2f, 3.7f, out_ - 0.15f), V(mid + half + 0.2f, 3.7f, out_ - 0.15f), V(mid + half, 5, PaulFront), V(mid - half, 5, PaulFront));
            foreach (var side in new[] { -1f, 1f })
            {
                m.Panel(Trim, Vector3.right * side, V(mid + side * half, 3.7f, out_), V(mid + side * half, 3.7f, PaulFront), V(mid + side * half, 5, PaulFront));
                ChurchRail(m, Trim, V(mid + side * 1.25f, 3.72f, out_ - 0.2f), V(mid, 4.85f, out_ - 0.2f), 0.18f, 0.18f);
                m.Panel(Slate, V(side, 1, 0), V(mid + side * 1.3f, 3.75f, out_ - 0.2f), V(mid, 4.92f, out_ - 0.2f), V(mid, 4.92f, -8.1f), V(mid + side * 1.3f, 3.75f, -8.9f));
            }
            m.Panel(Paint, Vector3.back, V(mid - 1.1f, 3.72f, out_ - 0.12f), V(mid + 1.1f, 3.72f, out_ - 0.12f), V(mid, 4.75f, out_ - 0.12f));
        }

        /// Neither has been seen: boards over brick, with a plain row of the same windows.
        static void PaulRearAndLeft(Maker m)
        {
            // The left side steps out and back as the outline does.
            foreach (var (x, from, to) in new[] { (-6.45f, PaulFront, -2.5f), (-7.45f, -2.5f, 6.45f), (-6.3f, 6.45f, 9.4f) })
            {
                var wall = ChurchWall(Vector3.left, x);
                PaulWall(m, wall, from, to);
                for (var at = from + 1.4f; at < to - 0.8f; at += 2.6f)
                {
                    PaulWindow(m, wall, at, 4.4f, 6.6f, 0.45f, 0);
                    PaulLow(m, wall, at, 0.4f);
                }
            }
            foreach (var z in new[] { -2.5f, 6.45f })
            {
                var step = ChurchWall(Vector3.forward * (z < 0 ? -1 : 1), z);
                PaulWall(m, step, -7.45f, -6.3f);
            }
            // The bump is roofed by carrying the main slope on down.
            m.Panel(Slate, V(-1, 1, 0), V(-7.65f, PaulEave - 0.25f, -2.5f), V(-6.45f, PaulEave + 0.2f, -2.5f), V(-6.45f, PaulEave + 0.2f, 6.45f), V(-7.65f, PaulEave - 0.25f, 6.45f));

            var rear = ChurchWall(Vector3.forward, 9.4f);
            PaulWall(m, rear, -6.45f, PaulSide);
            foreach (var at in new[] { -4.2f, -2, 0.2f, 3.8f })
            {
                PaulWindow(m, rear, at, 4.4f, 6.6f, 0.45f, 0);
                PaulLow(m, rear, at, 0.4f);
            }
        }

        static void PaulTower(Maker m)
        {
            const float half = (TowerRight - TowerLeft) / 2, cx = (TowerRight + TowerLeft) / 2, cz = (TowerNear + TowerFar) / 2, top = 16.1f;
            m.Tower(cx, cz, half, Brick, 0, PaulBrick);
            var walls = m.Tower(cx, cz, half, Paint, PaulBrick, top);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                var street = wall.Out.z < -0.5f || wall.Out.x > 0.5f;
                m.Block(wall, Brownstone, centre, 0.3f, wall.Length + 0.2f, 0.6f, 0.12f);
                m.Block(wall, Trim, centre, PaulBrick, wall.Length + 0.16f, 0.18f, 0.16f);
                // The two brown bands that part the three stages.
                foreach (var up in new[] { 9.2f, 11.9f }) m.Block(wall, Trim, centre, up, wall.Length + 0.26f, 0.32f, 0.2f);
                PaulCross(m, wall, centre, 13.9f, 2.2f, 0.11f);
                // The deep cornice on its row of brackets.
                m.Block(wall, Trim, centre, top - 0.45f, wall.Length + 0.2f, 0.2f, 0.18f);
                m.Block(wall, Trim, centre, top + 0.12f, wall.Length + 0.8f, 0.34f, 0.44f);
                if (!m.Far)
                    for (var along = 0.22f; along < wall.Length; along += 0.54f) m.Block(wall, Trim, along, top - 0.18f, 0.16f, 0.4f, 0.32f);
                if (!street) continue;
                PaulWindow(m, wall, centre, 4.9f, 7.4f, 0.62f);
                if (wall.Out.x > 0.5f) PaulDoor(m, wall, centre, 0.55f);
                else PaulLow(m, wall, centre, 0.6f);
            }
            // A shallow hipped cap.
            var over = half + 0.45f;
            var apex = V(cx, top + 0.85f, cz);
            Vector3[] corners = { V(cx - over, top + 0.28f, cz - over), V(cx + over, top + 0.28f, cz - over), V(cx + over, top + 0.28f, cz + over), V(cx - over, top + 0.28f, cz + over) };
            for (var i = 0; i < 4; i++)
            {
                var out_ = (corners[i] + corners[(i + 1) % 4]) / 2 - V(cx, top + 0.28f, cz);
                m.Panel(Slate, out_.normalized * 0.35f + Vector3.up, corners[i], corners[(i + 1) % 4], apex);
            }
            m.Panel(Trim, Vector3.down, corners);
        }

        /// The notice board on the scrap of lawn at the corner, inside its low fence. No lettering.
        static void PaulCorner(Maker m)
        {
            foreach (var x in new[] { 3.6f, 5 }) m.Shape.Tube(0.05f, Dark, m.Far ? 4 : 6, V(x, 0, -9.7f), V(x, 1.6f, -9.7f));
            m.Shape.Box(V(4.3f, 1.35f, -9.7f), V(1.6f, 0.9f, 0.1f), 0, Dark, 0);
            m.Shape.Box(V(4.3f, 1.35f, -9.76f), V(1.35f, 0.68f, 0.04f), 0, Sash, 0);
            if (m.Far) return;
            Vector3[] run = { V(1.6f, 0, -10.3f), V(8, 0, -10.3f), V(8, 0, -4.4f) };
            m.Shape.Tube(0.03f, Dark, 4, run[0] + Vector3.up * 0.8f, run[1] + Vector3.up * 0.8f, run[2] + Vector3.up * 0.8f);
            for (var i = 0; i < 2; i++)
            {
                var posts = Mathf.CeilToInt(Vector3.Distance(run[i], run[i + 1]) / 0.35f);
                for (var post = 0; post <= posts; post++)
                {
                    var at = Vector3.Lerp(run[i], run[i + 1], post / (float)posts);
                    m.Shape.Tube(0.018f, Dark, 3, at, at + Vector3.up * 0.9f);
                }
            }
        }
    }
}
