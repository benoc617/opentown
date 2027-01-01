using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the Massachusetts Avenue blocks from Essex to Norfolk Street share. Bark is their flat roofs.
    public static partial class LandmarkArt
    {
        /// The outline's edge on the avenue, running from the left of someone looking at it, and every other edge.
        static Wall Group3Front(Vector2[] outline, bool east, out List<Wall> others)
        {
            var walls = Maker.Round(outline);
            var street = east ? Vector3.left : Vector3.right;
            var line = east ? outline.Min(p => p.x) : outline.Max(p => p.x);
            var found = walls.Where(w => Vector3.Dot(w.Out, street) > 0.9f && Mathf.Abs(w.Start.x - line) < 1.5f).OrderByDescending(w => w.Length).First();
            others = walls.Where(w => w.Start != found.Start).ToList();
            Vector3 a = found.Start, b = found.P(found.Length, 0);
            // Looking east, left is north.
            if ((a.z < b.z) == east) (a, b) = (b, a);
            return new Wall(a, b, found.Out);
        }

        static void Group3Plain(Maker m, IEnumerable<Wall> walls, ArtSlot slot, float height, ArtSlot coping)
        {
            foreach (var wall in walls)
            {
                m.Face(wall, slot, 0, wall.Length, 0, height);
                m.Block(wall, coping, wall.Length / 2, height - 0.08f, wall.Length, 0.16f, 0.08f);
            }
        }

        /// A flat roof over any outline that doesn't cross itself, cut into triangles ear by ear.
        static void Group3Roof(Maker m, Vector2[] outline, float height)
        {
            var left = outline.ToList();
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var way = Mathf.Sign(outline.Select((p, i) => p.x * outline[(i + 1) % outline.Length].y - outline[(i + 1) % outline.Length].x * p.y).Sum());
            void Lay(Vector2 a, Vector2 b, Vector2 c) => m.Panel(Bark, Vector3.up, V(a.x, height, a.y), V(b.x, height, b.y), V(c.x, height, c.y));
            while (left.Count > 3)
            {
                var ear = Enumerable.Range(0, left.Count).FirstOrDefault(i =>
                {
                    Vector2 a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    return Turn(a, b, c) * way > 0 && !left.Any(p => p != a && p != b && p != c && Turn(a, b, p) * way >= 0 && Turn(b, c, p) * way >= 0 && Turn(c, a, p) * way >= 0);
                });
                Lay(left[(ear + left.Count - 1) % left.Count], left[ear], left[(ear + 1) % left.Count]);
                left.RemoveAt(ear);
            }
            Lay(left[0], left[1], left[2]);
        }

        /// A sash window: glass set behind a standing frame, a sill under it and, if asked, a lintel over it.
        static void Group3Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, ArtSlot stone, int lights = 1, float lintel = 0.2f)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.03f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, frame, along + side * (width / 2 - 0.025f), sill + height / 2, 0.06f, height, 0.09f);
            for (var i = 1; i < lights; i++) m.Block(wall, frame, along - width / 2 + width * i / lights, sill + height / 2, 0.055f, height, 0.08f);
            m.Block(wall, frame, along, sill + height - 0.04f, width, 0.08f, 0.09f);
            m.Block(wall, frame, along, sill + height * 0.5f, width, 0.07f, 0.07f);
            m.Block(wall, stone, along, sill - 0.07f, width + 0.14f, 0.14f, 0.18f);
            if (lintel > 0) m.Block(wall, stone, along, sill + height + lintel / 2, width + 0.14f, lintel, 0.12f);
        }

        /// A glazed shopfront: a stall riser, glass divided by posts, and a door with its handle in one of the divisions.
        static void Group3Shop(Maker m, Wall wall, float from, float to, float head, ArtSlot frame, int lights, int door, float riser = 0.45f)
        {
            float wide = to - from, step = wide / lights;
            m.Face(wall, Glass, from, to, riser, head, 0.04f);
            if (door >= 0) m.Face(wall, Glass, from + step * door, from + step * (door + 1), 0, riser, 0.04f);
            if (m.Far)
            {
                m.Face(wall, frame, from, to, head - 0.15f, head, 0.06f);
                return;
            }
            for (var i = 0; i <= lights; i++) m.Block(wall, frame, from + step * i, head / 2, 0.08f, head, 0.14f);
            m.Block(wall, frame, (from + to) / 2, head - 0.06f, wide, 0.12f, 0.15f);
            m.Block(wall, frame, (from + to) / 2, Mathf.Min(head - 0.7f, 2.55f), wide, 0.08f, 0.1f);
            for (var i = 0; i < lights; i++)
            {
                var along = from + step * (i + 0.5f);
                if (i != door) m.Block(wall, frame, along, riser / 2, step, riser, 0.1f);
                else
                {
                    m.Block(wall, frame, along, 0.07f, step, 0.14f, 0.1f);
                    m.Block(wall, frame, along, 1.2f, 0.07f, 2.4f, 0.1f);
                    foreach (var side in new[] { -1f, 1f }) m.Block(wall, Chrome, along + side * 0.1f, 1.15f, 0.035f, 0.45f, 0.05f, 0.1f);
                }
            }
        }

        /// A moulded cornice in three steps, each standing further out, with blocks under it if asked.
        static void Group3Cornice(Maker m, Wall wall, ArtSlot slot, float up, float height, float depth, float dentil = 0)
        {
            m.Block(wall, slot, wall.Length / 2, up + height * 0.18f, wall.Length, height * 0.36f, depth * 0.35f);
            m.Block(wall, slot, wall.Length / 2, up + height * 0.62f, wall.Length + 0.04f, height * 0.3f, depth);
            m.Block(wall, slot, wall.Length / 2, up + height * 0.88f, wall.Length + 0.02f, height * 0.24f, depth * 0.72f);
            if (m.Far || dentil <= 0) return;
            for (var along = dentil / 2; along < wall.Length; along += dentil) m.Block(wall, slot, along, up + height * 0.4f, dentil * 0.5f, height * 0.18f, depth * 0.7f);
        }

        /// A painted wall of our own: overlapping leaves and wedges of colour, each a hair prouder than the last.
        static void Group3Mural(Maker m, Wall wall, float low, float high, int shapes)
        {
            var colours = new[] { Accent, Red, Leaf, White, Accent, Leaf };
            var chance = new System.Random(shapes);
            float Next() => (float)chance.NextDouble();
            m.Face(wall, Accent, 0, wall.Length, low, high, 0.012f);
            for (var i = 0; i < shapes; i++)
            {
                float along = wall.Length * (i + 0.5f) / shapes, half = wall.Length / shapes;
                var proud = 0.02f + i % 5 * 0.004f;
                Vector3 P(float a, float u) => wall.P(Mathf.Clamp(along + a * half, 0, wall.Length), Mathf.Lerp(low, high, u), proud);
                m.Panel(colours[i % colours.Length], wall.Out, P(-1.3f, Next() * 0.4f), P(0.2f, 0), P(1.2f, Next() * 0.5f), P(0.1f + Next(), 0.5f + Next() * 0.5f), P(-0.9f, 0.4f + Next() * 0.5f));
                m.Panel(colours[(i + 3) % colours.Length], wall.Out, P(-0.5f, 0.15f + Next() * 0.3f), P(0.9f, 0.3f + Next() * 0.2f), P(-0.1f, 0.65f + Next() * 0.3f));
            }
        }
    }
}
