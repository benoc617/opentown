using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The office and shop block at Binney Street and Cardinal Medeiros Avenue: tan panel wings with hooded
    /// windows, glass between them and a plain pale end to the north. Siding is the tan panel, Paint its joints,
    /// White the pale panel, Door the timber soffit.
    public static partial class LandmarkArt
    {
        const float KendallBinneyStreet = 4.8f, KendallBinneyFloor = 4.2f, KendallBinneyEaves = KendallBinneyStreet + KendallBinneyFloor * 3, KendallBinneyTop = 18.2f;

        static void KendallBinney399(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                var length = wall.Length;
                switch (i)
                {
                    // Binney Street, which runs from its east end to the west.
                    case 0:
                        KendallBinneyTan(m, wall, length - 11, length);
                        KendallBinneyGlass(m, wall, length - 23, length - 11);
                        KendallBinneyTan(m, wall, 0, length - 23);
                        KendallBinneySoffit(m, wall, length - 25, length - 23);
                        break;
                    // The planted court on Cardinal Medeiros, glass behind upright louvres.
                    case 2 or 3 or 4:
                        KendallBinneyGlass(m, wall, 0, length);
                        if (!m.Far)
                            for (var x = 0.3f; x < length; x += 0.55f) m.Block(wall, Metal, x, (KendallBinneyStreet + KendallBinneyTop) / 2, 0.1f, KendallBinneyTop - KendallBinneyStreet - 0.6f, 0.3f, 0.15f);
                        break;
                    case 8:
                        KendallBinneyPale(m, wall);
                        break;
                    case 9 or 10 or 11 or 12 or 13:
                        KendallBinneyGlass(m, wall, 0, length);
                        break;
                    default:
                        if (length < 2.5f) KendallBinneyPlain(m, wall, 0, length);
                        else KendallBinneyTan(m, wall, 0, length);
                        break;
                }
                // The parapet's inner face and coping.
                if (m.Far) continue;
                m.Face(new Wall(wall.P(0, 0, -0.3f), wall.P(length, 0, -0.3f), -wall.Out), Paint, 0, length, KendallBinneyEaves, KendallBinneyTop);
                m.Panel(White, Vector3.up, wall.P(0, KendallBinneyTop), wall.P(length, KendallBinneyTop), wall.P(length, KendallBinneyTop, -0.3f), wall.P(0, KendallBinneyTop, -0.3f));
            }
            NamedRiverRoof(m, Slate, outline, KendallBinneyEaves);
            foreach (var (x, z, wide, deep) in new[] { (-9f, -8f, 8f, 11f), (7f, 5f, 9f, 8f) })
            {
                m.Shape.Box(V(x, KendallBinneyEaves + 1.3f, z), V(wide, 2.6f, deep), 0, Metal, 0);
                if (m.Far) continue;
                for (var up = 0.5f; up < 2.4f; up += 0.45f) m.Shape.Box(V(x, KendallBinneyEaves + up, z), V(wide + 0.15f, 0.12f, deep + 0.15f), 0, Dark, 0);
            }
        }

        static void KendallBinneyPlain(Maker m, Wall wall, float from, float to)
        {
            m.Face(wall, Glass, from, to, 0, KendallBinneyStreet);
            m.Face(wall, Siding, from, to, KendallBinneyStreet, KendallBinneyTop);
        }

        static void KendallBinneyTan(Maker m, Wall wall, float from, float to)
        {
            GroupBCurtain(m, wall, from, to, 0.1f, KendallBinneyStreet - 0.5f, 1.4f, Metal, 0, 3.1f);
            m.Face(wall, Metal, from, to, 0, 0.1f);
            GroupBBand(m, wall, Metal, (from + to) / 2, KendallBinneyStreet - 0.25f, to - from, 0.5f, 0.3f);
            var count = Mathf.Max(1, Mathf.RoundToInt((to - from) / 3.6f));
            var bay = (to - from) / count;
            m.Face(wall, Siding, from, to, KendallBinneyEaves, KendallBinneyTop);
            for (var floor = 0; floor < 3; floor++)
            {
                var low = KendallBinneyStreet + floor * KendallBinneyFloor;
                float sill = low + 0.75f, head = low + 3.45f;
                if (m.Far)
                {
                    m.Face(wall, Siding, from, to, low, low + KendallBinneyFloor);
                    for (var i = 0; i < count; i++) m.Face(wall, Glass, from + (i + 0.5f) * bay - 1.1f, from + (i + 0.5f) * bay + 1.1f, sill, head, 0.04f);
                    continue;
                }
                m.Face(wall, Siding, from, to, low, sill);
                m.Face(wall, Siding, from, to, head, low + KendallBinneyFloor);
                for (var i = 0; i < count; i++)
                {
                    float a = from + i * bay, middle = a + bay / 2, half = Mathf.Min(1.2f, bay / 2 - 0.35f);
                    m.Face(wall, Siding, a, middle - half, sill, head);
                    m.Face(wall, Siding, middle + half, a + bay, sill, head);
                    GroupBWindow(m, wall, middle - half, middle + half, sill, head, 0, 0, 0.22f, Siding, Metal);
                    foreach (var x in new[] { middle - half * 0.35f, middle + half * 0.45f }) m.Face(wall, Metal, x, x + 0.07f, sill, head, -0.19f);
                    // The sunshade hood and the arms it hangs on.
                    m.Panel(Metal, Vector3.up + wall.Out * 0.5f, wall.P(middle - half - 0.1f, head + 0.1f), wall.P(middle + half + 0.1f, head + 0.1f), wall.P(middle + half + 0.1f, head - 0.25f, 0.7f), wall.P(middle - half - 0.1f, head - 0.25f, 0.7f));
                    m.Panel(Paint, Vector3.down, wall.P(middle - half - 0.1f, head - 0.02f), wall.P(middle + half + 0.1f, head - 0.02f), wall.P(middle + half + 0.1f, head - 0.3f, 0.7f), wall.P(middle - half - 0.1f, head - 0.3f, 0.7f));
                    foreach (var x in new[] { middle - half, middle + half }) m.Block(wall, Metal, x, head - 0.28f, 0.07f, 0.09f, 0.72f);
                }
                if (!m.Far) m.Face(wall, Paint, from, to, low + 0.02f, low + 0.06f, 0.01f);
            }
            if (m.Far) return;
            m.Face(wall, Paint, from, to, KendallBinneyEaves + 0.02f, KendallBinneyEaves + 0.06f, 0.01f);
            for (var x = from; x <= to + 0.01f; x += bay / 2)
                foreach (var (low, high) in new[] { (KendallBinneyEaves, KendallBinneyTop), (KendallBinneyStreet, KendallBinneyStreet + 0.75f), (KendallBinneyStreet + 3.45f, KendallBinneyStreet + KendallBinneyFloor + 0.75f), (KendallBinneyStreet + KendallBinneyFloor + 3.45f, KendallBinneyStreet + 2 * KendallBinneyFloor + 0.75f) })
                    m.Face(wall, Paint, Mathf.Clamp(x - 0.02f, from, to - 0.04f), Mathf.Clamp(x - 0.02f, from, to - 0.04f) + 0.04f, low, high, 0.012f);
        }

        static void KendallBinneyGlass(Maker m, Wall wall, float from, float to)
        {
            GroupBCurtain(m, wall, from, to, 0.1f, KendallBinneyEaves, 1.5f, Metal, 0, 3.1f, KendallBinneyStreet + 3, KendallBinneyStreet + KendallBinneyFloor + 3, KendallBinneyStreet + 2 * KendallBinneyFloor + 3);
            m.Face(wall, Metal, from, to, 0, 0.1f);
            m.Face(wall, White, from, to, KendallBinneyEaves, KendallBinneyTop - 1.2f);
            m.Face(wall, m.Far ? White : Glass, from, to, KendallBinneyTop - 1.2f, KendallBinneyTop);
            for (var floor = 0; floor < 3; floor++)
            {
                var up = KendallBinneyStreet + floor * KendallBinneyFloor;
                GroupBBand(m, wall, White, (from + to) / 2, up, to - from, 0.35f, 0.1f);
            }
            if (m.Far) return;
            m.Block(wall, Metal, (from + to) / 2, KendallBinneyEaves, to - from, 0.14f, 0.5f);
            m.Block(wall, Metal, (from + to) / 2, KendallBinneyTop, to - from, 0.08f, 0.08f);
            for (var x = from; x < to; x += 1.5f) m.Face(wall, Metal, x, x + 0.06f, KendallBinneyTop - 1.2f, KendallBinneyTop, 0.03f);
        }

        /// The pale end: tall panels, a band of louvres and a strip of glass under the roof.
        static void KendallBinneyPale(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Face(wall, White, 0, length, 0, 9.5f);
            m.Face(wall, Dark, 0, length, 9.5f, 12.8f);
            m.Face(wall, White, 0, length, 12.8f, 13.6f);
            GroupBCurtain(m, wall, 0.5f, length - 0.5f, 13.6f, 17, 1.8f, Metal, 0.02f, 16);
            m.Face(wall, White, 0, length, 13.6f, KendallBinneyTop);
            GroupBBand(m, wall, White, length / 2, 17.6f, length, 1.2f, 0.4f);
            GroupBCurtain(m, wall, 1, 5, 0, 3.2f, 1, Metal, 0.03f, 2.5f);
            m.Face(wall, Metal, length - 8, length - 3, 0, 3.8f, 0.02f);
            if (m.Far) return;
            for (var x = 1.9f; x < length; x += 1.9f) m.Face(wall, Paint, x, x + 0.05f, 3.4f, 9.5f, 0.01f);
            for (var up = 9.7f; up < 12.7f; up += 0.4f) m.Block(wall, Metal, length / 2, up, length, 0.12f, 0.2f);
        }

        /// The pale lip with a timber underside where the east wing's roof oversails its west end.
        static void KendallBinneySoffit(Maker m, Wall wall, float from, float to)
        {
            GroupBBand(m, wall, White, (from + to) / 2 + 1, KendallBinneyTop - 0.35f, to - from + 2, 0.7f, 1.4f);
            m.Panel(ArtSlot.Door, Vector3.down, wall.P(from, KendallBinneyTop - 0.72f), wall.P(to + 2, KendallBinneyTop - 0.72f), wall.P(to + 2, KendallBinneyTop - 0.72f, 1.35f), wall.P(from, KendallBinneyTop - 0.72f, 1.35f));
        }
    }
}
