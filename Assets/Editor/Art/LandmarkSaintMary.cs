using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Saint Mary of the Annunciation, and the church parts it shares with Saint Paul. Both are drawn in the
    /// church's own frame: +Z runs from the front door to the back, +X is to the right of someone facing it.
    public static partial class LandmarkArt
    {
        // ---- Shared church parts ----

        /// A wall facing `outward` at a distance along that axis. Things on it are placed by their own X (front
        /// and back walls) or Z (side walls).
        static Wall ChurchWall(Vector3 outward, float plane)
        {
            var sideways = Mathf.Abs(outward.x) > 0.5f;
            var start = sideways ? V(plane, 0, 0) : V(0, 0, plane);
            return new Wall(start, start + (sideways ? Vector3.forward : Vector3.right), outward);
        }

        /// Turns everything drawn next so that +Z runs the way given on the map.
        static void ChurchFrame(Maker m, Vector2 into) => m.Shape.At = Matrix4x4.Rotate(Quaternion.LookRotation(V(into.x, 0, into.y)));

        /// A pointed arch from its left springing over to its right one. `sharp` is the radius in half widths:
        /// 1 is a round head. `out_` moves the line out from the opening, for the ring round it.
        static Vector3[] ChurchHead(Maker m, Wall wall, float along, float spring, float half, float sharp, float out_, float proud)
        {
            var steps = m.Far ? 3 : 8;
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

        /// A flat filling with a pointed head.
        static void ChurchFill(Maker m, Wall wall, ArtSlot slot, float along, float sill, float spring, float half, float sharp, float proud) =>
            m.Panel(slot, wall.Out, new[] { wall.P(along - half, sill, proud) }.Concat(ChurchHead(m, wall, along, spring, half, sharp, 0, proud)).Append(wall.P(along + half, sill, proud)).ToArray());

        /// The moulding round a pointed head, standing proud of the wall.
        static void ChurchRing(Maker m, Wall wall, ArtSlot slot, float along, float spring, float half, float sharp, float thick, float proud)
        {
            Vector3[] inner = ChurchHead(m, wall, along, spring, half, sharp, 0, proud), outer = ChurchHead(m, wall, along, spring, half, sharp, thick, proud);
            var middle = wall.P(along, spring, proud);
            for (var i = 0; i + 1 < inner.Length; i++)
            {
                m.Panel(slot, wall.Out, inner[i], outer[i], outer[i + 1], inner[i + 1]);
                if (m.Far) continue;
                var back = wall.Out * proud;
                m.Panel(slot, (outer[i] + outer[i + 1]) / 2 - middle, outer[i], outer[i + 1], outer[i + 1] - back, outer[i] - back);
                m.Panel(slot, middle - (inner[i] + inner[i + 1]) / 2, inner[i], inner[i + 1], inner[i + 1] - back, inner[i] - back);
            }
        }

        /// A pointed window: glass, a moulded head and jambs, a sill and so many upright bars.
        static void ChurchLancet(Maker m, Wall wall, float along, float sill, float spring, float half, ArtSlot surround, float thick = 0.18f, int bars = 0, ArtSlot bar = Sash, float sharp = 1.7f)
        {
            ChurchFill(m, wall, Glass, along, sill, spring, half, sharp, 0.04f);
            if (thick <= 0) return;
            ChurchRing(m, wall, surround, along, spring, half, sharp, thick, 0.17f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, surround, along + side * (half + thick / 2), (sill + spring) / 2, thick, spring - sill, 0.17f);
            m.Block(wall, surround, along, sill - 0.08f, half * 2 + thick * 2 + 0.08f, 0.16f, 0.26f);
            var rise = half * Mathf.Sqrt(2 * sharp - 1);
            for (var i = 1; i <= bars; i++)
                m.Block(wall, bar, along - half + half * 2 * i / (bars + 1), (sill + spring + rise * 0.4f) / 2, 0.07f, spring - sill + rise * 0.4f, 0.05f, 0.05f);
            m.Block(wall, bar, along, spring, half * 2, 0.07f, 0.05f, 0.05f);
            if (spring - sill > 2.5f) m.Block(wall, bar, along, (sill + spring) / 2, half * 2, 0.06f, 0.05f, 0.05f);
            // Two small heads inside the big one stand in for its tracery.
            if (bars == 1)
                foreach (var side in new[] { -0.5f, 0.5f }) ChurchRing(m, wall, bar, along + side * half, spring - half * 0.25f, half * 0.43f, 1.6f, 0.07f, 0.08f);
        }

        /// The triangle of a gable over a wall.
        static void ChurchGable(Maker m, Wall wall, ArtSlot slot, float from, float to, float eave, float apex, float proud = 0) =>
            m.Panel(slot, wall.Out, wall.P(from, eave, proud), wall.P(to, eave, proud), wall.P((from + to) / 2, apex, proud));

        /// A squared bar from one point to another, as along the rake of a gable.
        static void ChurchRail(Maker m, ArtSlot slot, Vector3 from, Vector3 to, float wide, float deep) =>
            m.Shape.Box((from + to) / 2, V(wide, deep, Vector3.Distance(from, to)), 0, slot, 0, Quaternion.LookRotation(to - from), slot is Brick or Stone or Brownstone ? new Vector2(Walls.Bay, Walls.Storey) : null);

        /// A pitched roof whose ridge runs along Z (or X), over `a`..`b` across it and `from`..`to` along it.
        static void ChurchRoof(Maker m, bool alongZ, float a, float b, float from, float to, float eave, float ridge)
        {
            Vector3 P(float across, float up, float along) => alongZ ? V(across, up, along) : V(along, up, across);
            var mid = (a + b) / 2;
            var out_ = alongZ ? Vector3.right : Vector3.forward;
            var half = (b - a) / 2;
            m.Panel(Slate, -out_ * (ridge - eave) + Vector3.up * half, P(a, eave, from), P(mid, ridge, from), P(mid, ridge, to), P(a, eave, to));
            m.Panel(Slate, out_ * (ridge - eave) + Vector3.up * half, P(b, eave, from), P(mid, ridge, from), P(mid, ridge, to), P(b, eave, to));
        }

        /// A buttress in stages, each shallower than the one below, each capped with a sloping stone.
        static void ChurchButtress(Maker m, Wall wall, float along, float width, float depth, params float[] tops)
        {
            var low = 0f;
            for (var stage = 0; stage < tops.Length; stage++)
            {
                var out_ = depth * (1 - stage * 0.28f);
                var top = tops[stage];
                m.Block(wall, Brick, along, (low + top) / 2, width, top - low, out_);
                var next = stage + 1 < tops.Length ? depth * (1 - (stage + 1) * 0.28f) : 0;
                var wide = width / 2 + 0.05f;
                Vector3 P(float side, float up, float proud) => wall.P(along + side * wide, up, proud);
                m.Panel(Brownstone, wall.Out + Vector3.up, P(-1, top, out_ + 0.08f), P(1, top, out_ + 0.08f), P(1, top + 0.55f, next), P(-1, top + 0.55f, next));
                foreach (var side in new[] { -1f, 1f })
                    m.Panel(Brownstone, wall.Along * side, P(side, top, next), P(side, top, out_ + 0.08f), P(side, top + 0.55f, next));
                low = top;
            }
        }

        // ---- Saint Mary of the Annunciation ----

        const float MaryEave = 13.4f, MaryApex = 19.8f, MaryFloor = 1.25f, MaryAisle = 8.2f, MaryLean = 10.4f;

        /// Red brick Victorian Gothic: a steep front gable with three tall lancets over a gabled porch, aisles
        /// under lean-to roofs with a clerestory of green copper above, cross gables and a chimney at the back.
        static void SaintMary(Maker m, Vector2[] outline)
        {
            ChurchFrame(m, (outline[1] - outline[0]).normalized);
            MaryFront(m);
            MaryNave(m);
            // The outline lets the two sides differ: the right begins its aisle sooner.
            MaryAisleSide(m, 1, -5, 3);
            MaryAisleSide(m, -1, -2.8f, 5.4f);
            MaryRightPorch(m);
            MaryLeftPorch(m);
            MaryStair(m);
            MaryTransept(m, 1, 3, 10, 10.7f, 14.8f);
            MaryTransept(m, -1, 5.4f, 11.1f, 10.95f, 14.2f);
            MaryBack(m);
        }

        static void MaryFront(Maker m)
        {
            var wall = ChurchWall(Vector3.back, -12);
            m.Face(wall, Brick, -6.45f, 6.45f, 0, MaryEave);
            ChurchGable(m, wall, Brick, -6.45f, 6.45f, MaryEave, MaryApex);
            // Copper along the rakes, the stone finial and the gilded cross.
            foreach (var side in new[] { -1f, 1f })
            {
                ChurchRail(m, Metal, wall.P(side * 6.65f, MaryEave - 0.1f, 0), wall.P(0, MaryApex + 0.12f, 0), 0.34f, 0.36f);
                ChurchRail(m, Brownstone, wall.P(side * 6.4f, MaryEave - 0.45f, 0.02f), wall.P(0, MaryApex - 0.28f, 0.02f), 0.18f, 0.16f);
                m.Block(wall, Brownstone, side * 6.4f, MaryEave - 0.15f, 0.6f, 0.55f, 0.35f);
                ChurchButtress(m, wall, side * 6.1f, 0.8f, 0.9f, 4.4f, 8.6f, 12.2f);
                ChurchButtress(m, wall, side * 3, 0.65f, 1.15f, 3.9f, 6.7f, 9.2f);
            }
            m.Block(wall, Brownstone, 0, MaryApex + 0.3f, 0.4f, 0.7f, 0.5f, -0.25f);
            m.Block(wall, Gilt, 0, MaryApex + 1.3f, 0.16f, 1.3f, 0.14f, -0.07f);
            m.Block(wall, Gilt, 0, MaryApex + 1.5f, 0.75f, 0.16f, 0.14f, -0.07f);

            // The three tall lancets, and the little three high in the gable under one head.
            ChurchLancet(m, wall, 0, 9.8f, 13.9f, 0.72f, Brownstone, 0.26f, 1, Brownstone);
            foreach (var side in new[] { -1f, 1f }) ChurchLancet(m, wall, side * 1.85f, 9.8f, 12.8f, 0.5f, Brownstone, 0.22f);
            ChurchLancet(m, wall, 0, 15.7f, 17.3f, 0.25f, Brownstone, 0.13f);
            foreach (var side in new[] { -1f, 1f }) ChurchLancet(m, wall, side * 0.72f, 15.7f, 16.7f, 0.22f, Brownstone, 0.11f);
            if (!m.Far) ChurchRing(m, wall, Brownstone, 0, 16.8f, 1.15f, 1.35f, 0.16f, 0.14f);

            // Belt courses, then the side doors and small lancets either side of the porch.
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Brownstone, side * 4.75f, 2.05f, 3.4f, 0.32f, 0.14f);
                ChurchLancet(m, wall, side * 3.75f, 3.1f, 4.6f, 0.2f, Brownstone, 0.14f);
                MaryDoor(m, wall, side * 4.9f, MaryFloor, 3.5f, 0.52f, 1.5f);
            }

            var porch = ChurchWall(Vector3.back, -13.9f);
            m.Face(porch, Brick, -2.7f, 2.7f, 0, 6);
            ChurchGable(m, porch, Brick, -2.7f, 2.7f, 6, 9.2f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Face(ChurchWall(Vector3.right * side, side * 2.7f), Brick, -13.9f, -12, 0, 6);
                m.Panel(Slate, V(side, 1, 0), V(side * 2.85f, 5.9f, -13.8f), V(0, 9.15f, -13.8f), V(0, 9.15f, -12), V(side * 2.85f, 5.9f, -12));
                ChurchRail(m, Brownstone, porch.P(side * 2.95f, 5.85f, 0.05f), porch.P(0, 9.3f, 0.05f), 0.32f, 0.26f);
                m.Block(porch, Brownstone, side * 2.78f, 5.95f, 0.5f, 0.5f, 0.3f);
                // A lamp and a parish board each side of the arch.
                m.Block(porch, Dark, side * 1.9f, 4.3f, 0.26f, 0.75f, 0.22f);
                m.Block(porch, Lens, side * 1.9f, 4.3f, 0.16f, 0.45f, 0.1f, 0.2f);
                m.Block(porch, Dark, side * 2.05f, 2.6f, 0.78f, 1.4f, 0.08f);
                ChurchFill(m, porch, Dark, side * 2.05f, 3.25f, 3.3f, 0.39f, 1.5f, 0.06f);
            }
            m.Block(porch, Stone, 0, 9.55f, 0.16f, 0.7f, 0.16f, -0.08f);
            m.Block(porch, Stone, 0, 9.65f, 0.48f, 0.14f, 0.16f, -0.08f);
            MaryDoor(m, porch, 0, MaryFloor, 3.9f, 1.12f, 1.55f);
            ChurchRing(m, porch, Brownstone, 0, 3.9f, 1.37f, 1.5f, 0.24f, 0.3f);
            foreach (var side in new[] { -1f, 1f }) m.Block(porch, Brownstone, side * 1.49f, 2.55f, 0.24f, 2.7f, 0.3f);
            m.Block(porch, Brownstone, 0, 7.4f, 1.1f, 0.9f, 0.1f);
            if (!m.Far) ChurchRing(m, porch, Brownstone, 0, 7.75f, 0.45f, 1.4f, 0.12f, 0.16f);

            // The granite flight across the whole front, and its iron rails.
            for (var step = 0; step < 5; step++)
            {
                var from = -15.4f + step * 0.32f;
                m.Shape.Box(V(0, 0.25f * step + 0.125f, (from - 12) / 2), V(13, 0.25f, -12 - from), 0, Stone, 0, unit: new Vector2(Walls.Bay, Walls.Storey));
            }
            if (m.Far) return;
            foreach (var x in new[] { -4.2f, -1.6f, 1.6f, 4.2f })
                m.Shape.Tube(0.04f, Dark, 5, V(x, 0, -15.35f), V(x, 0.95f, -15.35f), V(x, 2.2f, -14), V(x, 1.25f, -14));
        }

        /// A green pointed double door in a brownstone head, with its lights.
        static void MaryDoor(Maker m, Wall wall, float along, float sill, float spring, float half, float sharp)
        {
            ChurchFill(m, wall, ArtSlot.Door, along, sill, spring, half, sharp, 0.06f);
            ChurchRing(m, wall, Brownstone, along, spring, half, sharp, 0.25f, 0.18f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Brownstone, along + side * (half + 0.12f), (sill + spring) / 2, 0.25f, spring - sill, 0.18f);
                foreach (var at in new[] { 0.35f, 0.62f })
                    m.Face(wall, Glass, along + side * half * at - half * 0.07f, along + side * half * at + half * 0.07f, sill + 1.65f, spring - 0.15f, 0.08f);
                ChurchLancet(m, wall, along + side * half * 0.36f, spring + 0.1f, spring + half * 0.35f, half * 0.18f, ArtSlot.Door, 0);
                m.Block(wall, ArtSlot.Door, along + side * half * 0.5f, sill + 0.75f, half * 0.7f, 1.1f, 0.05f, 0.06f);
            }
            m.Block(wall, Dark, along, (sill + spring + half * 0.9f) / 2, 0.04f, spring - sill + half * 0.9f, 0.03f, 0.07f);
            m.Block(wall, ArtSlot.Door, along, spring, half * 2, 0.16f, 0.08f, 0.06f);
        }

        /// The tall middle: brick by the front, the copper clerestory behind, the steep roof and its faceted end.
        static void MaryNave(Maker m)
        {
            const float half = 6.4f, end = 11;
            foreach (var side in new[] { -1f, 1f })
            {
                var wall = ChurchWall(Vector3.right * side, side * half);
                var aisle = side > 0 ? -5f : -2.8f;
                var back = side > 0 ? 3f : 5.4f;
                m.Face(wall, Brick, -12, end, 0, MaryEave);
                // A trio of little windows and a buttress on the side of the front block.
                foreach (var at in new[] { -0.55f, 0, 0.55f }) ChurchLancet(m, wall, -8.4f + at, 6.3f, at == 0 ? 7.8f : 7.5f, 0.17f, Brownstone, 0.1f);
                ChurchButtress(m, wall, aisle - 0.45f, 0.6f, 0.65f, 5.5f, 9.6f);
                m.Block(wall, Metal, (end - 12) / 2, MaryEave, end + 12, 0.22f, 0.42f);

                // The clerestory: seven pointed copper panels, each holding a pair of lancets.
                m.Face(wall, Metal, aisle, back, MaryLean, MaryEave - 0.1f, 0.06f);
                var bay = (back - aisle) / 7;
                for (var i = 0; i < 7; i++)
                {
                    var at = aisle + bay * (i + 0.5f);
                    // A paler green picks the arches out from the sheet behind them.
                    ChurchRing(m, wall, Accent, at, MaryLean + 1.15f, bay * 0.38f, 1.6f, 0.17f, 0.24f);
                    foreach (var pair in new[] { -0.16f, 0.16f }) ChurchLancet(m, wall, at + pair * bay, MaryLean + 0.4f, MaryLean + 1.3f, bay * 0.11f, Metal, 0);
                    // The lancets stand just proud of the sheet behind them.
                    if (!m.Far) foreach (var pair in new[] { -0.16f, 0.16f }) ChurchFill(m, wall, Dark, at + pair * bay, MaryLean + 0.4f, MaryLean + 1.3f, bay * 0.11f, 1.7f, 0.075f);
                }
                foreach (var at in new[] { aisle + 0.1f, aisle + bay * 2, aisle + bay * 4, aisle + bay * 6, back - 0.1f })
                    m.Block(wall, Metal, at, (MaryLean + MaryEave) / 2, 0.22f, MaryEave - MaryLean - 0.1f, 0.3f);
                m.Block(wall, Metal, (aisle + back) / 2, MaryEave - 0.35f, back - aisle, 0.2f, 0.3f);
                if (!m.Far) m.Block(wall, Metal, (aisle + back) / 2, MaryLean + 0.12f, back - aisle, 0.18f, 0.24f);
            }

            ChurchRoof(m, true, -6.65f, 6.65f, -11.9f, end, MaryEave, MaryApex - 0.35f);
            m.Shape.Tube(0.1f, Metal, m.Far ? 4 : 6, V(0, MaryApex - 0.35f, -11.9f), V(0, MaryApex - 0.35f, end));

            // The faceted west end.
            Vector3[] foot = { V(half, 0, end), V(3.4f, 0, 14.2f), V(-3.4f, 0, 14.2f), V(-half, 0, end) };
            var up = Vector3.up * MaryEave;
            var ridge = V(0, MaryApex - 0.35f, end);
            for (var i = 0; i < 3; i++)
            {
                var outward = Vector3.Cross(foot[i + 1] - foot[i], Vector3.up);
                if (outward.z < 0) outward = -outward;
                m.Panel(Brick, outward, foot[i], foot[i + 1], foot[i + 1] + up, foot[i] + up);
                m.Panel(Slate, outward.normalized + Vector3.up, foot[i] + up, foot[i + 1] + up, ridge);
                ChurchRail(m, Metal, foot[i] + up, foot[i + 1] + up, 0.3f, 0.2f);
                if (!m.Far) m.Shape.Tube(0.08f, Metal, 4, foot[i] + up, ridge);
            }
            m.Shape.Tube(0.08f, Metal, 4, foot[3] + up, ridge);
        }

        /// An aisle: its buttressed wall, a pointed window in each bay and a lean-to roof.
        static void MaryAisleSide(Maker m, float side, float from, float to)
        {
            var x = side * 8;
            var wall = ChurchWall(Vector3.right * side, x);
            m.Face(wall, Brick, from, to, 0, MaryAisle);
            m.Block(wall, Brownstone, (from + to) / 2, 0.4f, to - from, 0.8f, 0.14f);
            var bays = 3;
            var bay = (to - from) / bays;
            for (var i = 0; i < bays; i++) ChurchLancet(m, wall, from + bay * (i + 0.5f), 5.3f, 6.7f, 0.42f, Brownstone, 0.18f, 1);
            for (var i = 0; i <= bays; i++) ChurchButtress(m, wall, Mathf.Clamp(from + bay * i, from + 0.3f, to - 0.3f), 0.5f, 0.6f, 3.6f, 6.6f);
            m.Panel(Slate, V(side * (MaryLean - MaryAisle), 1.6f, 0), V(x + side * 0.25f, MaryAisle, from), V(x + side * 0.25f, MaryAisle, to), V(side * 6.4f, MaryLean, to), V(side * 6.4f, MaryLean, from));
            m.Block(wall, Metal, (from + to) / 2, MaryAisle - 0.08f, to - from, 0.2f, 0.34f);

            // Its ends, with copper down the slope.
            foreach (var (z, facing) in new[] { (from, -1f), (to, 1f) })
            {
                m.Panel(Brick, Vector3.forward * facing, V(side * 6.4f, 0, z), V(x, 0, z), V(x, MaryAisle, z), V(side * 6.4f, MaryLean, z));
                ChurchRail(m, Metal, V(x + side * 0.3f, MaryAisle - 0.05f, z), V(side * 6.4f, MaryLean + 0.08f, z), 0.28f, 0.2f);
            }
        }

        /// The low lean-to with its row of small lights, against an aisle.
        static void MaryBay(Maker m, float side, float from, float to, float out_)
        {
            var wall = ChurchWall(Vector3.right * side, side * out_);
            m.Face(wall, Brick, from, to, 0, 3.8f);
            m.Block(wall, Brownstone, (from + to) / 2, 0.4f, to - from, 0.8f, 0.14f);
            foreach (var at in new[] { -0.7f, 0, 0.7f }) ChurchLancet(m, wall, (from + to) / 2 + at, 1.6f, 2.9f, 0.24f, Brownstone, 0.14f, 0, Sash, 1.05f);
            m.Panel(Slate, V(side, 1.2f, 0), V(side * (out_ + 0.2f), 3.75f, from), V(side * (out_ + 0.2f), 3.75f, to), V(side * 8, 5, to), V(side * 8, 5, from));
            m.Block(wall, Metal, (from + to) / 2, 3.75f, to - from, 0.18f, 0.4f);
            foreach (var z in new[] { from, to })
                m.Panel(Brick, Vector3.forward * (z == from ? -1 : 1), V(side * 8, 0, z), V(side * out_, 0, z), V(side * out_, 3.8f, z), V(side * 8, 5, z));
        }

        /// A gabled porch with a pair of doors and a carved roundel over them.
        static void MaryGablePorch(Maker m, float side, float from, float to, float out_)
        {
            var wall = ChurchWall(Vector3.right * side, side * out_);
            var mid = (from + to) / 2;
            var half = (to - from) / 2;
            const float eave = 3.8f, apex = 6.6f;
            m.Face(wall, Brick, from, to, 0, eave);
            ChurchGable(m, wall, Brick, from, to, eave, apex);
            foreach (var z in new[] { from, to })
                m.Face(ChurchWall(Vector3.forward * (z == from ? -1 : 1), z), Brick, Mathf.Min(side * 8, side * out_), Mathf.Max(side * 8, side * out_), 0, eave);
            ChurchRoof(m, false, from - 0.1f, to + 0.1f, side * 8, side * (out_ - 0.05f), eave - 0.1f, apex - 0.1f);
            foreach (var end in new[] { from - 0.12f, to + 0.12f })
                ChurchRail(m, Brownstone, wall.P(end, eave - 0.15f, 0.05f), wall.P(mid, apex + 0.08f, 0.05f), 0.28f, 0.22f);
            ChurchRail(m, Metal, V(side * 8, apex, mid), V(side * (out_ + 0.1f), apex, mid), 0.18f, 0.14f);
            var width = Mathf.Min(0.95f, half - 0.4f);
            MaryDoor(m, wall, mid, 0.15f, 2.4f, width, 1.15f);
            // The roundel.
            var steps = m.Far ? 6 : 16;
            Vector3[] Disc(float r, float proud) => Enumerable.Range(0, steps).Select(i => wall.P(mid + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, 5 + Mathf.Sin(i * Mathf.PI * 2 / steps) * r, proud)).ToArray();
            m.Panel(Brownstone, wall.Out, Disc(0.48f, 0.08f));
            if (!m.Far) m.Panel(Brick, wall.Out, Disc(0.3f, 0.1f));
        }

        static void MaryRightPorch(Maker m)
        {
            MaryBay(m, 1, -4.9f, -1.7f, 9.35f);
            MaryGablePorch(m, 1, -1.5f, 2.7f, 9.55f);
        }

        /// The parking side: lights, the little many-sided bay under its copper cap, and a second porch.
        static void MaryLeftPorch(Maker m)
        {
            MaryBay(m, -1, -2.7f, 0.5f, 9.15f);
            var centre = V(-8.6f, 0, 1.7f);
            var steps = m.Far ? 4 : 6;
            Vector3 Corner(int i, float r, float up) => centre + V(-Mathf.Sin(i * Mathf.PI / steps) * r, up, -Mathf.Cos(i * Mathf.PI / steps) * r);
            for (var i = 0; i < steps; i++)
            {
                var out_ = Corner(i, 1, 0) + Corner(i + 1, 1, 0) - centre * 2;
                m.Panel(Brick, out_, Corner(i, 1.25f, 0), Corner(i + 1, 1.25f, 0), Corner(i + 1, 1.25f, 3.6f), Corner(i, 1.25f, 3.6f));
                var face = new Wall(Corner(i, 1.25f, 0), Corner(i + 1, 1.25f, 0), out_);
                ChurchLancet(m, face, face.Length / 2, 1.5f, 2.6f, 0.17f, Brownstone, 0.09f);
                m.Panel(Metal, out_.normalized + Vector3.up * 0.8f, Corner(i, 1.5f, 3.6f), Corner(i + 1, 1.5f, 3.6f), centre + Vector3.up * 5.4f);
                ChurchRail(m, Metal, Corner(i, 1.45f, 3.6f), Corner(i + 1, 1.45f, 3.6f), 0.14f, 0.18f);
            }
            MaryGablePorch(m, -1, 2.9f, 5.5f, 9.3f);
            if (m.Far) return;
            // The fenced walk in front.
            for (var z = -2.6f; z <= 2.5f; z += 0.5f) m.Shape.Tube(0.025f, Dark, 4, V(-10.5f, 0, z), V(-10.5f, 1, z));
            m.Shape.Tube(0.035f, Dark, 5, V(-10.5f, 1, -2.6f), V(-10.5f, 1, 2.4f));
        }

        /// The flight that climbs along the parking-side wall, from by the front up to a side door.
        static void MaryStair(Maker m)
        {
            const float floor = 1.9f, outer = -7.85f, inner = -6.45f;
            var wall = ChurchWall(Vector3.left, inner);
            MaryDoor(m, wall, -6.4f, floor, 3.7f, 0.62f, 1.4f);
            var unit = new Vector2(Walls.Bay, Walls.Storey);
            m.Shape.Box(V((outer + inner) / 2, floor / 2, -6.35f), V(inner - outer, floor, 1.9f), 0, Stone, 0, unit: unit);
            for (var step = 0; step < 7; step++)
            {
                var high = floor - (step + 1) * floor / 8;
                m.Shape.Box(V((outer + inner) / 2, high / 2, -7.5f - step * 0.5f), V(inner - outer, high, 0.5f), 0, Stone, 0, unit: unit);
            }
            // The solid parapet, level by the door and then sloping down.
            foreach (var (x, facing) in new[] { (outer - 0.22f, -1f), (outer, 1f) })
            {
                var face = Vector3.right * facing;
                m.Panel(Stone, face, V(x, 0, -5.4f), V(x, 0, -7.3f), V(x, floor + 0.7f, -7.3f), V(x, floor + 0.7f, -5.4f));
                m.Panel(Stone, face, V(x, 0, -7.3f), V(x, 0, -10.8f), V(x, 0.8f, -10.8f), V(x, floor + 0.7f, -7.3f));
            }
            ChurchRail(m, Stone, V(outer - 0.11f, floor + 0.74f, -5.4f), V(outer - 0.11f, floor + 0.74f, -7.3f), 0.34f, 0.14f);
            ChurchRail(m, Stone, V(outer - 0.11f, floor + 0.74f, -7.3f), V(outer - 0.11f, 0.84f, -10.8f), 0.34f, 0.14f);
            if (!m.Far) m.Shape.Tube(0.035f, Metal, 5, V(outer - 0.11f, floor + 1.2f, -5.4f), V(outer - 0.11f, floor + 1.2f, -7.3f), V(outer - 0.11f, 1.3f, -10.8f));
        }

        /// A cross gable breaking out of a long side toward the back.
        static void MaryTransept(Maker m, float side, float from, float to, float out_, float apex)
        {
            const float eave = 9.4f;
            var wall = ChurchWall(Vector3.right * side, side * out_);
            var mid = (from + to) / 2;
            var half = (to - from) / 2;
            m.Face(wall, Brick, from, to, 0, eave);
            ChurchGable(m, wall, Brick, from, to, eave, apex);
            foreach (var z in new[] { from, to })
            {
                var end = ChurchWall(Vector3.forward * (z == from ? -1 : 1), z);
                m.Face(end, Brick, Mathf.Min(side * 6.4f, side * out_), Mathf.Max(side * 6.4f, side * out_), 0, eave);
                ChurchLancet(m, end, side * (out_ - 1.3f), 3.2f, 5.6f, 0.4f, Brownstone);
            }
            ChurchRoof(m, false, from - 0.15f, to + 0.15f, side * 4.6f, side * (out_ - 0.05f), eave, apex - 0.15f);
            foreach (var end in new[] { from - 0.2f, to + 0.2f })
                ChurchRail(m, Metal, wall.P(end, eave - 0.1f, 0.05f), wall.P(mid, apex + 0.08f, 0.05f), 0.3f, 0.26f);
            m.Block(wall, Brownstone, mid, 0.4f, to - from, 0.8f, 0.14f);
            ChurchLancet(m, wall, mid, 5, 9.6f, Mathf.Min(0.85f, half - 1.4f), Brownstone, 0.24f, 1, Brownstone);
            foreach (var at in new[] { -1.4f, 0, 1.4f }) ChurchLancet(m, wall, mid + at, 1.5f, 2.9f, 0.34f, Brownstone, 0.16f, 0, Sash, 1);
            foreach (var at in new[] { from + 0.35f, to - 0.35f }) ChurchButtress(m, wall, at, 0.6f, 0.7f, 4.2f, 7.8f);
        }

        /// The lower sacristy end, its hipped roof and the tall chimney. Nothing shows the rear wall itself, so it
        /// is plain brick with round-headed windows.
        static void MaryBack(Maker m)
        {
            const float eave = 7.6f;
            Vector3 a = V(-8.1f, 0, 11), b = V(8.3f, 0, 10), c = V(8.4f, 0, 17.6f), d = V(-8.1f, 0, 16.35f);
            var up = Vector3.up * eave;
            foreach (var (from, to, outward) in new[] { (d, a, Vector3.left), (b, c, Vector3.right), (c, d, Vector3.forward), (a, b, Vector3.back) })
            {
                var wall = new Wall(from, to, Vector3.Cross(to - from, Vector3.up) * (Vector3.Dot(Vector3.Cross(to - from, Vector3.up), outward) > 0 ? 1 : -1));
                m.Face(wall, Brick, 0, wall.Length, 0, eave);
                m.Block(wall, Metal, wall.Length / 2, eave, wall.Length + 0.2f, 0.22f, 0.34f);
                var windows = Mathf.FloorToInt(wall.Length / 2.6f);
                for (var i = 0; i < windows; i++)
                {
                    var along = wall.Length * (i + 0.5f) / windows;
                    ChurchLancet(m, wall, along, 1.5f, 2.9f, 0.38f, Brownstone, 0.16f, 0, Sash, 1);
                    ChurchLancet(m, wall, along, 4.6f, 5.9f, 0.38f, Brownstone, 0.16f, 0, Sash, 1);
                }
            }
            Vector3 e = V(-3.6f, 11, 13.6f), f = V(3.6f, 11, 13.8f);
            m.Panel(Slate, V(0, 1, -0.8f), a + up, b + up, f, e);
            m.Panel(Slate, V(1, 1, 0), b + up, c + up, f);
            m.Panel(Slate, V(0, 1, 0.8f), c + up, d + up, e, f);
            m.Panel(Slate, V(-1, 1, 0), d + up, a + up, e);
            m.Shape.Tube(0.08f, Metal, 4, e, f);

            var unit = new Vector2(Walls.Bay, Walls.Storey);
            m.Shape.Box(V(-4.6f, 14.5f, 14.6f), V(1.15f, 15, 1.15f), 0, Brick, 0, unit: unit);
            m.Shape.Box(V(-4.6f, 22.1f, 14.6f), V(1.45f, 0.35f, 1.45f), 0, Brownstone, 0, unit: unit);
            m.Shape.Box(V(-4.6f, 20.9f, 14.6f), V(1.3f, 0.2f, 1.3f), 0, Brownstone, 0, unit: unit);
        }
    }
}
