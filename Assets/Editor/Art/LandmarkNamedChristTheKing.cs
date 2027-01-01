using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Christ the King: a red brick Romanesque church with a square tower in the middle of its front under a
    /// slate pyramid, little polygonal bays at the front corners, round-headed windows between pilasters down
    /// the sides and a lower wing behind. Drawn in the church's own frame, the front at -Z.
    public static partial class LandmarkArt
    {
        const float KingLeft = -6.32f, KingRight = 7.18f, KingFront = -5.7f, KingRear = 22.4f, KingEnd = 28.35f, KingEave = 10, KingRidge = 15, KingMid = (KingLeft + KingRight) / 2;

        static void NamedChristTheKing(Maker m, Vector2[] outline)
        {
            var into = (outline[1] - outline[0]).normalized;
            ChurchFrame(m, into);
            KingNave(m);
            KingWing(m);
            KingTower(m);
            foreach (var x in new[] { KingLeft + 1.9f, KingRight - 1.9f }) KingBay(m, x);
            var front = ChurchWall(Vector3.back, KingFront);
            foreach (var x in new[] { KingLeft + 1.9f, KingRight - 1.9f }) NamedGroup1Arch(m, front, x, 6.6f, 8.6f, 0.55f, 0.55f, 0.24f, Brownstone, Dark);
        }

        static void KingCorbels(Maker m, Wall wall, float from, float to, float up)
        {
            NamedGroup1Block(m, wall, Brick, (from + to) / 2, up + 0.25f, to - from + 0.2f, 0.3f, 0.34f);
            NamedGroup1Teeth(m, wall, Brick, up - 0.08f, 0.55f, V(0.28f, 0.36f, 0.22f), from, to);
        }

        static void KingNave(Maker m)
        {
            var front = ChurchWall(Vector3.back, KingFront);
            var rear = ChurchWall(Vector3.forward, KingRear);
            foreach (var wall in new[] { front, rear })
            {
                m.Face(wall, Brick, KingLeft, KingRight, 0, KingEave);
                ChurchGable(m, wall, Brick, KingLeft, KingRight, KingEave, KingRidge);
                foreach (var x in new[] { KingLeft, KingRight })
                    ChurchRail(m, Brownstone, wall.P(x, KingEave, 0.08f), wall.P(KingMid, KingRidge + 0.08f, 0.08f), 0.3f, 0.24f);
            }
            ChurchRoof(m, true, KingLeft - 0.35f, KingRight + 0.35f, KingFront + 0.1f, KingRear - 0.1f, KingEave - 0.1f, KingRidge);
            foreach (var (outward, plane) in new[] { (Vector3.left, KingLeft), (Vector3.right, KingRight) })
            {
                var side = ChurchWall(outward, plane);
                m.Face(side, Brick, KingFront, KingRear, 0, KingEave);
                NamedGroup1Block(m, side, Brownstone, (KingFront + KingRear) / 2, 2.1f, KingRear - KingFront, 0.26f, 0.16f);
                KingCorbels(m, side, KingFront, KingRear, KingEave - 0.65f);
                var bay = (KingRear - KingFront) / 7;
                for (var i = 0; i < 7; i++)
                {
                    var along = KingFront + bay * (i + 0.5f);
                    NamedGroup1Arch(m, side, along, 3, 7.3f, 0.7f, 0.7f, 0.26f, Brick, Dark, Brownstone);
                    NamedGroup1Window(m, side, along, 0.7f, 1, 0.8f, Brownstone, Dark);
                }
                for (var i = 0; i <= 7; i++)
                    NamedGroup1Block(m, side, Brick, KingFront + bay * i + (i == 0 ? 0.3f : i == 7 ? -0.3f : 0), (KingEave - 0.8f) / 2, 0.6f, KingEave - 0.8f, 0.26f);
            }
        }

        static void KingWing(Maker m)
        {
            const float eave = 6.6f, ridge = 10;
            var rear = ChurchWall(Vector3.forward, KingEnd);
            m.Face(rear, Brick, KingLeft, KingRight, 0, eave);
            ChurchGable(m, rear, Brick, KingLeft, KingRight, eave, ridge);
            foreach (var (outward, plane) in new[] { (Vector3.left, KingLeft), (Vector3.right, KingRight) })
            {
                var side = ChurchWall(outward, plane);
                m.Face(side, Brick, KingRear, KingEnd, 0, eave);
                KingCorbels(m, side, KingRear, KingEnd, eave - 0.6f);
                for (var z = KingRear + 1.1f; z < KingEnd - 0.5f; z += 1.9f) NamedGroup1Arch(m, side, z, 2.4f, 4.6f, 0.45f, 0.45f, 0.2f, Brick, Dark);
            }
            ChurchRoof(m, true, KingLeft - 0.3f, KingRight + 0.3f, KingRear, KingEnd + 0.2f, eave - 0.1f, ridge);
        }

        static void KingTower(Maker m)
        {
            const float half = 2.75f, cz = -8.75f + half, eave = 24.6f;
            var walls = m.Tower(KingMid, cz, half, Brick, 0, eave);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                var front = wall.Out.z < -0.5f;
                foreach (var along in new[] { 0.35f, wall.Length - 0.35f }) NamedGroup1Block(m, wall, Brick, along, eave / 2, 0.7f, eave, 0.18f);
                KingCorbels(m, wall, 0.7f, wall.Length - 0.7f, 14);
                KingCorbels(m, wall, 0.7f, wall.Length - 0.7f, 18);
                KingCorbels(m, wall, 0, wall.Length, eave - 0.35f);
                // Three blind lights, an oculus and then the belfry's pair.
                foreach (var at in new[] { -1.1f, 0, 1.1f }) NamedGroup1Arch(m, wall, centre + at, 9.2f, at == 0 ? 12.4f : 11.8f, 0.38f, 0.38f, 0.18f, Brick, Dark);
                NamedGroup1Disc(m, wall, Glass, centre, 16.3f, 0.6f, 0.04f);
                NamedGroup1Disc(m, wall, Brownstone, centre, 16.3f, 0.82f, 0.08f, 0.6f);
                foreach (var at in new[] { -0.78f, 0.78f })
                {
                    NamedGroup1Arch(m, wall, centre + at, 19.4f, 22.2f, 0.55f, 0.55f, 0.26f, Brownstone, Dark, null, Dark);
                    if (!m.Far)
                        for (var slat = 19.6f; slat < 22.3f; slat += 0.4f) NamedGroup1Quad(m, wall, Metal, centre + at, slat, 1, 0.12f, 0.07f);
                }
                if (!front) continue;
                NamedGroup1Arch(m, wall, centre, 0.9f, 3.9f, 1.15f, 1.15f, 0.5f, Brownstone, Dark, Brownstone, ArtSlot.Door);
                NamedGroup1Arch(m, wall, centre, 6.1f, 7.4f, 0.6f, 0.6f, 0.22f, Brownstone, Dark);
                for (var step = 0; step < 4; step++)
                    NamedGroup1Block(m, wall, Stone, centre, 0.11f + step * 0.22f, 5 - step * 0.4f, 0.22f, 1.2f - step * 0.3f);
            }
            NamedGroup1Pyramid(m, KingMid, cz, half + 0.4f, eave + 0.1f, 28.2f);
            m.Panel(Trim, Vector3.down, V(KingMid - half - 0.4f, eave + 0.1f, cz - half - 0.4f), V(KingMid + half + 0.4f, eave + 0.1f, cz - half - 0.4f), V(KingMid + half + 0.4f, eave + 0.1f, cz + half + 0.4f), V(KingMid - half - 0.4f, eave + 0.1f, cz + half + 0.4f));
            m.Shape.Tube(0.06f, Metal, 4, V(KingMid, 28.1f, cz), V(KingMid, 29.2f, cz));
        }

        /// A half-octagon against the front, under its own cap.
        static void KingBay(Maker m, float x)
        {
            const float radius = 1.55f, top = 5.6f;
            var z = KingFront;
            Vector3 On(int i, float r, float up) => V(x - Mathf.Cos(i * Mathf.PI / 4) * r, up, z - Mathf.Sin(i * Mathf.PI / 4) * r);
            for (var i = 0; i < 4; i++)
            {
                var wall = new Wall(On(i, radius, 0), On(i + 1, radius, 0), On(i, radius, 0) + On(i + 1, radius, 0) - V(x, 0, z) * 2);
                m.Face(wall, Brick, 0, wall.Length, 0, top);
                KingCorbels(m, wall, 0, wall.Length, top - 0.4f);
                NamedGroup1Arch(m, wall, wall.Length / 2, 2.2f, 3.6f, 0.3f, 0.3f, 0.14f, Brownstone, Dark);
                m.Panel(Slate, wall.Out + Vector3.up, On(i, radius + 0.25f, top + 0.1f), On(i + 1, radius + 0.25f, top + 0.1f), V(x, top + 1.9f, z));
            }
        }
    }
}
