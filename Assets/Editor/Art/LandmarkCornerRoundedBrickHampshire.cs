using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Three brick floors on a wedge between two streets, its point rounded off. Trim is the dark shopfront,
    /// Accent the blue awnings, Red the door in the point.
    public static partial class LandmarkArt
    {
        static void CornerRoundedBrickHampshire(Maker m, Vector2[] outline)
        {
            const float Ground = 4.1f, Roof = 11.6f, Radius = 0.9f, Out = 0.1f;
            var ring = CornerBRing(outline);
            var grown = CornerBGrow(ring, Out);
            // The point is corner 1 of the outline (with the sliver at 2); the faces run to it from 0 and 3.
            var westDir = (ring[1] - ring[0]).normalized;
            var eastDir = (ring[2] - ring[3]).normalized;
            Vector3 westOut = CornerBEdge(outline, 0).Out, eastOut = CornerBEdge(outline, 2).Out;
            Vector3 w0 = ring[0] + westOut * Out, e0 = ring[3] + eastOut * Out;
            float Cross(Vector3 a, Vector3 b) => a.x * b.z - a.z * b.x;
            var tip = w0 + westDir * (Cross(e0 - w0, eastDir) / Cross(westDir, eastDir));
            var half = Vector3.Angle(-westDir, -eastDir) / 2 * Mathf.Deg2Rad;
            var inward = -(westDir + eastDir).normalized;
            var centre = tip + inward * (Radius / Mathf.Sin(half));
            var run = Radius / Mathf.Tan(half);
            Vector3 westEnd = tip - westDir * run, eastEnd = tip - eastDir * run;

            var sweep = Vector3.Angle(westEnd - centre, eastEnd - centre) / 2;
            var round = CornerBArc(centre, Radius, -inward, sweep, m.Far ? 4 : 9);
            // Seen from outside, the Hampshire Street face is left of the point when looking south-east.
            var first = round[0].Start;
            var eastFirst = Vector3.Distance(first, eastEnd) < Vector3.Distance(first, westEnd);
            var west = eastFirst ? CornerBLine(westEnd, grown[0]) : CornerBLine(grown[0], westEnd);
            var east = eastFirst ? CornerBLine(grown[3], eastEnd) : CornerBLine(eastEnd, grown[3]);
            var south = CornerBEdge(outline, 3);
            CornerBFill(m, south, Brick, 0, south.Length, 0, Roof);

            void Cornice(Wall wall)
            {
                m.Band(wall, Brick, Roof - 0.75f, 0.2f, 0.16f);
                m.Band(wall, Brick, Roof - 0.45f, 0.3f, 0.34f);
                m.Band(wall, Metal, Roof - 0.16f, 0.22f, 0.55f);
                m.Band(wall, Trim, Ground - 0.35f, 0.6f, 0.24f);
                m.Band(wall, Metal, Ground, 0.12f, 0.36f);
                if (!m.Far)
                    for (var along = 0.15f; along < wall.Length; along += 0.5f) m.Block(wall, Brick, along, Roof - 0.95f, 0.2f, 0.22f, 0.14f);
            }

            foreach (var wall in round.Concat(new[] { west, east }))
            {
                CornerBFill(m, wall, Brick, 0, wall.Length, Ground - 0.1f, Roof);
                CornerBFill(m, wall, Trim, 0, wall.Length, 0, Ground);
                Cornice(wall);
            }

            void Upper(Wall wall, float along)
            {
                CornerBWindow(m, wall, along, 4.75f, 1.0f, 2.15f, Sash, Stone, 1, 0.26f);
                CornerBWindow(m, wall, along, 7.95f, 1.0f, 1.85f, Sash, Stone, 1, 0.26f);
            }

            var crown = round[round.Length / 2];
            var bow = CornerBLine(crown.P(crown.Length / 2, 0) - crown.Along * 0.6f, crown.P(crown.Length / 2, 0) + crown.Along * 0.6f);
            Upper(new Wall(bow.P(0, 0, 0.04f), bow.P(1.2f, 0, 0.04f), bow.Out), 0.6f);
            // `near` measures from the point along either face, whichever way the wall happens to run.
            float Near(Wall wall, float from) => Vector3.Distance(wall.Start, tip) < Vector3.Distance(wall.P(wall.Length, 0), tip) ? from : wall.Length - from;
            foreach (var at in new[] { 0.09f, 0.27f, 0.47f, 0.66f, 0.86f }) Upper(west, Near(west, at * west.Length));
            foreach (var at in new[] { 0.14f, 0.37f, 0.61f, 0.84f }) Upper(east, Near(east, at * east.Length));

            void Shop(Wall wall, float from, float to) => CornerBShop(m, wall, Mathf.Min(Near(wall, from), Near(wall, to)), Mathf.Max(Near(wall, from), Near(wall, to)), 0.6f, 3.15f, Trim, 1.2f);
            foreach (var i in Enumerable.Range(0, round.Length).Where(i => i % 2 == 0))
                CornerBFill(m, round[i], Glass, 0.04f, round[i].Length - 0.04f, 0.9f, 3.1f, 0.04f);
            var door = round[m.Far ? 2 : 6];
            CornerBFill(m, door, Red, -0.15f, door.Length + 0.15f, 0.05f, 2.7f, 0.06f);

            Shop(west, 0.5f, west.Length * 0.55f);
            CornerBAwning(m, west, Accent, Mathf.Min(Near(west, 0.5f), Near(west, west.Length * 0.55f)), Mathf.Max(Near(west, 0.5f), Near(west, west.Length * 0.55f)), 3.5f, 0.55f, 1.1f);
            var pier = Near(west, west.Length * 0.63f);
            m.Block(west, Brick, pier, Ground / 2, 1.6f, Ground, 0.14f);
            m.Shape.Lathe(west.P(pier, 2.1f, 0.14f), west.Out, new[] { (0f, 0f), (0f, 0.3f), (0.05f, 0.3f), (0.05f, 0f) }, m.Far ? 6 : 14, Dark);
            Shop(west, west.Length * 0.71f, west.Length - 0.4f);
            m.Block(west, Accent, Near(west, west.Length * 0.83f), 3.45f, 2.6f, 0.55f, 0.1f, 0.14f);

            Shop(east, 0.6f, east.Length * 0.4f);
            CornerBAwning(m, east, Accent, Mathf.Min(Near(east, 0.4f), Near(east, east.Length * 0.4f)), Mathf.Max(Near(east, 0.4f), Near(east, east.Length * 0.4f)), 3.5f, 0.55f, 1.1f);
            Shop(east, east.Length * 0.46f, east.Length - 0.4f);
            CornerBDoor(m, east, Near(east, east.Length * 0.43f), 0.05f, 0.9f, Dark, Trim);

            foreach (var wall in new[] { west, east })
            {
                var at = Near(wall, 2.5f);
                m.Block(wall, White, at, 7.4f, 0.9f, 4.4f, 0.06f, 0.25f);
                m.Block(wall, Red, at, 8.4f, 0.92f, 0.9f, 0.07f, 0.25f);
                foreach (var up in new[] { 5.25f, 9.55f }) m.Block(wall, Dark, at, up, 1, 0.07f, 0.32f);
            }

            var roof = round.Select(w => w.Start).Append(round[^1].P(round[^1].Length, 0));
            CornerBCap(m, Dark, Roof - 0.3f, roof.Append(eastFirst ? grown[0] : grown[3]).Append(eastFirst ? grown[3] : grown[0]).ToArray());
        }
    }
}
