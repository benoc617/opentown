using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 200 Broadway: an old three-storey clapboard workshop on a black brick footing, with a pink band round
    /// its foot (Accent), dark small-paned sashes and a brick north end on Broadway.
    public static partial class LandmarkArt
    {
        const float NamedClapEave = 11.4f;

        static void NamedClapboardHouse(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            foreach (var wall in walls)
            {
                NamedGroup4Walled(m, wall, Siding, 0, NamedClapEave);
                NamedGroup4Band(m, wall, Trim, 0.55f, 1.1f, 0.14f);
                m.Face(wall, Accent, 0, wall.Length, 1.1f, 2.4f, 0.03f);
                NamedGroup4Band(m, wall, Trim, NamedClapEave - 0.1f, 0.4f, 0.4f);
                foreach (var along in new[] { 0.08f, wall.Length - 0.08f }) NamedGroup4Pier(m, wall, Trim, along, 0, NamedClapEave, 0.18f, 0.05f);
            }

            // Davis Street, left to right.
            var davis = walls[2];
            var step = davis.Length / 6;
            float At(int column) => step * (column + 0.5f);
            // The old loading door, boarded, with a sash let into it.
            NamedGroup4Quad(m, davis, Trim, At(0), 1.1f, 2.4f, 3.35f, 0.05f);
            NamedGroup4Quad(m, davis, Paint, At(0), 1.15f, 2.1f, 3.15f, 0.07f);
            NamedClapWindow(m, new Wall(davis.P(0, 0, 0.07f), davis.P(davis.Length, 0, 0.07f), davis.Out), At(0), 2.1f, 1.1f, 1.5f);
            NamedClapWindow(m, davis, At(3), 2.6f, 1.15f, 2.4f);
            NamedClapWindow(m, davis, At(4), 2.6f, 1.3f, 2.4f);
            foreach (var column in new[] { 1, 2, 3 }) NamedClapWindow(m, davis, At(column), 6.1f, 1.15f, 2);
            NamedClapWindow(m, davis, At(4) + 0.4f, 7, 0.75f, 0.7f);
            NamedClapWindow(m, davis, At(5), 6.1f, 1.15f, 2);
            for (var column = 0; column < 6; column++) NamedClapWindow(m, davis, At(column), 9.1f, 1.05f, 1.5f);

            // Broadway: boards on the south two thirds, brick on the rest.
            var broadway = walls[1];
            var seam = broadway.Length * 0.68f;
            m.Face(broadway, Brick, seam, broadway.Length, 2.4f, NamedClapEave, 0.04f);
            m.Block(broadway, Trim, seam, NamedClapEave / 2, 0.18f, NamedClapEave, 0.08f);
            foreach (var along in NamedGroup4Bays(0.2f, seam, 4))
                foreach (var sill in new[] { 6, 9.1f }) NamedClapWindow(m, broadway, along, sill, 1.05f, sill < 7 ? 1.9f : 1.5f);
            foreach (var along in NamedGroup4Bays(seam, broadway.Length, 2))
                foreach (var sill in new[] { 6, 9.1f }) NamedClapWindow(m, broadway, along, sill, 1.05f, sill < 7 ? 1.9f : 1.5f);
            NamedGroup4Quad(m, broadway, Dark, 0.9f, 0, 1, 2.9f, 0.06f);
            NamedGroup4Quad(m, broadway, White, 0.9f, 0.1f, 0.75f, 2.5f, 0.08f);
            NamedClapWindow(m, broadway, 2.9f, 2.5f, 1.15f, 2.2f);
            NamedClapWindow(m, broadway, 5.6f, 1.9f, 3, 2.9f);
            NamedClapWindow(m, broadway, seam - 1, 2.5f, 1.15f, 2.2f);
            NamedClapWindow(m, broadway, seam + 1, 2.5f, 1, 2.2f);
            NamedGroup4Quad(m, broadway, Trim, broadway.Length - 1.3f, 1.7f, 1.9f, 2.8f, 0.07f);
            NamedGroup4Quad(m, broadway, Paint, broadway.Length - 1.3f, 1.85f, 1.6f, 2.5f, 0.09f);
            m.Block(broadway, Paint, broadway.Length - 0.2f, 5, 0.1f, 0.9f, 1.4f);

            NamedGroup4Roof(m, outline, NamedClapEave - 0.2f, Slate);
        }

        static void NamedClapWindow(Maker m, Wall wall, float along, float sill, float width, float height)
        {
            NamedGroup4Window(m, wall, along, sill, width, height, Sash, 3, 0.25f, 0.5f, 0.75f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Trim, along + side * (width / 2 + 0.07f), sill + height / 2, 0.14f, height, 0.1f);
            m.Block(wall, Trim, along, sill - 0.07f, width + 0.3f, 0.14f, 0.14f);
            m.Block(wall, Trim, along, sill + height + 0.08f, width + 0.3f, 0.16f, 0.14f);
        }
    }
}
