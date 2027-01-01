using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A low flat-roofed brick hall of the 1960s round a forecourt: a glazed middle between two blind wings.
    /// Accent is the blue spandrels, Red the double doors.
    public static partial class LandmarkArt
    {
        static void NamedCorpsHall(Maker m, Vector2[] outline)
        {
            const float Top = 7.8f;
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = NamedGroup2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, Top);
                m.Block(wall, Stone, wall.Length / 2, Top + 0.06f, wall.Length + 0.1f, 0.2f, 0.2f, -0.06f);
            }
            NamedGroup2Lid(m, Dark, Top - 0.05f, -7.65f, 5.4f, -10.9f, -4.9f);
            NamedGroup2Lid(m, Dark, Top - 0.05f, 5.4f, 7.8f, -11.2f, -5.8f);
            NamedGroup2Lid(m, Dark, Top - 0.05f, -6.5f, 5.4f, -4.9f, 5);
            NamedGroup2Lid(m, Dark, Top - 0.05f, -8.65f, -6.5f, -0.45f, 5);
            NamedGroup2Lid(m, Dark, Top - 0.05f, -3.25f, 9.95f, 4.6f, 13.1f);

            var middle = NamedGroup2Edge(outline, 7);
            for (var i = 0; i < 4; i++)
            {
                var at = middle.Length * (i + 0.5f) / 4;
                var wide = middle.Length / 4 - 0.35f;
                m.Face(middle, Accent, at - wide / 2, at + wide / 2, 0.3f, 1.2f, 0.04f);
                NamedGroup2Window(m, middle, at, 1.25f, wide, 2.1f, White, White, 3);
                NamedGroup2Window(m, middle, at - 0.25f, 4.4f, 0.75f, 2.5f, White, White, 1, 2);
            }
            m.Block(middle, Stone, middle.Length / 2, 3.65f, middle.Length, 0.2f, 0.14f);

            var doors = NamedGroup2Edge(outline, 5);
            var along = doors.Length * 0.6f;
            m.Face(doors, Red, along - 1.15f, along + 1.15f, 0.05f, 3.1f, 0.05f);
            m.Block(doors, Stone, along, 3.28f, 2.7f, 0.3f, 0.2f);
            if (!m.Far)
            {
                m.Block(doors, Dark, along, 1.55f, 0.06f, 3, 0.04f, 0.05f);
                foreach (var side in new[] { -0.55f, 0.55f })
                {
                    m.Face(doors, Glass, along + side - 0.12f, along + side + 0.12f, 1.2f, 2.5f, 0.08f);
                    m.Block(doors, Stone, along + side * 2.3f, 1.55f, 0.12f, 3.1f, 0.1f);
                }
            }

            // The other wing has only a slot window and a blank board.
            var slot = NamedGroup2Edge(outline, 9);
            NamedGroup2Window(m, slot, slot.Length * 0.3f, 0.6f, 0.6f, 6.4f, Stone, Dark, 1, 5);
            m.Face(slot, Stone, slot.Length * 0.52f, slot.Length - 0.4f, 4.4f, 4.9f, 0.05f);

            var end = NamedGroup2Edge(outline, 10);
            foreach (var at in new[] { 0.62f, 0.78f }) NamedGroup2Window(m, end, end.Length * at, 1.2f, 0.5f, 5.2f, Stone, White, 1, 3);
        }
    }
}
