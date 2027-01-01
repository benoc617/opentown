using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The five-storey brick apartments at the head of the avenue: stone quoins and lintels, a bracketed cornice,
    /// and the tall orange and violet painted panel on the corner. Accent is the orange, Paint the violet.
    public static partial class LandmarkArt
    {
        const float CornerBrickEave = 18.6f, CornerBrickTop = 20, CornerBrickMural = 21, CornerBrickBay = 2.4f;

        static void CornerBrickApartments(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, CornerBrickTop - 0.4f);
                CornerABand(m, wall, Stone, 0, wall.Length, CornerBrickTop - 0.4f, CornerBrickTop - 0.2f, 0.12f);
            }
            NamedRiverRoof(m, Slate, outline, CornerBrickTop - 0.45f);

            var west = CornerAWall(outline, 2);
            var south = CornerAWall(outline, 0);
            var north = CornerAWall(outline, 5);
            var notch = CornerAWall(outline, 8);
            foreach (var (wall, from, columns, quoin) in new[]
            {
                (west, CornerBrickBay, new[] { 3.5f, 5.1f, 6.7f }, true), (south, 0f, new[] { 1.15f, 3.1f }, false),
                (north, 0f, new[] { 1f, 2.7f }, true), (notch, 0f, new[] { notch.Length / 2 }, false),
            })
            {
                CornerABand(m, wall, Stone, from, wall.Length, 1.5f, 1.8f, 0.14f);
                CornerABand(m, wall, Stone, from, wall.Length, 5.05f, 5.3f, 0.1f);
                CornerABand(m, wall, Trim, from, wall.Length, CornerBrickEave - 0.35f, CornerBrickEave, 0.18f);
                CornerABand(m, wall, Trim, from, wall.Length, CornerBrickEave, CornerBrickEave + 0.3f, 0.5f);
                if (!m.Far)
                    for (var along = from + 0.25f; along < wall.Length; along += 0.5f) m.Block(wall, Trim, along, CornerBrickEave - 0.5f, 0.16f, 0.3f, 0.32f);
                foreach (var along in columns)
                {
                    CornerAPane(m, wall, along, 0.25f, 0.9f, 0.9f, Sash, rail: false);
                    for (var floor = 0; floor < 5; floor++)
                    {
                        // One round window among the sashes on the avenue.
                        if (floor == 1 && wall.Start == west.Start && along > 4 && along < 6) CornerBrickRound(m, wall, along, 6.8f, 0.6f);
                        else CornerAPane(m, wall, along, 2.4f + floor * 3.45f, 1.15f, 2.1f, Sash, 2, Stone);
                    }
                }
                if (!quoin || m.Far) continue;
                for (var up = 0.4f; up < 5; up += 0.62f)
                    m.Block(wall, Stone, wall.Length - ((int)(up / 0.62f) % 2 == 0 ? 0.32f : 0.22f), up, (int)(up / 0.62f) % 2 == 0 ? 0.64f : 0.44f, 0.38f, 0.06f);
            }

            // The curved parapet over the avenue front, as on the block next door.
            var middle = west.Length * 0.68f;
            var steps = m.Far ? 5 : 12;
            for (var i = 0; i < steps; i++)
            {
                float a = i / (float)steps, b = (i + 1f) / steps;
                Vector3 P(float t, float low) => west.P(middle - 1.7f + 3.4f * t, CornerBrickTop - 0.2f + low * Mathf.Sin(t * Mathf.PI), 0.05f);
                m.Panel(Brick, west.Out, P(a, 0), P(b, 0), P(b, 1.2f), P(a, 1.2f));
                if (!m.Far) m.Shape.Tube(0.09f, Stone, 5, P(a, 1.2f), P(b, 1.2f));
            }

            CornerBrickPainted(m, CornerAWall(outline, 3), 0, 99);
            CornerBrickPainted(m, west, 0, CornerBrickBay);

        }

        static void CornerBrickRound(Maker m, Wall wall, float along, float up, float radius)
        {
            var steps = m.Far ? 8 : 20;
            Vector3[] Ring(float r, float proud) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, steps),
                i => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * r * 1.25f, proud)));
            m.Panel(Stone, wall.Out, Ring(radius + 0.18f, 0.03f));
            m.Panel(Glass, wall.Out, Ring(radius, 0.05f));
        }

        /// The painted panel: violet, with swirls of orange crowding its middle. Our own pattern.
        static void CornerBrickPainted(Maker m, Wall wall, float from, float to)
        {
            to = Mathf.Min(to, wall.Length);
            m.Face(wall, Paint, from, to, 0, CornerBrickMural, 0.12f);
            foreach (var along in new[] { from, to })
                m.Panel(Paint, wall.Along * (along == from ? -1 : 1), wall.P(along, CornerBrickTop - 0.5f, -0.3f), wall.P(along, CornerBrickTop - 0.5f, 0.12f), wall.P(along, CornerBrickMural, 0.12f), wall.P(along, CornerBrickMural, -0.3f));
            var middle = (from + to) / 2;
            var heart = (to - from) * 0.24f;
            m.Face(wall, Accent, middle - heart, middle + heart, 0.15f, CornerBrickMural - 0.15f, 0.13f);
            if (m.Far) return;
            var random = new System.Random(7);
            float Next() => (float)random.NextDouble();
            // Orange curls out on the violet, violet ones back across the orange.
            for (var up = 0.4f; up < CornerBrickMural - 0.4f; up += 0.4f)
                for (var k = 0; k < 3; k++)
                {
                    var size = 0.13f + Next() * 0.14f;
                    var along = Mathf.Clamp(middle + (k - 1 + Next() - 0.5f) * heart * 1.5f, from + size, to - size);
                    var turn = Next() * 6.3f;
                    var slot = Mathf.Abs(along - middle) < heart * 0.8f ? Paint : Accent;
                    Vector3 P(float angle, float r) => wall.P(along + Mathf.Cos(angle + turn) * r, up + Mathf.Sin(angle + turn) * r * 1.3f, 0.14f + k * 0.004f);
                    for (var i = 0; i < 4; i++)
                        m.Panel(slot, wall.Out, P(i * 0.9f, size), P((i + 1) * 0.9f, size), P((i + 1) * 0.9f, size * 0.55f), P(i * 0.9f, size * 0.55f));
                }
        }
    }
}
