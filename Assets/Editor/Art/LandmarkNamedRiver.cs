using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Shared by the buildings by River Street and Green Street.
    public static partial class LandmarkArt
    {
        /// The points of a pointed head from its left springing to its right, `out_` outside the opening.
        static Vector3[] NamedRiverHead(Maker m, Wall wall, float along, float spring, float half, float sharp, float out_, float proud)
        {
            var steps = m.Far ? 2 : 4;
            var radius = half * sharp;
            var centre = radius - half;
            var top = Mathf.Acos(-centre / (radius + out_));
            var left = Enumerable.Range(0, steps + 1).Select(i =>
            {
                var angle = Mathf.Lerp(Mathf.PI, top, i / (float)steps);
                return new Vector2(centre + Mathf.Cos(angle) * (radius + out_), Mathf.Sin(angle) * (radius + out_));
            }).ToArray();
            return left.Concat(left.Reverse().Skip(1).Select(p => new Vector2(-p.x, p.y))).Select(p => wall.P(along + p.x, spring + p.y, proud)).ToArray();
        }

        static void NamedRiverFill(Maker m, Wall wall, ArtSlot slot, float along, float sill, float spring, float half, float sharp, float proud) =>
            m.Panel(slot, wall.Out, new[] { wall.P(along - half, sill, proud) }.Concat(NamedRiverHead(m, wall, along, spring, half, sharp, 0, proud)).Append(wall.P(along + half, sill, proud)).ToArray());

        static void NamedRiverHood(Maker m, Wall wall, ArtSlot slot, float along, float spring, float half, float sharp, float thick, float proud)
        {
            Vector3[] inner = NamedRiverHead(m, wall, along, spring, half, sharp, 0, proud), outer = NamedRiverHead(m, wall, along, spring, half, sharp, thick, proud);
            var middle = wall.P(along, spring, proud);
            var back = wall.Out * proud;
            for (var i = 0; i + 1 < inner.Length; i++)
            {
                m.Panel(slot, wall.Out, inner[i], outer[i], outer[i + 1], inner[i + 1]);
                if (!m.Far) m.Panel(slot, (outer[i] + outer[i + 1]) / 2 - middle, outer[i], outer[i + 1], outer[i + 1] - back, outer[i] - back);
            }
        }

        /// A pointed window: pane, hood, jambs, sill and leading. Far off it is only the pane.
        static void NamedRiverLancet(Maker m, Wall wall, float along, float sill, float spring, float half, ArtSlot surround, float thick = 0.16f, bool mullion = false, float sharp = 1.5f, ArtSlot glazing = Glass)
        {
            NamedRiverFill(m, wall, glazing, along, sill, spring, half, sharp, 0.04f);
            if (m.Far) return;
            NamedRiverHood(m, wall, surround, along, spring, half, sharp, thick, 0.16f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, surround, along + side * (half + thick / 2), (sill + spring) / 2, thick, spring - sill, 0.14f);
            m.Block(wall, Brownstone, along, sill - 0.1f, half * 2 + thick * 2 + 0.06f, 0.2f, 0.24f);
            void Bar(float x0, float x1, float low, float high) => m.Face(wall, Sash, x0, x1, low, high, 0.06f);
            Bar(along - half, along + half, spring - 0.05f, spring + 0.05f);
            if (spring - sill > 2.2f) Bar(along - half, along + half, (sill + spring) / 2 - 0.05f, (sill + spring) / 2 + 0.05f);
            if (mullion) Bar(along - 0.05f, along + 0.05f, sill, spring + half * 0.8f);
        }

        /// A disc, or a ring of one slot between two radii, on a wall.
        static void NamedRiverDisc(Maker m, Wall wall, ArtSlot slot, float along, float up, float radius, float proud, int steps, float inner = 0)
        {
            Vector3 P(int i, float r) => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * r, proud);
            if (inner <= 0) m.Panel(slot, wall.Out, Enumerable.Range(0, steps).Select(i => P(i, radius)).ToArray());
            else
                for (var i = 0; i < steps; i++) m.Panel(slot, wall.Out, P(i, inner), P(i, radius), P(i + 1, radius), P(i + 1, inner));
        }

        /// A punched window as flat faces: a surround, the pane and a meeting rail. Far off it is only the pane.
        static void NamedRiverPane(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, float edge = 0.1f, ArtSlot glazing = Glass)
        {
            if (!m.Far && edge > 0) m.Face(wall, frame, along - width / 2 - edge, along + width / 2 + edge, sill - edge, sill + height + edge, 0.025f);
            m.Face(wall, glazing, along - width / 2, along + width / 2, sill, sill + height, 0.05f);
            if (!m.Far && edge > 0) m.Face(wall, frame, along - width / 2, along + width / 2, sill + height * 0.55f - 0.04f, sill + height * 0.55f + 0.04f, 0.07f);
        }

        /// A flat roof over an outline of any shape.
        static void NamedRiverRoof(Maker m, ArtSlot slot, Vector2[] outline, float up)
        {
            // Cut ear by ear, as the outlines are not all convex.
            var left = outline.ToList();
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var way = Mathf.Sign(left.Select((p, i) => p.x * left[(i + 1) % left.Count].y - left[(i + 1) % left.Count].x * p.y).Sum());
            for (var guard = 0; left.Count > 2 && guard < 200; guard++)
                for (var i = 0; i < left.Count; i++)
                {
                    Vector2 a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Turn(a, b, c) * way < 0) continue;
                    if (left.Any(p => p != a && p != b && p != c && Turn(a, b, p) * way >= 0 && Turn(b, c, p) * way >= 0 && Turn(c, a, p) * way >= 0)) continue;
                    m.Panel(slot, Vector3.up, V(a.x, up, a.y), V(b.x, up, b.y), V(c.x, up, c.y));
                    left.RemoveAt(i);
                    break;
                }
        }
    }
}
