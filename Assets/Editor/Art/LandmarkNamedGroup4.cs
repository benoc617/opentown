using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the Kendall-end and institute buildings are drawn with. Big blocks have hundreds of windows, so
    /// frames and glazing bars are flat quads, at a sixth of a box's vertices.
    public static partial class LandmarkArt
    {
        /// The outline's walls, each running left to right as seen from outside, in the outline's own order.
        static Wall[] NamedGroup4Walls(params Vector2[] outline) => Maker.Round(outline).Select(wall =>
            Vector3.Dot(wall.Along, Vector3.Cross(Vector3.up, -wall.Out)) >= 0 ? wall : new Wall(wall.P(wall.Length, 0), wall.Start, wall.Out)).ToArray();

        static void NamedGroup4Quad(Maker m, Wall wall, ArtSlot slot, float along, float low, float width, float height, float proud) =>
            m.Face(wall, slot, along - width / 2, along + width / 2, low, low + height, proud);

        /// Glass in a flat frame with so many lights across and a bar at each height given (0 to 1).
        static void NamedGroup4Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, int across, params float[] rails)
        {
            NamedGroup4Quad(m, wall, Glass, along, sill, width, height, 0.03f);
            if (m.Far) return;
            const float bar = 0.07f;
            NamedGroup4Quad(m, wall, frame, along, sill, width, bar, 0.052f);
            NamedGroup4Quad(m, wall, frame, along, sill + height - bar, width, bar, 0.052f);
            for (var i = 0; i <= across; i++)
                NamedGroup4Quad(m, wall, frame, along + (width - bar) * ((float)i / across - 0.5f), sill, bar, height, 0.05f);
            foreach (var rail in rails) NamedGroup4Quad(m, wall, frame, along, sill + height * rail - bar / 2, width, bar * 0.7f, 0.056f);
        }

        /// A window with a projecting sill, and a head if it has a stone for one.
        static void NamedGroup4Silled(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot stone, ArtSlot frame, int across, bool head = false)
        {
            NamedGroup4Window(m, wall, along, sill, width, height, frame, across, 0.5f);
            if (m.Far) return;
            m.Block(wall, stone, along, sill - 0.08f, width + 0.2f, 0.16f, 0.18f);
            if (head) m.Block(wall, stone, along, sill + height + 0.14f, width + 0.24f, 0.28f, 0.12f);
        }

        /// The middles of so many equal bays between two distances along a wall.
        static IEnumerable<float> NamedGroup4Bays(float from, float to, int count) =>
            Enumerable.Range(0, count).Select(i => Mathf.Lerp(from, to, (i + 0.5f) / count));

        /// A band or pier, which at a distance is only a flat strip: a sixth of the vertices.
        static void NamedGroup4Band(Maker m, Wall wall, ArtSlot slot, float up, float height, float depth)
        {
            if (m.Far) m.Face(wall, slot, 0, wall.Length, up - height / 2, up + height / 2, depth);
            else m.Band(wall, slot, up, height, depth);
        }

        static void NamedGroup4Pier(Maker m, Wall wall, ArtSlot slot, float along, float low, float high, float width, float depth)
        {
            if (m.Far) NamedGroup4Quad(m, wall, slot, along, low, width, high - low, depth);
            else m.Block(wall, slot, along, (low + high) / 2, width, high - low, depth);
        }

        static void NamedGroup4Walled(Maker m, Wall wall, ArtSlot slot, float low, float high) => m.Face(wall, slot, 0, wall.Length, low, high);

        /// The parapet's inner face and coping, so the roof isn't open when seen from above.
        static void NamedGroup4Parapet(Maker m, Wall[] walls, ArtSlot inside, ArtSlot coping, float deck, float top)
        {
            foreach (var wall in walls)
            {
                m.Panel(inside, -wall.Out, wall.P(0, deck, -0.25f), wall.P(wall.Length, deck, -0.25f), wall.P(wall.Length, top, -0.25f), wall.P(0, top, -0.25f));
                if (!m.Far) m.Block(wall, coping, wall.Length / 2, top, wall.Length + 0.1f, 0.22f, 0.4f, -0.26f);
            }
        }

        /// A flat roof over any outline that doesn't cross itself, by cutting off one ear at a time.
        static void NamedGroup4Roof(Maker m, Vector2[] outline, float height, ArtSlot slot)
        {
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var ring = outline.ToList();
            if (ring.Select((p, i) => p.x * ring[(i + 1) % ring.Count].y - ring[(i + 1) % ring.Count].x * p.y).Sum() < 0) ring.Reverse();
            while (ring.Count > 2)
            {
                var n = ring.Count;
                var ear = Enumerable.Range(0, n).FirstOrDefault(i =>
                {
                    Vector2 a = ring[(i + n - 1) % n], b = ring[i], c = ring[(i + 1) % n];
                    return Turn(a, b, c) > 0 && !ring.Any(p => p != a && p != b && p != c && Turn(a, b, p) >= 0 && Turn(b, c, p) >= 0 && Turn(c, a, p) >= 0);
                });
                m.Panel(slot, Vector3.up, new[] { ring[(ear + n - 1) % n], ring[ear], ring[(ear + 1) % n] }.Select(p => V(p.x, height, p.y)).ToArray());
                ring.RemoveAt(ear);
            }
        }
    }
}
