using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Orthodox church on Inman Street: white clapboard, two giant columns either side of a great arch with
    /// a wheel window, a pediment over them and a square tower with roundels and corner finials. White is the
    /// trim. Drawn in the church's own frame, the front at -Z.
    public static partial class LandmarkArt
    {
        const float OrthodoxLeft = -5.65f, OrthodoxRight = 4.95f, OrthodoxFront = -17.2f, OrthodoxBack = 0.9f, OrthodoxEave = 10.4f, OrthodoxRidge = 13.4f;

        static void NamedSaintMaryOrthodox(Maker m, Vector2[] outline)
        {
            ChurchFrame(m, new Vector2(0, -1));
            var front = ChurchWall(Vector3.back, OrthodoxFront);
            var west = ChurchWall(Vector3.left, OrthodoxLeft);
            var east = ChurchWall(Vector3.right, OrthodoxRight);
            var rear = ChurchWall(Vector3.forward, OrthodoxBack);
            const float mid = (OrthodoxLeft + OrthodoxRight) / 2;

            foreach (var (wall, from, to) in new[] { (front, OrthodoxLeft, OrthodoxRight), (west, OrthodoxFront, OrthodoxBack), (east, OrthodoxFront, OrthodoxBack), (rear, OrthodoxLeft, OrthodoxRight) })
            {
                OrthodoxBoards(m, wall, from, to, OrthodoxEave);
                NamedGroup1Block(m, wall, White, (from + to) / 2, OrthodoxEave - 0.35f, to - from + 0.3f, 0.7f, 0.2f);
                NamedGroup1Block(m, wall, White, (from + to) / 2, OrthodoxEave + 0.08f, to - from + 0.8f, 0.24f, 0.45f);
                foreach (var at in new[] { from + 0.3f, to - 0.3f }) NamedGroup1Block(m, wall, White, at, OrthodoxEave / 2, 0.6f, OrthodoxEave, 0.18f);
            }
            foreach (var side in new[] { west, east })
            {
                for (var z = OrthodoxFront + 2.6f; z < OrthodoxBack - 1; z += 4.1f)
                    NamedGroup1Arch(m, side, z, 2.6f, 7.6f, 0.75f, 0.75f, 0.2f, White, White);
                NamedGroup1Teeth(m, side, White, OrthodoxEave - 0.85f, 0.6f, V(0.2f, 0.25f, 0.25f), OrthodoxFront, OrthodoxBack);
            }
            ChurchGable(m, front, Siding, OrthodoxLeft, OrthodoxRight, OrthodoxEave, OrthodoxRidge);
            ChurchGable(m, rear, Siding, OrthodoxLeft, OrthodoxRight, OrthodoxEave, OrthodoxRidge);
            ChurchRoof(m, true, OrthodoxLeft - 0.35f, OrthodoxRight + 0.35f, OrthodoxFront, OrthodoxBack + 0.2f, OrthodoxEave + 0.15f, OrthodoxRidge + 0.12f);
            foreach (var wall in new[] { front, rear })
            foreach (var x in new[] { OrthodoxLeft, OrthodoxRight })
                ChurchRail(m, White, wall.P(x, OrthodoxEave + 0.2f, 0.15f), wall.P(mid, OrthodoxRidge + 0.15f, 0.15f), 0.3f, 0.22f);

            OrthodoxFrontDetails(m, front, mid);
            OrthodoxTower(m, mid);
            OrthodoxHind(m);
        }

        static void OrthodoxBoards(Maker m, Wall wall, float from, float to, float top)
        {
            m.Face(wall, Stone, from, to, 0, 0.5f);
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, 0.5f), wall.P(to, 0.5f), wall.P(to, top), wall.P(from, top));
        }

        static void OrthodoxFrontDetails(Maker m, Wall front, float mid)
        {
            // The centre breaks forward under its own pediment.
            foreach (var at in new[] { -2.55f, 2.55f })
            {
                var x = mid + at;
                NamedGroup1Block(m, front, White, x, 1.2f, 1, 2.4f, 0.55f);
                m.Shape.Tube(0.32f, White, m.Far ? 6 : 12, front.P(x, 2.4f, 0.3f), front.P(x, 10.2f, 0.3f));
                NamedGroup1Block(m, front, White, x, 10.35f, 0.85f, 0.4f, 0.62f);
                NamedGroup1Block(m, front, White, x, 2.5f, 0.82f, 0.22f, 0.6f);
            }
            NamedGroup1Block(m, front, White, mid, 10.95f, 6.2f, 0.8f, 0.62f);
            NamedGroup1Teeth(m, front, White, 11.4f, 0.42f, V(0.16f, 0.16f, 0.75f), mid - 3.1f, mid + 3.1f);
            NamedGroup1Block(m, front, White, mid, 11.6f, 6.7f, 0.24f, 0.9f);
            var proud = new Wall(front.P(0, 0, 0.6f), front.P(1, 0, 0.6f), front.Out);
            ChurchGable(m, proud, Siding, mid - 3.1f, mid + 3.1f, 11.7f, 13.9f);
            foreach (var side in new[] { -3.3f, 3.3f })
                ChurchRail(m, White, front.P(mid + side, 11.75f, 0.7f), front.P(mid, 14.15f, 0.7f), 0.45f, 0.28f);
            NamedGroup1Block(m, front, Dark, mid, 14.9f, 0.14f, 1, 0.14f, 0.55f);
            NamedGroup1Block(m, front, Dark, mid, 15.05f, 0.6f, 0.14f, 0.14f, 0.55f);

            // The great arch, its wheel of roundels and the three lights under it.
            NamedGroup1Arch(m, front, mid, 5, 8, 1.75f, 1.75f, 0.36f, White, White, White);
            NamedGroup1Disc(m, front, White, mid, 8, 1.55f, 0.065f, 1.38f);
            if (!m.Far)
            {
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Mathf.PI / 4;
                    NamedGroup1Disc(m, front, White, mid + Mathf.Cos(angle) * 0.95f, 8 + Mathf.Sin(angle) * 0.95f, 0.42f, 0.07f, 0.31f);
                }
                NamedGroup1Disc(m, front, White, mid, 8, 0.45f, 0.075f, 0.32f);
                foreach (var at in new[] { -0.6f, 0.6f }) NamedGroup1Quad(m, front, White, mid + at, 5, 0.1f, 1.45f, 0.075f);
                NamedGroup1Quad(m, front, White, mid, 6.4f, 3.5f, 0.14f, 0.08f);
            }

            // Tall lights between columns and corners, and a little door on the left.
            foreach (var side in new[] { -1f, 1f })
            {
                NamedGroup1Window(m, front, mid + side * 3.45f, 5, 0.6f, 4.4f, White, White, 1);
                NamedGroup1Arch(m, front, mid + side * 4.65f, 7.3f, 8.9f, 0.36f, 0.36f, 0.12f, White, White);
                NamedGroup1Window(m, front, mid + side * 4.65f, 4.4f, 0.72f, 1.9f, White, White);
                NamedGroup1Block(m, front, White, mid + side * 4.1f, 5.2f, 0.4f, 9.4f, 0.14f);
            }
            NamedGroup1Glazing(m, front, mid - 4.4f, 0.5f, 0.9f, 2.3f, White, 1);

            // The double door under a small pediment.
            m.Face(front, ArtSlot.Door, mid - 1.05f, mid + 1.05f, 0.35f, 3.4f, 0.06f);
            if (!m.Far)
            {
                NamedGroup1Block(m, front, Dark, mid, 1.9f, 0.05f, 3, 0.03f, 0.07f);
                foreach (var side in new[] { -0.52f, 0.52f })
                foreach (var up in new[] { 1.1f, 2.5f }) NamedGroup1Block(m, front, ArtSlot.Door, mid + side, up, 0.6f, 1, 0.05f, 0.06f);
            }
            foreach (var side in new[] { -1.25f, 1.25f }) NamedGroup1Block(m, front, White, mid + side, 1.85f, 0.3f, 3.1f, 0.2f);
            NamedGroup1Block(m, front, White, mid, 3.6f, 3.1f, 0.35f, 0.34f);
            ChurchGable(m, front, White, mid - 1.6f, mid + 1.6f, 3.75f, 4.5f, 0.36f);
            for (var step = 0; step < 2; step++)
                NamedGroup1Block(m, front, Stone, mid, 0.09f + step * 0.17f, 3.2f - step * 0.5f, 0.18f, 0.8f, -0.05f - step * 0.25f);
        }

        static void OrthodoxTower(Maker m, float mid)
        {
            const float half = 2.1f, cz = OrthodoxFront + 2.7f, top = 21.4f;
            var walls = m.Tower(mid, cz, half, White, OrthodoxEave, top);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                foreach (var along in new[] { 0.25f, wall.Length - 0.25f }) NamedGroup1Block(m, wall, White, along, (15.6f + top) / 2, 0.5f, top - 15.6f, 0.14f);
                foreach (var (up, high, deep) in new[] { (15.6f, 0.4f, 0.4f), (top - 0.45f, 0.3f, 0.2f), (top, 0.34f, 0.46f) })
                    NamedGroup1Block(m, wall, White, centre, up, wall.Length + deep, high, deep);
                NamedGroup1Disc(m, wall, Siding, centre, 18.4f, 1.35f, 0.04f);
                NamedGroup1Disc(m, wall, Accent, centre, 18.4f, 1.3f, 0.06f, 1.05f);
                // The balustrade.
                NamedGroup1Block(m, wall, White, centre, top + 1, wall.Length, 0.14f, 0.16f);
                for (var at = 0.3f; !m.Far && at < wall.Length; at += 0.32f) NamedGroup1Block(m, wall, White, at, top + 0.55f, 0.1f, 0.8f, 0.1f);
            }
            m.Panel(Slate, Vector3.up, V(mid - half, top + 0.2f, cz - half), V(mid + half, top + 0.2f, cz - half), V(mid + half, top + 0.2f, cz + half), V(mid - half, top + 0.2f, cz + half));
            foreach (var x in new[] { -half, half })
            foreach (var z in new[] { -half, half })
            {
                var at = V(mid + x, top, cz + z);
                m.Shape.Box(at + Vector3.up * 0.65f, V(0.36f, 1.3f, 0.36f), 0, White, 0);
                m.Shape.Lathe(at + Vector3.up * 1.3f, Vector3.up, new[] { (0f, 0f), (0.1f, 0.2f), (0.3f, 0.2f), (0.75f, 0f) }, m.Far ? 4 : 8, White);
            }
        }

        /// The lower rear, and the porch steps in the outline's back corner. Unseen: plain boards.
        static void OrthodoxHind(Maker m)
        {
            const float west = -3.76f, east = 5, end = 5.2f;
            OrthodoxBoards(m, ChurchWall(Vector3.left, west), OrthodoxBack, end, 6.4f);
            OrthodoxBoards(m, ChurchWall(Vector3.right, east), OrthodoxBack, end, 6.4f);
            OrthodoxBoards(m, ChurchWall(Vector3.forward, end), west, east, 6.4f);
            m.Panel(Slate, Vector3.up, V(west - 0.2f, 6.4f, OrthodoxBack), V(east + 0.2f, 6.4f, OrthodoxBack), V(east + 0.2f, 6.4f, end + 0.2f), V(west - 0.2f, 6.4f, end + 0.2f));
        }
    }
}
