using System.Collections.Generic;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the western half of the mill complex shares: windows, cornices, square towers and flat roofs.
    public static partial class LandmarkArt
    {
        static Vector3 GroupCPoint(Vector2 at, float up) => V(at.x, up, at.y);

        /// A window with a segmental head (rise 0 for a square one) in a dark sash, on a stone sill.
        static void GroupCWindow(Maker m, Wall wall, float along, float sill, float head, float half, float rise, int columns, int rows, float proud = 0.04f)
        {
            if (m.Far) return;
            var spring = head - rise;
            var curve = rise > 0
                ? new[] { (-half, spring), (-half / 2, spring + rise * 0.75f), (0f, head), (half / 2, spring + rise * 0.75f), (half, spring) }
                : new[] { (-half, head), (half, head) };
            var ring = new List<Vector3> { wall.P(along - half, sill, proud) };
            foreach (var (x, y) in curve) ring.Add(wall.P(along + x, y, proud));
            ring.Add(wall.P(along + half, sill, proud));
            m.Panel(Glass, wall.Out, ring.ToArray());
            if (rise > 0)
                for (var i = 0; i + 1 < curve.Length; i++)
                {
                    var ((x0, y0), (x1, y1)) = (curve[i], curve[i + 1]);
                    m.Panel(Accent, wall.Out, wall.P(along + x0, y0, proud + 0.04f), wall.P(along + x0, y0 + 0.34f, proud + 0.04f), wall.P(along + x1, y1 + 0.34f, proud + 0.04f), wall.P(along + x1, y1, proud + 0.04f));
                }
            m.Face(wall, Stone, along - half - 0.08f, along + half + 0.08f, sill - 0.2f, sill, proud + 0.1f);
            m.Panel(Stone, Vector3.up, wall.P(along - half - 0.08f, sill, 0), wall.P(along + half + 0.08f, sill, 0), wall.P(along + half + 0.08f, sill, proud + 0.1f), wall.P(along - half - 0.08f, sill, proud + 0.1f));
            for (var i = 0; i <= columns; i++)
            {
                var at = along - half + 0.025f + (half * 2 - 0.05f) * i / columns;
                m.Face(wall, Sash, at - 0.025f, at + 0.025f, sill, spring, proud + 0.02f);
            }
            for (var i = 1; i <= rows; i++)
            {
                var up = sill + (spring - sill) * i / rows;
                m.Face(wall, Sash, along - half, along + half, up - 0.04f, up + 0.04f, proud + 0.025f);
            }
        }

        /// A dark cornice over a course of brick teeth.
        static void GroupCCornice(Maker m, Wall wall, float top)
        {
            if (m.Far)
            {
                m.Face(wall, Trim, 0, wall.Length, top - 0.4f, top, 0.2f);
                return;
            }
            m.Block(wall, Trim, wall.Length / 2, top - 0.2f, wall.Length + 0.3f, 0.4f, 0.4f);
            m.Face(wall, Accent, 0, wall.Length, top - 0.62f, top - 0.4f, 0.14f);
            for (var at = 0.15f; at + 0.22f < wall.Length; at += 0.48f) m.Face(wall, Accent, at, at + 0.22f, top - 0.92f, top - 0.62f, 0.12f);
        }

        /// The four faces of a square tower set along the building's own lines; the first looks along `front`.
        static Wall[] GroupCTower(Vector2 middle, Vector2 front, float half)
        {
            front.Normalize();
            var side = new Vector2(-front.y, front.x);
            var walls = new Wall[4];
            var looks = new[] { front, side, -front, -side };
            for (var i = 0; i < 4; i++)
            {
                var along = new Vector2(-looks[i].y, looks[i].x);
                var face = middle + looks[i] * half;
                walls[i] = new Wall(GroupCPoint(face - along * half, 0), GroupCPoint(face + along * half, 0), V(looks[i].x, 0, looks[i].y));
            }
            return walls;
        }

        /// A green pyramid cap over a tower's four faces.
        static void GroupCCap(Maker m, Wall[] walls, float eave, float rise)
        {
            var middle = Vector3.zero;
            foreach (var wall in walls) middle += wall.P(wall.Length / 2, eave) / 4;
            var top = middle + Vector3.up * rise;
            foreach (var wall in walls)
            {
                Vector3 a = wall.P(-0.45f, eave, 0.45f), b = wall.P(wall.Length + 0.45f, eave, 0.45f);
                m.Panel(Metal, wall.Out * rise + Vector3.up * wall.Length / 2, a, b, top);
                if (!m.Far) m.Shape.Tube(0.06f, Metal, 4, a, top);
            }
            if (!m.Far) m.Shape.Tube(0.04f, Dark, 4, top - Vector3.up * 0.1f, top + Vector3.up * 1.2f);
        }

        /// A flat roof over an outline of any shape, clipped off ear by ear.
        static void GroupCRoof(Maker m, ArtSlot slot, Vector2[] outline, float up)
        {
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var left = new List<Vector2>(outline);
            var turn = 0f;
            for (var i = 0; i < left.Count; i++) turn += Cross(Vector2.zero, left[i], left[(i + 1) % left.Count]);
            while (left.Count > 2)
            {
                var clipped = false;
                for (var i = 0; i < left.Count && !clipped; i++)
                {
                    Vector2 a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Cross(a, b, c) * turn <= 0) continue;
                    if (left.Exists(p => p != a && p != b && p != c && Cross(a, b, p) * turn >= 0 && Cross(b, c, p) * turn >= 0 && Cross(c, a, p) * turn >= 0)) continue;
                    m.Panel(slot, Vector3.up, GroupCPoint(a, up), GroupCPoint(b, up), GroupCPoint(c, up));
                    left.RemoveAt(i);
                    clipped = true;
                }
                if (!clipped) break;
            }
        }
    }
}
