using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The supermarket on Prospect Street: a carved cream stone parapet and fluted end piers over a tan band,
    /// a plain dark awning on iron struts and a glazed front. Brownstone is the tan band, Brick the side walls,
    /// Paint the shaded squares of the carving.
    public static partial class LandmarkArt
    {
        static void NamedGrocery(Maker m, Vector2[] outline)
        {
            const float Low = 6.5f, High = 8.6f, Top = 9.5f, Left = -3.2f, Right = 10.1f, Front = -14.9f;
            var local = NamedGroup3Frame(m, outline, -0.149f, 0.989f);
            foreach (var each in Maker.Round(local))
            {
                var wall = NamedGroup3Ordered(each);
                var middle = wall.P(wall.Length / 2, 0);
                if (wall.Out.z < -0.9f && middle.z < -14) continue;
                var side = Mathf.Abs(wall.Out.x) > 0.8f;
                if (side && wall.Length > 25)
                {
                    // The long sides step down behind the front.
                    var west = wall.Out.x < 0;
                    float near = west ? wall.Length - 7 : 0, far = west ? wall.Length : 7;
                    m.Face(wall, Brick, 0, wall.Length, 0, Low);
                    m.Face(wall, Brick, near, far, Low, High);
                    m.Block(wall, Stone, wall.Length / 2, Low - 0.06f, wall.Length, 0.18f, 0.12f);
                    m.Block(wall, Stone, (near + far) / 2, High - 0.06f, far - near, 0.18f, 0.14f);
                    if (west)
                    {
                        for (var i = 0; i < 11; i++) NamedGroup3Sash(m, wall, 1.4f + i * 2.1f, 2.3f, 0.9f, 1, Dark, Stone, 0.14f);
                    }
                    else
                    {
                        // The painted lower band by the parking lot.
                        m.Face(wall, Accent, 0, wall.Length * 0.4f, 0, 2.8f, 0.015f);
                    }
                }
                else
                {
                    var high = middle.z < -8 ? High : Low;
                    m.Face(wall, Brick, 0, wall.Length, 0, high);
                    m.Block(wall, Stone, wall.Length / 2, high - 0.06f, wall.Length, 0.18f, 0.12f);
                    if (side && middle.z < -8 && wall.Length > 3)
                    {
                        // The side door under its own awning.
                        Group3Shop(m, wall, 0.5f, wall.Length - 0.5f, 3.2f, Dark, 3, 1, 0.3f);
                        NamedGroup3Awning(m, wall, 0.2f, wall.Length - 0.2f, 3.5f, 0.9f);
                    }
                }
            }
            Group3Roof(m, local, Low - 0.35f);
            NamedGroup3Box(m, Brick, Left, Right, Low - 0.35f, High, -8.1f, -7.9f);

            var face = ChurchWall(Vector3.back, Front);
            m.Face(face, Dark, Left, Right, 0, 4.9f);
            Group3Shop(m, face, Left + 0.95f, Right - 0.95f, 4, Dark, 9, -1, 1);
            if (!m.Far) m.Face(face, White, Left + 0.95f, Right - 0.95f, 1.05f, 1.9f, 0.05f);
            m.Face(face, Brownstone, Left, Right, 4.9f, 7.3f);
            m.Face(face, Stone, Left, Right, 7.3f, Top);
            m.Block(face, Stone, (Left + Right) / 2, Top - 0.06f, Right - Left + 0.1f, 0.16f, 0.24f);
            m.Block(face, Stone, (Left + Right) / 2, 7.35f, Right - Left, 0.16f, 0.16f);
            m.Face(ChurchWall(Vector3.forward, Front + 0.4f), Brick, Left, Right, Low - 0.35f, Top);
            m.Panel(Stone, Vector3.up, V(Left, Top, Front), V(Right, Top, Front), V(Right, Top, Front + 0.4f), V(Left, Top, Front + 0.4f));
            // Eight panels of squares set one inside another.
            var bay = (Right - Left - 1.9f) / 8;
            for (var i = 0; i < 8; i++)
            {
                var x = Left + 0.95f + bay * (i + 0.5f);
                if (m.Far)
                {
                    m.Face(face, Accent, x - 0.35f, x + 0.35f, 7.9f, 8.9f, 0.03f);
                    continue;
                }
                for (var ring = 0; ring < 3; ring++)
                {
                    float wide = 0.6f - ring * 0.18f, tall = 0.82f - ring * 0.24f;
                    // Every other square is a shade darker, or the carving is lost in the stone.
                    var shade = ring % 2 == 0 ? Paint : Stone;
                    foreach (var s in new[] { -1f, 1f })
                    {
                        m.Block(face, shade, x + s * wide, 8.4f, 0.07f, tall * 2, 0.09f - ring * 0.015f);
                        m.Block(face, shade, x, 8.4f + s * tall, wide * 2, 0.09f, 0.09f - ring * 0.015f);
                    }
                }
                m.Block(face, Stone, x - bay / 2, 8.4f, 0.06f, 1.9f, 0.07f);
            }
            foreach (var x in new[] { Left + 0.45f, Right - 0.45f })
            {
                m.Block(face, Stone, x, Top / 2, 0.95f, Top, 0.22f);
                if (!m.Far) foreach (var flute in new[] { -0.28f, -0.09f, 0.09f, 0.28f }) m.Block(face, Stone, x + flute, 3.9f, 0.08f, 6.6f, 0.06f, 0.2f);
                m.Block(face, Dark, x, 0.5f, 1, 1, 0.26f);
            }
            NamedGroup3Awning(m, face, Left + 0.9f, Right - 0.9f, 5.1f, 1.3f);
            if (m.Far) return;
            for (var x = Left + 2.6f; x < Right - 1; x += 3.2f) m.Block(face, Lens, x, 4.35f, 0.14f, 0.24f, 0.14f, 0.1f);
        }

        /// A flat sloping awning on triangulated iron struts.
        static void NamedGroup3Awning(Maker m, Wall wall, float from, float to, float up, float reach)
        {
            m.Panel(Trim, wall.Out * 0.4f + Vector3.up, wall.P(from, up + 0.55f, 0.05f), wall.P(to, up + 0.55f, 0.05f), wall.P(to, up + 0.1f, reach), wall.P(from, up + 0.1f, reach));
            m.Panel(Trim, Vector3.down - wall.Out * 0.4f, wall.P(from, up + 0.52f, 0.05f), wall.P(to, up + 0.52f, 0.05f), wall.P(to, up + 0.07f, reach), wall.P(from, up + 0.07f, reach));
            m.Block(wall, Trim, (from + to) / 2, up, to - from, 0.2f, 0.08f, reach - 0.06f);
            if (m.Far) return;
            var count = Mathf.Max(1, Mathf.RoundToInt((to - from) / 1.5f));
            for (var i = 0; i <= count; i++)
            {
                var x = Mathf.Lerp(from, to, i / (float)count);
                m.Shape.Tube(0.03f, Dark, 4, wall.P(x, up - 0.5f, 0.05f), wall.P(x, up + 0.05f, reach - 0.1f));
                m.Shape.Tube(0.03f, Dark, 4, wall.P(x, up - 0.5f, 0.05f), wall.P(x, up + 0.45f, 0.1f));
                if (i < count) m.Shape.Tube(0.025f, Dark, 4, wall.P(x, up + 0.4f, 0.1f), wall.P(x + (to - from) / count / 2, up - 0.35f, 0.08f), wall.P(x + (to - from) / count, up + 0.4f, 0.1f));
            }
        }
    }
}
