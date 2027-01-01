using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 50 Hampshire: two tall storeys of brick piers, glass and louvres, five floors of wide windows in red
    /// brick, and a cream top floor. Accent is the awnings, Paint the ground floor's pale glazing bars.
    public static partial class LandmarkArt
    {
        const float NamedHampshireBase = 9.6f, NamedHampshireBrick = 27.6f, NamedHampshireRoof = 31.4f;

        static void NamedHampshireBlock(Maker m, Vector2[] outline)
        {
            var ring = new Vector2[]
            {
                new(-17.5f, -13), new(-3.9f, -13), new(-3.9f, -19.1f), new(17.64f, -21.84f), new(21.06f, 10.73f),
                new(17.07f, 10.97f), new(17.36f, 14.19f), new(-8.53f, 15.83f), new(-8.46f, 13), new(-17.11f, 13),
            };
            var walls = NamedGroup4Walls(ring);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                NamedGroup4Walled(m, wall, Brick, 0, NamedHampshireBrick);
                NamedGroup4Walled(m, wall, White, NamedHampshireBrick, NamedHampshireRoof);
                NamedGroup4Band(m, wall, Stone, NamedHampshireBase - 0.2f, 0.6f, 0.4f);
                NamedGroup4Band(m, wall, White, NamedHampshireBrick + 0.1f, 0.3f, 0.35f);
                // The north side was not pictured.
                if (i is 5 or 6 or 7 or 8 || wall.Length < 3) continue;
                // East: the last six metres at the north end are a glass bay.
                var to = i == 3 ? wall.Length - 6 : wall.Length;
                var count = Mathf.Max(1, Mathf.RoundToInt(to / 2.9f));
                var bay = to / count;
                // From afar each floor is one ribbon of glass.
                if (m.Far)
                    for (var floor = 0; floor < 6; floor++) NamedGroup4Quad(m, wall, Glass, to / 2, floor < 5 ? 10.5f + floor * 3.5f : 28.3f, to - 0.75f, 2.1f, 0.05f);
                else foreach (var along in NamedGroup4Bays(0, to, count))
                {
                    // Two top-floor bays over Broadway are an open roof terrace.
                    var open = i == 9 && (int)(along / bay) is 3 or 4;
                    for (var floor = 0; floor < 5; floor++)
                        NamedGroup4Silled(m, wall, along, 10.5f + floor * 3.5f, bay - 0.75f, 2.1f, Stone, Sash, 3);
                    if (open) NamedGroup4Quad(m, wall, Dark, along, 28, bay - 0.5f, 2.7f, 0.04f);
                    else NamedGroup4Window(m, wall, along, 28.3f, bay - 0.75f, 2.2f, Sash, 3);
                }
                if (i > 1) NamedHampshireFoot(m, wall, to, i == 9);
                if (i == 3) NamedHampshireGlass(m, wall, to);
            }
            NamedGroup4Roof(m, ring, NamedHampshireRoof - 0.3f, Slate);
            NamedGroup4Parapet(m, walls, White, White, NamedHampshireRoof - 0.3f, NamedHampshireRoof + 0.2f);
            m.Shape.Box(V(3, NamedHampshireRoof + 1.2f, -3), V(16, 3, 12), 0, Paint, 0);

            // The low wing at the south end: blank brick and a big louvre, with a glass rail round its roof.
            var wing = new Vector2[] { new(-17.22f, -20.92f), new(-3.87f, -19.1f), new(-3.9f, -13), new(-17.5f, -13), new(-17.94f, -16.05f) };
            var low = NamedGroup4Walls(wing);
            foreach (var wall in low)
            {
                NamedGroup4Walled(m, wall, Brick, 0, 11.4f);
                NamedGroup4Band(m, wall, White, 11.4f, 0.25f, 0.25f);
                if (!m.Far) NamedGroup4Quad(m, wall, Sash, wall.Length / 2, 11.5f, wall.Length, 1, -0.1f);
            }
            NamedGroup4Roof(m, wing, 11.3f, Slate);
            var louvred = low[4];
            NamedGroup4Quad(m, louvred, Dark, louvred.Length / 2, 0.3f, louvred.Length - 0.5f, 6.8f, 0.04f);
            if (!m.Far)
                for (var up = 0.6f; up < 7; up += 0.4f) NamedGroup4Quad(m, louvred, Trim, louvred.Length / 2, up, louvred.Length - 0.5f, 0.14f, 0.06f);
        }

        /// Piers every other window, and between them the tall glass, the louvres and perhaps awnings.
        static void NamedHampshireFoot(Maker m, Wall wall, float to, bool awnings)
        {
            var count = Mathf.Max(1, Mathf.RoundToInt(to / 5.4f));
            var bay = to / count;
            foreach (var along in NamedGroup4Bays(0, to, count))
            {
                var width = bay - 0.9f;
                NamedGroup4Window(m, wall, along, 0.15f, width, 5.2f, Paint, 5, 0.62f);
                NamedGroup4Quad(m, wall, Dark, along, 6.5f, width, 1.7f, 0.03f);
                if (!m.Far)
                {
                    for (var up = 6.7f; up < 8.2f; up += 0.3f) NamedGroup4Quad(m, wall, Paint, along, up, width, 0.08f, 0.05f);
                    m.Block(wall, Stone, along, 5.65f, width + 0.2f, 0.3f, 0.2f);
                }
                if (!awnings) continue;
                m.Panel(Accent, wall.Out + Vector3.up, wall.P(along - width / 2, 4, 0.9f), wall.P(along + width / 2, 4, 0.9f), wall.P(along + width / 2, 4.6f, 0.05f), wall.P(along - width / 2, 4.6f, 0.05f));
                m.Face(wall, Accent, along - width / 2, along + width / 2, 3.65f, 4, 0.9f);
            }
            for (var i = 0; i <= count; i++) NamedGroup4Pier(m, wall, Brick, Mathf.Clamp(i * bay, 0.4f, to - 0.4f), 0, NamedHampshireBase, 0.8f, 0.2f);
        }

        static void NamedHampshireGlass(Maker m, Wall wall, float from)
        {
            var middle = (from + wall.Length) / 2;
            var width = wall.Length - from;
            for (var floor = 0; floor < 8; floor++)
                NamedGroup4Window(m, wall, middle, 0.1f + floor * 3.9f, width, 3.8f, Sash, 4, 0.25f);
            m.Block(wall, White, middle, 4, width, 0.25f, 1.6f);
        }
    }
}
