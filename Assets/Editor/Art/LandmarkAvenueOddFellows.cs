using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Odd Fellows' lodge at 536: shops, a hall storey under two great arches, a floor of square windows
    /// and one of round-headed ones. Accent is the ochre shop woodwork, Metal the iron.
    public static partial class LandmarkArt
    {
        const float OddShops = 4.5f, OddHall = 11, OddThird = 14.5f, OddTop = 19.4f;

        static void AvenueOddFellows(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            foreach (var wall in walls)
            {
                if (Group4Same(wall, front)) continue;
                // The side walls stand as high as the front beside it and curve down toward the back.
                var south = Vector3.Dot(wall.Out, Vector3.back) > 0.7f;
                var north = Vector3.Dot(wall.Out, Vector3.forward) > 0.7f;
                if (!south && !north)
                {
                    m.Face(wall, Brick, 0, wall.Length, 0, 17.6f);
                    continue;
                }
                var heights = new[] { (0f, OddTop), (1.5f, OddTop - 0.1f), (2.8f, 18.5f), (4.2f, 17.8f), (6f, 17.6f), (wall.Length, 17.6f) };
                for (var i = 0; i + 1 < heights.Length; i++)
                {
                    // Distance from the front, which is the wall's right end seen from the south.
                    float a = heights[i].Item1, b = heights[i + 1].Item1;
                    float x = south ? wall.Length - a : a, y = south ? wall.Length - b : b;
                    var ring = new[] { wall.P(x, 0), wall.P(y, 0), wall.P(y, heights[i + 1].Item2), wall.P(x, heights[i].Item2) };
                    m.Panel(Brick, wall.Out, ring);
                    m.Panel(Brick, -wall.Out, wall.P(x, 17.2f, -0.3f), wall.P(y, 17.2f, -0.3f), wall.P(y, heights[i + 1].Item2, -0.3f), wall.P(x, heights[i].Item2, -0.3f));
                    m.Panel(Brownstone, Vector3.up, ring[3], ring[2], ring[2] - wall.Out * 0.3f, ring[3] - wall.Out * 0.3f);
                }
                if (south) m.Shape.Box(wall.P(3, 18.3f, -0.6f), V(1.1f, 2.6f, 0.8f), 0, Brick, 0, wall.Turn);
            }
            m.Shape.Cap(System.Array.ConvertAll(walls, wall => wall.Start + Vector3.up * 17.2f), Vector3.up, Paint);

            var length = front.Length;
            var middle = length / 2;
            m.Face(front, Brick, 0, length, 0, OddTop);
            OddShopfronts(m, front);

            // The hall storey.
            foreach (var side in new[] { -1f, 1f })
            {
                var at = middle + side * 4.25f;
                Group4Arch(m, front, at, 5.2f, 8.1f, 2.25f, 0.42f, Brick, Trim);
                if (m.Far) continue;
                Group4Arch(m, front, at, 5.2f, 8.1f, 2.67f, 0.12f, Brownstone, Trim);
                foreach (var off in new[] { -0.75f, 0.75f }) Group4Quad(m, front, Trim, at + off, 5.2f, 0.1f, 4.9f, 0.06f);
                foreach (var up in new[] { 6.5f, 9.1f }) Group4Quad(m, front, Trim, at, up, up < 8 ? 4.5f : 3.9f, 0.08f, 0.062f);
            }
            Group4Window(m, front, middle, 5.4f, 1.3f, 2.4f, Brownstone, Trim, 2);
            Group4Arch(m, front, middle, 8.35f, 8.4f, 0.85f, 0.2f, Brownstone, Brownstone);
            m.Panel(Brownstone, front.Out, front.P(middle - 0.85f, 8.4f, 0.07f), front.P(middle, 9.25f, 0.07f), front.P(middle + 0.85f, 8.4f, 0.07f));
            m.Block(front, Brownstone, middle, OddHall - 0.05f, length, 0.3f, 0.22f);

            // Two floors of five bays.
            var pitch = (length - 0.9f) / 5;
            for (var i = 0; i < 5; i++)
            {
                var at = 0.45f + pitch * (i + 0.5f);
                Group4Window(m, front, at, 11.6f, 1.4f, 2.2f, Brownstone, Trim, 2);
                Group4Arch(m, front, at, 15.3f, 16.75f, 0.68f, 0.26f, Brownstone, Trim);
                if (!m.Far && i < 4)
                    m.Block(front, Brownstone, at + pitch / 2, 16.75f, pitch - 1.88f, 0.16f, 0.14f);
            }
            OddBalcony(m, front, 0.45f + pitch * 2.05f, 0.45f + pitch * 3.95f);

            // The corbelled course between them, and the parapet's.
            m.Block(front, Brownstone, middle, 14.35f, length, 0.24f, 0.3f);
            m.Block(front, Brick, middle, 14.65f, length, 0.36f, 0.2f);
            m.Block(front, Brownstone, middle, 14.92f, length, 0.18f, 0.38f);
            Group4Teeth(m, front, Brick, 14.08f, 0.36f, V(0.18f, 0.32f, 0.22f));
            m.Block(front, Brownstone, middle, 18.25f, length, 0.2f, 0.24f);
            Group4Teeth(m, front, Brick, 18.02f, 0.4f, V(0.2f, 0.26f, 0.18f));
            m.Block(front, Brownstone, middle, OddTop - 0.06f, length, 0.22f, 0.4f);

            // Piers at the corners, each ending in a little pinnacle.
            foreach (var at in new[] { 0.28f, length - 0.28f })
            {
                m.Block(front, Brick, at, (OddShops + OddTop) / 2, 0.5f, OddTop - OddShops, 0.2f);
                m.Block(front, Brick, at, OddTop + 0.35f, 0.62f, 0.9f, 0.5f, -0.35f);
                m.Block(front, Brownstone, at, OddTop + 0.86f, 0.74f, 0.16f, 0.62f, -0.41f);
            }
        }

        static void OddShopfronts(Maker m, Wall front)
        {
            var length = front.Length;
            // The yellow-framed shop on the left, the lodge's door, and the wider shop on the right.
            m.Face(front, Accent, 0.5f, 5.4f, 0.6f, 3.5f, 0.015f);
            foreach (var at in new[] { 1.45f, 2.95f, 4.45f }) Group4Glazing(m, front, at, 0.9f, 1.3f, 2.4f, Accent, 1, 0.78f);
            m.Block(front, White, 4.3f, 3.85f, 1.1f, 0.5f, 0.1f);
            m.Face(front, Dark, 6.1f, 8.6f, 0.05f, 3.3f, 0.02f);
            if (!m.Far)
            {
                foreach (var at in new[] { 6.75f, 7.95f }) Group4Glazing(m, front, at, 0.4f, 0.8f, 2.4f, Trim, 1, 0.3f);
                foreach (var at in new[] { 5.95f, 8.75f }) m.Block(front, Metal, at, 1.9f, 0.3f, 3.8f, 0.2f);
            }
            OddAwning(m, front, 5.9f, 8.8f, 3.55f, 0.9f, Red);
            Group4Glazing(m, front, 11.75f, 0.8f, 4.8f, 2.35f, Trim, 4, 0.75f);
            m.Block(front, Metal, 11.75f, 0.4f, 4.9f, 0.8f, 0.1f);
            OddAwning(m, front, 9.2f, 14.3f, 3.35f, 0.75f, Red);
            m.Block(front, Accent, 11.75f, 3.55f, 5.1f, 0.24f, 0.12f);
            m.Block(front, Dark, 11.75f, 4, 5.1f, 0.6f, 0.14f);
            foreach (var at in new[] { 0.25f, 5.55f, 9.15f, length - 0.25f })
            {
                m.Block(front, Metal, at, 2.05f, 0.36f, 4.1f, 0.22f);
                m.Block(front, Stone, at, 0.25f, 0.46f, 0.5f, 0.28f);
            }
            m.Block(front, Brownstone, length / 2, OddShops, length, 0.34f, 0.32f);
            m.Block(front, Brick, length / 2, 4.82f, length, 0.28f, 0.12f);
        }

        static void OddAwning(Maker m, Wall wall, float from, float to, float head, float reach, ArtSlot slot)
        {
            m.Panel(slot, wall.Out + Vector3.up, wall.P(from, head, 0.12f), wall.P(to, head, 0.12f), wall.P(to, head - 0.35f, reach), wall.P(from, head - 0.35f, reach));
            m.Panel(slot, wall.Out, wall.P(from, head - 0.55f, reach), wall.P(to, head - 0.55f, reach), wall.P(to, head - 0.35f, reach), wall.P(from, head - 0.35f, reach));
            m.Panel(Dark, Vector3.down, wall.P(from, head - 0.36f, 0.12f), wall.P(to, head - 0.36f, 0.12f), wall.P(to, head - 0.36f, reach), wall.P(from, head - 0.36f, reach));
        }

        /// The iron fire balcony across the third floor's right-hand bays.
        static void OddBalcony(Maker m, Wall wall, float from, float to)
        {
            m.Block(wall, Dark, (from + to) / 2, 11.35f, to - from, 0.08f, 0.8f);
            m.Block(wall, Dark, (from + to) / 2, 12.35f, to - from, 0.07f, 0.06f, 0.74f);
            if (m.Far) return;
            for (var at = from + 0.03f; at <= to; at += (to - from - 0.06f) / 14) m.Block(wall, Dark, at, 11.85f, 0.04f, 1, 0.04f, 0.75f);
            foreach (var at in new[] { from + 0.15f, to - 0.15f })
                m.Shape.Tube(0.035f, Dark, 4, wall.P(at, 10.5f, 0.05f), wall.P(at, 11.35f, 0.7f));
        }
    }
}
