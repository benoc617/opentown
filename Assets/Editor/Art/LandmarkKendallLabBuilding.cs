using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The laboratory block on Binney Street at Fulkerson: pale panels with terracotta fins over a set-back glass
    /// street storey, timber louvred volumes on the front and a ribbed screen round the rooftop plant. Accent is the
    /// terracotta, Trim the darker cladding in the court, Door the timber soffits and louvres, Sash the shutters.
    public static partial class LandmarkArt
    {
        const float KendallLabSoffit = 5.4f, KendallLabBase = 7, KendallLabFloor = 4.2f, KendallLabDeck = KendallLabBase + KendallLabFloor * 5, KendallLabTop = 33.5f, KendallLabOut = 0.5f;

        static void KendallLabBuilding(Maker m, Vector2[] outline)
        {
            var grown = GroupBGrow(outline, KendallLabOut);
            var ground = Maker.Round(outline);
            var walls = Maker.Round(grown);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                // The court on Fulkerson Street, and the zigzag of the front that the louvres stand before.
                var court = i is 5 or 6 or 7;
                var louvred = i is 1 or 2;
                KendallLabStreet(m, ground[i], i);
                GroupBLedge(m, ArtSlot.Door, ground[i], wall, KendallLabSoffit, Vector3.down);
                // Over the lobby the glass carries on up to the canopy's soffit.
                m.Face(wall, i == 3 ? Glass : court ? Trim : White, 0, wall.Length, KendallLabSoffit, KendallLabBase);
                if (louvred) GroupBCurtain(m, wall, 0, wall.Length, KendallLabBase, KendallLabDeck, 1.6f, Metal, 0, KendallLabBase + KendallLabFloor, KendallLabBase + 2 * KendallLabFloor, KendallLabBase + 3 * KendallLabFloor, KendallLabBase + 4 * KendallLabFloor);
                else if (i == 6) KendallLabBridge(m, wall);
                else if (wall.Length < 3.5f) m.Face(wall, court ? Trim : White, 0, wall.Length, KendallLabBase, KendallLabDeck);
                else KendallLabFloors(m, wall, court ? Trim : White, court ? White : Accent, court);
                KendallLabScreen(m, wall, court ? Trim : White, court, i is 9 or 10 or 11);
            }
            KendallLabLouvres(m, outline);
            KendallLabCanopy(m, outline);

            NamedRiverRoof(m, Paint, grown, KendallLabDeck);
            // Plant behind the screen.
            foreach (var (x, z, wide, deep, high) in new[] { (-24f, 4f, 12f, 9f, 3.8f), (-6f, 14f, 14f, 11f, 4.6f), (18f, 8f, 11f, 12f, 3.4f), (-26f, -20f, 9f, 10f, 4.2f), (31f, 10f, 8f, 9f, 2.6f) })
            {
                m.Shape.Box(V(x, KendallLabDeck + high / 2, z), V(wide, high, deep), 0, Metal, 0);
                if (m.Far) continue;
                for (var n = -wide / 2 + 1; n < wide / 2; n += 2.2f) m.Shape.Box(V(x + n, KendallLabDeck + high + 0.35f, z), V(1.3f, 0.7f, 1.3f), 0, Paint, 0);
            }
        }

        static void KendallLabFloors(Maker m, Wall wall, ArtSlot surround, ArtSlot fin, bool court)
        {
            var count = Mathf.Max(1, Mathf.RoundToInt(wall.Length / (court ? 2.9f : 2.35f)));
            var bay = wall.Length / count;
            if (m.Far) m.Face(wall, surround, 0, wall.Length, KendallLabBase, KendallLabDeck);
            for (var floor = 0; floor < 5; floor++)
            {
                var low = KendallLabBase + floor * KendallLabFloor;
                float sill = low + 1, head = low + 3.75f;
                if (m.Far)
                {
                    m.Face(wall, Glass, 0.4f, wall.Length - 0.4f, sill, head, 0.04f);
                    if (!court)
                        for (var i = floor % 2; i < count; i += 6) m.Face(wall, fin, i * bay + 0.2f, i * bay + 0.9f, sill, head, 0.06f);
                    continue;
                }
                m.Face(wall, surround, 0, wall.Length, low, sill);
                m.Face(wall, surround, 0, wall.Length, head, low + KendallLabFloor);
                for (var i = 0; i < count; i++)
                    GroupBWindow(m, wall, i * bay, (i + 1) * bay, sill, head, court ? 0.55f : 0.12f, court ? 0.06f : 0.62f, court ? 0.15f : 0.32f, surround, fin);
                // A panel joint along each floor.
                m.Face(wall, Paint, 0, wall.Length, low + 0.28f, low + 0.32f, 0.01f);
            }
        }

        static void KendallLabScreen(Maker m, Wall wall, ArtSlot slot, bool court, bool striped)
        {
            m.Face(wall, slot, 0, wall.Length, KendallLabDeck, KendallLabTop);
            if (!m.Far)
            {
                m.Face(new Wall(wall.P(0, 0, -0.3f), wall.P(wall.Length, 0, -0.3f), -wall.Out), Metal, 0, wall.Length, KendallLabDeck, KendallLabTop);
                m.Panel(slot, Vector3.up, wall.P(0, KendallLabTop), wall.P(wall.Length, KendallLabTop), wall.P(wall.Length, KendallLabTop, -0.3f), wall.P(0, KendallLabTop, -0.3f));
            }
            if (m.Far)
            {
                if (striped || court)
                    for (var x = 0.8f; x + 1 < wall.Length; x += 5.6f) m.Face(wall, court ? Dark : Metal, x, x + 0.9f, KendallLabDeck + 0.8f, KendallLabTop - 0.5f, 0.03f);
                return;
            }
            var step = court ? 1.1f : 0.75f;
            var n = 0;
            for (var x = 0.3f; x + 0.4f < wall.Length; x += step, n++)
            {
                if (court) m.Face(wall, Dark, x, x + 0.3f, KendallLabDeck + 0.5f + GroupBChance(n, 3) * 1.5f, KendallLabTop - 0.6f, 0.02f);
                else if (striped && n % 4 < 2) m.Face(wall, Metal, x, x + 0.5f, KendallLabDeck + 0.3f, KendallLabTop - 0.3f - GroupBChance(n, 5), 0.02f);
                else m.Face(wall, Paint, x - 0.07f, x + 0.07f, KendallLabDeck + 0.1f, KendallLabTop - 0.1f, 0.02f);
            }
        }

        /// The glazed link across the back of the court, banded in timber.
        static void KendallLabBridge(Maker m, Wall wall)
        {
            GroupBCurtain(m, wall, 0, wall.Length, KendallLabBase, KendallLabDeck, 1.3f, Metal, 0);
            for (var floor = 0; floor <= 5; floor++)
            {
                var up = KendallLabBase + floor * KendallLabFloor;
                GroupBBand(m, wall, ArtSlot.Door, wall.Length / 2, Mathf.Min(up, KendallLabDeck - 0.35f), wall.Length, floor % 2 == 0 ? 0.7f : 1.1f, floor % 2 == 0 ? 0.9f : 0.45f);
            }
            if (m.Far) return;
            for (var x = 0.4f; x < wall.Length; x += 0.6f) m.Block(wall, ArtSlot.Door, x, KendallLabBase + 2.5f * KendallLabFloor, 0.1f, KendallLabFloor - 1, 0.25f, 0.1f);
        }

        /// The street storey under the overhang: which side is which is the outline's edge number.
        static void KendallLabStreet(Maker m, Wall wall, int edge)
        {
            if (edge == 0)
            {
                // The loading bay: two shutters at the west end, then boards and a door.
                m.Face(wall, ArtSlot.Door, 0, wall.Length, 0, KendallLabSoffit);
                foreach (var at in new[] { 2.4f, 6.2f })
                {
                    m.Face(wall, Sash, at - 1.6f, at + 1.6f, 0, 4.4f, 0.04f);
                    if (m.Far) continue;
                    for (var up = 0.3f; up < 4.4f; up += 0.3f) m.Face(wall, Paint, at - 1.6f, at + 1.6f, up, up + 0.04f, 0.05f);
                }
                if (!m.Far)
                    for (var x = 8.3f; x < wall.Length; x += 0.35f) m.Block(wall, ArtSlot.Door, x, KendallLabSoffit / 2, 0.12f, KendallLabSoffit, 0.08f);
                GroupBCurtain(m, wall, wall.Length - 2.6f, wall.Length - 0.8f, 0, 3, 0.9f, Metal, 0.12f, 2.4f);
                return;
            }
            if (edge >= 12)
            {
                // The railway side: a long painted wall of coloured panels under a strip of glass.
                m.Face(wall, ArtSlot.Door, 0, wall.Length, 0, KendallLabSoffit);
                m.Face(wall, Glass, 0, wall.Length, 3.6f, 4.8f, 0.03f);
                if (m.Far) return;
                var colours = new[] { Red, Gilt, Leaf, Accent, White, Sash, Metal };
                var n = 0;
                for (var x = 0.1f; x + 0.8f < wall.Length; x += 0.9f)
                    for (var up = 0.4f; up < 2.8f; up += 1.2f, n++)
                        m.Face(wall, colours[(int)(GroupBChance(n, edge) * colours.Length)], x, x + 0.75f, up + GroupBChance(edge, n) * 0.4f, up + 0.9f + GroupBChance(n, 7) * 0.4f, 0.02f);
                return;
            }
            GroupBCurtain(m, wall, 0, wall.Length, 0.15f, KendallLabSoffit, 1.4f, Metal, 0, 3.2f);
            m.Face(wall, Metal, 0, wall.Length, 0, 0.15f);
            if (edge is 5 or 7) m.Face(wall, ArtSlot.Door, 0, wall.Length, 0, KendallLabSoffit, 0.06f);
        }

        /// Faceted boxes of horizontal timber slats standing out from the middle of the front.
        static void KendallLabLouvres(Maker m, Vector2[] outline)
        {
            var chord = new Wall(V(outline[1].x, 0, outline[1].y), V(outline[3].x, 0, outline[3].y), V(outline[3].y - outline[1].y, 0, outline[1].x - outline[3].x));
            if (Vector3.Dot(chord.Out, Maker.Round(outline)[1].Out) < 0) chord = new Wall(chord.Start, chord.P(chord.Length, 0), -chord.Out);
            // Left and right along the front, how far out each end of the face stands, and its foot and head.
            foreach (var (from, to, left, right, low, high) in new[]
            {
                (0.3f, 9.4f, 0.7f, 1.0f, KendallLabBase, 15.8f),
                (-0.4f, 9.2f, 1.1f, 3.0f, 17.6f, 26.4f),
                (8.4f, 16.6f, 3.4f, 1.4f, 15.2f, 28.6f),
                (5.6f, 11f, 1.2f, 2.2f, 24f, 35.5f),
            })
            {
                Vector3 backLeft = chord.P(from, 0, -1.2f), frontLeft = chord.P(from, 0, left), frontRight = chord.P(to, 0, right), backRight = chord.P(to, 0, -1.2f);
                Vector3 Up(Vector3 p, float up) => p + Vector3.up * up;
                m.Panel(ArtSlot.Door, Vector3.down, Up(backLeft, low), Up(frontLeft, low), Up(frontRight, low), Up(backRight, low));
                m.Panel(ArtSlot.Door, Vector3.up, Up(backLeft, high), Up(frontLeft, high), Up(frontRight, high), Up(backRight, high));
                foreach (var (a, b, outward) in new[] { (backLeft, frontLeft, -chord.Along), (frontLeft, frontRight, chord.Out), (frontRight, backRight, chord.Along) })
                {
                    var normal = Vector3.Cross(b - a, Vector3.up).normalized;
                    if (Vector3.Dot(normal, outward) < 0) normal = -normal;
                    var face = new Wall(a, b, normal);
                    m.Face(face, m.Far ? ArtSlot.Door : Glass, 0, face.Length, low, high);
                    var window = low + (high - low) * 0.4f;
                    if (m.Far)
                    {
                        m.Face(face, Glass, 0.3f, face.Length - 0.3f, window, window + 1.8f, 0.05f);
                        continue;
                    }
                    for (var x = 0.6f; x < face.Length; x += 1.2f) m.Face(face, Metal, x, x + 0.08f, low, high, 0.02f);
                    for (var up = low + 0.1f; up < high - 0.2f; up += 0.55f)
                    {
                        // Wider gaps where the office windows look out.
                        if (up > window && up < window + 1.9f && (int)((up - low) / 0.55f) % 2 == 0) continue;
                        m.Face(face, ArtSlot.Door, 0, face.Length, up, up + 0.3f, 0.22f);
                        m.Panel(ArtSlot.Door, Vector3.down, face.P(0, up), face.P(face.Length, up), face.P(face.Length, up, 0.22f), face.P(0, up, 0.22f));
                    }
                    m.Block(face, ArtSlot.Door, face.Length / 2, low + 0.15f, face.Length, 0.3f, 0.3f);
                    m.Block(face, ArtSlot.Door, face.Length / 2, high - 0.15f, face.Length, 0.3f, 0.3f);
                }
            }
        }

        /// The deep white-edged canopy over the double-height lobby, round the Fulkerson corner.
        static void KendallLabCanopy(Maker m, Vector2[] outline)
        {
            const float Low = 6.1f, High = 7.7f;
            var walls = Maker.Round(outline);
            var out_ = GroupBGrow(outline, 2.4f);
            var from = V(outline[1].x, 0, outline[1].y) + (V(outline[3].x, 0, outline[3].y) - V(outline[1].x, 0, outline[1].y)) * 0.56f;
            var inner = new[] { from, V(outline[3].x, 0, outline[3].y), V(outline[4].x, 0, outline[4].y), walls[4].P(5, 0) };
            var outer = new[] { from + walls[2].Out * 3.4f, V(out_[3].x, 0, out_[3].y), V(out_[4].x, 0, out_[4].y), walls[4].P(5, 0, 2.4f) };
            for (var i = 0; i < 3; i++)
            {
                m.Panel(ArtSlot.Door, Vector3.down, inner[i] + Vector3.up * Low, outer[i] + Vector3.up * Low, outer[i + 1] + Vector3.up * Low, inner[i + 1] + Vector3.up * Low);
                m.Panel(White, Vector3.up, inner[i] + Vector3.up * High, outer[i] + Vector3.up * High, outer[i + 1] + Vector3.up * High, inner[i + 1] + Vector3.up * High);
                var normal = Vector3.Cross(outer[i + 1] - outer[i], Vector3.up).normalized;
                if (Vector3.Dot(normal, outer[i] - inner[i]) < 0) normal = -normal;
                var fascia = new Wall(outer[i], outer[i + 1], normal);
                m.Face(fascia, White, 0, fascia.Length, Low, High);
                if (m.Far) continue;
                for (var x = 1.4f; x < fascia.Length; x += 1.4f) m.Face(fascia, Paint, x, x + 0.04f, Low, High, 0.01f);
                for (var x = 1f; x < fascia.Length - 1; x += 2.6f) m.Block(fascia, Leaf, x, High + 0.25f, 1.6f, 0.5f, 0.7f, -1);
            }
            // The two ends.
            foreach (var (end, facing) in new[] { (0, outer[0] - outer[1]), (3, outer[3] - outer[2]) })
                m.Panel(White, facing, inner[end] + Vector3.up * Low, outer[end] + Vector3.up * Low, outer[end] + Vector3.up * High, inner[end] + Vector3.up * High);
            // A timber pier at the west side of the doors, and the doors themselves.
            var front = new Wall(inner[0], inner[1], walls[2].Out);
            m.Shape.Box(from + walls[2].Out * 1.2f + Vector3.up * Low / 2, V(0.7f, Low, 2.6f), 0, ArtSlot.Door, 0, front.Turn);
            if (m.Far) return;
            var doors = walls[3];
            GroupBCurtain(m, doors, 1.5f, 5.5f, 0, 2.9f, 1, Dark, 0.1f, 2.4f);
        }
    }
}
