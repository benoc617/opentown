using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Jackson Building: a five-storey daylight factory, a grey painted concrete frame filled with wide
    /// dark two-light windows. Paint is the frame, White the panels under each window.
    public static partial class LandmarkArt
    {
        const float NamedJacksonRoof = 19.4f;

        static void NamedJacksonBuilding(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                NamedGroup4Walled(m, wall, Paint, 0, NamedJacksonRoof);
                // The two street faces, north and east; the others were not pictured.
                if (i != 9 && i != 10) continue;
                var count = Mathf.RoundToInt(wall.Length / 2.7f);
                var bay = wall.Length / count;
                foreach (var along in NamedGroup4Bays(0, wall.Length, count))
                {
                    for (var floor = 0; floor < 5; floor++)
                    {
                        var sill = 1.4f + floor * 3.55f;
                        NamedGroup4Window(m, wall, along, sill, bay - 0.65f, 2.55f, Sash, 2);
                        if (!m.Far) m.Block(wall, White, along, sill - 0.35f, bay - 0.6f, 0.55f, 0.07f);
                    }
                }
                for (var k = 0; k <= count; k++)
                {
                    var along = Mathf.Clamp(k * bay, 0.3f, wall.Length - 0.3f);
                    NamedGroup4Pier(m, wall, Paint, along, 0, NamedJacksonRoof, 0.6f, 0.24f);
                    if (!m.Far) m.Block(wall, White, along, 18.6f, 0.3f, 0.5f, 0.2f, 0.22f);
                }
                NamedGroup4Band(m, wall, Paint, 0.2f, 0.4f, 0.56f);
                NamedGroup4Band(m, wall, White, 18.95f, 0.25f, 0.56f);
            }
            NamedGroup4Roof(m, outline, NamedJacksonRoof - 0.5f, Slate);
            NamedGroup4Parapet(m, walls, Paint, White, NamedJacksonRoof - 0.5f, NamedJacksonRoof);
            m.Shape.Box(V(6, NamedJacksonRoof + 0.8f, -6), V(10, 2.8f, 12), 0, Metal, 0);
        }
    }
}
