using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Shared by the middle-of-the-square buildings on Massachusetts Avenue.
    public static partial class LandmarkArt
    {
        /// The edge of an outline from one of its points to the next, running left to right as seen from outside.
        static Wall Group2Edge(Vector2[] outline, int edge)
        {
            var wall = Maker.Round(outline)[edge];
            var end = wall.Start + wall.Along * wall.Length;
            return Vector3.Dot(wall.Along, Vector3.Cross(wall.Out, Vector3.up)) > 0 ? wall : new Wall(end, wall.Start, wall.Out);
        }

        /// A flat roof over a ring that can all be seen from its middle.
        static void Group2Roof(Maker m, ArtSlot slot, float up, params Vector2[] ring) =>
            m.Shape.Cap(ring.Select(p => V(p.x, up, p.y)).ToArray(), Vector3.up, slot);

        static void Group2Band(Maker m, Wall wall, ArtSlot slot, float low, float high, float depth) =>
            m.Band(wall, slot, (low + high) / 2, high - low, depth);

        /// A square-headed window: pane, frame, sill, head and a meeting rail.
        static void Group2Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, ArtSlot sash, bool mullion = false)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.03f);
            if (m.Far) return;
            m.Block(wall, frame, along, sill - 0.08f, width + 0.22f, 0.16f, 0.18f);
            m.Block(wall, frame, along, sill + height + 0.1f, width + 0.22f, 0.2f, 0.13f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, sash, along + side * width / 2, sill + height / 2, 0.08f, height, 0.1f);
            m.Face(wall, sash, along - width / 2, along + width / 2, sill + height * 0.52f - 0.04f, sill + height * 0.52f + 0.04f, 0.05f);
            if (mullion) m.Face(wall, sash, along - 0.03f, along + 0.03f, sill, sill + height, 0.052f);
        }

        /// A window under a shallow arch, with the arch's ring standing proud in the surround's material.
        static void Group2Segmental(Maker m, Wall wall, float along, float sill, float spring, float half, float rise, ArtSlot surround, float thick, ArtSlot sash)
        {
            var radius = (half * half + rise * rise) / (2 * rise);
            var sweep = Mathf.Asin(half / radius);
            var steps = m.Far ? 2 : 6;
            Vector3 P(int i, float grow, float proud)
            {
                var angle = Mathf.Lerp(-sweep, sweep, i / (float)steps);
                return wall.P(along + Mathf.Sin(angle) * (radius + grow), spring + rise - radius + Mathf.Cos(angle) * (radius + grow), proud);
            }
            m.Panel(Glass, wall.Out, new[] { wall.P(along - half, sill, 0.03f) }.Concat(Enumerable.Range(0, steps + 1).Select(i => P(i, 0, 0.03f))).Append(wall.P(along + half, sill, 0.03f)).ToArray());
            for (var i = 0; i < steps; i++)
            {
                m.Panel(surround, wall.Out, P(i, 0, 0.12f), P(i, thick, 0.12f), P(i + 1, thick, 0.12f), P(i + 1, 0, 0.12f));
                if (!m.Far) m.Panel(surround, Vector3.up, P(i, thick, 0), P(i + 1, thick, 0), P(i + 1, thick, 0.12f), P(i, thick, 0.12f));
            }
            if (m.Far) return;
            m.Block(wall, surround, along, sill - 0.08f, half * 2 + 0.24f, 0.16f, 0.18f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, surround, along + side * (half + thick / 2), (sill + spring) / 2, thick, spring - sill, 0.12f);
                m.Face(wall, sash, along + side * half - (side > 0 ? 0.07f : 0), along + side * half + (side < 0 ? 0.07f : 0), sill, spring, 0.05f);
            }
            foreach (var up in new[] { (sill + spring) / 2, spring }) m.Face(wall, sash, along - half, along + half, up - 0.035f, up + 0.035f, 0.052f);
            m.Face(wall, sash, along - 0.03f, along + 0.03f, sill, spring + rise, 0.054f);
        }

        /// Shop glazing between two distances: a stall riser, posts, a transom bar and perhaps a door.
        static void Group2Shop(Maker m, Wall wall, float from, float to, float head, ArtSlot frame, int lights, int door = -1)
        {
            m.Face(wall, Glass, from, to, 0.05f, head, 0.03f);
            if (m.Far) return;
            var wide = (to - from) / lights;
            for (var i = 0; i < lights; i++)
                if (i != door) m.Block(wall, frame, from + wide * (i + 0.5f), 0.28f, wide, 0.5f, 0.1f);
            for (var i = 0; i <= lights; i++) m.Block(wall, frame, from + wide * i, head / 2, 0.08f, head, 0.08f);
            m.Block(wall, frame, (from + to) / 2, head - 0.75f, to - from, 0.08f, 0.08f);
            m.Block(wall, frame, (from + to) / 2, head - 0.04f, to - from, 0.1f, 0.12f);
            if (door < 0) return;
            var middle = from + wide * (door + 0.5f);
            m.Face(wall, frame, middle - 0.03f, middle + 0.03f, 0.05f, head - 0.75f, 0.05f);
            m.Face(wall, frame, middle - wide / 2, middle + wide / 2, 0.05f, 0.18f, 0.05f);
        }
    }
}
