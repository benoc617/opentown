using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// What the painted concrete mills at Kendall Square share: Paint is the concrete, White its sills and caps,
    /// Sash the steel frames and Chrome the flat roofs. Everything is single quads: the window rows are long.
    public static partial class LandmarkArt
    {
        const float GroupDPierOut = 0.28f, GroupDPierWide = 0.5f;

        /// A window's row: how high, and how its steel frame is divided.
        readonly struct GroupDFloor
        {
            public readonly float Sill, Height;
            public readonly int Across, Down;
            public GroupDFloor(float sill, float height, int across, int down) => (Sill, Height, Across, Down) = (sill, height, across, down);
        }

        /// A window flat on the wall, its depth coming from the piers beside it.
        static void GroupDWindow(Maker m, Wall wall, float from, float to, float sill, float height, int across, int down, bool sillStone = true)
        {
            if (m.Far)
            {
                m.Face(wall, Glass, from, to, sill, sill + height, 0.05f);
                return;
            }
            const float Frame = 0.07f, Bar = 0.045f;
            m.Face(wall, Sash, from, to, sill, sill + height, 0.035f);
            m.Face(wall, Glass, from + Frame, to - Frame, sill + Frame, sill + height - Frame, 0.045f);
            for (var i = 1; i < across; i++)
            {
                var at = Mathf.Lerp(from, to, i / (float)across);
                m.Face(wall, Sash, at - Bar / 2, at + Bar / 2, sill, sill + height, 0.055f);
            }
            for (var i = 1; i < down; i++)
            {
                var up = sill + height * i / down;
                m.Face(wall, Sash, from, to, up - Bar / 2, up + Bar / 2, 0.056f);
            }
            if (sillStone) GroupDLedge(m, wall, White, from - 0.05f, to + 0.05f, sill - 0.12f, sill, 0.14f);
        }

        /// A moulding seen from in front, above and below.
        static void GroupDLedge(Maker m, Wall wall, ArtSlot slot, float from, float to, float low, float high, float depth)
        {
            m.Face(wall, slot, from, to, low, high, depth);
            if (m.Far) return;
            m.Panel(slot, Vector3.up, wall.P(from, high, 0), wall.P(to, high, 0), wall.P(to, high, depth), wall.P(from, high, depth));
            m.Panel(slot, Vector3.down, wall.P(from, low, 0), wall.P(to, low, 0), wall.P(to, low, depth), wall.P(from, low, depth));
        }

        /// A full-height concrete pier: its front and two sides.
        static void GroupDPier(Maker m, Wall wall, float along, float width, float low, float high, float depth = GroupDPierOut, ArtSlot slot = Paint)
        {
            if (m.Far) return;
            float from = Mathf.Max(0, along - width / 2), to = Mathf.Min(wall.Length, along + width / 2);
            m.Face(wall, slot, from, to, low, high, depth);
            foreach (var (at, side) in new[] { (from, -1f), (to, 1f) })
                m.Panel(slot, wall.Along * side, wall.P(at, low, 0), wall.P(at, high, 0), wall.P(at, high, depth), wall.P(at, low, depth));
        }

        /// Equal bays between two distances along a wall: a window to each floor and a pier between bays.
        static void GroupDBays(Maker m, Wall wall, float from, float to, int bays, GroupDFloor[] floors, float top, int first = 0)
        {
            var bay = (to - from) / bays;
            for (var i = 0; i < bays; i++)
            {
                var left = from + bay * i + GroupDPierWide / 2 + 0.06f;
                var right = from + bay * (i + 1) - GroupDPierWide / 2 - 0.06f;
                for (var floor = first; floor < floors.Length; floor++)
                    GroupDWindow(m, wall, left, right, floors[floor].Sill, floors[floor].Height, floors[floor].Across, floors[floor].Down);
            }
            var foot = first == 0 ? 0 : floors[first].Sill - 0.5f;
            for (var i = 0; i <= bays; i++) GroupDPier(m, wall, from + bay * i, GroupDPierWide, foot, top);
        }

        /// The coping round a roof, and the roof inside it.
        static void GroupDRoof(Maker m, Vector2[] outline, float top)
        {
            var ring = new Vector3[outline.Length];
            for (var i = 0; i < ring.Length; i++) ring[i] = V(outline[i].x, top - 0.5f, outline[i].y);
            m.Shape.Cap(ring, Vector3.up, Chrome);
            foreach (var wall in Maker.Round(outline))
            {
                GroupDLedge(m, wall, White, -0.1f, wall.Length + 0.1f, top - 0.25f, top, GroupDPierOut + 0.08f);
                // The parapet's back, seen from a roof or the air.
                if (!m.Far) m.Panel(Paint, -wall.Out, wall.P(0, top - 0.5f, -0.02f), wall.P(wall.Length, top - 0.5f, -0.02f), wall.P(wall.Length, top, -0.02f), wall.P(0, top, -0.02f));
            }
        }

        /// A box of plant or a penthouse set back from a wall, with louvres along its near face.
        static void GroupDPlant(Maker m, Wall wall, float along, float width, float back, float deep, float foot, float height)
        {
            m.Block(wall, Metal, along, foot + height / 2, width, height, deep, -back - deep);
            if (m.Far) return;
            for (var up = 0.4f; up < height - 0.2f; up += 0.45f)
                m.Face(wall, Dark, along - width / 2 + 0.3f, along + width / 2 - 0.3f, foot + up, foot + up + 0.18f, -back + 0.01f);
        }

        /// A louvred vent filling an opening.
        static void GroupDLouvre(Maker m, Wall wall, float from, float to, float low, float high, float proud = 0.065f)
        {
            m.Face(wall, Dark, from, to, low, high, proud);
            if (m.Far) return;
            for (var up = low + 0.12f; up < high - 0.08f; up += 0.22f) m.Face(wall, Sash, from, to, up, up + 0.07f, proud + 0.012f);
        }
    }
}
