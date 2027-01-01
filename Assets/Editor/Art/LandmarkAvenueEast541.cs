using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Numbers 541 to 565: a one-storey row of shops at Norfolk Street, pale at its north end and black at
    /// the corner, with a tall blank blade sign on a steel frame on its roof and a painted side wall.
    public static partial class LandmarkArt
    {
        const float RowRoof = 6.4f, RowCorner = 8;

        static void AvenueEast541(Maker m, Vector2[] outline)
        {
            var front = Group3Front(outline, true, out var others);
            // The chamfer at the corner, and the side street wall that runs back from it.
            var cut = others.First(w => w.Out.x < -0.5f && w.Out.z < -0.2f);
            var south = others.First(w => w.Out.z < -0.9f && w.Length > 8);
            Group3Plain(m, others.Where(w => w.Start != cut.Start && w.Start != south.Start), Brick, RowRoof - 0.3f, Trim);
            Group3Roof(m, outline, RowRoof - 0.5f);

            var width = front.Length;
            m.Face(front, Trim, 0, width, 0, RowRoof);
            var pale = width * 0.52f;
            var tower = width - 3.3f;

            // The pale shop: a framed panel with a blank blue board, over its windows.
            m.Block(front, Paint, pale / 2, 5.15f, pale - 0.2f, 2.3f, 0.14f);
            foreach (var up in new[] { 3.95f, 6.36f }) m.Block(front, Metal, pale / 2, up, pale, 0.16f, 0.24f);
            foreach (var along in new[] { 0.08f, pale - 0.08f }) m.Block(front, Metal, along, 5.15f, 0.16f, 2.5f, 0.24f);
            m.Block(front, Accent, pale / 2, 5.3f, pale * 0.55f, 1.1f, 0.05f, 0.12f);
            m.Block(front, Metal, pale / 2, 3.6f, pale, 0.55f, 0.18f);
            Group3Shop(m, front, 0.25f, pale * 0.46f, 3.3f, Metal, 3, -1, 0.35f);
            Group3Shop(m, front, pale * 0.48f, pale * 0.64f, 3.3f, White, 2, 0, 0.15f);
            Group3Shop(m, front, pale * 0.66f, pale - 0.25f, 3.3f, Metal, 3, -1, 0.9f);

            // The black shops.
            Group3Shop(m, front, pale + 0.25f, tower - 0.2f, 3.9f, Metal, 5, 2, 0.35f);
            m.Block(front, Trim, (pale + tower) / 2, 4.6f, tower - pale, 0.9f, 0.2f);
            m.Block(front, Dark, (pale + tower) / 2, 4.6f, (tower - pale) * 0.6f, 0.55f, 0.04f, 0.18f);
            // A shutter pulled down over part of the black front.
            float from_ = pale + (tower - pale) * 0.63f, to_ = tower - 0.35f;
            m.Face(front, Metal, from_, to_, 0.35f, 3.3f, 0.15f);
            if (!m.Far)
                for (var up = 0.6f; up < 3.2f; up += 0.25f) m.Block(front, Trim, (from_ + to_) / 2, up, to_ - from_, 0.035f, 0.03f, 0.145f);

            // The corner stands higher: its two faces, the chamfer and the side street, and their backs.
            var corner = new Wall(front.P(tower, 0), front.P(width, 0), front.Out);
            var from = south.Start.x < south.P(south.Length, 0).x ? south.Start : south.P(south.Length, 0);
            var to = from == south.Start ? south.P(south.Length, 0) : south.Start;
            var along_ = (to - from).normalized;
            var flank = new Wall(from, from + along_ * 4, south.Out);
            foreach (var wall in new[] { corner, cut, flank }) RowBlackCorner(m, wall);
            var inner = corner.Start - front.Out * 4;
            var end = flank.P(flank.Length, 0);
            var join = new Vector3(end.x, 0, inner.z);
            foreach (var wall in new[] { new Wall(corner.Start, inner, -front.Along), new Wall(inner, join, -south.Out), new Wall(join, end, along_) })
                m.Face(wall, Trim, 0, wall.Length, RowRoof - 0.6f, RowCorner);
            m.Panel(Bark, Vector3.up, V(corner.Start.x, RowCorner - 0.2f, corner.Start.z), V(inner.x, RowCorner - 0.2f, inner.z), V(join.x, RowCorner - 0.2f, join.z),
                V(end.x, RowCorner - 0.2f, end.z), V(from.x, RowCorner - 0.2f, from.z), V(corner.P(corner.Length, 0).x, RowCorner - 0.2f, corner.P(corner.Length, 0).z));

            var painted = new Wall(end, to, south.Out);
            m.Face(painted, Trim, 0, painted.Length, 0, RowRoof);
            Group3Mural(m, painted, 0.1f, 5.4f, 16);
            m.Block(painted, Trim, painted.Length / 2, RowRoof - 0.15f, painted.Length, 0.3f, 0.16f);

            RowSign(m, front, tower - 0.6f);
        }

        static void RowBlackCorner(Maker m, Wall wall)
        {
            var width = wall.Length;
            m.Face(wall, Trim, 0, width, 0, RowCorner);
            if (width > 0.8f)
                Group3Shop(m, wall, 0.18f, width - 0.18f, 3.9f, Metal, Mathf.Max(1, Mathf.RoundToInt(width)), -1, 0.3f);
            m.Block(wall, Trim, width / 2, 4.45f, width + 0.1f, 0.5f, 0.3f);
            m.Block(wall, Trim, width / 2, 6.25f, width + 0.04f, 3.1f, 0.14f);
            m.Block(wall, Trim, width / 2, RowCorner - 0.06f, width + 0.1f, 0.14f, 0.24f);
        }

        /// The steel lattice and the tall blade sign it carries, square to the street.
        static void RowSign(Maker m, Wall front, float along)
        {
            const float foot = 6.2f, top = 16.5f;
            var sides = m.Far ? 3 : 4;
            foreach (var back in new[] { -0.4f, -1.8f })
                m.Shape.Tube(0.07f, Metal, sides, front.P(along, foot, back), front.P(along, top - 1, back));
            if (!m.Far)
                for (var up = foot; up < top - 1.9f; up += 1.1f)
                {
                    m.Shape.Tube(0.035f, Metal, 4, front.P(along, up + 1.1f, -1.8f), front.P(along, up + 1.1f, -0.4f));
                    m.Shape.Tube(0.03f, Metal, 4, front.P(along, up, -1.8f), front.P(along, up + 1.1f, -0.4f));
                }
            m.Shape.Box(front.P(along, 12.9f, 0.1f), V(0.35f, 7.2f, 0.85f), 0, White, 0, front.Turn);
            m.Shape.Box(front.P(along, 10.4f, 0.1f), V(0.39f, 2.2f, 0.89f), 0, Accent, 0, front.Turn);
            foreach (var up in new[] { 10.4f, 15.4f }) m.Shape.Tube(0.05f, Metal, sides, front.P(along, up, -0.4f), front.P(along, up, 0));
        }
    }
}
