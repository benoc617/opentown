using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The one-storey shops south of 698: banded stone piers (Brownstone), dark shopfronts and a flat grey
    /// canopy. White is the pale sign panel at the north end.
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
                Group2Shop(m, front, from, to, 3.6f, Trim, 3, i == 1 ? 1 : i == 0 ? 2 : -1);
                m.Block(front, i == 2 ? White : Accent, (from + to) / 2, 4.08f, to - from + 0.1f, 0.85f, 0.14f);
                if (!m.Far)
                    foreach (var at in new[] { 0.3f, 0.7f }) m.Block(front, Metal, Mathf.Lerp(from, to, at), 4.42f, 0.12f, 0.1f, 0.3f, 0.1f);
            }
            for (var i = 0; i <= 3; i++)
            {
                var along = 0.35f + bay * i;
                if (m.Far) m.Block(front, Brownstone, along, 2.25f, 0.7f, 4.5f, 0.2f);
                else
                    for (var course = 0; course < 8; course++) m.Block(front, Brownstone, along, 0.3f + course * 0.56f, 0.7f, 0.5f, 0.22f);
            }
            Group2Band(m, front, Metal, 4.55f, 4.85f, 0.85f);
            Group2Band(m, front, Accent, 4.85f, 4.98f, 0.5f);
            Group2Band(m, front, Brownstone, 5.38f, 5.55f, 0.3f);

            Group2Roof(m, Metal, 5.1f, new Vector2(-2.5f, -5.5f), new Vector2(8.95f, -5.65f), new Vector2(9.1f, 1.9f), new Vector2(-2.5f, 1.9f));
            Group2Roof(m, Metal, 5.1f, outline[3], new Vector2(9.1f, 1.9f), outline[5], outline[4]);
        }
    }
}
