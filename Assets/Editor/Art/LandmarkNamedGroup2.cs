using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Shared by the buildings round Lafayette Square and the south of The Port.
    public static partial class LandmarkArt
    {
        /// The edge of an outline from one of its points to the next, running left to right as seen from outside.
        static Wall NamedGroup2Edge(Vector2[] outline, int edge)
        {
            var wall = Maker.Round(outline)[edge];
            var end = wall.Start + wall.Along * wall.Length;
            return Vector3.Dot(wall.Along, Vector3.Cross(wall.Out, Vector3.up)) > 0 ? wall : new Wall(end, wall.Start, wall.Out);
        }

        /// A window: pane, jambs, head, sill, so many lights across and a meeting rail.
        static void NamedGroup2Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, ArtSlot bar, int across = 2, int rails = 1)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.03f);
            if (m.Far) return;
            m.Block(wall, frame, along, sill - 0.07f, width + 0.2f, 0.14f, 0.16f);
            m.Face(wall, frame, along - width / 2 - 0.1f, along + width / 2 + 0.1f, sill + height, sill + height + 0.16f, 0.07f);
            foreach (var side in new[] { -0.5f, 0.5f }) m.Face(wall, frame, along + side * width - 0.05f, along + side * width + 0.05f, sill, sill + height, 0.06f);
            for (var i = 1; i < across; i++)
            {
                var at = along - width / 2 + width * i / across;
                m.Face(wall, bar, at - 0.03f, at + 0.03f, sill, sill + height, 0.05f);
            }
            for (var i = 1; i <= rails; i++)
            {
                var up = sill + height * i / (rails + 1);
                m.Face(wall, bar, along - width / 2, along + width / 2, up - 0.03f, up + 0.03f, 0.055f);
            }
        }

        /// Clapboards, laid in bays and storeys as the wall picture wants them.
        static void NamedGroup2Boards(Maker m, Wall wall, float from, float to, float low, float high, float proud = 0) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, low, proud), wall.P(to, low, proud), wall.P(to, high, proud), wall.P(from, high, proud));

        static void NamedGroup2BoardGable(Maker m, Wall wall, float from, float to, float eave, float apex, float proud = 0) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, eave, proud), wall.P(to, eave, proud), wall.P((from + to) / 2, apex, proud));

        static void NamedGroup2Lid(Maker m, ArtSlot slot, float up, float x0, float x1, float z0, float z1) =>
            m.Panel(slot, Vector3.up, V(x0, up, z0), V(x1, up, z0), V(x1, up, z1), V(x0, up, z1));

        /// The four boarded faces of a square tower.
        static Wall[] NamedGroup2Tower(Maker m, float cx, float cz, float half, float low, float high)
        {
            var walls = new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward }.Select(outward =>
            {
                var middle = V(cx, 0, cz) + outward * half;
                var side = Vector3.Cross(outward, Vector3.up) * half;
                return new Wall(middle - side, middle + side, outward);
            }).ToArray();
            foreach (var wall in walls) NamedGroup2Boards(m, wall, 0, wall.Length, low, high);
            return walls;
        }

        static void NamedGroup2Pyramid(Maker m, ArtSlot slot, Vector3 middle, float half, float rise)
        {
            var corners = new[] { V(-half, 0, -half), V(half, 0, -half), V(half, 0, half), V(-half, 0, half) }.Select(c => middle + c).ToArray();
            var top = middle + Vector3.up * rise;
            for (var i = 0; i < 4; i++)
            {
                var out_ = (corners[i] + corners[(i + 1) % 4]) / 2 - middle;
                m.Panel(slot, out_.normalized * rise + Vector3.up * half, corners[i], corners[(i + 1) % 4], top);
            }
            m.Panel(slot, Vector3.down, corners);
        }

        /// A filling under a segmental head, with a ring of `thick` round it standing proud.
        static void NamedGroup2Arch(Maker m, Wall wall, ArtSlot slot, float along, float sill, float spring, float half, float rise, ArtSlot ring, float thick, float proud)
        {
            var radius = (half * half + rise * rise) / (2 * rise);
            var sweep = Mathf.Asin(Mathf.Min(1, half / radius));
            var steps = m.Far ? 3 : 10;
            Vector3 P(int i, float grow, float out_)
            {
                var angle = Mathf.Lerp(-sweep, sweep, i / (float)steps);
                return wall.P(along + Mathf.Sin(angle) * (radius + grow), spring + rise - radius + Mathf.Cos(angle) * (radius + grow), out_);
            }
            m.Panel(slot, wall.Out, new[] { wall.P(along - half, sill, proud) }.Concat(Enumerable.Range(0, steps + 1).Select(i => P(i, 0, proud))).Append(wall.P(along + half, sill, proud)).ToArray());
            if (thick <= 0) return;
            for (var i = 0; i < steps; i++) m.Panel(ring, wall.Out, P(i, 0, proud + 0.06f), P(i, thick, proud + 0.06f), P(i + 1, thick, proud + 0.06f), P(i + 1, 0, proud + 0.06f));
        }

        /// The two slopes of a roof whose ridge runs front to back, and its verge boards on the front and back gables.
        static void NamedGroup2Pitch(Maker m, float x0, float x1, float z0, float z1, float eave, float ridge, ArtSlot verge, float over = 0.25f)
        {
            var mid = (x0 + x1) / 2;
            var half = (x1 - x0) / 2;
            var drop = over * (ridge - eave) / half;
            ChurchRoof(m, true, x0 - over, x1 + over, z0 - over, z1 + over, eave - drop + 0.06f, ridge + 0.06f);
            foreach (var z in new[] { z0 - over, z1 + over })
            foreach (var x in new[] { x0 - over, x1 + over })
                ChurchRail(m, verge, V(x, eave - drop, z), V(mid, ridge, z), 0.14f, 0.24f);
        }
    }
}
