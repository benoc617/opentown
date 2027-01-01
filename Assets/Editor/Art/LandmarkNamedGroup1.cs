using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the ten buildings round City Hall and the north end of the square share. Flat quads stand in for
    /// frames and bars, which cost a sixth of what boxes do.
    public static partial class LandmarkArt
    {
        /// The outline's walls, each running left to right as seen from outside.
        static Wall[] NamedGroup1Walls(Vector2[] outline) => Maker.Round(outline).Select(wall =>
            Vector3.Dot(wall.Along, Vector3.Cross(Vector3.up, -wall.Out)) >= 0 ? wall : new Wall(wall.P(wall.Length, 0), wall.Start, wall.Out)).ToArray();

        /// A wall from the left end to the right, for someone looking against `outward`.
        static Wall NamedGroup1Wall(Vector3 outward, float plane, float from, float to)
        {
            var out_ = outward.normalized;
            var right = Vector3.Cross(Vector3.up, -out_);
            var across = Mathf.Abs(right.x) > 0.5f;
            var (a, b) = right.x + right.z > 0 ? (from, to) : (to, from);
            return across ? new Wall(V(a, 0, plane), V(b, 0, plane), out_) : new Wall(V(plane, 0, a), V(plane, 0, b), out_);
        }

        static void NamedGroup1Quad(Maker m, Wall wall, ArtSlot slot, float along, float low, float width, float height, float proud) =>
            m.Face(wall, slot, along - width / 2, along + width / 2, low, low + height, proud);

        /// `Maker.Block`, but only its face in the distance, and nothing at all where that would be a speck.
        static void NamedGroup1Block(Maker m, Wall wall, ArtSlot slot, float along, float up, float width, float height, float depth, float proud = 0)
        {
            if (!m.Far) m.Block(wall, slot, along, up, width, height, depth, proud);
            else if (width * height > 1) NamedGroup1Quad(m, wall, slot, along, up - height / 2, width, height, proud + depth);
        }

        static void NamedGroup1Lancet(Maker m, Wall wall, float along, float sill, float spring, float half, ArtSlot surround, float thick = 0.18f, int bars = 0, ArtSlot bar = Sash, float sharp = 1.7f)
        {
            if (!m.Far) ChurchLancet(m, wall, along, sill, spring, half, surround, thick, bars, bar, sharp);
            else NamedGroup1Quad(m, wall, Glass, along, sill, half * 2, spring + half - sill, 0.04f);
        }

        static void NamedGroup1Buttress(Maker m, Wall wall, float along, float width, float depth, params float[] tops)
        {
            if (!m.Far) ChurchButtress(m, wall, along, width, depth, tops);
            else NamedGroup1Quad(m, wall, Brick, along, 0, width, tops[^1], depth * 0.7f);
        }

        /// Glass with a frame, so many lights across and a rail at each height given (0 to 1).
        static void NamedGroup1Glazing(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, int across = 2, params float[] rails)
        {
            NamedGroup1Quad(m, wall, Glass, along, sill, width, height, 0.03f);
            if (m.Far) return;
            const float bar = 0.08f;
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                NamedGroup1Quad(m, wall, frame, along + side * (width - bar), sill, bar, height, 0.05f);
                NamedGroup1Quad(m, wall, frame, along, sill + (side + 0.5f) * (height - bar), width, bar, 0.052f);
            }
            for (var i = 1; i < across; i++) NamedGroup1Quad(m, wall, frame, along - width / 2 + width * i / across, sill, bar * 0.7f, height, 0.054f);
            foreach (var rail in rails) NamedGroup1Quad(m, wall, frame, along, sill + height * rail - bar / 2, width, bar, 0.056f);
        }

        /// A square-headed window with a projecting sill and head.
        static void NamedGroup1Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot surround, ArtSlot frame, int across = 2)
        {
            NamedGroup1Glazing(m, wall, along, sill, width, height, frame, across, 0.5f);
            if (m.Far) return;
            m.Block(wall, surround, along, sill - 0.08f, width + 0.2f, 0.16f, 0.18f);
            NamedGroup1Quad(m, wall, surround, along, sill + height, width + 0.24f, 0.22f, 0.09f);
        }

        /// A window under an arch that rises `rise` above its spring (half the width is a round head), with a
        /// ring of `ring` standing proud and, for a keystone, a block at the top.
        static void NamedGroup1Arch(Maker m, Wall wall, float along, float sill, float spring, float half, float rise, float thick, ArtSlot ring, ArtSlot frame, ArtSlot? key = null, ArtSlot glazing = Glass)
        {
            if (m.Far)
            {
                NamedGroup1Quad(m, wall, glazing, along, sill, half * 2, spring + rise * 0.7f - sill, 0.03f);
                return;
            }
            const int steps = 8;
            Vector3 On(float angle, float wide, float high, float proud) => wall.P(along - Mathf.Cos(angle) * wide, spring + Mathf.Sin(angle) * high, proud);
            m.Panel(glazing, wall.Out, new[] { wall.P(along - half, sill, 0.03f) }
                .Concat(Enumerable.Range(0, steps + 1).Select(i => On(i * Mathf.PI / steps, half, rise, 0.03f)))
                .Append(wall.P(along + half, sill, 0.03f)).ToArray());
            for (var i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI / steps, b = (i + 1) * Mathf.PI / steps;
                m.Panel(ring, wall.Out, On(a, half, rise, 0.11f), On(a, half + thick, rise + thick, 0.11f), On(b, half + thick, rise + thick, 0.11f), On(b, half, rise, 0.11f));
            }
            if (key is { } stone) m.Block(wall, stone, along, spring + rise + thick / 2, thick, thick + 0.14f, 0.16f);
            m.Block(wall, ring, along, sill - 0.08f, half * 2 + thick, 0.16f, 0.18f);
            foreach (var side in new[] { -1f, 1f }) NamedGroup1Quad(m, wall, frame, along + side * (half - 0.04f), sill, 0.08f, spring - sill, 0.05f);
            NamedGroup1Quad(m, wall, frame, along, sill, half * 2, 0.09f, 0.052f);
            NamedGroup1Quad(m, wall, frame, along, spring - 0.04f, half * 2, 0.08f, 0.054f);
            NamedGroup1Quad(m, wall, frame, along, sill + (spring - sill) / 2, half * 2, 0.07f, 0.058f);
            NamedGroup1Quad(m, wall, frame, along, sill, 0.07f, spring + rise - sill - 0.04f, 0.056f);
        }

        /// A row of small blocks under a cornice.
        static void NamedGroup1Teeth(Maker m, Wall wall, ArtSlot slot, float up, float pitch, Vector3 size, float from = 0, float to = -1)
        {
            if (m.Far) return;
            if (to < 0) to = wall.Length;
            var count = Mathf.Max(1, Mathf.FloorToInt((to - from) / pitch));
            for (var i = 0; i < count; i++)
            {
                float a = from + (to - from) * (i + 0.5f) / count - size.x / 2, b = a + size.x, low = up - size.y / 2;
                m.Face(wall, slot, a, b, low, up + size.y / 2, size.z);
                m.Panel(slot, Vector3.down, wall.P(a, low), wall.P(b, low), wall.P(b, low, size.z), wall.P(a, low, size.z));
            }
        }

        /// A flat roof a little below the parapet, and the parapet's inner faces.
        static void NamedGroup1Roof(Maker m, Wall[] walls, Vector2[] outline, ArtSlot roof, ArtSlot inside, float deck, float top)
        {
            // Outlines that turn back on themselves can't be fanned from their middle.
            var ring = outline.Select(p => V(p.x, deck, p.y)).ToArray();
            foreach (var (a, b, c) in NamedGroup1Triangles(outline)) m.Panel(roof, Vector3.up, ring[a], ring[b], ring[c]);
            if (m.Far || top <= deck) return;
            foreach (var wall in walls)
                m.Panel(inside, -wall.Out, wall.P(0, deck), wall.P(wall.Length, deck), wall.P(wall.Length, top), wall.P(0, top));
        }

        /// Ears clipped off a simple outline until only triangles are left.
        static System.Collections.Generic.IEnumerable<(int, int, int)> NamedGroup1Triangles(Vector2[] outline)
        {
            float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            var left = Enumerable.Range(0, outline.Length).ToList();
            var way = Mathf.Sign(Enumerable.Range(0, outline.Length).Sum(i => Cross(Vector2.zero, outline[i], outline[(i + 1) % outline.Length])));
            while (left.Count > 3)
            {
                var ear = Enumerable.Range(0, left.Count).FirstOrDefault(i =>
                {
                    Vector2 a = outline[left[(i + left.Count - 1) % left.Count]], b = outline[left[i]], c = outline[left[(i + 1) % left.Count]];
                    return Cross(a, b, c) * way > 0 && !left.Any(j => outline[j] != a && outline[j] != b && outline[j] != c
                        && Cross(a, b, outline[j]) * way >= 0 && Cross(b, c, outline[j]) * way >= 0 && Cross(c, a, outline[j]) * way >= 0);
                });
                yield return (left[(ear + left.Count - 1) % left.Count], left[ear], left[(ear + 1) % left.Count]);
                left.RemoveAt(ear);
            }
            yield return (left[0], left[1], left[2]);
        }

        /// A disc, or with `inner` a ring, flat on a wall.
        static void NamedGroup1Disc(Maker m, Wall wall, ArtSlot slot, float along, float up, float radius, float proud, float inner = 0)
        {
            var steps = m.Far ? 8 : 16;
            Vector3 On(int i, float r) => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * r, proud);
            if (inner <= 0) m.Panel(slot, wall.Out, Enumerable.Range(0, steps).Select(i => On(i, radius)).ToArray());
            else
                for (var i = 0; i < steps; i++) m.Panel(slot, wall.Out, On(i, inner), On(i, radius), On(i + 1, radius), On(i + 1, inner));
        }

        /// A pyramid roof over a square.
        static void NamedGroup1Pyramid(Maker m, float cx, float cz, float half, float eave, float apex)
        {
            var top = V(cx, apex, cz);
            Vector3[] corners = { V(cx - half, eave, cz - half), V(cx + half, eave, cz - half), V(cx + half, eave, cz + half), V(cx - half, eave, cz + half) };
            for (var i = 0; i < 4; i++)
            {
                var out_ = (corners[i] + corners[(i + 1) % 4]) / 2 - V(cx, eave, cz);
                m.Panel(Slate, out_.normalized * (apex - eave) + Vector3.up * half, corners[i], corners[(i + 1) % 4], top);
            }
        }
    }
}
