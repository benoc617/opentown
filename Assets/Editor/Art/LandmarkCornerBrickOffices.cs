using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The two-storey brick offices at Broadway and Prospect: ribbon windows, a canted corner and blank sign
    /// boards (Paint). Accent is the darker brick of its courses.
    public static partial class LandmarkArt
    {
        const float CornerOfficeTop = 7.4f;

        static void CornerBrickOffices(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, CornerOfficeTop);
                CornerABand(m, wall, Metal, 0, wall.Length, CornerOfficeTop, CornerOfficeTop + 0.2f, 0.1f);
                CornerABand(m, wall, Accent, 0, wall.Length, 3.35f, 3.55f, 0.05f);
                CornerABand(m, wall, Accent, 0, wall.Length, 6.65f, 6.85f, 0.05f);
                CornerABand(m, wall, Stone, 0, wall.Length, 0, 0.3f, 0.05f);
            }
            NamedRiverRoof(m, Slate, outline, CornerOfficeTop - 0.2f);

            // Broadway.
            var west = CornerAWall(outline, 0);
            CornerOfficeRibbon(m, west, 0.5f, 4.9f, 4.5f, 1.9f, 4);
            CornerOfficeRibbon(m, west, 2.8f, 5.4f, 0.9f, 2.1f, 4);
            m.Block(west, Paint, 2.4f, 3.9f, 1.9f, 0.55f, 0.08f);
            CornerOfficeDoor(m, west, 6.05f, 0.4f);

            // The projecting block's Prospect face and its canted corner.
            var block = CornerAWall(outline, 4);
            foreach (var at in new[] { 1.15f, 3.1f }) CornerOfficeRibbon(m, block, at - 0.75f, at + 0.75f, 4.4f, 1.9f, 2);
            CornerOfficeDoor(m, block, 0.9f, 0.5f);
            CornerOfficeRibbon(m, block, 1.7f, 3.8f, 0.6f, 2.2f, 3);
            m.Block(block, White, 2.1f, 3.55f, 2.3f, 0.55f, 0.1f);
            var cant = CornerAWall(outline, 3);
            CornerOfficeRibbon(m, cant, 0.5f, cant.Length - 0.5f, 4.4f, 1.9f, 1);
            CornerOfficeRibbon(m, cant, 0.5f, cant.Length - 0.5f, 0.8f, 2, 1);

            var wing = CornerAWall(outline, 1);
            CornerOfficeRibbon(m, wing, 0.6f, 5.3f, 4.4f, 1.6f, 5);
            CornerOfficeRibbon(m, wing, 6.1f, 10, 4.4f, 1.6f, 4);
            CornerOfficeRibbon(m, wing, 6.4f, 9.3f, 0.8f, 2.1f, 4);
            CornerOfficeDoor(m, wing, 9.9f, 0.45f);
            m.Block(wing, Paint, 5.4f, 3.9f, 1.5f, 0.55f, 0.08f);
        }

        static void CornerOfficeRibbon(Maker m, Wall wall, float from, float to, float sill, float height, int lights)
        {
            CornerAPane(m, wall, (from + to) / 2, sill, to - from, height, Metal, lights, rail: false);
            CornerABand(m, wall, Stone, from - 0.1f, to + 0.1f, sill - 0.2f, sill - 0.07f, 0.1f);
        }

        static void CornerOfficeDoor(Maker m, Wall wall, float along, float half)
        {
            m.Face(wall, Metal, along - half - 0.08f, along + half + 0.08f, 0, 2.75f, 0.04f);
            m.Face(wall, Glass, along - half, along + half, 0.1f, 2.65f, 0.06f);
            if (!m.Far) m.Block(wall, Metal, along, 1.35f, 0.07f, 2.6f, 0.04f, 0.06f);
        }
    }
}
