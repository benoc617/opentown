using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Margaret Fuller House: a Federal box of three clapboard storeys on a painted brick basement, under
    /// a low hip roof, with a two-storey ell behind.
    public static partial class LandmarkArt
    {
        const float FullerSill = 1.6f, FullerEave = 11, FullerEll = 7.9f;

        static void FullerHouse(Maker m, Vector2[] outline)
        {
            Vector3 At(int i) => V(outline[i].x, 0, outline[i].y);
            var sides = Maker.Round(outline);
            // Vertex 5 to 0 faces Cherry Street; 0 to 1 is the side street.
            Vector3 right = At(5), left = At(0), depth = At(1) - At(0);
            var (a, b) = (left + depth * 0.7f, right + depth * 0.7f);
            var out_ = sides[5].Out;
            var side = sides[0].Out;

            var front = new Wall(right, left, out_);
            var south = new Wall(left, a, side);
            var north = new Wall(b, right, -side);
            var back = new Wall(a, b, -out_);
            foreach (var wall in new[] { front, south, north, back }) FullerShell(m, wall, FullerEave);

            var pitch = (front.Length - 0.7f) / 5;
            for (var i = 0; i < 5; i++)
            {
                var along = 0.35f + pitch * (i + 0.5f);
                if (i != 2) FullerWindow(m, front, along, 2.35f, 0.84f, 2.2f);
                FullerWindow(m, front, along, 5.55f, 0.84f, 2.2f);
                FullerWindow(m, front, along, 8.9f, 0.84f, 1.4f);
            }
            foreach (var (wall, columns) in new[] { (south, 2), (north, 2), (back, 3) })
                for (var i = 0; i < columns; i++)
                {
                    var along = wall.Length * (i + 0.5f) / columns;
                    // The ell covers the lower rear wall at that end.
                    if (wall.Start != back.Start || i == 2)
                    {
                        FullerWindow(m, wall, along, 2.35f, 0.85f, 2.2f);
                        FullerWindow(m, wall, along, 5.55f, 0.85f, 2.2f);
                    }
                    FullerWindow(m, wall, along, 8.9f, 0.85f, 1.4f);
                }
            foreach (var at in new[] { 0.3f, 0.7f }) FullerGrate(m, south, south.Length * at);

            // The ell stands back a little from the side street wall.
            var e0 = a - side * 0.3f;
            var e1 = left + depth - side * 0.3f;
            var across = (right - left) * 0.66f;
            var ellSouth = new Wall(e0, e1, side);
            var ellBack = new Wall(e1, e1 + across, -out_);
            var ellNorth = new Wall(e1 + across, e0 + across, -side);
            foreach (var wall in new[] { ellSouth, ellBack, ellNorth }) FullerShell(m, wall, FullerEll);
            FullerWindow(m, ellSouth, ellSouth.Length / 2, 2.35f, 0.85f, 2.0f);
            FullerWindow(m, ellSouth, ellSouth.Length / 2, 5.3f, 0.85f, 2.0f);
            foreach (var at in new[] { 0.3f, 0.7f })
            {
                FullerWindow(m, ellBack, ellBack.Length * at, 2.35f, 0.85f, 2.0f);
                FullerWindow(m, ellBack, ellBack.Length * at, 5.3f, 0.85f, 2.0f);
            }
            var rise = Vector3.up * FullerEll;
            m.Panel(Slate, Vector3.up, e0 + rise + Vector3.up * 0.5f, e0 + across + rise + Vector3.up * 0.5f, e1 + across + rise, e1 + rise);
            m.Panel(Siding, side, e0 + rise, e0 + rise + Vector3.up * 0.5f, e1 + rise);
            m.Panel(Siding, -side, e0 + across + rise, e0 + across + rise + Vector3.up * 0.5f, e1 + across + rise);

            FullerRoof(m, right, left, a, b, out_);
            FullerPorch(m, front, front.Length / 2);
            FullerDownpipe(m, front, front.Length - 0.32f);
            FullerHedge(m, front);
        }

        /// Red painted brick below, clapboard above, with white water table, corner boards and cornice.
        static void FullerShell(Maker m, Wall wall, float eave)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, FullerSill);
            // Boards are mapped in bays and storeys, as the town's own clapboard walls are.
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(0, FullerSill), wall.P(wall.Length, FullerSill), wall.P(wall.Length, eave), wall.P(0, eave));
            m.Band(wall, Sash, FullerSill + 0.08f, 0.18f, 0.14f);
            foreach (var along in new[] { 0.1f, wall.Length - 0.1f }) m.Block(wall, Sash, along, (FullerSill + eave) / 2, 0.2f, eave - FullerSill, 0.07f);
            m.Band(wall, Sash, eave - 0.18f, 0.3f, 0.14f);
            m.Band(wall, Sash, eave + 0.02f, 0.14f, 0.5f);
        }

        /// A double-hung window, six panes over six, in a slender white frame.
        static void FullerWindow(Maker m, Wall wall, float along, float sill, float width, float height)
        {
            var half = width / 2;
            m.Face(wall, Glass, along - half, along + half, sill, sill + height, 0.03f);
            if (m.Far)
            {
                // Without a rim of white the distant house has black holes for windows.
                m.Face(wall, Sash, along - half - 0.09f, along + half + 0.09f, sill - 0.1f, sill + height + 0.1f, 0.015f);
                return;
            }
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Sash, along + side * (half + 0.035f), sill + height / 2, 0.09f, height + 0.1f, 0.09f);
            m.Block(wall, Sash, along, sill - 0.05f, width + 0.22f, 0.1f, 0.14f);
            m.Block(wall, Sash, along, sill + height + 0.06f, width + 0.2f, 0.12f, 0.12f);
            m.Block(wall, Sash, along, sill + height / 2, width, 0.08f, 0.05f, 0.03f);
            foreach (var column in new[] { -1f, 1f }) m.Block(wall, Sash, along + column * width / 6, sill + height / 2, 0.028f, height, 0.03f, 0.035f);
            foreach (var at in new[] { 0.25f, 0.75f }) m.Block(wall, Sash, along, sill + height * at, width, 0.028f, 0.03f, 0.033f);
        }

        static void FullerGrate(Maker m, Wall wall, float along)
        {
            m.Face(wall, Dark, along - 0.35f, along + 0.35f, 0.3f, 1.2f, 0.03f);
            if (m.Far) return;
            for (var bar = -2; bar <= 2; bar++) m.Block(wall, Metal, along + bar * 0.14f, 0.75f, 0.035f, 0.9f, 0.03f, 0.04f);
        }

        /// A low hip over the main box, its ridge running the length of the front, and the small chimney.
        static void FullerRoof(Maker m, Vector3 right, Vector3 left, Vector3 a, Vector3 b, Vector3 out_)
        {
            const float over = 0.4f, rise = 1.7f;
            var along = (left - right).normalized;
            var up = Vector3.up * (FullerEave + 0.08f);
            Vector3 r = right + up + (out_ - along) * over, l = left + up + (out_ + along) * over;
            Vector3 la = a + up + (along - out_) * over, rb = b + up - (along + out_) * over;
            var half = Vector3.Distance(r, rb) / 2;
            var ridge0 = (r + rb) / 2 + along * half + Vector3.up * rise;
            var ridge1 = (l + la) / 2 - along * half + Vector3.up * rise;
            m.Panel(Slate, Vector3.up * half + out_ * rise, r, l, ridge1, ridge0);
            m.Panel(Slate, Vector3.up * half - out_ * rise, la, rb, ridge0, ridge1);
            m.Panel(Slate, Vector3.up * half - along * rise, rb, r, ridge0);
            m.Panel(Slate, Vector3.up * half + along * rise, l, la, ridge1);
            m.Panel(Sash, Vector3.down, r, l, la, rb);
            var chimney = Vector3.Lerp(ridge0, ridge1, 0.5f) - out_ * 1.2f;
            var turn = Quaternion.LookRotation(out_);
            m.Shape.Box(chimney + Vector3.down * 0.1f, V(0.7f, 1.6f, 0.5f), 0, Brick, 0, turn);
            m.Shape.Box(chimney + Vector3.up * 0.76f, V(0.85f, 0.14f, 0.65f), 0, Metal, 0, turn);
        }

        /// The small flat-roofed porch on two round columns, its wooden steps and rails, and the rusty sculpture.
        static void FullerPorch(Maker m, Wall wall, float middle)
        {
            m.Face(wall, ArtSlot.Door, middle - 0.55f, middle + 0.55f, FullerSill, 4.1f, 0.04f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Sash, middle + side * 0.66f, 2.95f, 0.2f, 2.7f, 0.12f);
            m.Block(wall, Sash, middle, 4.35f, 1.6f, 0.26f, 0.16f);
            if (!m.Far)
            {
                m.Face(wall, Glass, middle - 0.36f, middle + 0.36f, 3.25f, 3.85f, 0.05f);
                m.Block(wall, Sash, middle, 3.55f, 0.04f, 0.6f, 0.03f, 0.05f);
                foreach (var side in new[] { -1f, 1f }) m.Block(wall, ArtSlot.Door, middle + side * 0.25f, 2.35f, 0.34f, 1.1f, 0.04f, 0.04f);
            }

            m.Block(wall, Brick, middle, FullerSill / 2 - 0.05f, 2.5f, FullerSill - 0.1f, 1.3f);
            m.Block(wall, Trim, middle, FullerSill - 0.05f, 2.6f, 0.1f, 1.36f);
            foreach (var side in new[] { -1f, 1f })
            {
                var foot = wall.P(middle + side * 0.98f, FullerSill, 1.15f);
                m.Shape.Lathe(foot, Vector3.up, new[] { (0f, 0.19f), (0.14f, 0.19f), (0.18f, 0.14f), (2.62f, 0.115f), (2.68f, 0.17f), (2.8f, 0.17f) }, m.Far ? 6 : 14, Sash);
            }
            m.Block(wall, Sash, middle, 4.62f, 2.4f, 0.42f, 1.34f);
            m.Block(wall, Sash, middle, 4.9f, 2.65f, 0.16f, 1.48f);

            for (var step = 0; step < 6; step++)
                m.Block(wall, Trim, middle, (step + 0.5f) * FullerSill / 7, 1.5f, FullerSill / 7, (6 - step) * 0.22f, 1.3f);
            foreach (var side in new[] { -1f, 1f })
            {
                float at = middle + side * 0.75f, far = 1.3f + 5.5f * 0.22f;
                m.Shape.Tube(0.04f, Trim, m.Far ? 4 : 6, wall.P(at, 0.1f, far), wall.P(at, 1.05f, far), wall.P(at, FullerSill + 0.9f, 1.25f), wall.P(at, FullerSill, 1.25f));
                m.Shape.Tube(0.035f, Trim, m.Far ? 4 : 6, wall.P(at + side * 0.4f, FullerSill + 0.9f, 1.25f), wall.P(at, FullerSill + 0.9f, 1.25f));
                if (m.Far) continue;
                for (var i = 1; i < 5; i++)
                {
                    var t = i / 5f;
                    var proud = Mathf.Lerp(1.25f, far, t);
                    var high = Mathf.Lerp(FullerSill + 0.9f, 1.05f, t);
                    m.Shape.Tube(0.022f, Trim, 4, wall.P(at, high - 0.85f, proud), wall.P(at, high, proud));
                }
            }

            // Two bowed blades of rusty steel crossing, just left of the door.
            var base_ = wall.P(middle + 1.15f, 0, 2.55f);
            foreach (var side in new[] { -1f, 1f })
                m.Shape.Tube(0.07f, Accent, m.Far ? 4 : 6, base_ + wall.Along * side * 0.1f, base_ + wall.Along * side * 0.34f + Vector3.up * 1.6f,
                    base_ + wall.Along * side * 0.24f + Vector3.up * 3.2f, base_ - wall.Along * side * 0.08f + Vector3.up * 4.3f);
            m.Shape.Tube(0.12f, Accent, m.Far ? 4 : 6, base_, base_ + Vector3.up * 2.1f);
        }

        static void FullerDownpipe(Maker m, Wall wall, float along) =>
            m.Shape.Tube(0.055f, Metal, m.Far ? 4 : 6, wall.P(along, FullerEave - 0.1f, 0.4f), wall.P(along, FullerEave - 0.6f, 0.14f), wall.P(along, 0.35f, 0.14f), wall.P(along, 0.1f, 0.45f));

        /// A clipped hedge along the front, parted for the steps and the sculpture.
        static void FullerHedge(Maker m, Wall wall)
        {
            var middle = wall.Length / 2;
            foreach (var (from, to) in new[] { (0.2f, middle - 1.15f), (middle + 1.6f, wall.Length - 0.1f) })
            {
                m.Shape.Box(wall.P((from + to) / 2, 0.62f, 2.35f), V(to - from, 1.24f, 0.7f), m.Far ? 0 : 0.16f, Leaf, m.Far ? 0 : 2, wall.Turn);
            }
        }
    }
}
