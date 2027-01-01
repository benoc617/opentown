using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The tall brick hall at Harvard and Prospect: a high basement, a storey of square windows, then round-headed
    /// windows under a corbelled cornice. Door is its red-brown doors, Metal the basement's bars.
    public static partial class LandmarkArt
    {
        const float CornerArchedTop = 13.5f;

        static void CornerArchedBrick(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, CornerArchedTop);
                CornerABand(m, wall, Stone, 0, wall.Length, CornerArchedTop, CornerArchedTop + 0.16f, 0.14f);
                if (i > 1) continue;
                CornerABand(m, wall, Stone, 0, wall.Length, 3.35f, 3.65f, 0.14f);
                CornerABand(m, wall, Stone, 0, wall.Length, 7.15f, 7.45f, 0.16f);
                CornerABand(m, wall, Brick, 0, wall.Length, 12.2f, 12.4f, 0.14f);
                CornerABand(m, wall, Brick, 0, wall.Length, 12.6f, 12.9f, 0.24f);
                CornerABand(m, wall, Stone, 0, wall.Length, 0, 0.35f, 0.12f);
                if (!m.Far)
                    for (var along = 0.2f; along < wall.Length; along += 0.4f) m.Block(wall, Brick, along, 12.5f, 0.18f, 0.2f, 0.18f);
            }
            NamedRiverRoof(m, Slate, outline, CornerArchedTop - 0.3f);

            var west = CornerAWall(outline, 0);
            CornerArchedBays(m, west, 8);
            var bay = west.Length / 8;
            for (var i = 0; i < 8; i++)
            {
                var along = bay * (i + 0.5f);
                // From the south end: a door, three barred windows and the garage.
                if (i == 6) CornerArchedDoor(m, west, along, 0.55f, 2.9f);
                else if (i == 2) CornerArchedDoor(m, west, along, 1.25f, 2.9f);
                else if (i > 2 && i < 6) CornerArchedBars(m, west, along);
                else CornerAPane(m, west, along, 1.1f, 0.85f, 1.7f, Dark, 1, Stone);
            }

            var north = CornerAWall(outline, 1);
            CornerArchedBays(m, north, 6);
            bay = north.Length / 6;
            for (var i = 0; i < 6; i++)
                if (i != 4) CornerAPane(m, north, bay * (i + 0.5f), 1.1f, 0.85f, 1.7f, Dark, 1, Stone);
            var door = bay * 4.5f;
            m.Face(north, Stone, door - 1.1f, door + 1.1f, 0, 4.4f, 0.04f);
            CornerArchedDoor(m, north, door, 0.7f, 3.1f);
            CornerABand(m, north, Stone, door - 1.25f, door + 1.25f, 4.4f, 4.75f, 0.28f);

            // The Prospect Street parapet rises gently to a flat peak.
            var half = north.Length / 2;
            var rise = new[] { north.P(0, CornerArchedTop), north.P(half - 2, CornerArchedTop + 0.9f), north.P(half + 2, CornerArchedTop + 0.9f), north.P(north.Length, CornerArchedTop) };
            m.Panel(Brick, north.Out, rise);
            m.Panel(Brick, -north.Out, rise);
            if (!m.Far) m.Shape.Tube(0.1f, Stone, 5, rise);
        }

        static void CornerArchedBays(Maker m, Wall wall, int bays)
        {
            var bay = wall.Length / bays;
            for (var i = 0; i < bays; i++)
            {
                var along = bay * (i + 0.5f);
                var half = Mathf.Min(0.75f, bay / 2 - 0.45f);
                CornerAPane(m, wall, along, 4.55f, 1, 1.9f, Dark, 1, Stone);
                m.ArchWindow(wall, along, 7.65f, 10.6f, half, Brick, 0.24f);
                if (m.Far) continue;
                m.Block(wall, Stone, along, 10.6f + half + 0.3f, 0.24f, 0.36f, 0.3f);
                if (i > 0) CornerBrickRound(m, wall, bay * i, 11.3f, 0.14f);
            }
        }

        static void CornerArchedDoor(Maker m, Wall wall, float along, float half, float head)
        {
            m.Face(wall, ArtSlot.Door, along - half, along + half, 0.05f, head, 0.07f);
            CornerABand(m, wall, Stone, along - half - 0.1f, along + half + 0.1f, head, head + 0.22f, 0.12f);
        }

        static void CornerArchedBars(Maker m, Wall wall, float along)
        {
            m.Face(wall, ArtSlot.Door, along - 0.5f, along + 0.5f, 1.1f, 2.7f, 0.04f);
            m.Face(wall, Dark, along - 0.42f, along + 0.42f, 1.18f, 2.62f, 0.06f);
            if (m.Far) return;
            for (var i = -1; i <= 1; i++) m.Block(wall, ArtSlot.Door, along + i * 0.21f, 1.9f, 0.05f, 1.44f, 0.04f, 0.06f);
            for (var i = -1; i <= 1; i++) m.Block(wall, ArtSlot.Door, along, 1.9f + i * 0.36f, 0.84f, 0.05f, 0.04f, 0.06f);
        }
    }
}
