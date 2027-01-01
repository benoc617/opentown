using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The two-storey tan brick building on Prospect Street by Harvard Street: bands, chequers and diamonds in
    /// red (Brownstone), and dark windows in groups of two and three.
    public static partial class LandmarkArt
    {
        const float CornerPatternTop = 8.5f;

        static void CornerPatternedBrick(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, CornerPatternTop);
                CornerABand(m, wall, Brownstone, 0, wall.Length, CornerPatternTop, CornerPatternTop + 0.18f, 0.14f);
                // The back and the far end are not seen in any picture.
                if (i == 0 || i == 3) continue;
                m.Face(wall, Brownstone, 0, wall.Length, 1.1f, 3.2f, 0.01f);
                m.Face(wall, Brownstone, 0, wall.Length, 5.6f, 7.4f, 0.01f);
                CornerPatternChequer(m, wall, 3.35f, 3);
                CornerPatternChequer(m, wall, 7.9f, 2);
            }
            NamedRiverRoof(m, Slate, outline, CornerPatternTop - 0.15f);

            var front = CornerAWall(outline, 1);
            var scale = front.Length / 535;
            // Positions as read off a straight view, in its picture's units from the east end.
            float At(float x) => (x + 30) * scale;
            foreach (var (x, lights) in new[] { (17f, 2), (126f, 3), (212f, 3), (290f, 3), (360f, 3), (416f, 3), (468f, 2) })
                for (var i = 0; i < lights; i++)
                {
                    var along = At(x) + (i - (lights - 1) / 2f) * 0.62f;
                    CornerAPane(m, front, along, x == 290 ? 6.35f : 5.85f, 0.46f, x == 290 ? 0.95f : 1.35f, Trim, rail: false);
                    if (x == 290) CornerAPane(m, front, along, 5.25f, 0.46f, 0.75f, Trim, rail: false);
                }
            foreach (var x in new[] { 28f, 90f, 134f, 188f, 376f, 410f, 444f, 478f })
                CornerAPane(m, front, At(x), 1.45f, x > 300 ? 0.62f : 0.94f, 1.5f, Trim, rail: false);
            var door = At(288);
            m.Face(front, Dark, door - 0.72f, door + 0.72f, 0, 3.05f, 0.04f);
            if (!m.Far)
                foreach (var side in new[] { -0.7f, 0, 0.7f }) m.Block(front, Trim, door + side, 1.5f, 0.07f, 3, 0.06f, 0.03f);
            CornerABand(m, front, Trim, door - 0.78f, door + 0.78f, 3.05f, 3.2f, 0.12f);
            foreach (var x in new[] { 40f, 122f, 210f, 362f, 420f, 465f }) CornerPatternDiamond(m, front, At(x), 4.65f);

            var side_ = CornerAWall(outline, 2);
            foreach (var along in new[] { side_.Length * 0.28f, side_.Length * 0.72f })
            {
                foreach (var offset in new[] { -0.35f, 0.35f })
                {
                    CornerAPane(m, side_, along + offset, 5.85f, 0.5f, 1.35f, Trim, rail: false);
                    CornerAPane(m, side_, along + offset, 1.45f, 0.55f, 1.5f, Trim, rail: false);
                }
            }
            CornerPatternDiamond(m, side_, side_.Length / 2, 4.65f);
        }

        /// Two rows of alternating red and tan squares.
        static void CornerPatternChequer(Maker m, Wall wall, float low, int rows)
        {
            const float size = 0.24f;
            if (m.Far)
            {
                m.Face(wall, Brownstone, 0, wall.Length, low, low + size, 0.02f);
                return;
            }
            for (var row = 0; row < rows; row++)
                for (var along = row % 2 * size; along + size <= wall.Length; along += size * 2)
                    m.Face(wall, Brownstone, along, along + size, low + row * size, low + (row + 1) * size, 0.025f);
        }

        static void CornerPatternDiamond(Maker m, Wall wall, float along, float up)
        {
            if (m.Far) return;
            foreach (var (x, y) in new[] { (0, 0), (-1, 1), (1, 1), (-1, -1), (1, -1) })
                m.Face(wall, Brownstone, along + x * 0.2f - 0.1f, along + x * 0.2f + 0.1f, up + y * 0.22f - 0.11f, up + y * 0.22f + 0.11f, 0.025f);
        }
    }
}
