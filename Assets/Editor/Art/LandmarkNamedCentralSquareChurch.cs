using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The red brick Gothic church at Central Square. Drawn straight in the map's frame: the rose window front
    /// and the tower are at +X, the cross-gabled hall at -X. Accent is the red courses in the slate, Paint the
    /// spire's grey-green slates, Metal its verdigris.
    public static partial class LandmarkArt
    {
        // The hall (parish end), the nave with its aisles, and the tower. Across in map units, up in metres.
        const float ChurchHallWest = -17.3f, ChurchHallEast = -6.6f, ChurchSouth = -9.55f, ChurchNorth = 8.6f;
        const float ChurchHallEave = 8.5f, ChurchHallRidge = 16.2f, ChurchHallApex = 17.2f;
        const float ChurchNaveSouth = -8.6f, ChurchNaveNorth = -1.2f, ChurchAisleNorth = 1.15f, ChurchEast = 13.9f;
        const float ChurchAisleEave = 8.4f, ChurchNaveEave = 12.3f, ChurchNaveRidge = 21;
        const float ChurchTowerX = 13.25f, ChurchTowerZ = -7.95f, ChurchTowerHalf = 1.55f, ChurchTowerTop = 25, ChurchSpireTip = 53;

        static void NamedCentralSquareChurch(Maker m, Vector2[] outline)
        {
            CentralChurchHall(m);
            CentralChurchNave(m);
            CentralChurchFront(m);
            CentralChurchTower(m);
            CentralChurchVestibule(m);
        }

        /// Granite footing and the low arched cellar lights along a wall.
        static void CentralChurchFoot(Maker m, Wall wall, float from, float to)
        {
            CentralChurchTrim(m, wall, Stone, (from + to) / 2, 0.22f, to - from, 0.44f, 0.16f);
            CentralChurchTrim(m, wall, Brownstone, (from + to) / 2, 1.5f, to - from, 0.2f, 0.12f);
            if (m.Far) return;
            for (var at = from + 1.1f; at < to - 0.8f; at += 2.4f)
                NamedRiverFill(m, wall, Dark, at, 0.5f, 0.85f, 0.34f, 1.05f, 0.05f);
        }

        /// Mouldings and buttresses, too slight to draw from far off.
        static void CentralChurchTrim(Maker m, Wall wall, ArtSlot slot, float along, float up, float width, float height, float depth, float proud = 0)
        {
            if (!m.Far) m.Block(wall, slot, along, up, width, height, depth, proud);
        }

        static void CentralChurchButtress(Maker m, Wall wall, float along, float width, float depth, params float[] tops)
        {
            if (!m.Far) ChurchButtress(m, wall, along, width, depth, tops);
        }

        /// A stepped coping up one side of a gable, with the brick teeth that notch it.
        static void CentralChurchRake(Maker m, Wall wall, float foot, float eave, float mid, float apex)
        {
            ChurchRail(m, Brownstone, wall.P(foot, eave, 0.05f), wall.P(mid, apex, 0.05f), 0.4f, 0.3f);
            if (m.Far) return;
            var teeth = Mathf.RoundToInt((apex - eave) / 0.85f);
            for (var i = 1; i < teeth; i++)
            {
                var at = Vector3.Lerp(wall.P(foot, eave, 0.08f), wall.P(mid, apex, 0.08f), i / (float)teeth);
                m.Shape.Box(at + Vector3.up * 0.25f, V(0.24f, 0.28f, 0.24f), 0, Brick, 0, wall.Turn);
            }
        }

        static void CentralChurchGableEnd(Maker m, Wall wall, float from, float to, float eave, float apex)
        {
            var mid = (from + to) / 2;
            ChurchGable(m, wall, Brick, from, to, eave, apex);
            CentralChurchRake(m, wall, from, eave, mid, apex + 0.15f);
            CentralChurchRake(m, wall, to, eave, mid, apex + 0.15f);
            CentralChurchTrim(m, wall, Brownstone, mid, apex + 0.45f, 0.3f, 0.6f, 0.3f);
        }

        /// The lattice of darker brick set high in a gable, as rows of small diamonds.
        static void CentralChurchDiaper(Maker m, Wall wall, float along, float low, float halfWide, int rows)
        {
            if (m.Far) return;
            for (var row = 0; row < rows; row++)
            {
                var half = halfWide * (1 - row / (float)(rows + 1));
                for (var at = -half + (row % 2) * 0.21f; at <= half; at += 0.42f)
                {
                    var up = low + row * 0.32f;
                    m.Panel(Brownstone, wall.Out, wall.P(along + at - 0.16f, up, 0.03f), wall.P(along + at, up + 0.2f, 0.03f), wall.P(along + at + 0.16f, up, 0.03f), wall.P(along + at, up - 0.2f, 0.03f));
                }
            }
        }

        static void CentralChurchChimney(Maker m, float x, float z, float foot, float top)
        {
            m.Shape.Box(V(x, (foot + top) / 2, z), V(0.6f, top - foot, 0.75f), 0, Brick, 0, unit: new Vector2(Walls.Bay, Walls.Storey));
            m.Shape.Box(V(x, top - 0.6f, z), V(0.75f, 0.18f, 0.9f), 0, Brownstone, 0);
            m.Shape.Box(V(x, top + 0.1f, z), V(0.76f, 0.24f, 0.92f), 0, Brownstone, 0);
        }

        /// A slope of slates with two courses of red through it. `low` and `high` are its eave and ridge edges.
        static void CentralChurchSlope(Maker m, Vector3 low0, Vector3 low1, Vector3 high1, Vector3 high0)
        {
            var normal = Vector3.Cross(low1 - low0, high0 - low0);
            if (normal.y < 0) normal = -normal;
            m.Panel(Slate, normal, low0, low1, high1, high0);
            if (m.Far) return;
            var lift = normal.normalized * 0.03f;
            foreach (var (from, to) in new[] { (0.24f, 0.33f), (0.6f, 0.69f) })
                m.Panel(Accent, normal, Vector3.Lerp(low0, high0, from) + lift, Vector3.Lerp(low1, high1, from) + lift, Vector3.Lerp(low1, high1, to) + lift, Vector3.Lerp(low0, high0, to) + lift);
        }

        static void CentralChurchHall(Maker m)
        {
            const float mid = (ChurchHallWest + ChurchHallEast) / 2;
            // The two gabled ends, alike: paired windows, five lancets over them and a door toward Franklin Street.
            foreach (var wall in new[] { ChurchWall(Vector3.forward, ChurchNorth), ChurchWall(Vector3.back, ChurchSouth) })
            {
                m.Face(wall, Brick, ChurchHallWest, ChurchHallEast, 0, ChurchHallEave);
                CentralChurchGableEnd(m, wall, ChurchHallWest, ChurchHallEast, ChurchHallEave, ChurchHallApex);
                CentralChurchFoot(m, wall, ChurchHallWest + 2.9f, ChurchHallEast);
                foreach (var at in new[] { ChurchHallWest + 0.35f, ChurchHallWest + 3.1f, ChurchHallEast - 0.35f })
                    CentralChurchButtress(m, wall, at, 0.55f, 0.6f, 4.2f, 7.4f);
                NamedRiverLancet(m, wall, ChurchHallWest + 1.75f, 1.3f, 4.2f, 0.75f, Brownstone, 0.22f, false, 1.4f, ArtSlot.Door);
                for (var step = 0; step < 4; step++)
                    CentralChurchTrim(m, wall, Stone, ChurchHallWest + 1.75f, 0.16f + step * 0.32f - (step == 0 ? 0 : 0.16f), 2.1f, 0.32f, 1.1f - step * 0.25f);
                foreach (var pair in new[] { mid - 1.15f, mid + 1.35f })
                    foreach (var side in new[] { -0.48f, 0.48f })
                        NamedRiverLancet(m, wall, pair + side, 2.4f, 4.9f, 0.34f, Brownstone, 0.13f);
                NamedRiverLancet(m, wall, ChurchHallEast - 1.25f, 2.4f, 4.9f, 0.4f, Brownstone);
                for (var i = -2; i <= 2; i++) NamedRiverLancet(m, wall, mid + i * 1.02f, 7.4f, i == 0 ? 11.2f : 10.8f, 0.34f, Brownstone, 0.14f);
                CentralChurchTrim(m, wall, Brownstone, mid, 6.7f, ChurchHallEast - ChurchHallWest, 0.22f, 0.14f);
                CentralChurchTrim(m, wall, Brownstone, mid, 13.4f, 4.2f, 0.16f, 0.12f);
                CentralChurchDiaper(m, wall, mid, 12.5f, 2.4f, 3);
                CentralChurchDiaper(m, wall, mid, 14, 1.3f, 4);
                m.Face(wall, Dark, mid - 0.09f, mid + 0.09f, 14.6f, 15.8f, 0.05f);
            }
            CentralChurchChimney(m, mid - 2.3f, ChurchNorth - 0.4f, 12, 18.2f);
            CentralChurchChimney(m, mid - 0.9f, ChurchSouth + 0.5f, 15, 18);
            CentralChurchChimney(m, mid + 1.4f, ChurchSouth + 0.5f, 14, 17.4f);

            // The Franklin Street side, with its own gable in the middle.
            var west = ChurchWall(Vector3.left, ChurchHallWest);
            const float crossFrom = -4.6f, crossTo = 3.7f, cross = (crossFrom + crossTo) / 2, crossApex = 15.6f;
            m.Face(west, Brick, ChurchSouth, ChurchNorth, 0, ChurchHallEave);
            CentralChurchGableEnd(m, west, crossFrom, crossTo, ChurchHallEave, crossApex);
            CentralChurchFoot(m, west, ChurchSouth, ChurchNorth);
            CentralChurchTrim(m, west, Brownstone, (ChurchSouth + ChurchNorth) / 2, ChurchHallEave - 0.1f, ChurchNorth - ChurchSouth, 0.24f, 0.24f);
            for (var i = 0; i < 6; i++) NamedRiverLancet(m, west, cross + (i - 2.5f) * 0.82f, 7.6f, 10.9f, 0.27f, Brownstone, 0.11f);
            CentralChurchDiaper(m, west, cross, 12.8f, 1.5f, 4);
            foreach (var at in new[] { -7.9f, -6.2f, -3.2f, 2.3f, 5.3f, 7.1f })
                NamedRiverLancet(m, west, at, 2.4f, 5.2f, 0.45f, Brownstone, 0.15f);
            foreach (var at in new[] { ChurchSouth + 0.35f, crossFrom, crossTo, ChurchNorth - 0.35f }) CentralChurchButtress(m, west, at, 0.55f, 0.6f, 4.2f, 7.4f);

            // The little porch under it.
            var porch = ChurchWall(Vector3.left, ChurchHallWest - 0.8f);
            m.Face(porch, Brick, cross - 1.2f, cross + 1.2f, 0, 2.9f);
            NamedRiverLancet(m, porch, cross, 0.1f, 1.9f, 0.5f, Brownstone, 0.12f, true, 1.2f, ArtSlot.Door);
            foreach (var side in new[] { -1f, 1f })
                m.Face(ChurchWall(Vector3.forward * side, cross + side * 1.2f), Brick, ChurchHallWest - 0.8f, ChurchHallWest, 0, 2.9f);
            CentralChurchSlope(m, V(ChurchHallWest - 0.95f, 2.85f, cross - 1.35f), V(ChurchHallWest - 0.95f, 2.85f, cross + 1.35f), V(ChurchHallWest, 4.1f, cross + 1.35f), V(ChurchHallWest, 4.1f, cross - 1.35f));
            foreach (var side in new[] { -1f, 1f })
                m.Panel(Brick, Vector3.forward * side, V(ChurchHallWest - 0.8f, 2.9f, cross + side * 1.2f), V(ChurchHallWest, 2.9f, cross + side * 1.2f), V(ChurchHallWest, 4, cross + side * 1.2f));

            // The side toward the nave shows only beyond it, and above its roofs.
            var east = ChurchWall(Vector3.right, ChurchHallEast);
            m.Face(east, Brick, ChurchSouth, ChurchNorth, 0, ChurchHallEave);
            CentralChurchTrim(m, east, Brownstone, (ChurchAisleNorth + ChurchNorth) / 2, ChurchHallEave - 0.1f, ChurchNorth - ChurchAisleNorth, 0.24f, 0.24f);
            CentralChurchFoot(m, east, 6.1f, ChurchNorth);
            NamedRiverLancet(m, east, 7.35f, 2.4f, 5.2f, 0.45f, Brownstone, 0.15f);

            // A roof along the ridge between the gables, and the cross gable's running into it.
            const float over = 0.25f;
            foreach (var (edge, side) in new[] { (ChurchHallWest, -1f), (ChurchHallEast, 1f) })
                CentralChurchSlope(m, V(edge + side * over, ChurchHallEave - 0.15f, ChurchSouth + 0.15f), V(edge + side * over, ChurchHallEave - 0.15f, ChurchNorth - 0.15f),
                    V(mid, ChurchHallRidge, ChurchNorth - 0.15f), V(mid, ChurchHallRidge, ChurchSouth + 0.15f));
            foreach (var (edge, side) in new[] { (crossFrom, -1f), (crossTo, 1f) })
                CentralChurchSlope(m, V(ChurchHallWest + 0.1f, ChurchHallEave, edge + side * 0.1f), V(mid, ChurchHallEave, edge + side * 0.1f), V(mid, crossApex - 0.25f, cross), V(ChurchHallWest + 0.1f, crossApex - 0.25f, cross));
            if (!m.Far) m.Shape.Tube(0.1f, Trim, 4, V(mid, ChurchHallRidge, ChurchSouth + 0.2f), V(mid, ChurchHallRidge, ChurchNorth - 0.2f));
            CentralChurchLantern(m, V(mid, ChurchHallRidge - 0.4f, -0.4f));
        }

        /// The copper ventilator on the hall's ridge: an open eight-sided drum under a steep little cap.
        static void CentralChurchLantern(Maker m, Vector3 foot)
        {
            Vector3 P(int i, float r, float up) => foot + V(Mathf.Cos(i * Mathf.PI / 4) * r, up, Mathf.Sin(i * Mathf.PI / 4) * r);
            for (var i = 0; i < 8; i++)
            {
                var out_ = P(i, 1, 0) + P(i + 1, 1, 0) - foot * 2;
                m.Panel(Metal, out_, P(i, 0.85f, 0), P(i + 1, 0.85f, 0), P(i + 1, 0.75f, 1.1f), P(i, 0.75f, 1.1f));
                if (!m.Far)
                {
                    m.Panel(Dark, out_, P(i, 0.55f, 1.1f), P(i + 1, 0.55f, 1.1f), P(i + 1, 0.55f, 2.3f), P(i, 0.55f, 2.3f));
                    m.Shape.Tube(0.07f, Metal, 3, P(i, 0.66f, 1.1f), P(i, 0.66f, 2.35f));
                    m.Panel(Metal, Vector3.down, P(i, 0.9f, 2.3f), P(i + 1, 0.9f, 2.3f), foot + Vector3.up * 2.3f);
                }
                m.Panel(Metal, out_ + Vector3.up * 0.4f, P(i, 0.95f, 2.3f), P(i + 1, 0.95f, 2.3f), foot + Vector3.up * 5);
            }
            if (!m.Far) m.Shape.Tube(0.05f, Gilt, 4, foot + Vector3.up * 4.8f, foot + Vector3.up * 5.6f);
        }

        /// The high nave with its clerestory, and an aisle under a narrow slate skirt on each side.
        static void CentralChurchNave(Maker m)
        {
            const float zMid = (ChurchNaveSouth + ChurchNaveNorth) / 2;
            foreach (var (plane, nave, side, to, bays) in new[] { (ChurchAisleNorth, ChurchNaveNorth, 1f, 12.4f, 6), (ChurchSouth, ChurchNaveSouth, -1f, ChurchTowerX - ChurchTowerHalf, 6) })
            {
                var from = side > 0 ? -4.8f : ChurchHallEast;
                var wall = ChurchWall(Vector3.forward * side, plane);
                m.Face(wall, Brick, ChurchHallEast, to, 0, ChurchAisleEave);
                CentralChurchFoot(m, wall, from, to);
                var bay = (to - from) / bays;
                for (var i = 0; i < bays; i++) NamedRiverLancet(m, wall, from + bay * (i + 0.5f), 2.6f, 5.9f, 0.62f, Brownstone, 0.22f, true, 1.4f);
                for (var i = 1; i <= bays; i++) CentralChurchButtress(m, wall, Mathf.Min(from + bay * i, to - 0.25f), 0.5f, 0.55f, 3.8f, 6.8f);
                CentralChurchTrim(m, wall, Brownstone, (from + to) / 2, ChurchAisleEave - 0.15f, to - from, 0.26f, 0.22f);
                CentralChurchSlope(m, V(ChurchHallEast, ChurchAisleEave - 0.1f, plane + side * 0.25f), V(to, ChurchAisleEave - 0.1f, plane + side * 0.25f), V(to, 10, nave), V(ChurchHallEast, 10, nave));

                var high = ChurchWall(Vector3.forward * side, nave);
                m.Face(high, Brick, ChurchHallEast, ChurchEast, 8.4f, ChurchNaveEave);
                CentralChurchTrim(m, high, Brownstone, (ChurchHallEast + ChurchEast) / 2, ChurchNaveEave - 0.12f, ChurchEast - ChurchHallEast, 0.3f, 0.3f);
                for (var group = 0; group < 6; group++)
                    for (var i = -1; i <= 1; i++)
                    {
                        var at = from + (to - from) / 6 * (group + 0.5f) + i * 0.62f;
                        m.Face(high, Glass, at - 0.22f, at + 0.22f, 10.35f, 11.55f, 0.04f);
                        if (m.Far) continue;
                        m.Face(high, Brownstone, at - 0.28f, at + 0.28f, 11.55f, 11.75f, 0.06f);
                        m.Face(high, Brownstone, at - 0.28f, at + 0.28f, 10.2f, 10.35f, 0.06f);
                    }
                CentralChurchSlope(m, V(ChurchHallEast - 0.5f, ChurchNaveEave - 0.1f, nave + side * 0.25f), V(ChurchEast - 0.15f, ChurchNaveEave - 0.1f, nave + side * 0.25f),
                    V(ChurchEast - 0.15f, ChurchNaveRidge, zMid), V(ChurchHallEast - 0.5f, ChurchNaveRidge, zMid));
            }
            // The aisles' east ends, and the nave's back gable standing above the hall.
            m.Face(ChurchWall(Vector3.right, ChurchTowerX - ChurchTowerHalf), Brick, ChurchSouth, ChurchNaveSouth, 0, 10);
            var back = ChurchWall(Vector3.left, ChurchHallEast - 0.4f);
            m.Face(back, Brick, ChurchNaveSouth, ChurchNaveNorth, 8.4f, ChurchNaveEave);
            CentralChurchGableEnd(m, back, ChurchNaveSouth, ChurchNaveNorth, ChurchNaveEave, ChurchNaveRidge + 0.4f);
            CentralChurchChimney(m, ChurchHallEast - 0.2f, ChurchNaveNorth - 1.2f, 15, 20.5f);

            if (!m.Far) m.Shape.Tube(0.12f, Trim, 4, V(ChurchHallEast, ChurchNaveRidge, zMid), V(ChurchEast, ChurchNaveRidge, zMid));
            if (!m.Far)
                for (var x = ChurchHallEast + 0.7f; x < ChurchEast - 0.5f; x += 0.75f) m.Shape.Box(V(x, ChurchNaveRidge + 0.22f, zMid), V(0.12f, 0.3f, 0.12f), 0, Trim, 0);
        }

        /// The east front: the rose window under a steep gable, the porch, the pinnacle and the little bay.
        static void CentralChurchFront(Maker m)
        {
            const float zMid = (ChurchNaveSouth + ChurchNaveNorth) / 2, apex = 21.6f;
            var wall = ChurchWall(Vector3.right, ChurchEast);
            m.Face(wall, Brick, ChurchNaveSouth, ChurchNaveNorth, 0, ChurchNaveEave);
            m.Face(wall, Brick, ChurchSouth, ChurchNaveSouth, 0, 10);
            CentralChurchGableEnd(m, wall, ChurchNaveSouth, ChurchNaveNorth, ChurchNaveEave, apex);
            CentralChurchTrim(m, wall, Stone, zMid, 0.22f, ChurchNaveNorth - ChurchNaveSouth, 0.44f, 0.16f);
            foreach (var up in new[] { 9.2f, 9.9f, 16.4f }) CentralChurchTrim(m, wall, Brownstone, zMid, up, up > 12 ? 3.8f : 7.4f, 0.18f, 0.12f);
            CentralChurchDiaper(m, wall, zMid, 17.1f, 1.7f, 3);
            m.Face(wall, Dark, zMid - 0.09f, zMid + 0.09f, 19, 20.1f, 0.05f);

            // The rose: a deep brick ring, then stone tracery of twelve circles round six petals.
            const float rose = 13.4f;
            var steps = m.Far ? 10 : 24;
            NamedRiverDisc(m, wall, Brownstone, zMid, rose, 2.25f, 0.06f, steps);
            NamedRiverDisc(m, wall, Glass, zMid, rose, 1.9f, 0.09f, steps);
            NamedRiverDisc(m, wall, Brownstone, zMid, rose, 2.3f, 0.16f, steps, 2);
            if (!m.Far)
            {
                for (var i = 0; i < 12; i++)
                {
                    var a = i * Mathf.PI / 6;
                    NamedRiverDisc(m, wall, Stone, zMid + Mathf.Cos(a) * 1.5f, rose + Mathf.Sin(a) * 1.5f, 0.38f, 0.12f, 8, 0.27f);
                    m.Shape.Tube(0.045f, Stone, 3, wall.P(zMid, rose, 0.1f), wall.P(zMid + Mathf.Cos(a) * 1.1f, rose + Mathf.Sin(a) * 1.1f, 0.1f));
                }
                NamedRiverDisc(m, wall, Stone, zMid, rose, 1.12f, 0.13f, 24, 1);
                NamedRiverDisc(m, wall, Stone, zMid, rose, 0.4f, 0.14f, 12, 0.26f);
            }
            NamedRiverLancet(m, wall, -3.1f, 7.2f, 8.8f, 0.34f, Brownstone, 0.14f);
            NamedRiverLancet(m, wall, -2.75f, 2.4f, 4.4f, 0.34f, Brownstone, 0.14f);

            // The deep porch under its own gable, with the great doors and their traceried head.
            const float porchX = 15.1f, porchFrom = -8.9f, porchTo = -4.4f, porchMid = (porchFrom + porchTo) / 2, porchEave = 5.4f, porchApex = 10.8f;
            var porch = ChurchWall(Vector3.right, porchX);
            m.Face(porch, Brick, porchFrom, porchTo, 0, porchEave);
            CentralChurchGableEnd(m, porch, porchFrom, porchTo, porchEave, porchApex);
            CentralChurchDiaper(m, porch, porchMid, 8.6f, 0.7f, 3);
            NamedRiverFill(m, porch, ArtSlot.Door, porchMid, 0.5f, 4.4f, 1.45f, 1.25f, 0.05f);
            NamedRiverHood(m, porch, Brownstone, porchMid, 4.4f, 1.45f, 1.25f, 0.28f, 0.22f);
            NamedRiverHood(m, porch, Brick, porchMid, 4.4f, 1.73f, 1.25f, 0.25f, 0.32f);
            if (!m.Far)
            {
                NamedRiverFill(m, porch, Glass, porchMid, 4.5f, 4.55f, 1.25f, 1.25f, 0.07f);
                CentralChurchTrim(m, porch, Brownstone, porchMid, 4.45f, 2.9f, 0.2f, 0.14f);
                CentralChurchTrim(m, porch, Brownstone, porchMid, 2.45f, 0.14f, 3.9f, 0.12f);
                NamedRiverDisc(m, porch, Brownstone, porchMid, 5.75f, 0.45f, 0.11f, 10, 0.32f);
                foreach (var side in new[] { -1f, 1f })
                {
                    CentralChurchTrim(m, porch, Brownstone, porchMid + side * 0.6f, 5, 0.09f, 1.1f, 0.08f, 0.03f);
                    CentralChurchTrim(m, porch, Trim, porchMid + side * 0.72f, 2.4f, 0.08f, 3.6f, 0.05f, 0.04f);
                    NamedRiverDisc(m, porch, Leaf, porchMid + side * 0.72f, 2.9f, 0.32f, 0.12f, 10, 0.16f);
                }
            }
            foreach (var side in new[] { porchFrom + 0.2f, porchTo - 0.2f })
            {
                CentralChurchTrim(m, porch, Brownstone, side, 2.7f, 0.4f, 5.4f, 0.3f);
                CentralChurchTrim(m, porch, Stone, side, 5.5f, 0.55f, 0.35f, 0.45f);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var z = side < 0 ? porchFrom : porchTo;
                m.Face(ChurchWall(Vector3.forward * side, z), Brick, ChurchEast, porchX, 0, porchEave);
                CentralChurchSlope(m, V(ChurchEast, porchEave, z + side * 0.2f), V(porchX - 0.05f, porchEave, z + side * 0.2f), V(porchX - 0.05f, porchApex - 0.15f, porchMid), V(ChurchEast, porchApex - 0.15f, porchMid));
            }
            for (var step = 0; step < 3; step++)
                CentralChurchTrim(m, porch, Stone, porchMid, 0.08f + step * 0.16f, 3.6f - step * 0.2f, 0.16f, 0.9f - step * 0.25f);

            CentralChurchPinnacle(m, V(ChurchEast + 0.05f, 0, -1.25f), 0.48f, 15.2f, 19.6f);

            // The small many-sided bay at the north corner, under a hipped cap.
            Vector3[] ring = { V(12.4f, 0, ChurchAisleNorth), V(13.4f, 0, 1.25f), V(14.35f, 0, 0.5f), V(14.35f, 0, -0.7f), V(ChurchEast, 0, -1.1f) };
            var top = V(12.6f, 9.1f, -0.1f);
            for (var i = 0; i + 1 < ring.Length; i++)
            {
                var face = new Wall(ring[i], ring[i + 1], Vector3.Cross(ring[i + 1] - ring[i], Vector3.up) * -1);
                if (Vector3.Dot(face.Out, ring[i] - V(12.4f, 0, -0.1f)) < 0) face = new Wall(ring[i], ring[i + 1], -face.Out);
                m.Face(face, Brick, 0, face.Length, 0, 6.9f);
                CentralChurchTrim(m, face, Brownstone, face.Length / 2, 4.1f, face.Length, 0.2f, 0.12f);
                CentralChurchTrim(m, face, Stone, face.Length / 2, 0.22f, face.Length, 0.44f, 0.12f);
                if (i > 0 && i < 3) NamedRiverLancet(m, face, face.Length / 2, 4.5f, 5.7f, 0.3f, Brownstone, 0.11f);
                var eaveA = ring[i] + Vector3.up * 6.9f + face.Out * 0.2f;
                var eaveB = ring[i + 1] + Vector3.up * 6.9f + face.Out * 0.2f;
                m.Panel(Slate, face.Out + Vector3.up, eaveA, eaveB, top);
                if (!m.Far) m.Shape.Tube(0.07f, Trim, 3, eaveA, eaveB);
            }
            m.Panel(Brick, Vector3.right, V(12.4f, 0, ChurchAisleNorth), V(12.4f, ChurchAisleEave, ChurchAisleNorth), V(12.4f, 10, ChurchNaveNorth), V(12.4f, 0, ChurchNaveNorth));
            m.Face(ChurchWall(Vector3.forward, ChurchNaveNorth), Brick, 12.4f, ChurchEast, 0, ChurchAisleEave);
        }

        /// An eight-sided brick turret with stone bands and a steep cap.
        static void CentralChurchPinnacle(Maker m, Vector3 at, float r, float shoulder, float tip)
        {
            var sides = m.Far ? 4 : 8;
            Vector3 P(int i, float radius, float up) => at + V(Mathf.Cos((i + 0.5f) * Mathf.PI * 2 / sides) * radius, up, Mathf.Sin((i + 0.5f) * Mathf.PI * 2 / sides) * radius);
            for (var i = 0; i < sides; i++)
            {
                var out_ = P(i, 1, 0) + P(i + 1, 1, 0) - at * 2;
                m.Panel(Brick, out_, P(i, r, 0), P(i + 1, r, 0), P(i + 1, r, shoulder), P(i, r, shoulder));
                foreach (var band in new[] { shoulder - 2.6f, shoulder })
                    if (!m.Far) m.Panel(Brownstone, out_, P(i, r + 0.1f, band - 0.15f), P(i + 1, r + 0.1f, band - 0.15f), P(i + 1, r + 0.1f, band + 0.15f), P(i, r + 0.1f, band + 0.15f));
                m.Panel(Brownstone, out_ + Vector3.up * 0.3f, P(i, r + 0.08f, shoulder + 0.15f), P(i + 1, r + 0.08f, shoulder + 0.15f), at + Vector3.up * tip);
            }
            if (!m.Far) m.Shape.Box(at + Vector3.up * (tip + 0.1f), V(0.22f, 0.4f, 0.22f), 0, Brownstone, 0);
        }

        static void CentralChurchTower(Maker m)
        {
            const float half = ChurchTowerHalf, top = ChurchTowerTop;
            var walls = m.Tower(ChurchTowerX, ChurchTowerZ, half, Brick, 0, top);
            foreach (var wall in walls)
            {
                const float c = half;
                // Stepped corner buttresses, stone string courses and the carved blocks at the belfry's springing.
                foreach (var at in new[] { 0.22f, half * 2 - 0.22f })
                {
                    CentralChurchTrim(m, wall, Brick, at, 4.8f, 0.5f, 9.6f, 0.42f);
                    CentralChurchTrim(m, wall, Brick, at, 12.6f, 0.46f, 6, 0.28f);
                    CentralChurchTrim(m, wall, Brick, at, 20.3f, 0.42f, 9.4f, 0.16f);
                    CentralChurchTrim(m, wall, Brownstone, at, 9.75f, 0.58f, 0.35f, 0.52f);
                    CentralChurchTrim(m, wall, Brownstone, at, 15.75f, 0.54f, 0.35f, 0.38f);
                    CentralChurchTrim(m, wall, Stone, at, 20.5f, 0.5f, 0.4f, 0.3f);
                }
                CentralChurchTrim(m, wall, Stone, c, 0.22f, half * 2 + 0.3f, 0.44f, 0.18f);
                foreach (var up in new[] { 9.6f, 15.6f, 24.1f, top - 0.1f }) CentralChurchTrim(m, wall, Brownstone, c, up, half * 2 + 0.25f, 0.24f, 0.18f);
                CentralChurchDiaper(m, wall, c, 14.3f, 0.9f, 3);

                // The belfry's tall opening: two lights and a roundel behind a rail.
                NamedRiverFill(m, wall, Dark, c, 16.4f, 20.7f, 0.85f, 1.35f, 0.04f);
                NamedRiverHood(m, wall, Brownstone, c, 20.7f, 0.85f, 1.35f, 0.2f, 0.18f);
                NamedRiverHood(m, wall, Brick, c, 20.7f, 1.05f, 1.35f, 0.18f, 0.24f);
                if (!m.Far)
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        CentralChurchTrim(m, wall, Brownstone, c + side * 0.95f, 18.55f, 0.2f, 4.3f, 0.18f);
                        NamedRiverHood(m, wall, Brownstone, c + side * 0.42f, 19.8f, 0.34f, 1.35f, 0.1f, 0.12f);
                    }
                    CentralChurchTrim(m, wall, Brownstone, c, 18.1f, 0.14f, 3.4f, 0.14f);
                    NamedRiverDisc(m, wall, Brownstone, c, 21.35f, 0.38f, 0.12f, 10, 0.26f);
                    CentralChurchTrim(m, wall, Brownstone, c, 17.3f, 1.7f, 0.12f, 0.22f);
                    for (var i = 0; i < 6; i++) CentralChurchTrim(m, wall, Brownstone, c - 0.7f + i * 0.28f, 16.85f, 0.09f, 0.8f, 0.09f, 0.1f);
                    CentralChurchTrim(m, wall, Brownstone, c, 16.3f, 1.9f, 0.22f, 0.26f);
                }

                // Slit lancets lower down: four on the front, two on the other faces.
                var slits = wall.Out.x > 0.5f ? 4 : 2;
                for (var i = 0; i < slits; i++) NamedRiverLancet(m, wall, c + (i - (slits - 1) / 2f) * 0.44f, 10.6f, 11.9f, 0.15f, Brownstone, 0.07f);

                // The clock in its little gable at the foot of the spire.
                const float dial = 25.6f;
                m.Face(wall, Brick, c - 1.05f, c + 1.05f, top, 25.6f, 0.08f);
                ChurchGable(m, wall, Brick, c - 1.05f, c + 1.05f, 25.6f, 27.9f, 0.08f);
                foreach (var end in new[] { c - 1.15f, c + 1.15f }) ChurchRail(m, Metal, wall.P(end, 25.5f, 0.12f), wall.P(c, 28.05f, 0.12f), 0.18f, 0.22f);
                foreach (var end in new[] { c - 1.05f, c + 1.05f })
                    m.Panel(Paint, wall.Along * (end - c) + Vector3.up * 0.5f, wall.P(end, 25.6f, 0.08f), wall.P(c, 27.9f, 0.08f), wall.P(c, 27.9f, -0.7f), wall.P(end, 25.6f, -0.35f));
                var steps = m.Far ? 8 : 18;
                NamedRiverDisc(m, wall, Stone, c, dial, 0.82f, 0.12f, steps);
                NamedRiverDisc(m, wall, Trim, c, dial, 0.68f, 0.14f, steps);
                if (m.Far) continue;
                for (var hour = 0; hour < 12; hour++)
                {
                    var a = hour * Mathf.PI / 6;
                    var turn = Quaternion.AngleAxis(hour * 30, wall.Out);
                    m.Shape.Box(wall.P(c + Mathf.Cos(a) * 0.54f, dial + Mathf.Sin(a) * 0.54f, 0.15f), V(0.07f, 0.07f, 0.02f), 0, Gilt, 0, Quaternion.LookRotation(wall.Out, turn * Vector3.up));
                }
                foreach (var (angle, reach) in new[] { (-62f, 0.38f), (95f, 0.58f) })
                {
                    var turn = Quaternion.AngleAxis(angle, wall.Out);
                    m.Shape.Box(wall.P(c, dial, 0.17f) + turn * Vector3.up * reach / 2, V(0.07f, reach, 0.02f), 0, Gilt, 0, Quaternion.LookRotation(wall.Out, turn * Vector3.up));
                }
            }
            // The door on the River Street face, under a steep hood with patterned brick above.
            var south = ChurchWall(Vector3.back, ChurchSouth - 0.12f);
            m.Face(south, Brick, ChurchTowerX - 1.15f, ChurchTowerX + 1.15f, 0, 5.4f);
            NamedRiverLancet(m, south, ChurchTowerX, 0.5f, 3.9f, 0.72f, Brownstone, 0.24f, true, 1.3f, ArtSlot.Door);
            CentralChurchGableEnd(m, south, ChurchTowerX - 1.2f, ChurchTowerX + 1.2f, 5.4f, 8.2f);
            CentralChurchDiaper(m, south, ChurchTowerX, 6, 0.75f, 4);
            CentralChurchDiaper(m, ChurchWall(Vector3.back, ChurchTowerZ - half), ChurchTowerX, 8.5f, 1.05f, 3);

            CentralChurchSpire(m);
        }

        /// The eight-sided spire: slates, verdigris along each hip, small gabled lights and four corner pinnacles.
        static void CentralChurchSpire(Maker m)
        {
            const float foot = ChurchTowerTop, tip = ChurchSpireTip, r = 1.7f;
            var middle = V(ChurchTowerX, 0, ChurchTowerZ);
            Vector3 P(int i, float radius, float up) => middle + V(Mathf.Cos((i + 0.5f) * Mathf.PI / 4) * radius, up, Mathf.Sin((i + 0.5f) * Mathf.PI / 4) * radius);
            for (var i = 0; i < 8; i++)
            {
                var out_ = P(i, 1, 0) + P(i + 1, 1, 0) - middle * 2;
                m.Panel(Paint, out_ + Vector3.up * 0.1f, P(i, r, foot), P(i + 1, r, foot), middle + Vector3.up * tip);
                if (m.Far) continue;
                m.Shape.Tube(0.065f, Metal, 3, P(i, r, foot), middle + Vector3.up * tip);
                // Two bands of paler slates across it.
                foreach (var t in new[] { 0.33f, 0.62f })
                {
                    float low = Mathf.Lerp(foot, tip, t), high = Mathf.Lerp(foot, tip, t + 0.035f);
                    m.Panel(Slate, out_ + Vector3.up * 0.1f, P(i, r * (1 - t) + 0.02f, low), P(i + 1, r * (1 - t) + 0.02f, low), P(i + 1, r * (0.965f - t) + 0.02f, high), P(i, r * (0.965f - t) + 0.02f, high));
                }
            }
            foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                var along = Vector3.Cross(Vector3.up, dir);
                Vector3 Q(float side, float up, float out_) => middle + along * side + Vector3.up * up + dir * out_;
                // A lucarne on each face.
                var face = r * Mathf.Cos(Mathf.PI / 8) * (1 - 6.5f / (tip - foot));
                m.Panel(Dark, dir, Q(-0.38f, 31.2f, face + 0.08f), Q(0.38f, 31.2f, face + 0.08f), Q(0, 33.4f, face - 0.06f));
                if (!m.Far)
                    foreach (var side in new[] { -1f, 1f }) m.Shape.Tube(0.07f, Metal, 4, Q(side * 0.46f, 31.1f, face + 0.1f), Q(0, 33.7f, face - 0.04f));
            }
            foreach (var x in new[] { -1f, 1f })
                foreach (var z in new[] { -1f, 1f })
                {
                    var at = middle + V(x * 1.4f, foot, z * 1.4f);
                    for (var i = 0; i < 4; i++)
                    {
                        Vector3 C(int k) => at + V(Mathf.Cos(k * Mathf.PI / 2) * 0.34f, 0, Mathf.Sin(k * Mathf.PI / 2) * 0.34f);
                        m.Panel(Paint, C(i) + C(i + 1) - at * 2 + Vector3.up * 0.2f, C(i), C(i + 1), at + Vector3.up * 3.2f);
                    }
                }
            m.Shape.Tube(0.06f, Metal, 4, middle + Vector3.up * (tip - 0.6f), middle + Vector3.up * (tip + 1.4f));
            if (m.Far) return;
            m.Shape.Box(middle + Vector3.up * (tip + 0.5f), V(0.26f, 0.26f, 0.26f), 0.1f, Gilt, 1);
            m.Shape.Box(middle + Vector3.up * (tip + 1.05f), V(0.6f, 0.08f, 0.08f), 0, Gilt, 0);
        }

        /// The low link with a door, between the nave and the hall's north gable.
        static void CentralChurchVestibule(Maker m)
        {
            const float east = -4.8f, north = 6.1f, eave = 6, high = 7.8f;
            var front = ChurchWall(Vector3.forward, north);
            m.Face(front, Brick, ChurchHallEast, east, 0, eave);
            NamedRiverLancet(m, front, -5.7f, 1, 3.4f, 0.55f, Brownstone, 0.18f, true, 1.3f, ArtSlot.Door);
            var side = ChurchWall(Vector3.right, east);
            m.Face(side, Brick, ChurchAisleNorth, north, 0, eave);
            CentralChurchFoot(m, side, ChurchAisleNorth, north);
            foreach (var at in new[] { 2.5f, 4.6f }) NamedRiverLancet(m, side, at, 2.2f, 4.3f, 0.4f, Brownstone, 0.14f);
            CentralChurchTrim(m, front, Brownstone, -5.7f, eave - 0.1f, 1.9f, 0.22f, 0.2f);
            CentralChurchTrim(m, side, Brownstone, (ChurchAisleNorth + north) / 2, eave - 0.1f, north - ChurchAisleNorth, 0.22f, 0.2f);
            CentralChurchSlope(m, V(east + 0.2f, eave, ChurchAisleNorth), V(east + 0.2f, eave, north + 0.15f), V(ChurchHallEast, high, north + 0.15f), V(ChurchHallEast, high, ChurchAisleNorth));
            m.Panel(Brick, Vector3.forward, V(ChurchHallEast, eave, north), V(east, eave, north), V(ChurchHallEast, high, north));
            for (var step = 0; step < 3; step++)
                CentralChurchTrim(m, front, Stone, -5.7f, 0.16f + step * 0.3f, 1.6f, 0.32f, 0.9f - step * 0.25f);
        }
    }
}
