using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Lombardi building: two tall storeys of cream limestone with teal window frames (Accent) under a
    /// flat roof. Brownstone is the darker base course and the copings.
    public static partial class LandmarkArt
    {
        static void NamedLombardi(Maker m, Vector2[] outline)
        {
            const float Top = 9;
            var walls = NamedGroup1Walls(outline);
            foreach (var wall in walls)
            {
                m.Face(wall, Stone, 0, wall.Length, 0, Top);
                NamedGroup1Block(m, wall, Brownstone, wall.Length / 2, 0.4f, wall.Length + 0.14f, 0.8f, 0.14f);
                NamedGroup1Block(m, wall, Brownstone, wall.Length / 2, Top - 0.08f, wall.Length + 0.2f, 0.16f, 0.2f);
                if (!m.Far) NamedGroup1Block(m, wall, Stone, wall.Length / 2, Top - 1.05f, wall.Length + 0.1f, 0.12f, 0.1f);
                var south = Vector3.Dot(wall.Out, Vector3.back) > 0.9f;
                var bays = Mathf.FloorToInt((wall.Length - 0.8f) / 2);
                var bay = (wall.Length - 0.8f) / bays;
                for (var i = 0; i < bays; i++)
                {
                    var along = 0.4f + bay * (i + 0.5f);
                    NamedGroup1Window(m, wall, along, 5, 1.05f, 2.2f, Stone, Accent);
                    // The side street's door takes the place of one ground-floor window.
                    if (south && i == 2)
                    {
                        NamedGroup1Glazing(m, wall, along, 0.15f, 1.35f, 3.1f, Accent, 2, 0.75f);
                        NamedGroup1Block(m, wall, Stone, along, 3.45f, 1.9f, 0.24f, 0.5f);
                    }
                    else NamedGroup1Window(m, wall, along, 1.35f, 1.05f, 2.2f, Stone, Accent);
                }
            }
            NamedGroup1Roof(m, walls, outline, Metal, Stone, Top - 0.5f, Top);
            m.Shape.Box(V(outline.Average(p => p.x) + 1.5f, Top, outline.Average(p => p.y) + 2), V(3, 1.1f, 4), 0, Metal, 0);
        }
    }
}
