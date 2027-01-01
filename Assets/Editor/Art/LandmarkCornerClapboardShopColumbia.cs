using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A one-storey shop built onto the front of a gabled clapboard house. Siding is the house, Paint the shop's
    /// cream boards, White the painted wall behind it, Red the shop's frame and blank signs.
    public static partial class LandmarkArt
    {
        static void CornerClapboardShopColumbia(Maker m, Vector2[] outline)
        {
            const float Base = 0.9f, Eave = 6.6f, Ridge = 9.1f, ShopTop = 4.2f, Split = 0.31f;
            var ring = CornerBRing(outline);
            Vector3 nw = ring[1], ne = ring[2], se = ring[3], sw = ring[0];
            Vector3 mw = Vector3.Lerp(nw, sw, Split), me = Vector3.Lerp(ne, se, Split);

            var front = CornerBLine(se, me);
            var rear = CornerBLine(mw, sw);
            var north = CornerBLine(me, mw);
            var south = CornerBLine(sw, se);
            if (Vector3.Dot(front.Out, me - mw) < 0) (front, rear, north, south) = (CornerBLine(me, se), CornerBLine(sw, mw), CornerBLine(mw, me), CornerBLine(se, sw));
            foreach (var wall in new[] { front, rear, north, south })
            {
                CornerBFill(m, wall, Brick, 0, wall.Length, 0, Base);
                CornerBFill(m, wall, Siding, 0, wall.Length, Base, Eave);
                if (!m.Far)
                    foreach (var along in new[] { 0.08f, wall.Length - 0.08f }) m.Block(wall, White, along, (Base + Eave) / 2, 0.16f, Eave - Base, 0.07f);
            }
            foreach (var wall in new[] { north, south })
            {
                CornerBShape(m, wall, Siding, 0, (0, Eave), (wall.Length, Eave), (wall.Length / 2, Ridge));
                foreach (var end in new[] { -0.25f, wall.Length + 0.25f }) m.Shape.Tube(0.1f, White, 4, wall.P(end, Eave - 0.1f, 0.3f), wall.P(wall.Length / 2, Ridge + 0.08f, 0.3f));
                CornerBWindow(m, wall, wall.Length / 2, Eave + 0.5f, 0.65f, 1, White, White, 1, 0.14f);
            }
            Vector3 up = Vector3.up, ridgeN = north.P(north.Length / 2, Ridge + 0.08f, 0.3f), ridgeS = south.P(south.Length / 2, Ridge + 0.08f, 0.3f);
            foreach (var (a, b, outward) in new[]
            {
                (north.P(-0.25f, Eave - 0.1f, 0.3f), south.P(south.Length + 0.25f, Eave - 0.1f, 0.3f), rear.Out),
                (north.P(north.Length + 0.25f, Eave - 0.1f, 0.3f), south.P(-0.25f, Eave - 0.1f, 0.3f), front.Out),
            })
            {
                var side = Vector3.Dot((a + b) / 2 - (ridgeN + ridgeS) / 2, outward) > 0 ? outward : -outward;
                m.Panel(Slate, side * 2.5f + up * 3.3f, a, b, ridgeS, ridgeN);
                m.Shape.Tube(0.09f, White, 4, a, b);
            }
            m.Shape.Box(Vector3.Lerp(ridgeS, ridgeN, 0.2f) + up * 0.35f, V(0.6f, 1.5f, 0.6f), 0, Brick, 0);

            for (var i = 0; i < 4; i++)
            {
                var along = front.Length * (i + 0.5f) / 4;
                CornerBWindow(m, front, along, 4.4f, 0.8f, 1.5f, White, White, 1, 0.16f);
                if (i != 2) CornerBWindow(m, front, along, 1.9f, 0.8f, 1.6f, White, White, 1, 0.16f);
            }
            var door = front.Length * 2.5f / 4;
            CornerBDoor(m, front, door, Base, 0.9f, ArtSlot.Door, White);
            m.Block(front, White, door, 3.7f, 1.6f, 0.16f, 0.6f);
            for (var step = 0; step < 4; step++) m.Block(front, White, door, (Base - step * 0.22f) / 2, 1.3f, Base - step * 0.22f, 0.28f, step * 0.28f);
            if (!m.Far)
                foreach (var side in new[] { -0.65f, 0.65f })
                    m.Shape.Tube(0.04f, White, 4, front.P(door + side, 0, 1.1f), front.P(door + side, 1, 1.1f), front.P(door + side, Base + 1, 0.1f));
            for (var i = 0; i < 2; i++) CornerBWindow(m, south, south.Length * (i + 0.5f) / 2, 4.4f, 0.8f, 1.5f, White, White, 1, 0.16f, false);

            var flight = north.Length / 2;
            m.Block(north, Dark, flight, Eave - 0.1f, 2.4f, 0.08f, 0.9f);
            m.Block(north, Dark, flight, Eave + 0.9f, 2.4f, 0.05f, 0.05f, 0.85f);
            foreach (var along in new[] { -1.15f, -0.4f, 0.4f, 1.15f }) m.Block(north, Dark, flight + along, Eave + 0.4f, 0.05f, 1, 0.05f, 0.85f);
            foreach (var proud in new[] { 0.35f, 0.85f })
            {
                m.Shape.Tube(0.05f, Dark, 4, north.P(flight - 1, ShopTop, proud), north.P(flight + 1.1f, Eave - 0.1f, proud));
                m.Shape.Tube(0.03f, Dark, 4, north.P(flight - 1, ShopTop + 0.9f, proud), north.P(flight + 1.1f, Eave + 0.8f, proud));
            }
            if (!m.Far)
                for (var i = 1; i < 8; i++) m.Block(north, Dark, flight - 1 + 2.1f * i / 8, Mathf.Lerp(ShopTop, Eave - 0.1f, i / 8f), 0.28f, 0.04f, 0.55f, 0.32f);

            const float Cut = 1.15f;
            Vector3 east0 = ne + (me - ne).normalized * Cut, north0 = ne + (nw - ne).normalized * Cut;
            Wall Facing(Vector3 a, Vector3 b) => Vector3.Dot(CornerBLine(a, b).Out, (a + b) / 2 - (mw + me + nw + ne) / 4) > 0 ? CornerBLine(a, b) : CornerBLine(b, a);
            var street = Facing(east0, me);
            var cut = Facing(north0, east0);
            var side_ = Facing(nw, north0);
            var west = Facing(mw, nw);
            foreach (var wall in new[] { street, cut }) CornerBFill(m, wall, Paint, 0, wall.Length, 0, ShopTop);
            CornerBFill(m, west, White, 0, west.Length, 0, ShopTop - 0.3f);
            CornerBFill(m, side_, White, 0, side_.Length, 0, ShopTop - 0.3f);
            // How far along the Columbia Street side, measured from the cut corner.
            float In(float from) => Vector3.Distance(side_.Start, north0) < 0.1f ? from : side_.Length - from;
            const float Boards = 2.9f;
            m.Face(side_, Paint, Mathf.Min(In(0), In(Boards)), Mathf.Max(In(0), In(Boards)), 0, ShopTop, 0.01f);
            foreach (var (wall, from, to) in new[] { (street, 0f, street.Length), (cut, 0f, cut.Length), (side_, Mathf.Min(In(0), In(Boards)), Mathf.Max(In(0), In(Boards))) })
            {
                m.Block(wall, Red, (from + to) / 2, ShopTop - 0.4f, to - from + 0.1f, 0.8f, 0.14f);
                m.Block(wall, White, (from + to) / 2, ShopTop + 0.03f, to - from + 0.2f, 0.08f, 0.24f);
                foreach (var along in new[] { from + 0.08f, to - 0.08f }) m.Block(wall, Red, along, ShopTop / 2, 0.22f, ShopTop, 0.12f);
            }
            m.Block(cut, Red, cut.Length / 2, ShopTop + 0.18f, cut.Length * 0.6f, 0.34f, 0.12f);
            CornerBDoor(m, cut, cut.Length / 2, 0.05f, 0.85f, White, White);
            foreach (var (wall, at) in new[] { (street, street.Length / 2), (side_, In(1.45f)) })
            {
                CornerBWindow(m, wall, at, 1.55f, 1.4f, 1.35f, White, White, 2, 0.14f);
                m.Block(wall, Red, at, 0.9f, 1.6f, 0.8f, 0.06f, 0.04f);
            }

            CornerBCap(m, Dark, ShopTop - 0.35f, mw, nw, north0, east0, me);
        }
    }
}
