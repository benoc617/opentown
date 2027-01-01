using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Helpers shared by the second set of corner buildings. Walls run left to right as seen from outside.
    public static partial class LandmarkArt
    {
        static Wall CornerBLine(Vector3 from, Vector3 to) => new(from, to, Vector3.Cross(Vector3.up, to - from));

        static Wall CornerBEdge(Vector2[] outline, int i)
        {
            var wall = Maker.Round(outline)[i];
            var end = wall.P(wall.Length, 0);
            return Vector3.Dot(wall.Along, Vector3.Cross(wall.Out, Vector3.up)) > 0 ? wall : new Wall(end, wall.Start, wall.Out);
        }

        /// Any flat shape on a wall, as (along, up) points; boards need UVs in bays and storeys.
        static void CornerBShape(Maker m, Wall wall, ArtSlot slot, float proud, params (float along, float up)[] ring)
        {
            var points = ring.Select(p => wall.P(p.along, p.up, proud)).ToArray();
            if (slot == Siding) m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), slot, wall.Out, points);
            else m.Panel(slot, wall.Out, points);
        }

        static void CornerBFill(Maker m, Wall wall, ArtSlot slot, float from, float to, float low, float high, float proud = 0) =>
            CornerBShape(m, wall, slot, proud, (from, low), (to, low), (to, high), (from, high));

        /// A window: glass, and close to, its frame and meeting rail, a sill and a head.
        static void CornerBWindow(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, ArtSlot stone, int lights = 1, float head = 0.22f, bool stiles = true)
        {
            CornerBFill(m, wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.03f);
            if (m.Far) return;
            m.Block(wall, frame, along, sill + height * 0.52f, width, 0.07f, 0.05f, 0.02f);
            if (stiles)
            {
                foreach (var side in new[] { -0.5f, 0.5f }) m.Block(wall, frame, along + side * (width - 0.06f), sill + height / 2, 0.08f, height, 0.07f, 0.02f);
                m.Block(wall, frame, along, sill + height - 0.04f, width, 0.08f, 0.07f, 0.02f);
            }
            for (var i = 1; i < lights; i++) m.Block(wall, frame, along - width / 2 + width * i / lights, sill + height / 2, 0.09f, height, 0.07f, 0.02f);
            m.Block(wall, stone, along, sill - 0.07f, width + 0.18f, 0.14f, 0.16f);
            if (head > 0) m.Block(wall, stone, along, sill + height + head / 2, width + 0.2f, head, 0.1f);
        }

        /// Glazing on a low riser, divided by upright bars under a transom.
        static void CornerBShop(Maker m, Wall wall, float from, float to, float foot, float head, ArtSlot frame, float pane = 1.1f, ArtSlot glazing = Glass)
        {
            CornerBFill(m, wall, glazing, from, to, foot, head, 0.04f);
            if (foot > 0.05f) CornerBFill(m, wall, frame, from, to, 0, foot, 0.05f);
            if (m.Far) return;
            var count = Mathf.Max(1, Mathf.RoundToInt((to - from) / pane));
            for (var i = 0; i <= count; i++) m.Block(wall, frame, Mathf.Lerp(from, to, i / (float)count), (foot + head) / 2, 0.08f, head - foot, 0.08f, 0.03f);
            foreach (var up in new[] { foot, head - 0.65f, head }) m.Block(wall, frame, (from + to) / 2, up, to - from, 0.08f, 0.1f, 0.03f);
        }

        static void CornerBDoor(Maker m, Wall wall, float along, float foot, float width, ArtSlot leaf, ArtSlot frame)
        {
            CornerBFill(m, wall, leaf, along - width / 2, along + width / 2, foot, foot + 2.4f, 0.08f);
            CornerBFill(m, wall, Glass, along - width / 2 + 0.18f, along + width / 2 - 0.18f, foot + 0.9f, foot + 2.2f, 0.09f);
            if (m.Far) return;
            foreach (var side in new[] { -0.5f, 0.5f }) m.Block(wall, frame, along + side * (width + 0.08f), foot + 1.25f, 0.1f, 2.5f, 0.12f, 0.03f);
            m.Block(wall, frame, along, foot + 2.48f, width + 0.26f, 0.14f, 0.14f, 0.03f);
        }

        /// A sloped cloth awning with its valance and ends.
        static void CornerBAwning(Maker m, Wall wall, ArtSlot slot, float from, float to, float top, float drop, float reach)
        {
            var low = top - drop;
            m.Panel(slot, Vector3.up + wall.Out, wall.P(from, top, 0.05f), wall.P(to, top, 0.05f), wall.P(to, low, reach), wall.P(from, low, reach));
            m.Panel(slot, wall.Out, wall.P(from, low - 0.25f, reach), wall.P(to, low - 0.25f, reach), wall.P(to, low, reach), wall.P(from, low, reach));
            m.Panel(Dark, Vector3.down, wall.P(from, low - 0.02f, 0.05f), wall.P(to, low - 0.02f, 0.05f), wall.P(to, low - 0.02f, reach - 0.02f), wall.P(from, low - 0.02f, reach - 0.02f));
            foreach (var (at, side) in new[] { (from, -1f), (to, 1f) })
                m.Panel(slot, wall.Along * side, wall.P(at, top, 0.05f), wall.P(at, low, reach), wall.P(at, low, 0.05f));
        }

        /// The facets of a round bay, turned so far either side of the way it looks.
        static Wall[] CornerBArc(Vector3 middle, float radius, Vector3 look, float half, int facets)
        {
            Vector3 P(int i) => middle + Quaternion.Euler(0, Mathf.Lerp(half, -half, i / (float)facets), 0) * look.normalized * radius;
            return Enumerable.Range(0, facets).Select(i => CornerBLine(P(i), P(i + 1))).ToArray();
        }

        static void CornerBCap(Maker m, ArtSlot slot, float height, params Vector3[] ring) =>
            m.Shape.Cap(ring.Select(p => V(p.x, height, p.z)).ToArray(), Vector3.up, slot);

        static Vector3[] CornerBRing(Vector2[] outline) => outline.Select(p => V(p.x, 0, p.y)).ToArray();

        /// A closed ring of corners moved outward by so much (inward when negative), mitred.
        static Vector3[] CornerBGrow(Vector3[] ring, float by)
        {
            var n = ring.Length;
            var sign = Mathf.Sign(Enumerable.Range(0, n).Sum(i => ring[i].x * ring[(i + 1) % n].z - ring[(i + 1) % n].x * ring[i].z));
            Vector3 Out(int i) { var d = (ring[(i + 1) % n] - ring[i]).normalized; return V(d.z, 0, -d.x) * sign; }
            return ring.Select((p, i) =>
            {
                Vector3 a = Out((i + n - 1) % n), b = Out(i);
                return p + (a + b) * (by / Mathf.Max(0.3f, 1 + Vector3.Dot(a, b)));
            }).ToArray();
        }

        /// A mansard's steep sides, leaning in over a footprint, and its flat top.
        static void CornerBMansard(Maker m, Vector3[] ring, float low, float high, float lean)
        {
            Vector3[] foot = CornerBGrow(ring, 0.15f), crown = CornerBGrow(ring, -lean);
            for (var i = 0; i < ring.Length; i++)
            {
                var j = (i + 1) % ring.Length;
                var out_ = (foot[i] + foot[j]) / 2 - (crown[i] + crown[j]) / 2;
                m.Panel(Slate, out_ + Vector3.up * 0.4f, foot[i] + Vector3.up * low, foot[j] + Vector3.up * low, crown[j] + Vector3.up * high, crown[i] + Vector3.up * high);
                if (!m.Far) m.Shape.Tube(0.08f, White, 4, crown[i] + Vector3.up * high, crown[j] + Vector3.up * high);
            }
            CornerBCap(m, Dark, high, crown);
        }
    }
}
