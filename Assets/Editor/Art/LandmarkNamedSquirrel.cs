using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Squirrel Brand factory, now flats: four storeys of red brick with wide steel windows between piers,
    /// a recessed door at the narrow end and two blank sign boards. Sash is the grey window frames.
    public static partial class LandmarkArt
    {
        static void NamedSquirrel(Maker m, Vector2[] outline)
        {
            // The last edge is the Boardman Street end.
            ChurchFrame(m, -new Vector2(outline[3].x + outline[0].x, outline[3].y + outline[0].y).normalized);
            const float X = 4.1f, Z = 10.15f, Top = 15.6f;
            float[] sills = { 2, 5.6f, 9, 12.4f };

            var front = ChurchWall(Vector3.back, -Z);
            var back = ChurchWall(Vector3.forward, Z);
            var left = ChurchWall(Vector3.left, -X);
            var right = ChurchWall(Vector3.right, X);
            foreach (var (wall, half, bays) in new[] { (front, X, 3), (back, X, 3), (left, Z, 6), (right, Z, 6) })
            {
                m.Face(wall, Brick, -half, half, 0, Top);
                m.Block(wall, Stone, 0, Top + 0.05f, half * 2 + 0.2f, 0.18f, 0.22f, -0.06f);
                m.Block(wall, Brownstone, 0, 0.2f, half * 2 + 0.1f, 0.4f, 0.12f);
                var bay = half * 2 / bays;
                for (var i = 0; i <= bays; i++) m.Block(wall, Brick, Mathf.Clamp(-half + bay * i, -half + 0.24f, half - 0.24f), Top / 2, 0.48f, Top, 0.16f);
                // The back is unseen and left blank.
                if (wall.Out == back.Out) continue;
                for (var i = 0; i < bays; i++)
                {
                    var at = -half + bay * (i + 0.5f);
                    for (var floor = 0; floor < 4; floor++)
                    {
                        if (wall.Out == front.Out && i == 1 && floor == 0) continue;
                        NamedGroup2Window(m, wall, at, sills[floor], bay - 0.75f, floor == 0 ? 2.5f : 2.2f, Stone, Sash, 4, 2);
                    }
                    if (!m.Far && !(wall.Out == front.Out && i == 1))
                        foreach (var up in new[] { 1, 1.3f, 1.6f }) m.Face(wall, Stone, at - bay / 2 + 0.24f, at + bay / 2 - 0.24f, up, up + 0.08f, 0.015f);
                }
            }
            NamedGroup2Lid(m, Dark, Top - 0.1f, -X, X, -Z, Z);
            m.Shape.Box(V(0, Top + 1.1f, 5), V(3, 2.4f, 4), 0, Brick, 0);

            m.Face(front, Trim, -0.95f, 0.95f, 1, 4.4f, 0.03f);
            m.Face(front, White, -0.55f, 0.55f, 1.15f, 3.5f, 0.06f);
            m.Face(front, Glass, -0.4f, 0.4f, 2.5f, 3.3f, 0.08f);
            m.Block(front, Stone, 0, 4.5f, 2.1f, 0.2f, 0.3f);
            for (var step = 0; step < 5; step++)
                m.Shape.Box(V(0, (step + 1) * 0.11f, -Z - 1.25f + step * 0.26f), V(1.8f, (step + 1) * 0.22f, 0.28f), 0, Stone, 0);
            if (!m.Far)
                foreach (var x in new[] { -0.85f, 0, 0.85f })
                    m.Shape.Tube(0.035f, Metal, 4, V(x, 0, -Z - 1.4f), V(x, 1.1f, -Z - 1.4f), V(x, 2.1f, -Z - 0.15f), V(x, 1.1f, -Z - 0.15f));

            m.Shape.Box(V(-X + 0.2f, 10.8f, -Z - 0.55f), V(0.16f, 9.2f, 0.85f), 0, Dark, 0);
            foreach (var up in new[] { 6.6f, 15f }) m.Shape.Tube(0.05f, Metal, 4, V(-X + 0.2f, up, -Z), V(-X + 0.2f, up, -Z - 0.2f));
            m.Block(right, Dark, -5.5f, 5.05f, 5.2f, 0.85f, 0.14f, 0.16f);
        }
    }
}
