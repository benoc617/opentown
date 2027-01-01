using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A two-storey block of tan brick: piers, wide dark windows upstairs and three different shopfronts.
    /// Accent is the blue one, White the white one.
    public static partial class LandmarkArt
    {
        static void AvenueWest704(Maker m, Vector2[] outline)
        {
            const float Top = 9;
            var front = Group1Front(outline, 1);
            var length = front.Length;
            m.Face(front, Brick, 0, length, 0, Top);
            foreach (var wall in Group1Others(outline, front))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, Top - 0.2f);
                m.Band(wall, Stone, Top - 0.2f, 0.16f, 0.16f);
            }
            Group1Roof(m, outline, Top - 0.5f);

            m.Band(front, Stone, 3.8f, 0.3f, 0.24f);
            m.Band(front, Stone, 7.45f, 0.2f, 0.16f);
            m.Band(front, Brick, 8.25f, 0.18f, 0.18f);
            m.Band(front, Trim, Top, 0.18f, 0.26f);
            foreach (var place in new[] { 0.015f, 0.35f, 0.64f, 0.985f })
            {
                var along = place * length;
                m.Block(front, Stone, along, Top / 2, 0.28f, Top, 0.14f);
                m.Block(front, Stone, along, Top + 0.17f, 0.36f, 0.3f, 0.22f, -0.04f);
            }
            foreach (var (from, to) in new[] { (0.06f, 0.31f), (0.39f, 0.61f), (0.67f, 0.89f), (0.915f, 0.965f) })
                Group1Window(m, front, (from + to) / 2 * length, 4.85f, (to - from) * length, 2.1f, Dark, to - from > 0.1f ? 3 : 1, Stone);

            // South to north: blue, white, and black under an awning.
            Group1Shop(m, front, 0.04f * length, 0.33f * length, 2.9f, Accent, 0.27f * length);
            m.Block(front, Accent, 0.185f * length, 3.3f, 0.31f * length, 0.7f, 0.14f);
            m.Block(front, Dark, 0.185f * length, 3.3f, 0.2f * length, 0.45f, 0.06f, 0.14f);
            m.Face(front, White, 0.37f * length, 0.62f * length, 0, 3.6f, 0.02f);
            Group1Shop(m, front, 0.48f * length, 0.61f * length, 2.6f, Accent);
            m.Face(front, Accent, 0.39f * length, 0.46f * length, 0.05f, 2.5f, 0.05f);
            m.Face(front, Glass, 0.405f * length, 0.445f * length, 1.2f, 2.3f, 0.06f);
            m.Block(front, Dark, 0.495f * length, 3.15f, 0.2f * length, 0.5f, 0.06f, 0.02f);
            Group1Shop(m, front, 0.66f * length, 0.97f * length, 3, Dark, 0.72f * length);
            m.Block(front, Dark, 0.815f * length, 3.2f, 0.33f * length, 0.5f, 0.6f);
            m.Block(front, White, 0.815f * length, 2.92f, 0.33f * length, 0.06f, 0.62f);
        }
    }
}
