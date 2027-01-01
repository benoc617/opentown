using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 700 Technology Square: pale stone panels, a tall glazed ground floor between piers, three floors of
    /// square green windows and a set-back top floor of small ones. Metal is the entrance canopy.
    public static partial class LandmarkArt
    {
        const float NamedTechFloor = 6, NamedTechTop = 17.4f, NamedTechRoof = 20.4f;

        static void NamedLimestoneOffices(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                var street = i is 1 or 2;
                // The top floor stands back on the two street faces.
                var back = street ? -0.7f : 0;
                NamedGroup4Walled(m, wall, Stone, 0, NamedTechTop);
                m.Face(wall, Stone, 0, wall.Length, NamedTechTop, NamedTechRoof, back);
                if (street)
                    m.Panel(Stone, Vector3.up, wall.P(0, NamedTechTop), wall.P(wall.Length, NamedTechTop), wall.P(wall.Length, NamedTechTop, back), wall.P(0, NamedTechTop, back));
                NamedGroup4Band(m, wall, Stone, NamedTechTop - 0.1f, 0.25f, 0.24f);
                if (!street) continue;
                NamedGroup4Band(m, wall, Stone, NamedTechFloor - 0.2f, 0.5f, 0.24f);
                if (!m.Far)
                    foreach (var up in new[] { 7.2f, 11, 14.8f }) NamedGroup4Quad(m, wall, Metal, wall.Length / 2, up, wall.Length, 0.04f, 0.02f);

                var step = (wall.Length - 1) / 8;
                for (var k = 0; k < 8; k++)
                {
                    var along = 0.5f + step * (k + 0.5f);
                    foreach (var sill in new[] { 6.9f, 10.7f, 14.5f }) NamedGroup4Silled(m, wall, along, sill, step - 0.55f, 2.2f, Stone, Sash, k is 3 or 4 ? 2 : 1);
                    NamedGroup4Window(m, new Wall(wall.P(0, 0, back), wall.P(wall.Length, 0, back), wall.Out), along, 18, step - 0.9f, 1.7f, Sash, 1);
                }
                var bay = (wall.Length - 1) / 4;
                for (var k = 0; k < 4; k++)
                {
                    var along = 0.5f + bay * (k + 0.5f);
                    NamedGroup4Window(m, wall, along, 0.6f, bay - 1.1f, 4.8f, Dark, 4, 0.5f, 0.75f);
                }
                for (var k = 0; k <= 4; k++) m.Block(wall, Stone, Mathf.Clamp(0.5f + k * bay, 0.5f, wall.Length - 0.5f), NamedTechFloor / 2, 1, NamedTechFloor, 0.2f);
            }
            var door = walls[2];
            var at = door.Length * 0.62f;
            NamedGroup4Quad(m, door, Dark, at, 0, 5, 4, 0.22f);
            NamedGroup4Window(m, door, at, 0.05f, 2.6f, 3, Metal, 3, 0.8f);
            NamedGroup4Window(m, new Wall(door.P(0, 0, 0.2f), door.P(door.Length, 0, 0.2f), door.Out), at, 0.05f, 4.8f, 3.9f, Metal, 5, 0.78f);
            m.Block(door, Metal, at, 4.4f, 6, 0.6f, 1.8f);

            NamedGroup4Roof(m, outline, NamedTechRoof - 0.9f, Slate);
            NamedGroup4Parapet(m, walls, Stone, Stone, NamedTechRoof - 0.9f, NamedTechRoof);
        }
    }
}
