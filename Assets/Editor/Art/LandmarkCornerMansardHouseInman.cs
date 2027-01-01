using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A navy clapboard house with white trim: two floors under a mansard with dormers, a porch on Broadway,
    /// a two-storey bay on Inman Street and a lower wing behind.
    public static partial class LandmarkArt
    {
        const float MansardBase = 1, MansardEave = 7.5f, MansardTop = 10.1f, MansardWing = 6.2f, MansardWingTop = 8.4f;

        static void CornerMansardHouseInman(Maker m, Vector2[] outline)
        {
            var ring = CornerBRing(outline);
            // Where the lower wing starts, along the Inman Street side and the back.
            const float Split = 0.66f;
            Vector3 sw = ring[0], se = ring[5], ne = ring[4], nw = ring[3];
            Vector3 ms = Vector3.Lerp(sw, se, Split), mn = Vector3.Lerp(nw, ne, Split);
            var main = new[] { sw, ring[1], ring[2], nw, mn, ms };
            var wing = new[] { ms, mn, ne, se };

            MansardShell(m, main, MansardEave);
            MansardShell(m, wing, MansardWing);
            CornerBMansard(m, main, MansardEave, MansardTop, 0.85f);
            CornerBMansard(m, wing, MansardWing, MansardWingTop, 0.7f);

            var west0 = CornerBEdge(outline, 0);
            var west1 = CornerBEdge(outline, 2);
            var north = CornerBEdge(outline, 3);
            var south = CornerBEdge(outline, 5);
            var split = south.Length * Split;
            // Broadway's face runs from the north (left) to the Inman Street corner.
            foreach (var (wall, at) in new[] { (west1, 0.5f), (west0, 0.32f), (west0, 0.76f) })
            {
                CornerBWindow(m, wall, wall.Length * at, 5, 0.85f, 1.8f, White, White, 1, 0.22f);
                MansardDormer(m, wall, wall.Length * at, MansardEave);
            }
            CornerBWindow(m, west0, west0.Length * 0.8f, 1.9f, 0.9f, 2.1f, White, White, 1, 0.3f);

            var porch = CornerBLine(west1.Start, west0.P(west0.Length * 0.62f, 0));
            var deep = 1.4f;
            m.Block(porch, White, porch.Length / 2, MansardBase - 0.1f, porch.Length, 0.2f, deep);
            m.Block(porch, White, porch.Length / 2, 3.95f, porch.Length + 0.3f, 0.4f, deep + 0.2f);
            foreach (var at in new[] { 0.12f, porch.Length * 0.45f, porch.Length - 0.12f }) m.Block(porch, White, at, 2.35f, 0.2f, 2.8f, 0.2f, deep - 0.25f);
            CornerBDoor(m, west1, west1.Length * 0.6f, MansardBase, 1, ArtSlot.Door, White);
            CornerBDoor(m, west0, west0.Length * 0.2f, MansardBase, 1, ArtSlot.Door, White);
            for (var step = 0; step < 4; step++) m.Block(porch, White, porch.Length * 0.25f, (MansardBase - step * 0.24f) / 2, 1.3f, MansardBase - step * 0.24f, 0.3f, deep + step * 0.3f);
            if (!m.Far)
                for (var at = porch.Length * 0.4f; at < porch.Length; at += 0.25f) m.Block(porch, White, at, MansardBase + 0.4f, 0.07f, 0.8f, 0.07f, deep - 0.2f);
            m.Block(porch, White, porch.Length * 0.69f, MansardBase + 0.82f, porch.Length * 0.6f, 0.08f, 0.1f, deep - 0.2f);

            const float Bay = 1.75f, Proud = 0.65f;
            var plan = new[] { south.P(Bay - 1.4f, 0), south.P(Bay - 0.75f, 0, Proud), south.P(Bay + 0.75f, 0, Proud), south.P(Bay + 1.4f, 0) };
            for (var i = 0; i < 3; i++)
            {
                var face = CornerBLine(plan[i], plan[i + 1]);
                CornerBFill(m, face, Brick, 0, face.Length, 0, MansardBase);
                CornerBFill(m, face, White, 0, face.Length, MansardBase, MansardEave - 0.4f);
                foreach (var sill in new[] { 1.9f, 5f }) CornerBWindow(m, face, face.Length / 2, sill, i == 1 ? 1.1f : 0.6f, 1.8f, Trim, White, 1, 0.22f);
                m.Band(face, White, 4.25f, 0.3f, 0.2f);
                m.Band(face, White, MansardEave - 0.3f, 0.4f, 0.4f);
            }
            CornerBCap(m, Slate, MansardEave - 0.08f, plan);
            MansardDormer(m, south, Bay, MansardEave);

            var door = Bay + (split - Bay) * 0.65f;
            CornerBDoor(m, south, door, MansardBase, 1, ArtSlot.Door, White);
            m.Block(south, White, door, 3.85f, 1.7f, 0.2f, 0.7f);
            m.Block(south, White, door, MansardBase - 0.08f, 1.8f, 0.16f, 0.9f);
            for (var step = 0; step < 4; step++) m.Block(south, White, door + 1.1f + step * 0.28f, (MansardBase - step * 0.22f) / 2, 0.28f, MansardBase - step * 0.22f, 0.9f);
            CornerBWindow(m, south, door, 5, 0.9f, 1.7f, White, White, 1, 0.22f);
            MansardDormer(m, south, door, MansardEave);
            foreach (var part in new[] { 0.28f, 0.72f })
            {
                var at = split + (south.Length - split) * part;
                CornerBWindow(m, south, at, 2, 0.75f, 1.9f, White, White, 1, 0.22f);
                MansardDormer(m, south, at, MansardWing);
            }
            // The back runs from the wing (left) to the main house.
            CornerBWindow(m, north, north.Length * 0.17f, 1.9f, 0.85f, 1.7f, White, White, 1, 0.2f, false);
            MansardDormer(m, north, north.Length * 0.17f, MansardWing);
            foreach (var part in new[] { 0.52f, 0.8f })
            {
                foreach (var sill in new[] { 1.9f, 5f }) CornerBWindow(m, north, north.Length * part, sill, 0.85f, 1.7f, White, White, 1, 0.2f, false);
                MansardDormer(m, north, north.Length * part, MansardEave);
            }
        }

        static void MansardShell(Maker m, Vector3[] ring, float eave)
        {
            var middle = Vector3.zero;
            foreach (var p in ring) middle += p / ring.Length;
            for (var i = 0; i < ring.Length; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % ring.Length];
                var wall = CornerBLine(a, b);
                if (Vector3.Dot(wall.Out, (a + b) / 2 - middle) < 0) wall = CornerBLine(b, a);
                CornerBFill(m, wall, Brick, 0, wall.Length, 0, MansardBase);
                CornerBFill(m, wall, Siding, 0, wall.Length, MansardBase, eave);
                m.Band(wall, White, eave - 0.25f, 0.4f, 0.36f);
                if (m.Far) continue;
                m.Band(wall, White, MansardBase, 0.16f, 0.14f);
                m.Block(wall, White, 0.08f, (MansardBase + eave) / 2, 0.16f, eave - MansardBase, 0.08f);
            }
        }

        /// A white gabled dormer standing on the mansard's foot.
        static void MansardDormer(Maker m, Wall wall, float along, float eave)
        {
            const float Half = 0.55f, Back = -0.7f;
            float low = eave + 0.25f, high = eave + 1.75f;
            CornerBFill(m, wall, White, along - Half, along + Half, low, high, 0.04f);
            CornerBFill(m, wall, Glass, along - 0.34f, along + 0.34f, low + 0.18f, high - 0.12f, 0.06f);
            CornerBShape(m, wall, White, 0.04f, (along - Half, high), (along + Half, high), (along, high + 0.4f));
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f })
            {
                m.Panel(White, wall.Along * side, wall.P(along + side * Half, low, 0.04f), wall.P(along + side * Half, high, 0.04f), wall.P(along + side * Half, high, Back), wall.P(along + side * Half, low, Back));
                m.Panel(Slate, wall.Along * side + Vector3.up, wall.P(along + side * (Half + 0.12f), high - 0.06f, 0.14f), wall.P(along, high + 0.46f, 0.14f), wall.P(along, high + 0.46f, Back - 0.3f), wall.P(along + side * (Half + 0.12f), high - 0.06f, Back - 0.3f));
            }
        }
    }
}
