using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The old school that is City Hall's annex: three tall storeys of red brick over a low basement, dark
    /// windows under brick arches with pale keystones (Brownstone), a corbelled cornice and a gable breaking
    /// forward on the two long street fronts.
    public static partial class LandmarkArt
    {
        const float AnnexEave = 14.6f;

        static void NamedCityHallAnnex(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup1Walls(outline);
            foreach (var wall in walls)
            {
                var length = wall.Length;
                m.Face(wall, Brick, 0, length, 0, AnnexEave);
                NamedGroup1Block(m, wall, Brownstone, wall.Length / 2, 2, wall.Length + 0.22f, 0.28f, 0.22f);
                NamedGroup1Block(m, wall, Brownstone, wall.Length / 2, 0.25f, wall.Length + 0.14f, 0.5f, 0.14f);
                foreach (var up in new[] { 6.15f, 10.35f }) NamedGroup1Block(m, wall, Brick, wall.Length / 2, up, wall.Length + 0.14f, 0.18f, 0.14f);
                NamedGroup1Block(m, wall, Brick, wall.Length / 2, AnnexEave - 0.55f, wall.Length + 0.26f, 0.24f, 0.26f);
                NamedGroup1Block(m, wall, Brick, wall.Length / 2, AnnexEave - 0.12f, wall.Length + 0.46f, 0.24f, 0.46f);
                NamedGroup1Block(m, wall, Metal, wall.Length / 2, AnnexEave + 0.06f, wall.Length + 0.54f, 0.12f, 0.54f);
                // The corbel table: little brick arches, read as teeth from the street.
                NamedGroup1Teeth(m, wall, Brick, AnnexEave - 0.9f, 0.5f, V(0.2f, 0.45f, 0.18f));

                var pavilion = length > 15;
                var middle = length / 2;
                var bays = Mathf.FloorToInt((length - 0.6f) / 2.1f);
                var bay = (length - 0.6f) / Mathf.Max(1, bays);
                for (var i = 0; i < bays; i++)
                {
                    var along = 0.3f + bay * (i + 0.5f);
                    if (pavilion && Mathf.Abs(along - middle) < 3) continue;
                    AnnexWindows(m, wall, along, Mathf.Min(1.15f, bay - 0.55f));
                }
                if (bays < 1 || !pavilion) continue;
                AnnexPavilion(m, wall, middle);
            }
            NamedGroup1Roof(m, walls, outline, Slate, Brick, AnnexEave - 0.1f, AnnexEave);
        }

        static void AnnexWindows(Maker m, Wall wall, float along, float width)
        {
            NamedGroup1Glazing(m, wall, along, 0.6f, width, 1.05f, Dark, 2);
            NamedGroup1Arch(m, wall, along, 3, 5.2f, width / 2, 0.3f, 0.26f, Brick, Dark, Brownstone);
            NamedGroup1Arch(m, wall, along, 7.2f, 9.4f, width / 2, 0.3f, 0.26f, Brick, Dark, Brownstone);
            NamedGroup1Arch(m, wall, along, 11.2f, 12.6f, width / 2, width / 2, 0.26f, Brick, Dark, Brownstone);
        }

        static void AnnexPavilion(Maker m, Wall wall, float middle)
        {
            const float half = 3, peak = AnnexEave + 2.6f;
            var face = new Wall(wall.P(0, 0, 0.35f), wall.P(wall.Length, 0, 0.35f), wall.Out);
            m.Face(face, Brick, middle - half, middle + half, 0, AnnexEave + 0.4f);
            ChurchGable(m, face, Brick, middle - half, middle + half, AnnexEave + 0.4f, peak);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = middle + side * half;
                m.Panel(Brick, wall.Along * side, wall.P(x, 0), wall.P(x, AnnexEave + 0.4f), face.P(x, AnnexEave + 0.4f), face.P(x, 0));
                NamedGroup1Block(m, face, Brick, x - side * 0.3f, (AnnexEave + 1) / 2, 0.6f, AnnexEave + 1, 0.18f);
                NamedGroup1Block(m, face, Brownstone, x - side * 0.3f, AnnexEave + 1.1f, 0.75f, 0.22f, 0.34f);
                ChurchRail(m, Brownstone, face.P(x, AnnexEave + 0.45f, 0.05f), face.P(middle, peak + 0.05f, 0.05f), 0.3f, 0.22f);
                m.Panel(Slate, wall.Along * side + Vector3.up, face.P(x, AnnexEave + 0.4f), face.P(middle, peak), face.P(middle, peak, -3), face.P(x, AnnexEave + 0.4f, -3));
            }
            // The back of the gable, seen over the roof.
            m.Panel(Brick, -wall.Out, face.P(middle - half, AnnexEave - 0.1f, -3), face.P(middle + half, AnnexEave - 0.1f, -3), face.P(middle + half, AnnexEave + 0.4f, -3), face.P(middle, peak, -3), face.P(middle - half, AnnexEave + 0.4f, -3));
            NamedGroup1Block(m, face, Brownstone, middle, 2, half * 2, 0.28f, 0.22f);
            NamedGroup1Block(m, face, Brick, middle, AnnexEave - 0.2f, half * 2, 0.4f, 0.24f);
            NamedGroup1Disc(m, face, Glass, middle, AnnexEave + 1.15f, 0.48f, 0.04f);
            NamedGroup1Disc(m, face, Brownstone, middle, AnnexEave + 1.15f, 0.68f, 0.07f, 0.48f);
            // The arched way in, with a tall window over it and a pair either side.
            NamedGroup1Arch(m, face, middle, 0.2f, 3.6f, 1.15f, 1.15f, 0.42f, Brownstone, Dark, Brownstone, ArtSlot.Door);
            NamedGroup1Arch(m, face, middle, 6.6f, 11.6f, 0.95f, 0.95f, 0.36f, Brick, Dark, Brownstone);
            foreach (var side in new[] { -2, 2 }) AnnexWindows(m, face, middle + side, 0.8f);
        }
    }
}
