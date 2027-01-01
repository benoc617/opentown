using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Harvard Towers: ten floors of flats in brick, two stacks of balconies on each long side (concrete Paint,
    /// tan screens Accent, white rails), narrow window strips between them and a pale ground storey.
    public static partial class LandmarkArt
    {
        const float TowersGround = 3.3f, TowersStorey = 3.1f, TowersTop = 35.2f;
        const float TowersLeft = -4.35f, TowersRight = 3.35f, TowersEnd = 8.55f;

        static void NamedHarvardTowers(Maker m, Vector2[] outline)
        {
            // Its long axis runs from the south end's corner toward the north's.
            var along = (outline[11] - outline[0]).normalized;
            ChurchFrame(m, along);
            var west = NamedGroup1Wall(Vector3.left, TowersLeft, -TowersEnd, TowersEnd);
            var east = NamedGroup1Wall(Vector3.right, TowersRight, -TowersEnd, TowersEnd);
            var south = NamedGroup1Wall(Vector3.back, -TowersEnd, TowersLeft, TowersRight);
            var north = NamedGroup1Wall(Vector3.forward, TowersEnd, TowersLeft, TowersRight);
            foreach (var wall in new[] { west, east, south, north })
            {
                m.Face(wall, Paint, 0, wall.Length, 0, TowersGround);
                m.Face(wall, Brick, 0, wall.Length, TowersGround, TowersTop);
                NamedGroup1Block(m, wall, Paint, wall.Length / 2, TowersTop, wall.Length + 0.2f, 0.34f, 0.2f);
                for (var at = 1.2f; !m.Far && at < wall.Length - 1; at += 2.4f) NamedGroup1Window(m, wall, at, 0.9f, 1.2f, 1.7f, Paint, Sash);
            }
            foreach (var wall in new[] { east, west })
            {
                var mid = wall.Length / 2;
                foreach (var at in new[] { -1.15f, 1.15f }) TowersStrip(m, wall, mid + at, 0.65f);
                foreach (var at in new[] { -4.55f, 4.55f }) TowersBalconies(m, wall, mid + at, 4.2f);
                foreach (var at in new[] { 0.6f, wall.Length - 0.6f }) TowersStrip(m, wall, at, 0.65f);
                NamedGroup1Glazing(m, wall, mid, 0.1f, 2.2f, 2.6f, Dark, 3);
            }
            foreach (var wall in new[] { south, north }) TowersStrip(m, wall, wall.Length / 2, 1.4f);
            m.Panel(Slate, Vector3.up, V(TowersLeft, TowersTop - 0.1f, -TowersEnd), V(TowersRight, TowersTop - 0.1f, -TowersEnd), V(TowersRight, TowersTop - 0.1f, TowersEnd), V(TowersLeft, TowersTop - 0.1f, TowersEnd));
            m.Shape.Box(V(-0.5f, TowersTop + 0.4f, 0), V(3.8f, 0.9f, 5), 0, Paint, 0);
        }

        /// A column of small windows with pale panels between.
        static void TowersStrip(Maker m, Wall wall, float along, float width)
        {
            NamedGroup1Quad(m, wall, m.Far ? Glass : Paint, along, TowersGround, width + 0.14f, TowersStorey * 10, 0.02f);
            for (var floor = 0; floor < (m.Far ? 0 : 10); floor++)
            {
                var low = TowersGround + floor * TowersStorey + 0.9f;
                NamedGroup1Quad(m, wall, Glass, along, low, width, 1.7f, 0.05f);
                if (!m.Far) NamedGroup1Quad(m, wall, Sash, along, low + 0.8f, width, 0.09f, 0.07f);
            }
        }

        static void TowersBalconies(Maker m, Wall wall, float along, float width)
        {
            const float deep = 0.85f;
            if (m.Far) NamedGroup1Quad(m, wall, Glass, along, TowersGround, width - 0.7f, TowersStorey * 10, 0.03f);
            for (var floor = 0; floor < 10; floor++)
            {
                var low = TowersGround + floor * TowersStorey;
                if (!m.Far) NamedGroup1Glazing(m, wall, along, low + 0.15f, width - 0.7f, 2.4f, Sash, 4);
                NamedGroup1Block(m, wall, Paint, along, low + 0.04f, width, 0.34f, deep);
                var lip = new Wall(wall.P(0, 0, deep), wall.P(wall.Length, 0, deep), wall.Out);
                if (m.Far)
                {
                    NamedGroup1Quad(m, lip, White, along, low + 0.2f, width, 0.85f, 0);
                    continue;
                }
                NamedGroup1Block(m, lip, White, along, low + 1.18f, width, 0.08f, 0.08f, -0.08f);
                for (var at = -width / 2 + 0.1f; at < width / 2; at += 0.28f) NamedGroup1Quad(m, lip, White, along + at, low + 0.2f, 0.05f, 0.96f, -0.03f);
                foreach (var at in new[] { -width / 2 + 0.35f, 0.4f, width / 2 - 0.35f }) NamedGroup1Quad(m, lip, Accent, along + at, low + 0.24f, 0.55f, 0.9f, -0.01f);
                foreach (var side in new[] { -1f, 1f })
                    m.Panel(Accent, wall.Along * side, wall.P(along + side * width / 2, low + 0.2f), wall.P(along + side * width / 2, low + 0.2f, deep), wall.P(along + side * width / 2, low + 1.18f, deep), wall.P(along + side * width / 2, low + 1.18f));
            }
            // The slab that caps the stack.
            NamedGroup1Block(m, wall, Paint, along, TowersGround + 10 * TowersStorey + 0.04f, width, 0.24f, deep);
        }
    }
}
