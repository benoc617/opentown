using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Coffin building: three storeys of red brick over a raised basement, windows in pairs, a white
    /// cornice and a round-arched door on Inman Street.
    public static partial class LandmarkArt
    {
        static void NamedCoffin(Maker m, Vector2[] outline)
        {
            const float Top = 13.2f;
            var walls = NamedGroup1Walls(outline);
            var street = walls[0];
            foreach (var wall in walls)
                if (Vector3.Dot(wall.Out, Vector3.back) > Vector3.Dot(street.Out, Vector3.back)) street = wall;
            foreach (var wall in walls)
            {
                var length = wall.Length;
                m.Face(wall, Brick, 0, length, 0, Top);
                NamedGroup1Block(m, wall, Brownstone, wall.Length / 2, 1.85f, wall.Length + 0.16f, 0.2f, 0.16f);
                NamedGroup1Block(m, wall, Brick, wall.Length / 2, 5.5f, wall.Length + 0.12f, 0.16f, 0.12f);
                NamedGroup1Block(m, wall, Brick, wall.Length / 2, 9.1f, wall.Length + 0.12f, 0.16f, 0.12f);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, Top - 0.6f, wall.Length + 0.2f, 0.4f, 0.2f);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, Top - 0.22f, wall.Length + 0.6f, 0.2f, 0.6f);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, Top - 0.04f, wall.Length + 0.72f, 0.16f, 0.72f);
                NamedGroup1Teeth(m, wall, Sash, Top - 0.42f, 0.36f, V(0.15f, 0.18f, 0.4f));
                if (length < 2.2f) continue;
                var door = wall.Start == street.Start;
                var pairs = Mathf.Max(1, Mathf.FloorToInt(length / 3));
                var pair = length / pairs;
                for (var i = 0; i < pairs; i++)
                {
                    var middle = pair * (i + 0.5f);
                    var way = door && i == pairs / 2;
                    foreach (var side in new[] { -0.64f, 0.64f })
                    {
                        var along = middle + side;
                        NamedGroup1Window(m, wall, along, 6.3f, 0.82f, 2, Brownstone, Dark);
                        NamedGroup1Window(m, wall, along, 9.9f, 0.82f, 1.8f, Brownstone, Dark);
                        if (way) continue;
                        NamedGroup1Window(m, wall, along, 2.6f, 0.82f, 2.2f, Brownstone, Dark);
                        NamedGroup1Glazing(m, wall, along, 0.35f, 0.8f, 0.85f, Dark, 2);
                    }
                    if (way) NamedGroup1Arch(m, wall, middle, 0.2f, 3.6f, 0.95f, 0.95f, 0.36f, Brownstone, Dark, Brownstone, Dark);
                }
            }
            NamedGroup1Roof(m, walls, outline, Slate, Brick, Top - 0.2f, Top);
        }
    }
}
