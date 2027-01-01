using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the Norfolk-to-Douglass stretch of Massachusetts Avenue is drawn with. Flat quads stand in for
    /// glazing bars: a box costs six times the vertices and reads the same from the street.
    public static partial class LandmarkArt
    {
        /// The outline's walls, each running left to right as seen from outside.
        static Wall[] Group4Walls(Vector2[] outline) => Maker.Round(outline).Select(wall =>
            Vector3.Dot(wall.Along, Vector3.Cross(Vector3.up, -wall.Out)) >= 0 ? wall : new Wall(wall.P(wall.Length, 0), wall.Start, wall.Out)).ToArray();

        /// The wall looking a way that stands furthest that way.
        static Wall Group4Facing(Wall[] walls, Vector3 way) =>
            walls.Where(wall => Vector3.Dot(wall.Out, way) > 0.7f).OrderByDescending(wall => Vector3.Dot(wall.P(wall.Length / 2, 0), way)).First();

        static bool Group4Same(Wall a, Wall b) => (a.Start - b.Start).sqrMagnitude < 0.01f && Vector3.Dot(a.Out, b.Out) > 0.99f;

        static void Group4Quad(Maker m, Wall wall, ArtSlot slot, float along, float low, float width, float height, float proud) =>
            m.Face(wall, slot, along - width / 2, along + width / 2, low, low + height, proud);

        /// Glass with a frame, so many lights across and a meeting rail at each height given (0 to 1).
        static void Group4Glazing(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, int across, params float[] rails)
        {
            Group4Quad(m, wall, Glass, along, sill, width, height, 0.03f);
            if (m.Far) return;
            const float bar = 0.07f;
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                Group4Quad(m, wall, frame, along + side * (width - bar), sill, bar, height, 0.05f);
                Group4Quad(m, wall, frame, along, sill + (side + 0.5f) * (height - bar), width, bar, 0.052f);
            }
            for (var i = 1; i < across; i++) Group4Quad(m, wall, frame, along - width / 2 + width * i / across, sill, bar * 0.7f, height, 0.054f);
            foreach (var rail in rails) Group4Quad(m, wall, frame, along, sill + height * rail - bar / 2, width, bar, 0.056f);
        }

        /// A window with a projecting sill and head.
        static void Group4Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot surround, ArtSlot frame, int across = 1)
        {
            Group4Glazing(m, wall, along, sill, width, height, frame, across, 0.5f);
            if (m.Far) return;
            m.Block(wall, surround, along, sill - 0.08f, width + 0.2f, 0.16f, 0.18f);
            m.Block(wall, surround, along, sill + height + 0.11f, width + 0.24f, 0.22f, 0.12f);
        }

        /// A round-headed window under a ring standing proud of the wall.
        static void Group4Arch(Maker m, Wall wall, float along, float sill, float spring, float half, float thick, ArtSlot ring, ArtSlot frame)
        {
            var steps = m.Far ? 4 : 10;
            Vector3 On(float angle, float radius, float proud) => wall.P(along - Mathf.Cos(angle) * radius, spring + Mathf.Sin(angle) * radius, proud);
            m.Panel(Glass, wall.Out, new[] { wall.P(along - half, sill, 0.03f) }
                .Concat(Enumerable.Range(0, steps + 1).Select(i => On(i * Mathf.PI / steps, half, 0.03f)))
                .Append(wall.P(along + half, sill, 0.03f)).ToArray());
            for (var i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI / steps, b = (i + 1) * Mathf.PI / steps;
                m.Panel(ring, wall.Out, On(a, half, 0.12f), On(a, half + thick, 0.12f), On(b, half + thick, 0.12f), On(b, half, 0.12f));
                if (m.Far) continue;
                var out_ = wall.Along * -Mathf.Cos((a + b) / 2) + Vector3.up * Mathf.Sin((a + b) / 2);
                m.Panel(ring, out_, On(a, half + thick, 0), On(b, half + thick, 0), On(b, half + thick, 0.12f), On(a, half + thick, 0.12f));
                m.Panel(ring, -out_, On(a, half, 0), On(b, half, 0), On(b, half, 0.12f), On(a, half, 0.12f));
            }
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, ring, along + side * (half + thick / 2), (sill + spring) / 2, thick, spring - sill, 0.14f);
                Group4Quad(m, wall, frame, along + side * (half - 0.035f), sill, 0.07f, spring - sill, 0.05f);
            }
            m.Block(wall, ring, along, sill - 0.08f, (half + thick) * 2, 0.16f, 0.2f);
            Group4Quad(m, wall, frame, along, sill, half * 2, 0.08f, 0.052f);
            Group4Quad(m, wall, frame, along, spring - 0.04f, half * 2, 0.08f, 0.054f);
            Group4Quad(m, wall, frame, along, sill, 0.06f, spring + half - sill - 0.03f, 0.056f);
        }

        /// A row of small blocks under a cornice.
        static void Group4Teeth(Maker m, Wall wall, ArtSlot slot, float up, float pitch, Vector3 size)
        {
            if (m.Far) return;
            var count = Mathf.Max(1, Mathf.FloorToInt(wall.Length / pitch));
            for (var i = 0; i < count; i++) m.Block(wall, slot, wall.Length * (i + 0.5f) / count, up, size.x, size.y, size.z);
        }

        /// A flat roof a little below the parapet, and the parapet's inner faces.
        static void Group4Roof(Maker m, Wall[] walls, ArtSlot roof, ArtSlot inside, float deck, float top)
        {
            m.Shape.Cap(walls.Select(wall => wall.Start + Vector3.up * deck).ToArray(), Vector3.up, roof);
            if (m.Far) return;
            foreach (var wall in walls)
                m.Panel(inside, -wall.Out, wall.P(0, deck), wall.P(wall.Length, deck), wall.P(wall.Length, top), wall.P(0, top));
        }
    }
}
