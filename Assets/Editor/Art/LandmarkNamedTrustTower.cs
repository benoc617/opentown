using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The bank tower on Portland Street: a brick garage podium with barred openings, a great glazed arch
    /// under a blank stone name band at its east end, and a glassier tower set back above. Accent is the
    /// garage doors.
    public static partial class LandmarkArt
    {
        const float NamedTrustPodium = 15.6f, NamedTrustRoof = 38.8f;

        static void NamedTrustTower(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                NamedGroup4Walled(m, wall, Brick, 0, NamedTrustPodium);
                NamedGroup4Band(m, wall, Stone, 0.5f, 1, 0.12f);
                // Only the Portland Street side was pictured; the rest is left blank.
                if (i == 2) NamedTrustGarage(m, wall, 0.2f, wall.Length - 0.2f, 1);
                if (i == 0) NamedTrustGarage(m, wall, 0.2f, 5.6f, 2);
            }
            NamedTrustArch(m, walls[0]);
            NamedGroup4Roof(m, outline, NamedTrustPodium - 0.5f, Slate);
            NamedGroup4Parapet(m, walls, Brick, Stone, NamedTrustPodium - 0.5f, NamedTrustPodium);

            var tower = NamedGroup4Walls(new(-7, -3.6f), new(13, -3.6f), new(13, 7), new(6, 6.6f), new(4.6f, 11.8f), new(-8.4f, 11));
            foreach (var wall in tower)
            {
                NamedGroup4Walled(m, wall, Brick, NamedTrustPodium - 0.5f, NamedTrustRoof);
                if (wall.Length < 2) continue;
                var count = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 2.5f));
                var bay = (wall.Length - 0.6f) / count;
                // From afar each floor is one ribbon of glass.
                if (m.Far)
                    for (var floor = 0; floor < 5; floor++) NamedGroup4Quad(m, wall, Glass, wall.Length / 2, 16.8f + floor * 3.6f, wall.Length - 1.2f, 2.4f, 0.05f);
                else foreach (var along in NamedGroup4Bays(0.3f, wall.Length - 0.3f, count))
                    for (var floor = 0; floor < 5; floor++)
                        NamedGroup4Silled(m, wall, along, 16.8f + floor * 3.6f, bay - 0.6f, 2.4f, Stone, Sash, 2);
                // The top floor is nearly all glass between the two end windows.
                var end = Mathf.Min(bay, wall.Length / 4);
                NamedGroup4Window(m, wall, 0.3f + end / 2, 34.9f, end - 0.6f, 2.7f, Sash, 1);
                NamedGroup4Window(m, wall, wall.Length - 0.3f - end / 2, 34.9f, end - 0.6f, 2.7f, Sash, 1);
                var middle = wall.Length - 0.6f - end * 2;
                var wide = Mathf.Max(1, Mathf.RoundToInt(middle / 4.5f));
                foreach (var along in NamedGroup4Bays(0.3f + end, wall.Length - 0.3f - end, wide))
                    if (middle > 1) NamedGroup4Window(m, wall, along, 34.9f, middle / wide - 0.4f, 2.7f, Sash, 4, 0.7f);
                NamedGroup4Band(m, wall, Stone, NamedTrustPodium + 0.3f, 0.3f, 0.2f);
                NamedGroup4Band(m, wall, Stone, NamedTrustRoof - 0.3f, 0.24f, 0.16f);
            }
            NamedGroup4Roof(m, new Vector2[] { new(-7, -3.6f), new(13, -3.6f), new(13, 7), new(6, 6.6f), new(4.6f, 11.8f), new(-8.4f, 11) }, NamedTrustRoof - 0.4f, Slate);
            NamedGroup4Parapet(m, tower, Brick, Stone, NamedTrustRoof - 0.4f, NamedTrustRoof + 0.4f);
            m.Shape.Box(V(2, NamedTrustRoof + 0.8f, 3), V(8, 2.4f, 5), 0, Paint, 0);
        }

        /// Three floors of barred openings over a garage door, with stepped stones on the parapet.
        static void NamedTrustGarage(Maker m, Wall wall, float from, float to, int bays)
        {
            var bay = (to - from) / bays;
            foreach (var along in NamedGroup4Bays(from, to, bays))
            {
                var width = bay - 0.9f;
                foreach (var sill in new[] { 5.1f, 8.5f, 11.9f })
                {
                    NamedGroup4Quad(m, wall, Dark, along, sill, width, 2.1f, 0.03f);
                    if (m.Far) continue;
                    for (var rail = 0.25f; rail < 1.4f; rail += 0.36f) NamedGroup4Quad(m, wall, Sash, along, sill + rail, width, 0.07f, 0.05f);
                    NamedGroup4Quad(m, wall, Sash, along, sill, 0.07f, 2.1f, 0.055f);
                    m.Block(wall, Stone, along, sill - 0.08f, width + 0.2f, 0.16f, 0.16f);
                }
                if (!m.Far) m.Block(wall, Stone, along, NamedTrustPodium + 0.2f, width, 0.4f, 0.3f, -0.2f);
            }
            NamedGroup4Quad(m, wall, Accent, (from + to) / 2, 0, Mathf.Min(3.2f, to - from - 0.6f), 3.6f, 0.07f);
        }

        static void NamedTrustArch(Maker m, Wall wall)
        {
            const float middle = 11, half = 3.9f, spring = 6.4f, top = 17.6f;
            float from = 5.8f, to = wall.Length;
            // The pavilion stands a little forward of the podium and above it.
            var front = new Wall(wall.P(from, 0, 0.35f), wall.P(to, 0, 0.35f), wall.Out);
            NamedGroup4Walled(m, front, Brick, 0, top);
            m.Panel(Brick, -wall.Along, wall.P(from, 0), wall.P(from, 0, 0.35f), wall.P(from, top, 0.35f), wall.P(from, top));
            m.Panel(Brick, wall.Along, wall.P(to, 0), wall.P(to, 0, 0.35f), wall.P(to, top, 0.35f), wall.P(to, top));
            var at = middle - from;
            m.ArchWindow(front, at, spring, spring + 0.02f, half, Brick, 0.9f, Glass);
            NamedGroup4Quad(m, front, Glass, at, 0, half * 2, spring, 0.05f);
            if (!m.Far)
            {
                foreach (var side in new[] { -1f, 1f }) m.Block(front, Brick, at + side * (half + 0.45f), spring / 2, 0.9f, spring, 0.24f);
                for (var i = -3; i <= 3; i++)
                {
                    var x = i * half / 3.6f;
                    NamedGroup4Quad(m, front, Metal, at + x, 0, 0.12f, spring + Mathf.Sqrt(half * half - x * x), 0.08f);
                }
                foreach (var up in new[] { 2.7f, 4.6f, 6.4f, 8.3f })
                {
                    var reach = up <= spring ? half : Mathf.Sqrt(half * half - (up - spring) * (up - spring));
                    NamedGroup4Quad(m, front, Metal, at, up, reach * 2, 0.12f, 0.09f);
                }
                foreach (var x in new[] { -1.7f, 1.7f }) NamedGroup4Window(m, front, at + x, 0.05f, 1.6f, 2.5f, Metal, 2);
            }
            m.Block(front, Stone, at, 12.2f, front.Length - 0.5f, 1.5f, 0.28f);
            foreach (var x in new[] { -2.4f, 2.4f }) NamedGroup4Silled(m, front, at + x, 13.8f, 3.8f, 2.6f, Stone, Sash, 4);
            m.Block(front, Stone, front.Length / 2, top, front.Length + 0.2f, 0.4f, 0.6f, -0.3f);
        }
    }
}
