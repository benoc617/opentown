using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The old buff brick office block on Green Street: piers between tall iron-framed windows on a granite
    /// base, round stone panels, an attic storey and two cornices. Brownstone is the granite.
    public static partial class LandmarkArt
    {
        const float OfficeBase = 1.6f, OfficeCornice = 15.4f, OfficeTop = 20.4f;

        static void NamedGreenStreetOffices(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            foreach (var wall in walls)
            {
                // Green Street, and the short angled faces at the south end. The back and north have not been seen.
                var shown = wall.Out.x > 0.5f || wall.Out.z < -0.5f;
                m.Face(wall, Brick, 0, wall.Length, 0, OfficeTop);
                if (m.Far) m.Face(wall, Brownstone, 0, wall.Length, 0, OfficeBase, 0.05f);
                else m.Block(wall, Brownstone, wall.Length / 2, OfficeBase / 2, wall.Length, OfficeBase, 0.14f);
                m.Block(wall, Stone, wall.Length / 2, OfficeCornice + 0.25f, wall.Length + 0.2f, 0.7f, 0.35f);
                m.Block(wall, Stone, wall.Length / 2, OfficeTop + 0.15f, wall.Length + 0.3f, 0.5f, 0.45f);
                if (!shown || wall.Length < 2) continue;

                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 3.4f));
                var bay = wall.Length / bays;
                var wide = Mathf.Min(1.9f, bay - 0.8f);
                var front = wall.Out.x > 0.5f && wall.Length > 10;
                for (var i = 0; !m.Far && i <= bays && wall.Length > 3; i++)
                {
                    var at = Mathf.Clamp(bay * i, 0.5f, wall.Length - 0.5f);
                    m.Block(wall, Brick, at, (OfficeBase + OfficeCornice) / 2, 1.05f, OfficeCornice - OfficeBase, 0.35f);
                    m.Block(wall, Brownstone, at, OfficeBase / 2, 1.15f, OfficeBase, 0.45f);
                    m.Block(wall, Stone, at, OfficeCornice - 0.4f, 1.15f, 0.5f, 0.45f);
                }
                for (var i = 0; i < bays; i++)
                {
                    var at = bay * (i + 0.5f);
                    var door = front && i == bays - 3;
                    if (m.Far)
                    {
                        m.Face(wall, Dark, at - wide / 2, at + wide / 2, OfficeBase, 14.2f, 0.08f);
                        continue;
                    }
                    NamedRiverPane(m, wall, at, 17, wide * 0.8f, 2.2f, Dark);
                    NamedRiverPane(m, wall, at, 11.3f, wide, 2.9f, Dark);
                    NamedRiverPane(m, wall, at, 7, wide, 2.8f, Dark);
                    m.Face(wall, Stone, at - wide / 2, at + wide / 2, 5.1f, 6.8f, 0.06f);
                    if (door)
                    {
                        m.Block(wall, Brownstone, at, 3, wide + 0.5f, 6, 0.12f);
                        NamedRiverPane(m, wall, at, 0.1f, wide - 0.3f, 4.6f, Dark, 0.15f);
                    }
                    else NamedRiverPane(m, wall, at, OfficeBase + 0.2f, wide, 3.2f, Dark);
                    foreach (var side in new[] { -0.45f, 0.45f }) NamedRiverDisc(m, wall, White, at + side, 5.95f, 0.38f, door ? 0.2f : 0.09f, 10, 0.12f);
                    // The iron frame running up the three lower windows, and the railing at their foot.
                    foreach (var side in new[] { -1f, 0, 1 }) m.Face(wall, Dark, at + side * wide / 2 - 0.04f, at + side * wide / 2 + 0.04f, door ? 7 : OfficeBase, 9.9f, 0.1f);
                    m.Face(wall, Dark, at - wide / 2, at + wide / 2, 5.05f, 5.17f, 0.1f);
                    m.Face(wall, Dark, at - wide / 2, at + wide / 2, 6.8f, 6.92f, 0.1f);
                    if (!door)
                    {
                        m.Face(wall, Dark, at - wide / 2, at + wide / 2, 2.9f, 3, 0.14f);
                        for (var x = -wide / 2 + 0.1f; x < wide / 2; x += 0.24f) m.Face(wall, Dark, at + x - 0.025f, at + x + 0.025f, OfficeBase, 3.15f, 0.13f);
                    }
                    if (i + 1 < bays) NamedRiverDisc(m, wall, Stone, bay * (i + 1), 18.1f, 0.5f, 0.05f, 12, 0.3f);
                }
            }
            NamedRiverRoof(m, Slate, outline, OfficeTop);
        }
    }
}
