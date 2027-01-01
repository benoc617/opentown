using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Pentecostal Tabernacle on its corner: beige boards over painted red brick, a gable to the narrow front
    /// and a belfry with a slate spire at the Washington Street end of it. +X is Washington Street.
    public static partial class LandmarkArt
    {
        static void NamedPentecostal(Maker m, Vector2[] outline)
        {
            // The last edge is the gable front.
            ChurchFrame(m, -new Vector2(outline[3].x + outline[0].x, outline[3].y + outline[0].y).normalized);
            const float X = 3.24f, Z = 5.6f, Base = 3.2f, Eave = 8.6f, Apex = 11.6f, Top = 13.4f;

            foreach (var (outward, plane, half) in new[] { (Vector3.back, -Z, X), (Vector3.forward, Z, X), (Vector3.left, -X, Z), (Vector3.right, X, Z) })
            {
                var wall = ChurchWall(outward, plane);
                m.Face(wall, Brick, -half, half, 0, Base);
                NamedGroup2Boards(m, wall, -half, half, Base, Eave);
                m.Block(wall, White, 0, Base, half * 2 + 0.06f, 0.12f, 0.1f);
                m.Block(wall, White, 0, Eave - 0.08f, half * 2 + 0.2f, 0.22f, 0.2f);
            }
            var front = ChurchWall(Vector3.back, -Z);
            var back = ChurchWall(Vector3.forward, Z);
            foreach (var wall in new[] { front, back }) NamedGroup2BoardGable(m, wall, -X, X, Eave, Apex);
            NamedGroup2Pitch(m, -X, X, -Z, Z, Eave, Apex, White);

            m.Face(front, White, -1.25f, 0.55f, 0.15f, 3.25f, 0.04f);
            m.Face(front, ArtSlot.Door, -1, 0.3f, 0.15f, 2.9f, 0.06f);
            if (!m.Far)
            {
                m.Block(front, Dark, -0.35f, 1.5f, 0.05f, 2.7f, 0.03f, 0.06f);
                for (var x = -1f; x <= 0.31f; x += 0.16f) m.Block(front, Dark, x, 1.15f, 0.03f, 2, 0.03f, 0.2f);
                m.Block(front, Dark, -0.35f, 2.15f, 1.3f, 0.06f, 0.04f, 0.2f);
                m.Block(front, Stone, -0.35f, 0.08f, 2, 0.16f, 0.5f);
            }
            NamedGroup2Window(m, front, -2.25f, 1.6f, 0.75f, 0.85f, White, Dark);
            NamedGroup2Window(m, front, 2.1f, 1.4f, 0.65f, 0.8f, White, Dark);
            m.Block(front, White, 2.05f, 2.7f, 0.85f, 0.65f, 0.08f);

            foreach (var x in new[] { -2.35f, 2.15f }) NamedGroup2Window(m, front, x, 4.2f, 0.7f, 2, White, White, 2, 2);
            foreach (var x in new[] { -0.98f, -0.3f, 0.38f })
            {
                NamedGroup2Window(m, front, x, 4, 0.56f, 1.9f, White, White, 1);
                NamedGroup2Window(m, front, x, 6.5f, 0.56f, x == -0.3f ? 1.65f : 1.4f, White, White, 1);
            }
            NamedGroup2Arch(m, front, Glass, -0.3f, 8.15f, 8.2f, 0.28f, 0.28f, White, 0.1f, 0.05f);
            foreach (var x in new[] { -0.75f, -0.3f, 0.15f }) NamedGroup2Window(m, front, x, 9.4f, 0.36f, x == -0.3f ? 0.75f : 0.55f, White, White, 1);

            // The back and the left side are unseen and left blank.
            var side = ChurchWall(Vector3.right, X);
            NamedGroup2Window(m, side, -4.4f, 4.3f, 1, 2.6f, White, White, 2, 2);
            NamedGroup2Window(m, side, -0.9f, 4.4f, 0.7f, 2.4f, White, White, 1, 2);
            foreach (var z in new[] { 0.95f, 3.7f })
                foreach (var x in new[] { -0.58f, 0, 0.58f }) NamedGroup2Window(m, side, z + x, 4.4f, 0.48f, 2.4f, White, White, 1, 2);
            foreach (var z in new[] { -4.2f, -0.9f, 0.7f, 1.4f, 3.7f, 4.4f }) NamedGroup2Window(m, side, z, 1.1f, 0.6f, 1.4f, White, Dark, 1);
            m.Shape.Box(side.P(-2.1f, 4.2f, 0.06f), V(0.09f, 8.4f, 0.09f), 0, White, 0);
            if (!m.Far)
                for (var z = -3.1f; z < Z; z += 0.36f)
                    foreach (var x in new[] { -X - 0.15f, X + 0.15f }) m.Shape.Box(V(x, Eave + 0.16f, z), V(0.05f, 0.3f, 0.14f), 0, Dark, 0);

            const float Half = 1.15f, Cx = X - Half + 0.04f, Cz = -Z + Half - 0.04f;
            foreach (var wall in NamedGroup2Tower(m, Cx, Cz, Half, Eave - 0.1f, Top - 1.9f))
            {
                m.Block(wall, White, Half, Top - 1.9f, Half * 2 + 0.3f, 0.2f, 0.2f);
                if (wall.Out.x > 0.5f || wall.Out.z < -0.5f) NamedGroup2Window(m, wall, Half, 9.5f, 0.6f, 1, White, White, 1);
            }
            foreach (var wall in NamedGroup2Tower(m, Cx, Cz, Half - 0.2f, Top - 1.9f, Top))
            {
                var mid = wall.Length / 2;
                NamedGroup2Arch(m, wall, Dark, mid, Top - 1.5f, Top - 0.75f, 0.34f, 0.2f, White, 0.1f, 0.03f);
                m.Block(wall, White, mid, Top, wall.Length + 0.35f, 0.18f, 0.22f);
                if (m.Far) continue;
                for (var up = Top - 1.35f; up < Top - 0.75f; up += 0.18f) m.Face(wall, White, mid - 0.32f, mid + 0.32f, up, up + 0.05f, 0.05f);
                foreach (var along in new[] { 0.06f, wall.Length - 0.06f }) m.Block(wall, White, along, Top - 0.95f, 0.12f, 1.9f, 0.06f);
            }
            NamedGroup2Pyramid(m, Slate, V(Cx, Top + 0.08f, Cz), Half - 0.05f, 4.8f);
            if (!m.Far) m.Shape.Tube(0.04f, Dark, 4, V(Cx, Top + 4.7f, Cz), V(Cx, Top + 5.6f, Cz));
        }
    }
}
