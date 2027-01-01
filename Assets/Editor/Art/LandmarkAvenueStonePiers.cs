using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The one-storey shops south of 698: banded stone piers (Brownstone), dark shopfronts and a pale fascia
    /// (White) under a thin flat roof edge.
    public static partial class LandmarkArt
    {
        static void AvenueStonePiers(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < 5; i++)
            {
                var wall = Group2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, 5.4f);
                m.Block(wall, Metal, wall.Length / 2, 5.45f, wall.Length, 0.12f, 0.2f, -0.08f);
            }

            var front = Group2Edge(outline, 5);
            m.Face(front, Brownstone, 0, front.Length, 0, 5.4f);
            var bay = (front.Length - 0.7f) / 3;
            for (var i = 0; i < 3; i++)
            {
                float from = 0.35f + bay * i + 0.35f, to = from + bay - 0.7f;
                Group2Shop(m, front, from, to, 3.75f, Trim, 3, i == 1 ? 1 : i == 0 ? 2 : -1);
            }
            m.Face(front, White, 0, front.Length, 3.85f, 5.3f, 0.04f);
            for (var i = 0; i <= 3; i++)
            {
                var along = 0.35f + bay * i;
                if (m.Far) m.Block(front, Brownstone, along, 1.9f, 0.7f, 3.8f, 0.2f);
                else
                    for (var course = 0; course < 7; course++) m.Block(front, Brownstone, along, 0.3f + course * 0.56f, 0.7f, 0.5f, 0.22f);
            }
            var north = 0.35f + bay * 2;
            m.Face(front, Glass, north - 1.05f, north - 0.35f, 4.15f, 5, 0.06f);
            m.Block(front, Trim, north, 4.55f, 0.3f, 1.35f, 0.08f);
            if (!m.Far)
            {
                m.Block(front, Trim, north - 0.7f, 4.12f, 0.8f, 0.07f, 0.1f);
                m.Block(front, Trim, north - 0.7f, 5.03f, 0.8f, 0.07f, 0.1f);
            }
            Group2Band(m, front, Metal, 5.3f, 5.52f, 0.6f);

            Group2Roof(m, Metal, 5.1f, new Vector2(-2.5f, -5.5f), new Vector2(8.95f, -5.65f), new Vector2(9.1f, 1.9f), new Vector2(-2.5f, 1.9f));
            Group2Roof(m, Metal, 5.1f, outline[3], new Vector2(9.1f, 1.9f), outline[5], outline[4]);
        }
    }
}
