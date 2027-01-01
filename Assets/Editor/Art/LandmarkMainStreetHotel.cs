using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 907 Main: the hotel and ice cream shop at Main and Columbia. Brownstone is its buff sills and lintels,
    /// Accent the ice cream shop's paler paint, Paint the beige box on the roof.
    public static partial class LandmarkArt
    {
        // Real metres. The brick floors run from Fascia to Eave, the mansard from there to Terrace.
        const float HotelFascia = 4.2f, HotelEave = 11.95f, HotelTerrace = 15, HotelSlopeFoot = 0.1f, HotelSlopeHead = -0.75f;
        const float HotelOrielHalf = 1.2f;

        static void MainStreetHotel(Maker m, Vector2[] outline)
        {
            var v = outline.Select(p => V(p.x, 0, p.y)).ToArray();
            // The outline's corner is a metre of chamfer; the bow starts this far back along each front.
            const float Back = 2;
            Vector3 a = v[1] + (v[0] - v[1]).normalized * Back, b = v[2] + (v[3] - v[2]).normalized * Back;
            // Stops just short of the outline's own corner, so the bow stays gentle.
            var chord = b - a;
            var sag = Vector3.Dot(v[2] - a, HotelOutward(a, b)) - 0.35f;
            var radius = (chord.sqrMagnitude / 4 + sag * sag) / (2 * sag);
            var centre = (a + b) / 2 - HotelOutward(a, b) * (radius - sag);
            var half = Mathf.Asin(chord.magnitude / 2 / radius);
            Vector3[] Bow(int steps) => Enumerable.Range(0, steps + 1).Select(i =>
            {
                var angle = Mathf.Lerp(-half, half, i / (float)steps);
                return centre + (HotelOutward(a, b) * Mathf.Cos(angle) + chord.normalized * Mathf.Sin(angle)) * radius;
            }).ToArray();

            // The street fronts as one line, from the east end round the corner to the far end on Columbia Street.
            var front = new[] { v[0] }.Concat(Bow(m.Far ? 3 : 10)).Append(v[3]).ToArray();
            var main = new Wall(a, v[0], HotelOutward(v[0], a));
            var columbia = new Wall(b, v[3], HotelOutward(b, v[3]));

            for (var i = 0; i + 1 < front.Length; i++)
            {
                var wall = new Wall(front[i], front[i + 1], HotelOutward(front[i], front[i + 1]));
                m.Face(wall, Brick, 0, wall.Length, HotelFascia, HotelEave);
            }

            HotelGround(m, main, columbia, Bow(3));
            HotelCornices(m, front);
            HotelSweep(m, front, Slate, HotelSlopeFoot, HotelEave, HotelSlopeHead, HotelTerrace - 0.15f);

            // Oriels at both ends of each front and one between, with sash windows in the brick.
            foreach (var at in new[] { 1.35f, 10, main.Length - 1.35f }) HotelOriel(m, main, at);
            foreach (var at in new[] { 1.35f, 8.75f, columbia.Length - 1.35f }) HotelOriel(m, columbia, at);
            foreach (var (wall, places, width) in new[] { (main, new[] { 4.6f, 6.9f, 13.2f, 15.5f }, 1.05f), (columbia, new[] { 4.25f, 5.85f, 11.65f, 13.25f }, 0.92f) })
                foreach (var at in places)
                {
                    HotelSash(m, wall, at, 5, width, 2.35f, 2);
                    HotelSash(m, wall, at, 8.4f, width, 2.25f, 2);
                    HotelDormer(m, wall, at, width);
                }

            var bow = Bow(2);
            var crown = new Wall(bow[1] - chord.normalized, bow[1] + chord.normalized, HotelOutward(a, b));
            HotelSash(m, crown, 1, 5, 1.2f, 2.5f, 3);
            HotelSash(m, crown, 1, 8.4f, 1.2f, 2.4f, 3);
            HotelDormer(m, crown, 1, 1.2f);

            // A blank board hung between the first two windows.
            m.Block(main, Dark, 5.75f, 5.6f, 0.08f, 0.7f, 0.5f, 0.05f);

            HotelBackWalls(m, v);
            HotelRoof(m, front, v, main, columbia);
        }

        /// Outward of a stretch of the front line, walked from the east end to Columbia Street.
        static Vector3 HotelOutward(Vector3 from, Vector3 to) => V(from.z - to.z, 0, to.x - from.x).normalized;

        /// The front line moved out by so much, mitred where it turns.
        static Vector3[] HotelOffset(Vector3[] path, float by) => path.Select((point, i) =>
        {
            var before = HotelOutward(path[Mathf.Max(0, i - 1)], path[Mathf.Max(1, i)]);
            var after = HotelOutward(path[Mathf.Min(path.Length - 2, i)], path[Mathf.Min(path.Length - 1, i + 1)]);
            return point + (before + after) * (by / (1 + Vector3.Dot(before, after)));
        }).ToArray();

        /// A surface the length of the front line, from one offset and height to another.
        static void HotelSweep(Maker m, Vector3[] path, ArtSlot slot, float out0, float y0, float out1, float y1)
        {
            Vector3[] low = HotelOffset(path, out0), high = HotelOffset(path, out1);
            for (var i = 0; i + 1 < path.Length; i++)
            {
                var normal = HotelOutward(path[i], path[i + 1]) * (y1 - y0) + Vector3.up * (out0 - out1);
                m.Panel(slot, normal, low[i] + Vector3.up * y0, low[i + 1] + Vector3.up * y0, high[i + 1] + Vector3.up * y1, high[i] + Vector3.up * y1);
            }
        }

        /// A moulding standing out from the front line, closed at both ends.
        static void HotelBand(Maker m, Vector3[] path, ArtSlot slot, float low, float high, float depth)
        {
            HotelSweep(m, path, slot, depth, low, depth, high);
            HotelSweep(m, path, slot, depth, high, -0.05f, high);
            HotelSweep(m, path, slot, -0.05f, low, depth, low);
            Vector3[] inner = HotelOffset(path, -0.05f), outer = HotelOffset(path, depth);
            foreach (var (end, next) in new[] { (0, 1), (path.Length - 1, path.Length - 2) })
                m.Panel(slot, path[end] - path[next], inner[end] + Vector3.up * low, outer[end] + Vector3.up * low, outer[end] + Vector3.up * high, inner[end] + Vector3.up * high);
        }

        static void HotelCornices(Maker m, Vector3[] front)
        {
            HotelBand(m, front, Trim, 3.6f, HotelFascia, 0.2f);
            HotelBand(m, front, Trim, HotelFascia, HotelFascia + 0.22f, 0.42f);
            HotelBand(m, front, Trim, 11.15f, 11.45f, 0.16f);
            HotelBand(m, front, Trim, 11.7f, HotelEave, 0.5f);
            HotelBand(m, front, Sash, 12.2f, 12.32f, 0.16f);
            HotelBand(m, front, Trim, HotelTerrace - 0.2f, HotelTerrace + 0.05f, -0.55f);
            if (m.Far) return;
            for (var i = 0; i + 1 < front.Length; i++)
            {
                var wall = new Wall(front[i], front[i + 1], HotelOutward(front[i], front[i + 1]));
                var count = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 0.7f));
                for (var bracket = 0; bracket < count; bracket++)
                    m.Block(wall, Trim, wall.Length * (bracket + 0.5f) / count, 11.56f, 0.14f, 0.28f, 0.4f);
            }
        }

        // ---- The street storey ----

        static void HotelGround(Maker m, Wall main, Wall columbia, Vector3[] corner)
        {
            // Main Street: ten bays, the hotel door second from the corner, the ice cream shop the last four.
            // The shop's doorway is open: IceCream.cs fits the room behind it and must agree on where it is.
            var bay = main.Length / 10;
            for (var i = 0; i < 10; i++)
            {
                var slot = i >= 6 ? Accent : Trim;
                if (i == 1) HotelEntrance(m, main, bay * i, bay * (i + 1));
                else HotelShop(m, main, bay * i, bay * (i + 1), slot, door: i == 8, open: i == 8);
            }
            for (var i = 1; i <= 10; i++) HotelPier(m, main, Mathf.Min(bay * i, main.Length - 0.16f), i > 6 ? Accent : Trim);

            for (var i = 0; i + 1 < corner.Length; i++)
            {
                var facet = new Wall(corner[i], corner[i + 1], HotelOutward(corner[i], corner[i + 1]));
                HotelShop(m, facet, 0, facet.Length, Trim, door: false);
            }
            foreach (var point in corner)
            {
                var out_ = (point - (corner[0] + corner[^1]) / 2).normalized;
                var side = Vector3.Cross(Vector3.up, out_);
                HotelPier(m, new Wall(point - side, point + side, out_), 1, Trim);
            }

            // Columbia Street: the shopfront turns the corner, then plain brick to another shopfront at the far end.
            const float Near = 4.2f;
            var far_ = columbia.Length - 4.6f;
            foreach (var (from, to) in new[] { (0f, Near / 2), (Near / 2, Near), (far_, far_ + 2.3f), (far_ + 2.3f, columbia.Length) })
            {
                HotelShop(m, columbia, from, to, Trim, door: from > far_);
                HotelPier(m, columbia, Mathf.Min(to, columbia.Length - 0.16f), Trim);
            }
            HotelPier(m, columbia, far_, Trim);
            m.Face(columbia, Brick, Near, far_, 0, HotelFascia);
            m.Block(columbia, Stone, (Near + far_) / 2, 0.24f, far_ - Near, 0.48f, 0.1f);
            m.Block(columbia, Paint, far_ + 2.3f, 3.35f, 1.5f, 0.6f, 0.08f, 0.2f);
            if (m.Far) return;
            for (var at = Near + 1.4f; at < far_ - 0.8f; at += 2.5f)
            {
                HotelSash(m, columbia, at, 1.3f, 0.7f, 1.5f, 2);
                HotelLamp(m, columbia, at + 1.2f, 0);
            }
            // The fire connection's two white pipes.
            foreach (var at in new[] { Near + 0.35f, Near + 0.75f })
                m.Shape.Tube(0.07f, White, 6, columbia.P(at, 2.6f, 0), columbia.P(at, 3.1f, 0.28f), columbia.P(at + 0.18f, 3.25f, 0.28f));
        }

        static void HotelShop(Maker m, Wall wall, float from, float to, ArtSlot frame, bool door, bool open = false)
        {
            float left = from + 0.22f, right = to - 0.22f, foot = door ? 0.1f : 1;
            if (open && !m.Far)
            {
                // A doorway to walk through, with a fanlight over it.
                const float Head = 2.6f;
                m.Face(wall, frame, from, left, 0, HotelFascia, 0.02f);
                m.Face(wall, frame, right, to, 0, HotelFascia, 0.02f);
                m.Face(wall, frame, left, right, Head, HotelFascia, 0.02f);
                m.Face(wall, Glass, left, right, Head + 0.1f, 3.4f, 0.04f);
                m.Block(wall, Accent, (from + to) / 2, 3.9f, to - from, 0.5f, 0.06f, 0.18f);
                foreach (var at in new[] { left, right }) m.Block(wall, frame, at, Head / 2, 0.09f, Head, 0.04f, 0.04f);
                foreach (var up in new[] { Head + 0.05f, 3.4f }) m.Block(wall, frame, (left + right) / 2, up, right - left, 0.09f, 0.04f, 0.04f);
                return;
            }
            m.Face(wall, frame, from, to, 0, HotelFascia, 0.02f);
            m.Face(wall, door ? Dark : Glass, left, right, foot, 3.4f, 0.04f);
            // A little wide, to close the wedges round the bow.
            if (!door) m.Block(wall, Stone, (from + to) / 2, 0.24f, to - from + 0.08f, 0.48f, 0.1f);
            // The shop's fascia, paler than the hotel's over the same line.
            if (frame == Accent) m.Block(wall, Accent, (from + to) / 2, 3.9f, to - from, 0.5f, 0.06f, 0.18f);
            if (m.Far) return;
            var middle = (left + right) / 2;
            for (var i = 0; i <= 4; i++) m.Block(wall, door ? frame : Sash, Mathf.Lerp(left, right, i / 4f), (foot + 3.4f) / 2, i % 4 == 0 ? 0.09f : 0.035f, 3.4f - foot, 0.04f, 0.04f);
            for (var i = 0; i <= 4; i++) m.Block(wall, door ? frame : Sash, middle, Mathf.Lerp(foot, 3.4f, i / 4f), right - left, i % 4 == 0 ? 0.09f : 0.035f, 0.04f, 0.04f);
            if (!door) HotelPanel(m, wall, middle, 0.73f, right - left - 0.1f, 0.34f, 0.04f);
        }

        static void HotelPier(Maker m, Wall wall, float along, ArtSlot slot)
        {
            m.Block(wall, slot, along, 2.04f, 0.32f, 3.12f, 0.16f);
            m.Block(wall, Stone, along, 0.25f, 0.38f, 0.5f, 0.2f);
            if (!m.Far) HotelLamp(m, wall, along, 0.14f);
        }

        static void HotelLamp(Maker m, Wall wall, float along, float proud)
        {
            m.Block(wall, Dark, along, 2.45f, 0.13f, 0.5f, 0.12f, proud);
            m.Block(wall, Lens, along, 2.45f, 0.08f, 0.24f, 0.05f, proud + 0.1f);
        }

        /// The hotel's double door, set back in a lit doorway between two tall planters.
        static void HotelEntrance(Maker m, Wall wall, float from, float to)
        {
            const float Deep = -0.8f, Head = 3.3f;
            m.Face(wall, Trim, from, to, Head, HotelFascia, 0.02f);
            foreach (var (at, side) in new[] { (from, 1f), (to, -1f) })
                m.Panel(Trim, wall.Along * side, wall.P(at, 0, 0.02f), wall.P(at, Head, 0.02f), wall.P(at, Head, Deep), wall.P(at, 0, Deep));
            m.Panel(Trim, Vector3.down, wall.P(from, Head, 0.02f), wall.P(to, Head, 0.02f), wall.P(to, Head, Deep), wall.P(from, Head, Deep));
            m.Face(wall, Trim, from, to, 0, Head, Deep);
            var middle = (from + to) / 2;
            m.Face(wall, Glass, middle - 0.65f, middle + 0.65f, 0.12f, 2.9f, Deep + 0.03f);
            foreach (var at in new[] { -0.68f, 0, 0.68f }) m.Block(wall, Dark, middle + at, 1.5f, 0.07f, 2.8f, 0.05f, Deep + 0.04f);
            foreach (var at in new[] { -0.78f, 0.78f }) m.Block(wall, Lens, middle + at, 1.52f, 0.07f, 2.9f, 0.04f, Deep + 0.03f);
            m.Block(wall, Lens, middle, 2.98f, 1.63f, 0.07f, 0.04f, Deep + 0.03f);
            foreach (var at in new[] { from - 0.05f, to + 0.05f })
            {
                var foot = wall.P(at, 0, 0.55f);
                m.Shape.Lathe(foot, Vector3.up, new[] { (0f, 0f), (0f, 0.2f), (0.75f, 0.32f), (1.2f, 0.24f), (1.2f, 0f) }, m.Far ? 5 : 12, Dark);
                m.Shape.Box(foot + Vector3.up * 1.4f, V(0.36f, 0.48f, 0.36f), 0.17f, Leaf, m.Far ? 0 : 1);
            }
        }

        // ---- Windows, oriels and dormers ----

        /// A raised moulding round a panel.
        static void HotelPanel(Maker m, Wall wall, float along, float up, float width, float height, float proud)
        {
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                m.Block(wall, Sash, along + side * width, up, 0.04f, height, 0.04f, proud);
                m.Block(wall, Sash, along, up + side * height, width, 0.04f, 0.04f, proud);
            }
        }

        static void HotelSash(Maker m, Wall wall, float along, float sill, float width, float height, int across)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.04f);
            if (m.Far) return;
            m.Block(wall, Brownstone, along, sill - 0.08f, width + 0.22f, 0.16f, 0.2f);
            // A low segmental head: a lintel with a narrower course over its middle.
            m.Block(wall, Brownstone, along, sill + height + 0.11f, width + 0.2f, 0.22f, 0.1f);
            m.Block(wall, Brownstone, along, sill + height + 0.26f, width * 0.6f, 0.09f, 0.09f);
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                m.Block(wall, Sash, along + side * width, sill + height / 2, 0.09f, height, 0.07f, 0.03f);
                m.Block(wall, Sash, along, sill + height / 2 + side * height, width, 0.09f, 0.07f, 0.03f);
            }
            m.Block(wall, Sash, along, sill + height / 2, width, 0.08f, 0.05f, 0.04f);
            for (var i = 1; i < across; i++) m.Block(wall, Sash, along - width / 2 + width * i / across, sill + height / 2, 0.035f, height, 0.03f, 0.04f);
            if (across > 2)
                foreach (var up in new[] { 0.25f, 0.75f }) m.Block(wall, Sash, along, sill + height * up, width, 0.035f, 0.03f, 0.04f);
        }

        /// A solid standing off a wall on a plan of (along, out) points, with a lid and a floor.
        static Wall[] HotelPrism(Maker m, Wall wall, float along, ArtSlot slot, float low, float high, params (float x, float y)[] plan)
        {
            Vector3 P(int i, float up) => wall.P(along + plan[i].x, up, plan[i].y);
            var sides = new Wall[plan.Length - 1];
            var middle = wall.P(along, 0, plan.Average(p => p.y));
            for (var i = 0; i < sides.Length; i++)
            {
                var edge = P(i + 1, 0) - P(i, 0);
                var outward = Vector3.Cross(Vector3.up, edge).normalized;
                if (Vector3.Dot(outward, (P(i, 0) + P(i + 1, 0)) / 2 - middle) < 0) outward = -outward;
                sides[i] = new Wall(P(i, 0), P(i + 1, 0), outward);
                m.Face(sides[i], slot, 0, sides[i].Length, low, high);
            }
            foreach (var (up, normal) in new[] { (low, Vector3.down), (high, Vector3.up) })
                m.Panel(slot, normal, Enumerable.Range(0, plan.Length).Select(i => P(i, up)).ToArray());
            return sides;
        }

        /// A three-sided green bay through both brick floors, running up into a dormer of the same shape.
        static void HotelOriel(Maker m, Wall wall, float along)
        {
            const float w = HotelOrielHalf, face = 0.66f, proud = 0.65f;
            (float, float)[] Plan(float grow, float back) => new[] { (-w - grow, back), (-w - grow, 0.08f), (-face - grow / 2, proud + grow), (face + grow / 2, proud + grow), (w + grow, 0.08f), (w + grow, back) };

            var body = HotelPrism(m, wall, along, Trim, 4.55f, 11.5f, Plan(0, -0.05f));
            // The moulded base it is carried on, and its cornices.
            HotelPrism(m, wall, along, Trim, 4.1f, 4.35f, (-w * 0.65f, 0), (-face * 0.65f, 0.4f), (face * 0.65f, 0.4f), (w * 0.65f, 0));
            foreach (var (low, high, grow) in new[] { (4.35f, 4.6f, 0.08f), (7.75f, 8.05f, 0.12f), (11.4f, 11.55f, 0.08f), (11.7f, HotelEave, 0.22f) })
                HotelPrism(m, wall, along, Trim, low, high, Plan(grow, -0.05f));

            var dormer = HotelPrism(m, wall, along, Trim, HotelEave, 14.55f, Plan(-0.04f, -0.8f));
            HotelPrism(m, wall, along, Trim, 14.55f, 14.85f, Plan(0.14f, -0.8f));

            foreach (var (side, storeys) in new[] { (body, new[] { (5.5f, 2f), (8.75f, 2.2f) }), (dormer, new[] { (12.65f, 1.65f) }) })
                for (var i = 0; i < 5; i++)
                {
                    var wide = side[i].Length - 0.22f;
                    // The two returns to the wall are too narrow or hidden for windows.
                    if (i == 0 || i == 4) continue;
                    foreach (var (sill, height) in storeys)
                    {
                        var at = side[i].Length / 2;
                        m.Face(side[i], Glass, at - wide / 2, at + wide / 2, sill, sill + height, 0.02f);
                        if (m.Far) continue;
                        foreach (var x in new[] { -0.5f, 0.5f })
                        {
                            m.Block(side[i], Sash, at + x * wide, sill + height / 2, 0.07f, height, 0.05f, 0.02f);
                            m.Block(side[i], Sash, at, sill + height / 2 + x * height, wide, 0.07f, 0.05f, 0.02f);
                        }
                        m.Block(side[i], Sash, at, sill + height / 2, wide, 0.06f, 0.04f, 0.02f);
                        if (i == 2) m.Block(side[i], Sash, at, sill + height / 2, 0.04f, height, 0.03f, 0.02f);
                        if (sill < HotelEave) HotelPanel(m, side[i], at, sill - 0.45f, wide, 0.55f, 0.02f);
                    }
                }
        }

        /// A single window standing out of the mansard in a flat-topped green surround.
        static void HotelDormer(Maker m, Wall wall, float along, float width)
        {
            var half = width / 2 + 0.06f;
            HotelPrism(m, wall, along, Trim, 12.35f, 14.35f, (-half, -0.85f), (-half, 0.08f), (half, 0.08f), (half, -0.85f));
            HotelPrism(m, wall, along, Trim, 14.35f, 14.55f, (-half - 0.12f, -0.85f), (-half - 0.12f, 0.24f), (half + 0.12f, 0.24f), (half + 0.12f, -0.85f));
            m.Face(wall, Glass, along - width / 2 + 0.06f, along + width / 2 - 0.06f, 12.5f, 14.15f, 0.1f);
            if (m.Far) return;
            m.Block(wall, Sash, along, 13.32f, width - 0.1f, 0.07f, 0.05f, 0.09f);
            m.Block(wall, Sash, along, 13.32f, 0.04f, 1.65f, 0.04f, 0.09f);
        }

        // ---- The rear and the roof ----

        /// The east end, courtyard and far end: nothing is known of them beyond brick.
        static void HotelBackWalls(Maker m, Vector3[] v)
        {
            for (var i = 3; i < v.Length; i++)
            {
                Vector3 from = v[i], to = v[(i + 1) % v.Length];
                var wall = new Wall(from, to, HotelOutward(from, to));
                m.Face(wall, Brick, 0, wall.Length, 0, HotelTerrace + 0.1f);
                m.Block(wall, Stone, wall.Length / 2, HotelTerrace + 0.15f, wall.Length, 0.14f, 0.12f, -0.05f);
                // The east end, the last side, is blank.
                if (i == v.Length - 1) continue;
                var count = Mathf.FloorToInt(wall.Length / 3);
                for (var window = 0; window < count; window++)
                    foreach (var sill in new[] { 1.3f, 5.1f, 8.5f, 12.4f })
                        HotelSash(m, wall, wall.Length * (window + 0.5f) / count, sill, 0.8f, 1.7f, 2);
            }
        }

        static void HotelRoof(Maker m, Vector3[] front, Vector3[] v, Wall main, Wall columbia)
        {
            var edge = HotelOffset(front, HotelSlopeHead - 0.05f);
            var ring = edge.Concat(new[] { v[4], v[5], v[6] }).Select(p => p + Vector3.up * HotelTerrace).ToArray();
            m.Shape.Cap(ring, Vector3.up, Stone);

            // The railing right round, with globe lamps on posts along the street sides.
            var walked = 0f;
            var lamp = 1f;
            for (var i = 0; i < ring.Length; i++)
            {
                Vector3 from = ring[i], to = ring[(i + 1) % ring.Length];
                foreach (var up in m.Far ? new[] { 1.05f } : new[] { 0.4f, 0.72f, 1.05f })
                    m.Shape.Tube(up > 1 ? 0.06f : 0.025f, Metal, 4, from + Vector3.up * up, to + Vector3.up * up);
                var length = Vector3.Distance(from, to);
                var posts = Mathf.CeilToInt(length / (m.Far ? 5 : 1.5f));
                // The bow's stretches are short: a post at every other one is plenty.
                if (length > 0.8f || i % 3 == 0)
                    for (var post = 0; post < posts; post++)
                        m.Shape.Tube(0.04f, Metal, 4, Vector3.Lerp(from, to, post / (float)posts), Vector3.Lerp(from, to, post / (float)posts) + Vector3.up * 1.05f);
                if (i >= edge.Length - 1) continue;
                for (; lamp < walked + length; lamp += 4.5f)
                {
                    var foot = Vector3.Lerp(from, to, (lamp - walked) / length);
                    m.Shape.Tube(0.05f, Metal, 4, foot, foot + Vector3.up * 1.4f);
                    m.Shape.Box(foot + Vector3.up * 1.6f, Vector3.one * 0.42f, 0.2f, Lens, m.Far ? 0 : 2);
                }
                walked += length;
            }

            // The set-back storey: dark glazing under a louvred screen.
            foreach (var (wall, from, to, back) in new[] { (main, 7.5f, main.Length - 1, 7.8f), (columbia, 6.5f, columbia.Length - 1.5f, 7.2f) })
            {
                const float Set = 2.8f;
                m.Block(wall, Trim, (from + to) / 2, HotelTerrace + 1.4f, to - from, 2.8f, back - Set, -back);
                m.Face(wall, Glass, from + 0.3f, to - 0.3f, HotelTerrace + 0.2f, HotelTerrace + 2.4f, -Set + 0.01f);
                m.Block(wall, Metal, (from + to) / 2, HotelTerrace + 2.85f, to - from + 0.4f, 0.14f, back - Set + 0.4f, -back - 0.2f);
                if (m.Far) continue;
                for (var at = from + 0.3f; at < to; at += 1.2f) m.Block(wall, Trim, at, HotelTerrace + 1.3f, 0.08f, 2.2f, 0.06f, -Set);
                foreach (var up in new[] { 3.05f, 3.25f, 3.45f }) m.Block(wall, Metal, (from + to) / 2, HotelTerrace + up, to - from - 1, 0.07f, 0.06f, -Set - 0.6f);
            }
            // The plain tall box behind the corner.
            m.Block(main, Paint, 5.6f, HotelTerrace + 1.8f, 2.8f, 3.6f, 3, -7.4f);

            // A white pergola toward the corner.
            foreach (var at in new[] { 2f, 3.6f, 5.2f })
            {
                foreach (var back in new[] { -1.4f, -3.6f }) m.Shape.Tube(0.08f, White, 4, main.P(at, HotelTerrace, back), main.P(at, HotelTerrace + 2.6f, back));
                m.Shape.Tube(0.09f, White, 4, main.P(at, HotelTerrace + 2.6f, -1.1f), main.P(at, HotelTerrace + 2.6f, -3.9f));
            }
            foreach (var back in m.Far ? new[] { -1.4f, -3.6f } : new[] { -1.4f, -2.1f, -2.8f, -3.6f })
                m.Shape.Tube(0.06f, White, 4, main.P(1.7f, HotelTerrace + 2.72f, back), main.P(5.5f, HotelTerrace + 2.72f, back));
        }
    }
}
