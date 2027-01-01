using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 210 Broadway: four floors of red brick and ribbon windows, a grey panel and glass corner on Broadway,
    /// and on Moore Street a way in to parking under the block beside a pierced brick screen. White is the
    /// pale panels, Metal the grey ones.
    public static partial class LandmarkArt
    {
        const float NamedOfficesRoof = 15.3f;

        static void NamedBroadwayOffices(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            foreach (var wall in walls)
            {
                NamedGroup4Walled(m, wall, Brick, 0, NamedOfficesRoof);
                NamedGroup4Band(m, wall, Stone, 0.6f, 0.2f, 0.1f);
            }
            NamedOfficesMoore(m, walls[1]);
            NamedOfficesBroadway(m, walls[2]);
            NamedGroup4Roof(m, outline, NamedOfficesRoof - 0.5f, Slate);
            NamedGroup4Parapet(m, walls, Brick, Metal, NamedOfficesRoof - 0.5f, NamedOfficesRoof);
            m.Shape.Box(V(-6, NamedOfficesRoof + 0.6f, 2), V(12, 2.2f, 8), 0, Metal, 0);
        }

        /// Left to right from Moore Street: the glazed office, brick and a door, the way in, the screen.
        static void NamedOfficesMoore(Maker m, Wall wall)
        {
            NamedGroup4Quad(m, wall, White, 6, 3.5f, 11.4f, 1.1f, 0.06f);
            NamedGroup4Window(m, wall, 5.5f, 0.7f, 10, 2.8f, Sash, 5, 0.75f);
            NamedGroup4Window(m, wall, 11.3f, 0.05f, 1.1f, 3.4f, Sash, 1, 0.75f);
            NamedGroup4Quad(m, wall, Dark, 14.5f, 0, 1, 2.4f, 0.03f);
            NamedGroup4Quad(m, wall, Dark, 23.3f, 0, 11, 4.4f, 0.03f);
            foreach (var along in new[] { 22.5f, 25.5f }) m.Block(wall, Metal, along, 2.2f, 0.5f, 4.4f, 0.4f);
            if (!m.Far) m.Block(wall, Gilt, 24, 0.5f, 0.2f, 1, 0.5f);
            NamedGroup4Quad(m, wall, White, 35.4f, 3.7f, 11.6f, 0.8f, 0.06f);
            for (var along = 30f; along < 41; along += m.Far ? 2.6f : 0.55f)
                for (var up = 0.8f; up < 3.4f; up += m.Far ? 2.7f : 0.44f)
                    NamedGroup4Quad(m, wall, Dark, along + (Mathf.RoundToInt(up / 0.44f) % 2) * 0.27f, up, m.Far ? 1.6f : 0.22f, m.Far ? 2.4f : 0.2f, 0.03f);
            if (!m.Far)
                for (var along = 29.4f; along < 42; along += 3) m.Block(wall, Brick, along, 1.85f, 0.5f, 3.7f, 0.12f);
            for (var floor = 0; floor < 3; floor++)
            {
                var sill = 5.4f + floor * 3.5f;
                foreach (var along in new[] { 2.2f, 6.2f, 10.2f }) NamedGroup4Silled(m, wall, along, sill, 2.5f, 2, Stone, Sash, 2);
                NamedGroup4Silled(m, wall, 20, sill, 13.6f, 2, Stone, Sash, 9);
                NamedGroup4Silled(m, wall, 34.6f, sill, 11.6f, 2, Stone, Sash, 8);
            }
        }

        static void NamedOfficesBroadway(Maker m, Wall wall)
        {
            var end = wall.Length;
            const float seam = 9.6f;
            // The grey end at the south, its windows wrapping forward as shallow bays.
            m.Face(wall, Metal, 0, seam, 4.4f, NamedOfficesRoof, 0.05f);
            var bay = new Wall(wall.P(0, 0, 0.35f), wall.P(seam, 0, 0.35f), wall.Out);
            for (var floor = 0; floor < 3; floor++)
            {
                var sill = 5.3f + floor * 3.5f;
                NamedGroup4Window(m, bay, 2.4f, sill, 4.6f, 2.2f, Sash, 3, 0.7f);
                m.Block(wall, Metal, 2.4f, sill - 0.2f, 4.8f, 0.4f, 0.4f);
                m.Block(wall, Metal, 2.4f, sill + 2.35f, 4.8f, 0.3f, 0.4f);
                NamedGroup4Window(m, wall, 7.2f, sill, 4, 2.2f, Sash, 3);
                var high = sill + 0.1f;
                NamedGroup4Silled(m, wall, seam + 3.2f, high, 5, 2.2f, Stone, Sash, 4);
                NamedGroup4Silled(m, wall, seam + 7.4f, high, 1.9f, 2.2f, Stone, Sash, 2);
                NamedGroup4Silled(m, wall, end - 1.7f, high, 2.8f, 2.2f, Stone, Sash, 2);
            }
            NamedGroup4Window(m, wall, seam / 2, 0.1f, seam - 0.4f, 3.9f, White, 7, 0.75f);
            NamedGroup4Window(m, wall, seam + 4.5f, 0.1f, 6.6f, 3.4f, Sash, 5, 0.75f);
            m.Block(wall, Metal, seam + 3.5f, 3.75f, 5.4f, 0.3f, 1.3f);
            NamedGroup4Quad(m, wall, White, seam + 3.5f, 4, 3.4f, 0.5f, 0.07f);
            NamedGroup4Window(m, wall, end - 1.6f, 0.1f, 2.6f, 3.9f, Sash, 2, 0.75f);
            m.Block(wall, Metal, end / 2, NamedOfficesRoof - 0.4f, end, 0.8f, 0.2f);
        }
    }
}
