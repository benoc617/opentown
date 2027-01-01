using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Barron Building: three tall arched bays in a cream glazed terracotta frame (White), dark metal
    /// between the windows (Trim), over a green shopfront storey (Accent). Brick down the sides.
    public static partial class LandmarkArt
    {
        const float BarronShop = 5.6f, BarronSpring = 16, BarronTop = 19;

        static void AvenueBarron(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 4);
            for (var i = 0; i < 4; i++)
            {
                var wall = Group2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, BarronTop - 0.6f);
                m.Block(wall, Brownstone, wall.Length / 2, BarronTop - 0.55f, wall.Length, 0.14f, 0.24f, -0.08f);
            }
            var south = Group2Edge(outline, 0);
            Group2Window(m, south, south.Length - 8, 13.4f, 0.8f, 1.6f, Brownstone, Trim);

            var length = front.Length;
            m.Face(front, White, 0, length, 0, BarronTop);
            BarronStreet(m, front);

            const float edge = 0.48f, pier = 0.26f;
            var bay = (length - edge * 2 - pier * 2) / 3;
            for (var i = 0; i < 3; i++)
            {
                float from = edge + i * (bay + pier), middle = from + bay / 2, half = bay / 2;
                m.Face(front, Trim, from, from + bay, BarronShop + 0.5f, BarronSpring, 0.02f);
                m.Panel(Trim, front.Out, Enumerable.Range(0, 9).Select(k => front.P(middle - Mathf.Cos(k * Mathf.PI / 8) * half, BarronSpring + Mathf.Sin(k * Mathf.PI / 8) * half, 0.02f)).ToArray());
                m.Voussoirs(front, White, middle, BarronSpring, half, 0.2f, 0.18f);
                foreach (var sill in new[] { 6.5f, 9.8f, 13.1f })
                {
                    m.Face(front, Glass, from + 0.1f, from + bay - 0.1f, sill, sill + 2.3f, 0.04f);
                    if (m.Far) continue;
                    foreach (var at in new[] { 0.1f, bay * 0.27f, bay * 0.73f, bay - 0.1f }) m.Block(front, Trim, from + at, sill + 1.15f, 0.07f, 2.3f, 0.08f, 0.03f);
                    m.Block(front, Trim, middle, sill - 0.06f, bay, 0.12f, 0.16f);
                    m.Block(front, Trim, middle, sill + 2.35f, bay, 0.1f, 0.12f);
                    m.Block(front, Metal, middle, sill - 0.55f, bay - 0.4f, 0.5f, 0.05f, 0.03f);
                }
                if (!m.Far) m.Face(front, Glass, middle - half * 0.6f, middle + half * 0.6f, BarronSpring - 0.35f, BarronSpring + half * 0.6f, 0.04f);
            }
            // The mouldings up the piers, knotted like rope on the outer two.
            foreach (var along in new[] { edge / 2, edge + bay + pier / 2, length - edge - bay - pier / 2, length - edge / 2 })
            {
                var outer = along < edge || along > length - edge;
                m.Block(front, White, along, (BarronShop + BarronSpring) / 2, outer ? 0.2f : 0.16f, BarronSpring - BarronShop, 0.18f);
                if (!m.Far)
                    for (var up = BarronShop + 0.4f; up < BarronSpring; up += 0.55f) m.Block(front, White, along, up, outer ? edge : pier + 0.06f, 0.24f, 0.1f);
                m.Block(front, White, along, BarronSpring, outer ? edge : pier + 0.14f, 0.5f, 0.28f);
            }

            Group2Band(m, front, White, 17.15f, 17.4f, 0.3f);
            Group2Band(m, front, White, 17.9f, 18.15f, 0.55f);
            Group2Band(m, front, White, BarronTop - 0.16f, BarronTop, 0.28f);
            foreach (var along in new[] { 0.2f, length * 0.34f, length * 0.66f, length - 0.2f })
            {
                m.Block(front, White, along, BarronTop + 0.22f, 0.4f, 0.55f, 0.34f, -0.1f);
                if (!m.Far) m.Shape.Box(front.P(along, 17.65f, 0.14f), V(0.45f, 0.5f, 0.24f), 0.14f, White, 1, front.Turn);
            }
            if (!m.Far)
                for (var along = 0.3f; along < length; along += 0.3f) m.Block(front, White, along, 17.78f, 0.12f, 0.2f, 0.3f);
            Group2Roof(m, Metal, BarronTop - 0.75f, outline);
        }

        static void BarronStreet(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Face(wall, Accent, 0.5f, length - 0.2f, 0, BarronShop, 0.02f);
            m.Block(wall, White, 0.25f, BarronShop / 2, 0.5f, BarronShop, 0.16f);
            m.Block(wall, White, length - 0.12f, BarronShop / 2, 0.24f, BarronShop, 0.16f);
            Group2Band(m, wall, White, BarronShop + 0.1f, BarronShop + 0.45f, 0.36f);
            // A blank sign board, and the shop window under its small panes on the left.
            m.Block(wall, Dark, 1.9f, 4.5f, 1.7f, 0.7f, 0.08f, 0.03f);
            float left = 0.65f, right = length * 0.54f;
            m.Face(wall, Glass, left, right, 0.6f, 3.8f, 0.05f);
            // The arched doorway to the right.
            float middle = length * 0.75f, half = length * 0.19f;
            m.ArchWindow(wall, middle, 0.05f, 3.9f, half, Accent, 0.18f);
            m.Face(wall, Dark, middle - half + 0.1f, middle + half - 0.1f, 0.05f, 2.9f, 0.07f);
            if (m.Far) return;
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                m.Face(wall, Sash, middle + side * half - 0.36f, middle + side * half + 0.36f, 0.15f, 2.6f, 0.08f);
                m.Face(wall, Glass, middle + side * half - 0.27f, middle + side * half + 0.27f, 0.45f, 2.45f, 0.09f);
            }
            for (var i = 0; i <= 3; i++) m.Block(wall, Accent, Mathf.Lerp(left, right, i / 3f), 2.2f, 0.1f, 3.2f, 0.1f, 0.03f);
            foreach (var up in new[] { 0.6f, 2.9f, 3.35f, 3.8f }) m.Block(wall, Accent, (left + right) / 2, up, right - left, up == 3.35f ? 0.04f : 0.1f, 0.08f, 0.04f);
            for (var x = left + 0.2f; x < right; x += 0.2f) m.Face(wall, Accent, x - 0.015f, x + 0.015f, 2.9f, 3.8f, 0.07f);
        }
    }
}
