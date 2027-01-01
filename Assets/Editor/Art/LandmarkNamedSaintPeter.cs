using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Saint Peter's: a buttressed brick nave along Sellers Street under grey slate, and a square tower at the
    /// corner on the avenue with the door in a limestone frontispiece. Brownstone is the limestone dressing and
    /// Paint the stucco of the west gable. Drawn in the church's own frame, -X being Sellers Street.
    public static partial class LandmarkArt
    {
        const float PeterLeft = -4.45f, PeterRight = 7.14f, PeterFront = -12.65f, PeterRear = 11.35f, PeterEave = 9.6f, PeterRidge = 15, PeterTower = 4.9f, PeterTop = 22;

        static void NamedSaintPeter(Maker m, Vector2[] outline)
        {
            var into = (outline[0] - outline[3]).normalized;
            ChurchFrame(m, into);
            PeterGables(m);
            PeterSide(m);
            PeterTowerPart(m);
            PeterFrontDetails(m);
        }

        static void PeterGables(Maker m)
        {
            var mid = (PeterLeft + PeterRight) / 2;
            var front = ChurchWall(Vector3.back, PeterFront);
            var rear = ChurchWall(Vector3.forward, PeterRear);
            var north = ChurchWall(Vector3.right, PeterRight);
            m.Face(front, Brick, PeterLeft, PeterRight, 0, PeterEave);
            ChurchGable(m, front, Brick, PeterLeft, PeterRight, PeterEave, PeterRidge);
            m.Face(rear, Brick, PeterLeft, PeterRight, 0, 6);
            m.Face(rear, Paint, PeterLeft, PeterRight, 6, PeterEave);
            ChurchGable(m, rear, Paint, PeterLeft, PeterRight, PeterEave, PeterRidge);
            NamedGroup1Lancet(m, rear, mid, 8.2f, 10.8f, 0.55f, Brownstone, 0.18f, 1);
            // Unseen: plain brick.
            m.Face(north, Brick, PeterFront, PeterRear, 0, PeterEave);
            ChurchRoof(m, true, PeterLeft - 0.3f, PeterRight + 0.3f, PeterFront + 0.25f, PeterRear - 0.25f, PeterEave - 0.15f, PeterRidge - 0.15f);
            foreach (var wall in new[] { front, rear })
            foreach (var end in new[] { PeterLeft, PeterRight })
            {
                // At the front the tower stands where the left rake would start.
                var x = wall.Out.z < 0 ? Mathf.Max(end, PeterLeft + PeterTower) : end;
                var up = Mathf.Lerp(PeterEave, PeterRidge + 0.08f, (x - end) / (mid - end));
                ChurchRail(m, Brownstone, wall.P(x, up, -0.05f), wall.P(mid, PeterRidge + 0.08f, -0.05f), 0.35f, 0.22f);
            }
            NamedGroup1Block(m, front, Brownstone, mid, PeterRidge + 0.55f, 0.18f, 1, 0.18f, -0.18f);
            NamedGroup1Block(m, front, Brownstone, mid, PeterRidge + 0.75f, 0.6f, 0.18f, 0.18f, -0.18f);
        }

        static void PeterSide(Maker m)
        {
            var side = ChurchWall(Vector3.left, PeterLeft);
            const float from = PeterFront + PeterTower;
            m.Face(side, Brick, from, PeterRear, 0, PeterEave);
            NamedGroup1Block(m, side, Metal, (from + PeterRear) / 2, PeterEave, PeterRear - from, 0.26f, 0.3f);
            var bay = (PeterRear - from) / 6;
            for (var i = 0; i < 6; i++)
            {
                var along = from + bay * (i + 0.5f);
                NamedGroup1Lancet(m, side, along, 5.9f, 8, 0.52f, Brick, 0.14f);
                if (!m.Far) m.Face(side, Dark, along - 0.52f, along + 0.52f, 5.9f, 6.5f, 0.07f);
                if (i > 0)
                {
                    NamedGroup1Arch(m, side, along, 1.5f, 2.8f, 0.72f, 0.2f, 0.14f, Brick, ArtSlot.Door);
                    if (!m.Far)
                        for (var bar = -2; bar <= 2; bar++) NamedGroup1Quad(m, side, Dark, along + bar * 0.24f, 1.55f, 0.04f, 1.25f, 0.06f);
                }
                else
                {
                    // The side door under its copper hood.
                    NamedGroup1Arch(m, side, along, 0.8f, 3.2f, 0.7f, 0.45f, 0.14f, Sash, Dark, null, ArtSlot.Door);
                    NamedGroup1Block(m, side, Metal, along, 4.1f, 2.1f, 0.16f, 0.7f);
                }
                if (i < 5) NamedGroup1Buttress(m, side, along + bay / 2, 0.62f, 0.7f, 2.3f, 6.2f, 8.9f);
            }
            NamedGroup1Buttress(m, side, PeterRear - 0.35f, 0.7f, 0.7f, 2.3f, 6.2f, 8.9f);
        }

        static void PeterTowerPart(Maker m)
        {
            const float half = PeterTower / 2, cx = PeterLeft + half, cz = PeterFront + half;
            var walls = m.Tower(cx, cz, half - 0.06f, Brick, 0, PeterTop);
            foreach (var wall in walls)
            {
                var centre = wall.Length / 2;
                var street = wall.Out.x < -0.5f || wall.Out.z < -0.5f;
                foreach (var up in new[] { 6.2f, 13.2f }) NamedGroup1Block(m, wall, Brownstone, centre, up, wall.Length + 0.2f, 0.22f, 0.14f);
                NamedGroup1Block(m, wall, Brownstone, centre, PeterTop, wall.Length + 0.3f, 0.28f, 0.2f);
                // Clasping buttresses at the corners, stepped back once.
                foreach (var along in new[] { 0.35f, wall.Length - 0.35f })
                {
                    NamedGroup1Block(m, wall, Brick, along, 3.1f, 0.7f, 6.2f, 0.34f);
                    NamedGroup1Block(m, wall, Brick, along, 9.7f, 0.6f, 7, 0.22f);
                    NamedGroup1Block(m, wall, Brick, along, 17.4f, 0.5f, 8.4f, 0.1f);
                    NamedGroup1Block(m, wall, Brownstone, along, 6.4f, 0.74f, 0.4f, 0.38f);
                    NamedGroup1Block(m, wall, Brownstone, along, 13.4f, 0.64f, 0.4f, 0.26f);
                }
                NamedGroup1Teeth(m, wall, Brownstone, 15.3f, 0.6f, V(0.26f, 0.34f, 0.12f), 0.7f, wall.Length - 0.7f);
                // Three louvred openings to a side in the belfry.
                foreach (var at in new[] { -1.05f, 0, 1.05f })
                {
                    NamedGroup1Lancet(m, wall, centre + at, 17.4f, 19.6f, 0.38f, Brownstone, 0.16f);
                    if (!m.Far)
                        for (var slat = 17.6f; slat < 20; slat += 0.35f) NamedGroup1Quad(m, wall, Dark, centre + at, slat, 0.68f, 0.14f, 0.07f);
                }
                if (street) NamedGroup1Lancet(m, wall, centre, 8.2f, 11.4f, 0.6f, Brownstone, 0.26f, 1);
            }
            m.Panel(Slate, Vector3.up, V(PeterLeft, PeterTop - 0.4f, PeterFront), V(PeterLeft + PeterTower, PeterTop - 0.4f, PeterFront), V(PeterLeft + PeterTower, PeterTop - 0.4f, PeterFront + PeterTower), V(PeterLeft, PeterTop - 0.4f, PeterFront + PeterTower));
        }

        static void PeterFrontDetails(Maker m)
        {
            var front = ChurchWall(Vector3.back, PeterFront);
            const float door = PeterLeft + PeterTower / 2;
            NamedGroup1Block(m, front, Brownstone, door, 2.75f, 3.2f, 5.5f, 0.42f);
            var face = new Wall(front.P(0, 0, 0.4f), front.P(1, 0, 0.4f), front.Out);
            ChurchFill(m, face, ArtSlot.Door, door, 0.1f, 2.7f, 1, 1.3f, 0.06f);
            ChurchRing(m, face, Brownstone, door, 2.7f, 1, 1.3f, 0.34f, 0.2f);
            if (!m.Far)
            {
                NamedGroup1Block(m, face, Dark, door, 1.9f, 0.06f, 3.6f, 0.04f, 0.05f);
                foreach (var up in new[] { 0.9f, 2.4f }) NamedGroup1Block(m, face, Dark, door, up, 1.9f, 0.08f, 0.04f, 0.05f);
                for (var step = 0; step < 2; step++)
                    NamedGroup1Block(m, front, Stone, door, 0.08f + step * 0.1f, 3 - step * 0.5f, 0.16f, 0.55f, 0.4f - step * 0.2f);
            }
            // The nave's great window, three lights under one arch, and a lancet beside it.
            NamedGroup1Lancet(m, front, 3.2f, 4.2f, 8.2f, 1.35f, Brownstone, 0.28f, 2, Brownstone, 1.3f);
            NamedGroup1Lancet(m, front, 5.9f, 3.4f, 5.4f, 0.4f, Brownstone, 0.18f);
            NamedGroup1Block(m, front, Brownstone, (door + 1.6f + PeterRight) / 2, 2.9f, PeterRight - door - 1.6f, 0.2f, 0.14f);
        }
    }
}
