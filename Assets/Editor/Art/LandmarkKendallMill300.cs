using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The white-painted concrete frame: a tall ground storey, three floors of wide dark-framed windows, a
    /// ledge, and a lower top floor. Paint is the frame, White the ledges.
    public static partial class LandmarkArt
    {
        const float Mill300Top = 22.6f;

        static void KendallMill300(Maker m, Vector2[] outline)
        {
            foreach (var wall in Maker.Round(outline))
            {
                m.Face(wall, Paint, 0, wall.Length, 0, Mill300Top);
                if (m.Far) m.Face(wall, White, 0, wall.Length, 18.2f, 18.6f, 0.2f);
                else
                {
                    m.Block(wall, Trim, wall.Length / 2, Mill300Top - 0.05f, wall.Length + 0.2f, 0.2f, 0.3f);
                    m.Block(wall, White, wall.Length / 2, 18.4f, wall.Length + 0.3f, 0.45f, 0.42f);
                }
                if (wall.Length < 2.5f) continue;
                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 2));
                var bay = wall.Length / bays;
                var half = Mathf.Min(0.78f, bay * 0.39f);
                if (!m.Far) m.Block(wall, White, wall.Length / 2, 0.14f, wall.Length, 0.28f, 0.2f);
                for (var pier = 0; pier <= bays && !m.Far; pier++)
                    m.Block(wall, Paint, Mathf.Clamp(bay * pier, 0.22f, wall.Length - 0.22f), Mill300Top / 2, 0.38f, Mill300Top, 0.16f);
                for (var b = 0; b < bays; b++)
                {
                    var at = bay * (b + 0.5f);
                    if (m.Far)
                    {
                        m.Face(wall, Glass, at - half, at + half, 1.3f, 17.6f, 0.05f);
                        m.Face(wall, Glass, at - half, at + half, 19.2f, 21.6f, 0.05f);
                        continue;
                    }
                    Mill300Window(m, wall, at, half, 1.3f, 5.7f, 3, 5);
                    for (var floor = 0; floor < 3; floor++) Mill300Window(m, wall, at, half, 6.9f + floor * 3.8f, 9.8f + floor * 3.8f, 2, 2);
                    Mill300Window(m, wall, at, half, 19.3f, 21.6f, 2, 1);
                    m.Face(wall, Dark, at - half * 0.7f, at + half * 0.7f, 0.45f, 0.85f, 0.04f);
                }
            }
            GroupCRoof(m, Slate, outline, Mill300Top - 0.4f);
            // Plant behind a screen, and the stair head at the inner end.
            m.Shape.Box(V(-19, Mill300Top + 0.5f, 3), V(18, 1.8f, 6), 0, Metal, 0, Quaternion.Euler(0, 10.3f, 0));
            m.Shape.Box(V(-1, Mill300Top + 0.7f, 0), V(4, 2.2f, 4), 0, Paint, 0, Quaternion.Euler(0, 10.3f, 0));
        }

        static void Mill300Window(Maker m, Wall wall, float along, float half, float sill, float head, int columns, int rows)
        {
            m.Face(wall, Glass, along - half, along + half, sill, head, 0.03f);
            m.Face(wall, White, along - half, along + half, sill - 0.14f, sill, 0.1f);
            for (var i = 0; i <= columns; i++)
            {
                var at = along - half + 0.03f + (half * 2 - 0.06f) * i / columns;
                m.Face(wall, Sash, at - 0.03f, at + 0.03f, sill, head, 0.05f);
            }
            // The top light is divided off about three quarters of the way up.
            for (var i = 1; i <= rows; i++)
            {
                var up = sill + (head - sill) * (rows == 1 ? 1 : rows == 2 ? i == 1 ? 0.72f : 1 : (float)i / rows);
                m.Face(wall, Sash, along - half, along + half, up - 0.05f, up, 0.055f);
            }
        }
    }
}
