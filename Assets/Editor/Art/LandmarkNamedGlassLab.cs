using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The life science centre at Hampshire Street: a two-storey base of white stone, a finely divided glass
    /// box above, a blank white west wall and a dark glass slot over the door. Accent is the slot's glass.
    public static partial class LandmarkArt
    {
        const float NamedLabBase = 7, NamedLabRoof = 26.4f;

        static void NamedGlassLab(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                if (i != 2 && i != 3)
                {
                    // The west wall is blank in the pictures; the north was not seen.
                    NamedGroup4Walled(m, wall, Paint, 0, NamedLabRoof);
                    continue;
                }
                NamedGroup4Walled(m, wall, White, 0, NamedLabBase);
                NamedGroup4Walled(m, wall, Glass, NamedLabBase, NamedLabRoof);
                NamedGroup4Band(m, wall, Trim, 0.35f, 0.7f, 0.08f);
                NamedGroup4Band(m, wall, Sash, NamedLabBase, 0.15f, 0.2f);
                NamedGroup4Band(m, wall, White, NamedLabRoof, 0.25f, 0.2f);
                foreach (var end in new[] { 0.12f, wall.Length - 0.12f }) m.Block(wall, White, end, (NamedLabBase + NamedLabRoof) / 2, 0.24f, NamedLabRoof - NamedLabBase, 0.16f);
                if (m.Far)
                {
                    for (var floor = 1; floor < 5; floor++) NamedGroup4Quad(m, wall, Sash, wall.Length / 2, NamedLabBase + floor * (NamedLabRoof - NamedLabBase) / 5, wall.Length, 0.2f, 0.05f);
                    continue;
                }
                var count = Mathf.RoundToInt(wall.Length / 1.05f);
                for (var k = 1; k < count; k++) m.Block(wall, Sash, wall.Length * k / count, (NamedLabBase + NamedLabRoof) / 2, 0.06f, NamedLabRoof - NamedLabBase, 0.14f);
                for (var floor = 1; floor < 5; floor++)
                {
                    var up = NamedLabBase + floor * (NamedLabRoof - NamedLabBase) / 5;
                    NamedGroup4Quad(m, wall, Sash, wall.Length / 2, up, wall.Length, 0.12f, 0.05f);
                    NamedGroup4Quad(m, wall, Sash, wall.Length / 2, up - 0.9f, wall.Length, 0.05f, 0.052f);
                }
            }
            var south = walls[3];
            NamedGroup4Quad(m, south, Dark, south.Length * 0.45f, 0, 3.4f, 4.8f, 0.04f);
            NamedGroup4Quad(m, south, Sash, south.Length * 0.17f, 0, 0.9f, 2.6f, 0.05f);

            var east = walls[2];
            var door = east.Length * 0.45f;
            NamedGroup4Quad(m, east, Accent, door, 0, 1.6f, NamedLabRoof, 0.18f);
            NamedGroup4Window(m, east, door, 0.05f, 1.5f, 3.4f, Dark, 2, 0.75f);
            if (!m.Far)
                for (var up = 4.4f; up < NamedLabRoof; up += 1.9f) NamedGroup4Quad(m, east, Sash, door, up, 1.6f, 0.07f, 0.2f);
            foreach (var side in new[] { -1f, 1f }) m.Block(east, Sash, door + side * 0.85f, NamedLabRoof / 2, 0.14f, NamedLabRoof, 0.3f);
            NamedGroup4Quad(m, east, Dark, east.Length * 0.8f, 0, 2.4f, 3.4f, 0.04f);
            NamedGroup4Quad(m, east, Sash, east.Length * 0.88f, 0, 0.9f, 2.6f, 0.06f);

            NamedGroup4Roof(m, outline, NamedLabRoof - 0.4f, Slate);
            NamedGroup4Parapet(m, walls, Paint, White, NamedLabRoof - 0.4f, NamedLabRoof + 0.2f);
            m.Shape.Box(V(1, NamedLabRoof + 0.6f, 1), V(8, 2, 7), 0, Metal, 0);
        }
    }
}
