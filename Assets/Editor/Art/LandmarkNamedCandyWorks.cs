using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The five-storey concrete-framed candy factory on Main Street: pale piers and floor beams filled with
    /// cloudy wired glass, a few clear bays. Paint is the concrete, Accent the cloudy glass, Trim the awning.
    public static partial class LandmarkArt
    {
        const float CandyStorey = 4.1f, CandyTop = 21.4f;

        static void NamedCandyWorks(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = NamedGroup2Edge(outline, i);
                m.Face(wall, Paint, 0, wall.Length, 0, CandyTop);
                m.Block(wall, Paint, wall.Length / 2, CandyTop - 0.25f, wall.Length + 0.3f, 0.35f, 0.35f);
                // Main Street, State Street and the short return by Main Street have the windows.
                if (i != 8 && i != 2 && i != 9) continue;
                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 5.4f));
                var bay = wall.Length / bays;
                for (var pier = 0; pier <= bays; pier++)
                    m.Block(wall, Paint, Mathf.Clamp(bay * pier, 0.3f, wall.Length - 0.3f), (CandyTop - 0.4f) / 2, 0.6f, CandyTop - 0.4f, 0.28f);
                for (var floor = 0; floor < 5; floor++)
                {
                    m.Block(wall, Paint, wall.Length / 2, floor * CandyStorey + 0.25f, wall.Length, 0.5f, 0.18f);
                    for (var at = 0; at < bays; at++)
                    {
                        if (i == 8 && at == bays - 1 && floor == 0) continue;
                        var clear = i == 8 && floor == 2 && at == 1 || floor == 4 && at % 3 == 0;
                        NamedCandyPanel(m, wall, bay * at + 0.5f, bay * (at + 1) - 0.5f, floor * CandyStorey + (floor == 0 ? 1 : 1.2f), floor * CandyStorey + 3.7f, clear);
                    }
                }
            }
            NamedCandyRoof(m, outline);

            var main = NamedGroup2Edge(outline, 8);
            var door = main.Length - main.Length / 14;
            m.Face(main, Dark, door - 1.5f, door + 1.5f, 0.9f, 4, 0.06f);
            m.Block(main, Paint, door, 4.35f, 3.8f, 0.55f, 0.5f);
            foreach (var side in new[] { -1f, 1f }) m.Block(main, Paint, door + side * 1.75f, 2.1f, 0.5f, 4.2f, 0.4f);
            for (var step = 0; step < 4; step++) m.Block(main, Stone, door, (step + 1) * 0.11f, 3, (step + 1) * 0.22f, 1.2f - step * 0.28f);
            if (!m.Far)
                foreach (var x in new[] { -0.75f, 0, 0.75f }) m.Block(main, Metal, door + x, 2.45f, 0.08f, 3.1f, 0.06f, 0.05f);
            m.Face(main, Dark, 4.1f, 6.3f, 0.05f, 2.8f, 0.2f);
            m.Panel(Trim, main.Out + Vector3.up, main.P(3.2f, 3.9f, 0.3f), main.P(9.1f, 3.9f, 0.3f), main.P(9.1f, 3.2f, 1.5f), main.P(3.2f, 3.2f, 1.5f));
            m.Face(main, Trim, 3.2f, 9.1f, 2.95f, 3.2f, 1.5f);

            m.Shape.Tube(0.08f, White, 6, main.P(main.Length * 0.55f, CandyTop, -1), main.P(main.Length * 0.55f, CandyTop + 4, -1));
        }

        static void NamedCandyPanel(Maker m, Wall wall, float from, float to, float low, float high, bool clear)
        {
            m.Face(wall, clear ? Glass : Accent, from, to, low, high, 0.04f);
            if (m.Far) return;
            var bar = clear ? White : Metal;
            for (var i = 0; i <= 5; i++)
            {
                var at = Mathf.Lerp(from, to, i / 5f);
                m.Face(wall, bar, at - 0.03f, at + 0.03f, low, high, 0.05f);
            }
            foreach (var up in new[] { low, (low + high) / 2, high }) m.Face(wall, bar, from, to, up - 0.035f, up + 0.035f, 0.055f);
        }

        /// The outline is far from convex: three pieces each of which a fan can fill.
        static void NamedCandyRoof(Maker m, Vector2[] o)
        {
            foreach (var ring in new[] { new[] { 0, 1, 8, 9 }, new[] { 1, 2, 3, 4 }, new[] { 1, 4, 7, 8 } })
            {
                var points = new Vector3[ring.Length];
                for (var i = 0; i < ring.Length; i++) points[i] = V(o[ring[i]].x, CandyTop - 0.4f, o[ring[i]].y);
                m.Panel(Dark, Vector3.up, points);
            }
            m.Shape.Box(V(o[1].x * 0.5f - 6, CandyTop + 0.9f, o[1].y * 0.2f), V(5, 2.6f, 5), 0, Paint, 0);
        }
    }
}
