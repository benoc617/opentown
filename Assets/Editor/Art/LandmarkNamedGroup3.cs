using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the named buildings north of The Port and at Inman Square share. Each is drawn in its own frame:
    /// its front looks -Z, and +X is to the right of someone facing it.
    public static partial class LandmarkArt
    {
        /// Turns the drawing so that +Z runs `into` the building on the map, and gives the outline in that frame.
        static Vector2[] NamedGroup3Frame(Maker m, Vector2[] outline, float x, float z)
        {
            ChurchFrame(m, new Vector2(x, z));
            var back = Quaternion.Inverse(Quaternion.LookRotation(V(x, 0, z)));
            return outline.Select(p => { var q = back * V(p.x, 0, p.y); return new Vector2(q.x, q.z); }).ToArray();
        }

        /// The same wall, running from the left of someone looking at it.
        static Wall NamedGroup3Ordered(Wall wall)
        {
            if (Vector3.Dot(wall.Along, V(-wall.Out.z, 0, wall.Out.x)) >= 0) return wall;
            return new Wall(wall.P(wall.Length, 0), wall.Start, wall.Out);
        }

        static void NamedGroup3Box(Maker m, ArtSlot slot, float x0, float x1, float y0, float y1, float z0, float z1) =>
            m.Shape.Box(V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), 0, slot, 0, null, slot is Brick or Stone or Brownstone ? new Vector2(Walls.Bay, Walls.Storey) : null);

        /// Clapboards, whose picture counts in bays and storeys as brick's does.
        static void NamedGroup3Boards(Maker m, Wall wall, float from, float to, float low, float high) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, low), wall.P(to, low), wall.P(to, high), wall.P(from, high));

        /// The boarded triangle of a gable, its boards in step with the wall's below.
        static void NamedGroup3Gable(Maker m, Wall wall, float from, float to, float eave, float apex) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, eave), wall.P(to, eave), wall.P((from + to) / 2, apex));

        static Vector3[] NamedGroup3Arc(Maker m, Wall wall, float along, float spring, float half, float rise, float proud)
        {
            var steps = m.Far ? 4 : 8;
            return Enumerable.Range(0, steps + 1).Select(i => wall.P(along - Mathf.Cos(i * Mathf.PI / steps) * half, spring + Mathf.Sin(i * Mathf.PI / steps) * rise, proud)).ToArray();
        }

        /// A filling with a round (or flattened) head.
        static void NamedGroup3Fill(Maker m, Wall wall, ArtSlot slot, float along, float sill, float spring, float half, float rise, float proud) =>
            m.Panel(slot, wall.Out, new[] { wall.P(along - half, sill, proud) }.Concat(NamedGroup3Arc(m, wall, along, spring, half, rise, proud)).Append(wall.P(along + half, sill, proud)).ToArray());

        static void NamedGroup3Ring(Maker m, Wall wall, ArtSlot slot, float along, float spring, float half, float rise, float thick, float proud)
        {
            Vector3[] inner = NamedGroup3Arc(m, wall, along, spring, half, rise, proud), outer = NamedGroup3Arc(m, wall, along, spring, half + thick, rise + thick, proud);
            for (var i = 0; i + 1 < inner.Length; i++)
            {
                m.Panel(slot, wall.Out, inner[i], outer[i], outer[i + 1], inner[i + 1]);
                if (!m.Far) m.Panel(slot, (outer[i] + outer[i + 1]) / 2 - wall.P(along, spring, proud), outer[i], outer[i + 1], outer[i + 1] - wall.Out * proud, outer[i] - wall.Out * proud);
            }
        }

        static void NamedGroup3Disc(Maker m, Wall wall, ArtSlot slot, float along, float up, float half, float rise, float proud)
        {
            var steps = m.Far ? 6 : 16;
            m.Panel(slot, wall.Out, Enumerable.Range(0, steps).Select(i => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * half, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * rise, proud)).ToArray());
        }

        /// A round-headed window: glass, its ring, a sill and two bars.
        static void NamedGroup3Arched(Maker m, Wall wall, float along, float sill, float spring, float half, float rise, ArtSlot ring, ArtSlot bar, float thick = 0.14f)
        {
            NamedGroup3Fill(m, wall, Glass, along, sill, spring, half, rise, 0.04f);
            if (m.Far) return;
            if (thick > 0) NamedGroup3Ring(m, wall, ring, along, spring, half, rise, thick, 0.1f);
            m.Block(wall, ring, along, sill - 0.08f, half * 2 + thick * 2, 0.16f, 0.16f);
            m.Face(wall, bar, along - half, along + half, spring - 0.04f, spring + 0.04f, 0.055f);
            m.Face(wall, bar, along - 0.03f, along + 0.03f, sill, spring + rise, 0.06f);
        }

        /// A square sash, drawn light: a flat frame behind the glass, its rails, a sill and a lintel.
        static void NamedGroup3Sash(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, ArtSlot stone, float lintel = 0.18f, int lights = 1)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.045f);
            if (m.Far) return;
            m.Face(wall, frame, along - width / 2 - 0.08f, along + width / 2 + 0.08f, sill, sill + height + 0.08f, 0.03f);
            m.Face(wall, frame, along - width / 2, along + width / 2, sill + height / 2 - 0.04f, sill + height / 2 + 0.04f, 0.055f);
            for (var i = 1; i < lights; i++)
            {
                var at = along - width / 2 + width * i / lights;
                m.Face(wall, frame, at - 0.04f, at + 0.04f, sill, sill + height, 0.06f);
            }
            m.Block(wall, stone, along, sill - 0.08f, width + 0.24f, 0.14f, 0.18f);
            if (lintel > 0) m.Face(wall, stone, along - width / 2 - 0.12f, along + width / 2 + 0.12f, sill + height + 0.07f, sill + height + 0.07f + lintel, 0.04f);
        }

        /// Sashes spread evenly along a wall, one row to each sill.
        static void NamedGroup3Rows(Maker m, Wall wall, float spacing, float width, float height, ArtSlot frame, ArtSlot stone, params float[] sills)
        {
            var bays = Mathf.FloorToInt(wall.Length / spacing);
            for (var i = 0; i < bays; i++)
                foreach (var sill in sills) NamedGroup3Sash(m, wall, wall.Length * (i + 0.5f) / bays, sill, width, height, frame, stone);
        }

        /// A flight of steps climbing to a floor at the wall, `reach` out from it.
        static void NamedGroup3Steps(Maker m, Wall wall, ArtSlot slot, float along, float width, float floor, float reach)
        {
            var count = m.Far ? 2 : 6;
            for (var i = 0; i < count; i++)
                m.Block(wall, slot, along, floor * (count - i) / count / 2, width, floor * (count - i) / count, reach / count, reach * i / count);
        }

        // ---- The brick apartments on Harvard Street ----

        const float NamedGroup3FlatsRoof = 12.8f;
        static readonly float[] NamedGroup3FlatsSills = { 3.2f, 6.3f, 9.4f };

        /// A stretch of the 1920s flats: brick, three floors of sashes over basement lights, a string course
        /// and a dark coping. Bays listed at negative width are doorways.
        static void NamedGroup3Flats(Maker m, Wall wall, IEnumerable<(float along, float width)> bays)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, NamedGroup3FlatsRoof);
            if (!m.Far) m.Block(wall, Brownstone, wall.Length / 2, 9, wall.Length, 0.14f, 0.12f);
            if (!m.Far) m.Block(wall, Trim, wall.Length / 2, NamedGroup3FlatsRoof - 0.06f, wall.Length + 0.06f, 0.16f, 0.16f);
            foreach (var (along, width) in bays)
            {
                if (width < 0)
                {
                    NamedGroup3Doorway(m, wall, along);
                    continue;
                }
                foreach (var sill in NamedGroup3FlatsSills) NamedGroup3Sash(m, wall, along, sill, width, 1.7f, Sash, Brownstone, 0.14f, width > 1 ? 2 : 1);
                if (!m.Far) m.Face(wall, Dark, along - width / 2, along + width / 2, 0.45f, 1.45f, 0.02f);
            }
        }

        static IEnumerable<(float, float)> NamedGroup3Even(Wall wall, float spacing)
        {
            var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / spacing));
            return Enumerable.Range(0, bays).Select(i => (wall.Length * (i + 0.5f) / bays, i % 2 == 0 ? 1.2f : 0.75f));
        }

        /// The white pedimented doorway up a few steps, with the tall arched window on the stair over it.
        static void NamedGroup3Doorway(Maker m, Wall wall, float along)
        {
            m.Block(wall, White, along, 2.5f, 1.9f, 2.7f, 0.16f);
            m.Face(wall, Dark, along - 0.42f, along + 0.42f, 1.15f, 3.35f, 0.17f);
            foreach (var side in new[] { -1f, 1f }) m.Face(wall, Glass, along + side * 0.68f - 0.1f, along + side * 0.68f + 0.1f, 1.8f, 3.25f, 0.17f);
            m.Panel(White, wall.Out, wall.P(along - 1.1f, 3.85f, 0.3f), wall.P(along + 1.1f, 3.85f, 0.3f), wall.P(along, 4.6f, 0.3f));
            m.Block(wall, White, along, 3.85f, 2.2f, 0.18f, 0.34f);
            foreach (var side in new[] { -1f, 1f })
                ChurchRail(m, Trim, wall.P(along + side * 1.15f, 3.9f, 0.16f), wall.P(along, 4.68f, 0.16f), 0.34f, 0.1f);
            NamedGroup3Steps(m, wall, Stone, along, 1.7f, 1.15f, 0.9f);
            NamedGroup3Fill(m, wall, White, along, 5.9f, 7.8f, 0.85f, 0.9f, 0.02f);
            NamedGroup3Sash(m, wall, along, 6.2f, 1.3f, 1.5f, White, Brownstone, 0, 2);
            if (m.Far) return;
            NamedGroup3Ring(m, wall, Brownstone, along, 7.8f, 0.85f, 0.9f, 0.14f, 0.08f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Lens, along + side * 0.72f, 3.05f, 0.14f, 0.26f, 0.12f, 0.16f);
        }
    }
}
