using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The ten-storey apartments behind the church: red brick on a grey block ground floor, grey bands at the
    /// third floor and the top, and parts that step up above the rest.
    public static partial class LandmarkArt
    {
        const float CornerGround = 4.7f, CornerBand = 8.5f, CornerAbove = 10.5f, CornerAttic = 28.5f, CornerTop = 31.5f;

        static void NamedCornerApartments(Maker m, Vector2[] outline)
        {
            foreach (var wall in Maker.Round(outline))
            {
                // The Franklin Street side is blank grey block up to the fourth floor.
                var west = wall.Out.x < -0.9f && wall.Length > 10;
                var brickFrom = west ? CornerAbove : CornerGround;
                m.Face(wall, Stone, 0, wall.Length, 0, brickFrom);
                m.Face(wall, Brick, 0, wall.Length, brickFrom, CornerAttic);
                m.Face(wall, Stone, 0, wall.Length, CornerAttic, CornerTop);
                if (m.Far) m.Face(wall, Stone, 0, wall.Length, CornerBand, west ? CornerBand : CornerAbove, 0.05f);
                else if (!west) m.Block(wall, Stone, wall.Length / 2, (CornerBand + CornerAbove) / 2, wall.Length, CornerAbove - CornerBand, 0.1f);
                else m.Block(wall, Brick, wall.Length / 2, 7.4f, wall.Length, 0.9f, 0.08f);
                if (!m.Far) m.Block(wall, Trim, wall.Length / 2, CornerTop + 0.1f, wall.Length + 0.2f, 0.3f, 0.25f);
                if (wall.Length < 1.8f) continue;

                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 3));
                for (var bay = 0; bay < bays; bay++)
                {
                    var along = wall.Length * (bay + 0.5f) / bays;
                    var wide = Mathf.Min(1.5f, wall.Length / bays - 0.5f);
                    if (m.Far)
                    {
                        m.Face(wall, Dark, along - wide / 2, along + wide / 2, west ? CornerAbove + 0.6f : 0.15f, CornerAttic - 0.6f, 0.08f);
                        continue;
                    }
                    for (var floor = 0; floor < 7; floor++)
                        NamedRiverPane(m, wall, along, CornerAbove + 0.6f + floor * 3, wide, 1.8f, Dark);
                    if (west) continue;
                    NamedRiverPane(m, wall, along, 5.4f, wide, 2.6f, Dark);
                    // Glass doors and shop windows along the pavement.
                    NamedRiverPane(m, wall, along, 0.15f, wide + 0.2f, 3.1f, Dark);
                    m.Block(wall, Dark, along + wide / 2 + 0.35f, 3.6f, 0.16f, 0.4f, 0.16f);
                }
            }
            NamedRiverRoof(m, Slate, outline, CornerTop);

            // The pieces that stand above the roof.
            foreach (var (x0, x1, z0, z1, top) in new[] { (-4.7f, 4.6f, 5f, 12.05f, 35.4f), (13.8f, 18.5f, 6f, 11.15f, 34f), (-13.3f, -8f, 4f, 11.2f, 34f), (-4f, 3f, -6f, 1f, 34.5f) })
            {
                var ring = new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) };
                foreach (var wall in Maker.Round(ring))
                {
                    m.Face(wall, Stone, 0, wall.Length, CornerTop, top);
                    if (!m.Far) m.Block(wall, Trim, wall.Length / 2, top + 0.1f, wall.Length + 0.2f, 0.25f, 0.2f);
                    for (var at = 1.6f; !m.Far && at + 1 < wall.Length; at += 2.8f) NamedRiverPane(m, wall, at, CornerTop + 0.9f, 1.2f, Mathf.Min(1.6f, top - CornerTop - 1.4f), Dark);
                }
                NamedRiverRoof(m, Slate, ring, top);
            }

            // The brick porch on Franklin Street: an arch under a steep dark gable.
            const float front = -16.2f, back = -15.1f, from = 4.4f, to = 7.6f, mid = (from + to) / 2;
            var porch = new Wall(V(front, 0, from), V(front, 0, to), Vector3.left);
            m.Face(porch, Brick, 0, to - from, 0, 4);
            m.Panel(Brick, porch.Out, porch.P(0, 4), porch.P(to - from, 4), porch.P((to - from) / 2, 6.6f));
            NamedRiverFill(m, porch, Dark, (to - from) / 2, 0.05f, 2.6f, 1, 1, 0.05f);
            NamedRiverHood(m, porch, Accent, (to - from) / 2, 2.6f, 1, 1, 0.25f, 0.1f);
            foreach (var side in new[] { from, to })
            {
                m.Face(new Wall(V(front, 0, side), V(back, 0, side), V(0, 0, side - mid)), Brick, 0, back - front, 0, 4);
                m.Panel(Trim, V(0, 1, side - mid), V(front - 0.2f, 4, side + Mathf.Sign(side - mid) * 0.15f), V(back, 4, side + Mathf.Sign(side - mid) * 0.15f), V(back, 6.75f, mid), V(front - 0.2f, 6.75f, mid));
            }
        }
    }
}
