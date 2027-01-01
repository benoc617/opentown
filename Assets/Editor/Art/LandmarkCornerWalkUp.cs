using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The U-shaped three-storey brick apartments at Harvard and Prospect: white sashes in ones, twos and threes,
    /// white bay stacks on Harvard Street, hooded doors up a flight of steps and a stone band.
    public static partial class LandmarkArt
    {
        const float CornerWalkTop = 11.2f;

        static void CornerWalkUpApartments(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, CornerWalkTop);
                CornerABand(m, wall, Stone, 0, wall.Length, CornerWalkTop, CornerWalkTop + 0.16f, 0.1f);
                var street = i >= 13 && i <= 26;
                if (!street) continue;
                CornerABand(m, wall, Stone, 0, wall.Length, 1.65f, 1.95f, 0.1f);
                CornerABand(m, wall, Brick, 0, wall.Length, 10.35f, 10.55f, 0.1f);
            }
            NamedRiverRoof(m, Slate, outline, CornerWalkTop - 0.25f);

            // Harvard Street, placed by distance north and south of the middle.
            foreach (var (edge, z, wide, lights) in new[]
            {
                (26, 4.6f, 1.6f, 2), (26, 2.2f, 0.7f, 1), (24, -1.6f, 2.2f, 3), (22, -4.7f, 0.9f, 0), (22, -10.2f, 0.75f, 1), (22, -12.3f, 0.75f, 1),
                (20, -16.5f, 2.6f, -1), (16, -21.7f, 0.9f, 1),
            })
            {
                var wall = CornerAWall(outline, edge);
                var along = (z - wall.Start.z) / wall.Along.z;
                if (lights == 0) CornerWalkDoor(m, wall, along);
                else if (lights < 0) CornerWalkBay(m, wall, along, wide);
                else CornerWalkColumn(m, wall, along, wide, lights);
            }
            var flat = CornerAWall(outline, 22);
            CornerWalkBay(m, flat, (-7.5f - flat.Start.z) / flat.Along.z, 2.7f);

            foreach (var (edge, x, wide, lights) in new[]
            {
                (15, -3.7f, 1.6f, 2), (13, -1.6f, 1.7f, 2), (13, 1.7f, 2.3f, 3), (13, 4.4f, 0.75f, 0), (13, 7.5f, 2.3f, 3), (13, 10.7f, 0.75f, 1),
            })
            {
                var wall = CornerAWall(outline, edge);
                var along = (x - wall.Start.x) / wall.Along.x;
                if (lights == 0) CornerWalkDoor(m, wall, along);
                else CornerWalkColumn(m, wall, along, wide, lights);
            }

            // Corbelled brick down the corners.
            if (m.Far) return;
            foreach (var (edge, atEnd) in new[] { (26, false), (16, true), (15, false), (13, true) })
            {
                var wall = CornerAWall(outline, edge);
                for (var up = 2.4f; up < 10; up += 0.7f)
                {
                    var wide = (int)(up / 0.7f) % 2 == 0 ? 0.6f : 0.38f;
                    m.Block(wall, Brick, atEnd ? wall.Length - wide / 2 : wide / 2, up, wide, 0.4f, 0.12f);
                }
            }
        }

        static void CornerWalkColumn(Maker m, Wall wall, float along, float wide, int lights)
        {
            CornerAPane(m, wall, along, 0.35f, wide * 0.6f, 0.9f, Dark, 1, rail: false);
            for (var floor = 0; floor < 3; floor++) CornerAPane(m, wall, along, 2.5f + floor * 2.85f, wide, 1.75f, Sash, lights, Sash);
        }

        static void CornerWalkBay(Maker m, Wall wall, float along, float wide)
        {
            const float out_ = 0.6f, top = 10.4f, slant = 0.5f;
            var ring = new[] { wall.P(along - wide / 2, 0), wall.P(along - wide / 2 + slant, 0, out_), wall.P(along + wide / 2 - slant, 0, out_), wall.P(along + wide / 2, 0) };
            for (var i = 0; i < 3; i++)
            {
                var normal = Vector3.Cross(Vector3.up, ring[i + 1] - ring[i]).normalized;
                var face = new Wall(ring[i], ring[i + 1], Vector3.Dot(normal, wall.Out) > 0 ? normal : -normal);
                m.Face(face, White, 0, face.Length, 0, top);
                foreach (var (low, high) in new[] { (1.65f, 1.95f), (4.6f, 4.9f), (7.45f, 7.75f), (top - 0.15f, top + 0.15f) }) CornerABand(m, face, Sash, 0, face.Length, low, high, 0.1f);
                for (var floor = 0; floor < 3; floor++)
                    CornerAPane(m, face, face.Length / 2, 2.5f + floor * 2.85f, face.Length - 0.22f, 1.75f, Trim, i == 1 ? 2 : 1);
            }
            m.Panel(Slate, Vector3.up, ring[0] + Vector3.up * top, ring[1] + Vector3.up * top, ring[2] + Vector3.up * top, ring[3] + Vector3.up * top);
        }

        static void CornerWalkDoor(Maker m, Wall wall, float along)
        {
            m.Face(wall, Sash, along - 0.75f, along + 0.75f, 1.35f, 4.1f, 0.03f);
            m.Face(wall, ArtSlot.Door, along - 0.5f, along + 0.5f, 1.4f, 3.7f, 0.05f);
            m.Face(wall, Glass, along - 0.22f, along + 0.22f, 2.6f, 3.4f, 0.07f);
            // The hood: a low white arch on the jambs.
            var steps = m.Far ? 3 : 10;
            Vector3 P(int i, float proud) => wall.P(along - Mathf.Cos(i * Mathf.PI / steps) * 0.95f, 4.05f + Mathf.Sin(i * Mathf.PI / steps) * 0.55f, proud);
            for (var i = 0; i < steps; i++)
            {
                var middle = wall.P(along, 4.05f, 0.65f);
                m.Panel(Sash, wall.Out, middle, P(i, 0.65f), P(i + 1, 0.65f));
                m.Panel(Sash, Vector3.up, P(i, 0), P(i + 1, 0), P(i + 1, 0.65f), P(i, 0.65f));
            }
            m.Panel(Sash, Vector3.down, wall.P(along - 0.95f, 4.05f), wall.P(along + 0.95f, 4.05f), wall.P(along + 0.95f, 4.05f, 0.65f), wall.P(along - 0.95f, 4.05f, 0.65f));
            for (var step = 0; step < 6; step++) m.Block(wall, Stone, along, 0.12f + step * 0.23f, 1.35f, 0.24f, 1.4f - step * 0.22f);
            if (m.Far) return;
            foreach (var side in new[] { -0.68f, 0.68f })
                m.Shape.Tube(0.03f, Metal, 5, wall.P(along + side, 0, 1.4f), wall.P(along + side, 0.95f, 1.4f), wall.P(along + side, 2.3f, 0.1f));
        }
    }
}
