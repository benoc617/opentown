using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The multi-storey car park at One Kendall Square: a screen of pale grey slats in broken lengths to the south,
    /// east and west, open steel decks to the north and a glazed stair tower at the south-west. Paint, White and
    /// Accent are the screen's three greys, Metal the steelwork, Siding the concrete, Brownstone the buff stripes.
    public static partial class LandmarkArt
    {
        const float KendallDeckBase = 4.2f, KendallDeckHigh = 3.1f, KendallDeckRoof = KendallDeckBase + KendallDeckHigh * 6, KendallDeckTop = 23.9f, KendallDeckTower = 31;

        static void KendallGarage(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                var north = i is 6 or 7 or 8;
                if (north) KendallGarageDecks(m, wall);
                else KendallGarageScreen(m, wall, i);
                KendallGarageFoot(m, wall, i, north);
                if (m.Far) continue;
                m.Panel(Siding, Vector3.up, wall.P(0, KendallDeckTop - 0.4f), wall.P(wall.Length, KendallDeckTop - 0.4f), wall.P(wall.Length, KendallDeckTop - 0.4f, -0.4f), wall.P(0, KendallDeckTop - 0.4f, -0.4f));
                m.Face(new Wall(wall.P(0, 0, -0.4f), wall.P(wall.Length, 0, -0.4f), -wall.Out), Siding, 0, wall.Length, KendallDeckRoof, KendallDeckTop - 0.4f);
            }
            NamedRiverRoof(m, Dark, outline, KendallDeckRoof);
            KendallGarageTower(m, walls[5]);
        }

        static void KendallGarageScreen(Maker m, Wall wall, int edge)
        {
            var west = edge == 5;
            var foot = west ? KendallDeckBase + KendallDeckHigh : KendallDeckBase;
            var head = KendallDeckTop - 0.4f;
            m.Face(wall, Dark, 0, wall.Length, KendallDeckBase, head, -0.15f);
            if (west)
            {
                // A storey of open mesh under the screen.
                m.Face(wall, Metal, 0, wall.Length, KendallDeckBase + 0.15f, KendallDeckBase + 0.35f);
                if (!m.Far)
                    for (var x = 0f; x < wall.Length; x += 0.5f) m.Face(wall, Metal, x, x + 0.05f, KendallDeckBase + 0.35f, foot, -0.05f);
                GroupBBand(m, wall, Metal, wall.Length / 2, foot - 0.1f, wall.Length, 0.25f, 0.15f);
            }
            var greys = new[] { White, Paint, Paint, Accent };
            var wide = m.Far ? 5.5f : 0.92f;
            var count = Mathf.Max(1, Mathf.RoundToInt(wall.Length / wide));
            wide = wall.Length / count;
            for (var c = 0; c < count; c++)
            {
                float a = c * wide, b = a + wide;
                // The long east side has a few unscreened slits towards its north end.
                if (!m.Far && edge == 9 && a < wall.Length * 0.4f && c % 11 == 5)
                {
                    for (var up = KendallDeckBase + KendallDeckHigh; up < head; up += KendallDeckHigh) m.Face(wall, Siding, a, b, up - 0.35f, up, -0.05f);
                    continue;
                }
                float low = foot, lowRight = foot;
                for (var n = 0; low < head - 0.01f; n++)
                {
                    var high = low + (m.Far ? 9 : 1.2f + GroupBChance(c + edge * 31, n) * 3.4f);
                    var slant = m.Far ? 0 : (GroupBChance(n, c + edge) - 0.5f) * 1.2f;
                    var highRight = high + slant;
                    if (high > head - 1 || highRight > head - 1) high = highRight = head;
                    var slot = greys[(int)(GroupBChance(c * 7 + edge, n * 3 + 1) * greys.Length)];
                    m.Panel(slot, wall.Out, wall.P(a, low), wall.P(b - (m.Far ? 0 : 0.08f), lowRight), wall.P(b - (m.Far ? 0 : 0.08f), highRight), wall.P(a, high));
                    (low, lowRight) = (high, highRight);
                }
            }
            GroupBBand(m, wall, Metal, wall.Length / 2, head + 0.2f, wall.Length, 0.4f, 0.14f);
        }

        /// Open decks: concrete edges, cable rails and steel columns standing proud.
        static void KendallGarageDecks(Maker m, Wall wall)
        {
            m.Face(wall, Dark, 0, wall.Length, KendallDeckBase, KendallDeckRoof, -1.2f);
            for (var up = KendallDeckBase; up <= KendallDeckRoof + 0.1f; up += KendallDeckHigh)
            {
                m.Face(wall, Siding, 0, wall.Length, up - 0.45f, up);
                if (m.Far) continue;
                m.Panel(Siding, Vector3.down, wall.P(0, up - 0.45f), wall.P(wall.Length, up - 0.45f), wall.P(wall.Length, up - 0.45f, -1.2f), wall.P(0, up - 0.45f, -1.2f));
                m.Panel(Siding, Vector3.up, wall.P(0, up), wall.P(wall.Length, up), wall.P(wall.Length, up, -1.2f), wall.P(0, up, -1.2f));
                for (var rail = 0.35f; rail < 1.2f; rail += 0.35f) m.Face(wall, Metal, 0, wall.Length, up + rail, up + rail + 0.05f);
            }
            var count = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 5));
            for (var i = 0; i <= count; i += m.Far ? 2 : 1)
            {
                var x = Mathf.Clamp(wall.Length * i / count, 0.15f, wall.Length - 0.15f);
                GroupBBand(m, wall, Metal, x, (KendallDeckBase + KendallDeckTop) / 2, 0.28f, KendallDeckTop - KendallDeckBase, 0.25f);
            }
        }

        static void KendallGarageFoot(Maker m, Wall wall, int edge, bool north)
        {
            var brick = north || edge == 5;
            m.Face(wall, brick ? Brick : Siding, 0, wall.Length, 0, KendallDeckBase);
            GroupBBand(m, wall, brick ? Brownstone : Metal, wall.Length / 2, KendallDeckBase - 0.15f, wall.Length, 0.3f, 0.12f);
            if (brick && !m.Far)
                foreach (var up in new[] { 0.9f, 2.9f }) m.Face(wall, Brownstone, 0, wall.Length, up, up + 0.35f, 0.01f);
            if (edge == 5)
            {
                // Shopfronts towards the square.
                for (var x = 10f; x + 5 < wall.Length - 4; x += 8)
                {
                    GroupBCurtain(m, wall, x, x + 5, 0.4f, 3.2f, 1.25f, Dark, 0.06f, 2.5f);
                    if (!m.Far) m.Block(wall, Dark, x + 2.5f, 3.45f, 5.3f, 0.2f, 0.8f);
                }
            }
            if (edge != 9) return;
            // The way in, a blue door beside it, and louvred openings along the tracks.
            var south = wall.Length;
            m.Face(wall, Dark, south - 15, south - 9, 0, 3.2f, 0.03f);
            m.Face(wall, Red, south - 15, south - 9, 3.2f, 3.45f, 0.05f);
            m.Face(wall, ArtSlot.Door, south - 7.5f, south - 4.5f, 0, 3.3f, 0.03f);
            if (m.Far) return;
            for (var x = 4f; x < south - 20; x += 5)
                for (var up = 1.4f; up < 3.2f; up += 0.3f) m.Face(wall, Metal, x, x + 3, up, up + 0.14f, 0.03f);
        }

        /// The stair tower, set into the south-west corner: a pale frame round glass, with dark louvres at its head.
        static void KendallGarageTower(Maker m, Wall west)
        {
            const float wide = 7.5f, deep = 6;
            Vector3 P(float along, float in_) => west.P(along, 0, 0.25f - in_);
            var faces = new[]
            {
                new Wall(P(0, 0), P(wide, 0), west.Out), new Wall(P(wide, 0), P(wide, deep), west.Along),
                new Wall(P(wide, deep), P(0, deep), -west.Out), new Wall(P(0, deep), P(0, 0), -west.Along),
            };
            foreach (var face in faces)
            {
                m.Face(face, White, 0, face.Length, 0, KendallDeckTower);
                GroupBCurtain(m, face, 0.7f, face.Length - 0.7f, 3.4f, KendallDeckTower - 7, 1.5f, Metal, 0.04f, 7.3f, 10.4f, 13.5f, 16.6f, 19.7f);
                m.Face(face, Dark, 0.7f, face.Length - 0.7f, KendallDeckTower - 6.6f, KendallDeckTower - 0.8f, 0.04f);
                if (m.Far) continue;
                for (var up = KendallDeckTower - 6.4f; up < KendallDeckTower - 1; up += 0.45f) m.Block(face, Metal, face.Length / 2, up, face.Length - 1.4f, 0.14f, 0.16f, 0.04f);
                foreach (var x in new[] { 0.35f, face.Length - 0.35f }) m.Block(face, White, x, KendallDeckTower / 2, 0.7f, KendallDeckTower, 0.18f);
                m.Block(face, White, face.Length / 2, KendallDeckTower - 0.4f, face.Length, 0.8f, 0.25f);
            }
            GroupBCurtain(m, faces[0], 1.5f, 4.5f, 0, 3, 1, Metal, 0.06f, 2.4f);
            m.Panel(Dark, Vector3.up, P(0, 0) + Vector3.up * KendallDeckTower, P(wide, 0) + Vector3.up * KendallDeckTower, P(wide, deep) + Vector3.up * KendallDeckTower, P(0, deep) + Vector3.up * KendallDeckTower);
        }
    }
}
