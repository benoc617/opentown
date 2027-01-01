using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Central Square Building: ten storeys of tan cast stone in strong piers on the two street faces,
    /// and a bare brick back.
    public static partial class LandmarkArt
    {
        // The deck sits where the map's block ends, which is what anything landing on the roof rests on.
        const float SquareDeck = 36.45f, SquareTop = 38.3f;
        const float SquareShaft = 15.2f, SquareFloor = 3.4f;

        static void CentralSquareBuilding(Maker m, Vector2[] outline)
        {
            var sides = Maker.Round(outline);
            var (square, rear, neighbour, front) = (sides[0], sides[1], sides[2], sides[3]);
            SquareStoneFace(m, square, 4);
            SquareStoneFace(m, front, 2);
            SquareBrickBack(m, rear);
            SquareBlindSide(m, neighbour);
            SquareCorner(m, square, front);
            m.Panel(Paint, Vector3.up, outline.Select(p => V(p.x, SquareDeck, p.y)).ToArray());
            // Each wall's parapet has a back of its own.
            foreach (var wall in sides)
            {
                var slot = wall.Start == rear.Start ? Brick : Stone;
                m.Block(wall, slot, wall.Length / 2, (SquareDeck + SquareTop) / 2, wall.Length - 0.05f, SquareTop - SquareDeck, 0.3f, -0.28f);
                m.Block(wall, Stone, wall.Length / 2, SquareTop + 0.08f, wall.Length + 0.2f, 0.18f, 0.46f, -0.3f);
            }
            SquareRoof(m, square, front);
        }

        /// The points of a shallow segmental opening, from its bottom left round to its bottom right.
        static Vector3[] SquareArch(Maker m, Wall wall, float along, float sill, float spring, float crown, float half, float proud)
        {
            var steps = m.Far ? 4 : 12;
            return new[] { wall.P(along - half, sill, proud) }
                .Concat(Enumerable.Range(0, steps + 1).Select(i =>
                {
                    var x = i * 2f / steps - 1;
                    return wall.P(along + x * half, spring + (crown - spring) * (1 - x * x), proud);
                }))
                .Append(wall.P(along + half, sill, proud)).ToArray();
        }

        /// The moulded hood over such an opening.
        static void SquareHood(Maker m, Wall wall, ArtSlot slot, float along, float spring, float crown, float half, float thick, float proud)
        {
            var points = SquareArch(m, wall, along, spring, spring, crown, half, proud);
            for (var i = 1; i + 2 < points.Length; i++)
            {
                Vector3 a = points[i], b = points[i + 1], up = Vector3.up * thick, in_ = -wall.Out * proud;
                m.Panel(slot, wall.Out, a, b, b + up, a + up);
                m.Panel(slot, Vector3.up, a + up, b + up, b + up + in_, a + up + in_);
                m.Panel(slot, Vector3.down, a, b, b + in_, a + in_);
            }
        }

        static void SquareStoneFace(Maker m, Wall wall, int bays)
        {
            m.Face(wall, Stone, 0, wall.Length, 0, SquareTop);
            var pitch = wall.Length / bays;
            var wide = pitch - 0.8f;

            for (var bay = 0; bay < bays; bay++)
            {
                var along = pitch * (bay + 0.5f);
                SquareShop(m, wall, along, wide);
                SquareTallWindow(m, wall, along, wide);
                // The fourth floor: two plain windows.
                foreach (var side in new[] { -1f, 1f }) SquareWindow(m, wall, along + side * wide / 4, 12.4f, wide / 2 - 0.35f, 2.1f);
                for (var floor = 0; floor < 6; floor++)
                {
                    var sill = SquareShaft + 0.35f + floor * SquareFloor;
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var at = along + side * (wide / 4 + 0.03f);
                        SquareWindow(m, wall, at, sill, wide / 2 - 0.2f, 2.3f);
                        SquarePanel(m, wall, at, sill + 2.85f, wide / 2 - 0.14f);
                    }
                }
                m.Block(wall, Stone, along, (SquareShaft + SquareTop - 1.2f) / 2, 0.22f, SquareTop - 1.2f - SquareShaft, 0.2f);
                SquareCrown(m, wall, along, wide);
            }

            foreach (var (up, height, depth) in new[] { (5.35f, 0.4f, 0.4f), (12.15f, 0.25f, 0.34f), (14.95f, 0.4f, 0.4f) })
                m.Band(wall, Stone, up, height, depth);

            // The unbroken piers, each ending in a small pinnacle.
            for (var edge = 0; edge <= bays; edge++)
            {
                var end = edge == 0 || edge == bays;
                var width = end ? 0.9f : 0.74f;
                var along = Mathf.Clamp(pitch * edge, width / 2, wall.Length - width / 2);
                m.Block(wall, Stone, along, 2.6f, width + 0.08f, 5.2f, 0.34f);
                m.Block(wall, Stone, along, (5.2f + SquareTop + 0.3f) / 2, width, SquareTop - 4.9f, 0.44f);
                if (!m.Far)
                {
                    foreach (var side in new[] { -1f, 1f }) m.Block(wall, Stone, along + side * width * 0.22f, (SquareShaft + SquareTop) / 2, 0.1f, SquareTop - SquareShaft, 0.08f, 0.4f);
                    foreach (var up in new[] { 15.6f, 35.9f }) m.Block(wall, Stone, along, up, width + 0.14f, 0.5f, 0.56f, 0, 0.1f);
                    for (var up = 0.6f; up < 5; up += 0.62f) m.Block(wall, Stone, along, up, width + 0.14f, 0.52f, 0.38f);
                }
                var top = wall.P(along, SquareTop + 0.3f, 0.2f);
                m.Shape.Box(top + Vector3.up * 0.35f, V(0.42f, 0.7f, 0.42f), 0, Stone, 0, wall.Turn);
                m.Shape.Lathe(top + Vector3.up * 0.7f, Vector3.up, new[] { (0f, 0.34f), (0.12f, 0.2f), (1.0f, 0f) }, 4, Stone);
            }
        }

        static void SquareShop(Maker m, Wall wall, float along, float wide)
        {
            var half = wide / 2;
            m.Panel(Trim, wall.Out, SquareArch(m, wall, along, 0, 4.1f, 4.75f, half, 0.06f));
            m.Panel(Glass, wall.Out, SquareArch(m, wall, along, 0.6f, 3.0f, 3.0f, half - 0.22f, 0.09f));
            SquareHood(m, wall, Stone, along, 4.1f, 4.75f, half + 0.05f, 0.3f, 0.18f);
            if (m.Far) return;
            // A blank sign band, then the transom lights and the glazing bars.
            foreach (var side in new[] { -1f, 0, 1 }) m.Block(wall, Trim, along + side * half * 0.34f, 1.8f, 0.08f, 2.4f, 0.1f, 0.06f);
            m.Block(wall, Trim, along, 2.45f, wide - 0.4f, 0.1f, 0.1f, 0.06f);
            m.Block(wall, Trim, along, 3.15f, wide, 0.24f, 0.18f, 0.06f);
        }

        /// Floors two and three as one window: three lights, narrow, wide and narrow, two high.
        static void SquareTallWindow(Maker m, Wall wall, float along, float wide)
        {
            const float sill = 5.9f, spring = 10.6f, crown = 11.35f;
            var half = wide / 2 - 0.08f;
            m.Panel(Glass, wall.Out, SquareArch(m, wall, along, sill, spring, crown, half, 0.05f));
            SquareHood(m, wall, Stone, along, spring, crown, half + 0.04f, 0.34f, 0.28f);
            m.Block(wall, Metal, along, 8.5f, half * 2, 0.55f, 0.08f, 0.04f);
            if (m.Far) return;
            m.Block(wall, Stone, along, sill - 0.08f, half * 2 + 0.3f, 0.18f, 0.34f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Metal, along + side * half * 0.47f, (sill + crown) / 2, 0.12f, crown - sill - 0.25f, 0.1f, 0.04f);
                m.Block(wall, Metal, along + side * (half - 0.05f), (sill + spring) / 2, 0.11f, spring - sill, 0.1f, 0.04f);
                m.Block(wall, Stone, along + side * (half + 0.16f), spring + 0.05f, 0.26f, 0.3f, 0.3f, 0, 0.08f);
            }
            foreach (var up in new[] { sill + 0.08f, sill + 1.7f, 9.9f }) m.Block(wall, Metal, along, up, half * 2, 0.09f, 0.1f, 0.04f);
            SquareHood(m, wall, Metal, along, spring - 0.08f, crown - 0.08f, half, 0.08f, 0.1f);
        }

        static void SquareWindow(Maker m, Wall wall, float along, float sill, float width, float height)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.04f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Metal, along + side * (width / 2 - 0.035f), sill + height / 2, 0.07f, height, 0.07f, 0.03f);
            foreach (var at in new[] { 0.035f, height * 0.55f, height - 0.035f }) m.Block(wall, Metal, along, sill + at, width, 0.07f, 0.07f, 0.035f);
            m.Block(wall, Stone, along, sill - 0.07f, width + 0.1f, 0.12f, 0.2f);
        }

        /// A dark brown spandrel stamped with a diamond between two rings.
        static void SquarePanel(Maker m, Wall wall, float along, float up, float width)
        {
            m.Face(wall, Brownstone, along - width / 2, along + width / 2, up - 0.48f, up + 0.48f, 0.06f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Brownstone, along, up + side * 0.45f, width, 0.09f, 0.1f, 0.06f);
            m.Shape.Box(wall.P(along, up, 0.08f), V(0.4f, 0.4f, 0.07f), 0, Accent, 0, Quaternion.AngleAxis(45, wall.Out) * wall.Turn);
            foreach (var side in new[] { -1f, 1f })
                m.Shape.Lathe(wall.P(along + side * width * 0.32f, up, 0.06f), wall.Out, new[] { (0f, 0.22f), (0.05f, 0.22f), (0.05f, 0.13f), (0f, 0.13f) }, 8, Accent);
        }

        /// The ornamented parapet between two piers.
        static void SquareCrown(Maker m, Wall wall, float along, float wide)
        {
            m.Band(new Wall(wall.P(along - wide / 2, 0), wall.P(along + wide / 2, 0), wall.Out), Stone, 35.9f, 0.5f, 0.24f);
            m.Block(wall, Stone, along, SquareTop - 0.35f, wide, 0.35f, 0.24f);
            if (m.Far) return;
            for (var i = -1; i <= 1; i++)
            {
                var at = along + i * wide / 3;
                SquareHood(m, wall, Stone, at, 36.9f, 37.35f, wide / 6 - 0.08f, 0.16f, 0.16f);
                m.Face(wall, Brownstone, at - wide / 6 + 0.12f, at + wide / 6 - 0.12f, 36.3f, 36.9f, 0.04f);
                m.Shape.Box(wall.P(at, 36.6f, 0.06f), V(0.26f, 0.26f, 0.06f), 0, Accent, 0, Quaternion.AngleAxis(45, wall.Out) * wall.Turn);
            }
        }

        /// The canted stone pier at the street corner.
        static void SquareCorner(Maker m, Wall square, Wall front)
        {
            var corner = square.Start;
            var turn = Quaternion.LookRotation(front.Out + square.Out);
            m.Shape.Box(corner + Vector3.up * 2.6f, V(0.9f, 5.2f, 0.9f), 0, Stone, 0, turn);
            m.Shape.Box(corner + Vector3.up * 0.35f, V(1.05f, 0.7f, 1.05f), 0, Stone, 0, turn);
            m.Shape.Box(corner + Vector3.up * 5.25f, V(1.1f, 0.4f, 1.1f), 0, Stone, 0, turn);
        }

        /// Plain brick: six columns of square-headed windows, the fifth from the right louvred, with the cream
        /// stone just turning each corner.
        static void SquareBrickBack(Maker m, Wall wall)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, SquareTop);
            foreach (var along in new[] { 0.22f, wall.Length - 0.22f }) m.Block(wall, Stone, along, SquareTop / 2, 0.44f, SquareTop, 0.08f);
            var pitch = (wall.Length - 1.1f) / 6;
            for (var column = 0; column < 6; column++)
            for (var row = 0; row < 10; row++)
            {
                var along = 0.55f + pitch * (column + 0.5f);
                var sill = 1.6f + row * 3.5f;
                var louvred = column == 4;
                m.Face(wall, louvred ? Dark : Glass, along - 0.42f, along + 0.42f, sill, sill + 2.1f, 0.03f);
                if (m.Far) continue;
                m.Block(wall, Stone, along, sill - 0.08f, 1, 0.15f, 0.14f);
                m.Block(wall, Brick, along, sill + 2.22f, 1, 0.24f, 0.05f);
                if (louvred)
                {
                    for (var slat = 0.2f; slat < 2.1f; slat += 0.26f) m.Block(wall, Metal, along, sill + slat, 0.84f, 0.07f, 0.08f, 0.02f);
                    continue;
                }
                foreach (var side in new[] { -1f, 1f }) m.Block(wall, Sash, along + side * 0.39f, sill + 1.05f, 0.07f, 2.1f, 0.06f, 0.02f);
                foreach (var at in new[] { 0.04f, 1.05f, 2.06f }) m.Block(wall, Sash, along, sill + at, 0.84f, 0.08f, 0.06f, 0.025f);
            }
            foreach (var at in new[] { 0.16f, 0.45f, 0.78f }) m.Block(wall, Brick, wall.Length * at, SquareTop + 0.5f, 1.1f, 0.9f, 0.5f, -0.36f);
            var flue = wall.P(wall.Length - 1.3f, 35.5f, 0.3f);
            m.Shape.Tube(0.22f, Dark, m.Far ? 5 : 10, flue, flue + Vector3.up * 5.4f);
        }

        /// The side against the neighbour, not seen in any picture: brick, with windows clear of the next roof.
        static void SquareBlindSide(Maker m, Wall wall)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, SquareTop);
            foreach (var along in new[] { 0.22f, wall.Length - 0.22f }) m.Block(wall, Stone, along, SquareTop / 2, 0.44f, SquareTop, 0.08f);
            for (var column = 0; column < 4; column++)
            for (var row = 3; row < 10; row++)
            {
                var along = wall.Length * (column + 0.5f) / 4;
                var sill = 1.6f + row * 3.5f;
                m.Face(wall, Glass, along - 0.5f, along + 0.5f, sill, sill + 2, 0.03f);
                if (!m.Far) m.Block(wall, Stone, along, sill - 0.08f, 1.2f, 0.15f, 0.14f);
            }
        }

        /// Ducts, plant and the penthouse toward the north-west, on the flat roof.
        static void SquareRoof(Maker m, Wall square, Wall front)
        {
            // In from the avenue, and from the face to the square toward the neighbour.
            Vector3 On(float deep, float across, float up) => front.P(front.Length / 2, up) - front.Out * deep - square.Out * (across - front.Length / 2);
            void Box(float deep, float across, float width, float height, float depth, ArtSlot slot, float lift = 0) =>
                m.Shape.Box(On(deep, across, SquareDeck + height / 2 + lift), V(width, height, depth), 0, slot, 0, square.Turn);
            Box(9.5f, 5.6f, 5, 3, 3.2f, Brick);
            Box(9.5f, 5.6f, 5.3f, 0.2f, 3.5f, Metal, 3);
            Box(3.2f, 5.8f, 1.8f, 1.2f, 1.6f, Metal);
            Box(3.4f, 2.4f, 2.4f, 0.9f, 1.4f, Metal);
            Box(12.8f, 2.2f, 1.6f, 1.4f, 1.6f, Metal);
            if (m.Far) return;
            foreach (var across in new[] { 1.4f, 3.6f })
                m.Shape.Tube(0.2f, Metal, 8, On(2, across, SquareDeck + 0.5f), On(12, across, SquareDeck + 0.5f));
            foreach (var deep in new[] { 5.5f, 11.5f })
                m.Shape.Lathe(On(deep, 2.6f, SquareDeck), Vector3.up, new[] { (0f, 0.6f), (0.7f, 0.6f), (0.7f, 0.42f), (1.0f, 0.42f), (1.0f, 0f) }, 12, Metal);
        }
    }
}
