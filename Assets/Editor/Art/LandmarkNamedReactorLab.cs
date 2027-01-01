using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The reactor laboratory on Albany Street: a low tan brick block, the white domed containment drum, a
    /// concrete enclosure before it and the tall red stack. White is the drum, Brownstone the stack.
    public static partial class LandmarkArt
    {
        const float NamedReactorRoof = 6.4f, NamedStackTop = 44;

        static void NamedReactorLab(Maker m, Vector2[] outline)
        {
            var block = new Vector2[]
            {
                new(-36.77f, 0.52f), new(-31.9f, 12.25f), new(-32.84f, 12.61f), new(-25.4f, 32.43f), new(-0.26f, 22.4f),
                new(-4.04f, 13.03f), new(-4.69f, -1.35f), new(-9.22f, 0.16f), new(-12.3f, -7.51f),
            };
            var walls = NamedGroup4Walls(block);
            foreach (var wall in walls)
            {
                NamedGroup4Walled(m, wall, Brick, 0, NamedReactorRoof);
                NamedGroup4Band(m, wall, Trim, NamedReactorRoof + 0.05f, 0.14f, 0.16f);
            }
            NamedGroup4Roof(m, block, NamedReactorRoof - 0.4f, Slate);

            // Albany Street, left to right.
            var street = walls[3];
            m.Face(street, Brick, 6, street.Length, NamedReactorRoof, NamedReactorRoof + 1);
            m.Panel(Brick, -street.Out, street.P(6, NamedReactorRoof, -0.2f), street.P(street.Length, NamedReactorRoof, -0.2f), street.P(street.Length, NamedReactorRoof + 1, -0.2f), street.P(6, NamedReactorRoof + 1, -0.2f));
            m.Block(street, Trim, (6 + street.Length) / 2, NamedReactorRoof + 1.05f, street.Length - 6, 0.14f, 0.36f, -0.22f);
            foreach (var along in new[] { 3f, 8, 22.5f })
            {
                NamedGroup4Window(m, street, along, 1.4f, 2.6f, 2.6f, Trim, 2, 0.5f);
                NamedGroup4Quad(m, street, Accent, along, 1.47f, 2.46f, 2.46f, 0.04f);
                if (!m.Far) m.Block(street, Stone, along, 1.3f, 2.8f, 0.2f, 0.2f);
            }
            NamedGroup4Quad(m, street, ArtSlot.Door, 14.5f, 0, 4.4f, 4.4f, 0.05f);
            if (!m.Far)
                for (var up = 0.35f; up < 4.4f; up += 0.36f) NamedGroup4Quad(m, street, Dark, 14.5f, up, 4.4f, 0.05f, 0.07f);

            var drum = V(5.6f, 0, 4.2f);
            var around = m.Far ? 12 : 40;
            m.Shape.Lathe(drum, Vector3.up, new[] { (0f, 7.4f), (13.8f, 7.4f), (15.2f, 6.9f), (16.3f, 5.2f), (17, 2.8f), (17.2f, 0f) }, around, White);
            if (!m.Far)
                foreach (var up in new[] { 4.6f, 9.2f, 13.8f })
                    m.Shape.Lathe(drum, Vector3.up, new[] { (up - 0.08f, 7.4f), (up - 0.08f, 7.46f), (up + 0.08f, 7.46f), (up + 0.08f, 7.4f) }, around, White);

            // The concrete enclosure and its black railing, round the drum's open sides.
            var ledge = new Vector3[] { V(-4, 0, 11.6f), V(4.4f, 0, 11.4f), V(14.3f, 0, 3.6f), V(19.4f, 0, 0.6f), V(19.4f, 0, -2.4f), V(-4.4f, 0, -1.7f) };
            for (var i = 0; i + 1 < ledge.Length; i++)
            {
                var along = (ledge[i + 1] - ledge[i]).normalized;
                var wall = new Wall(ledge[i], ledge[i + 1], Vector3.Cross(along, Vector3.up));
                m.Block(wall, Stone, wall.Length / 2, 1.5f, wall.Length + 0.3f, 3, 0.5f, -0.25f);
                for (var at = 0f; at <= wall.Length; at += m.Far ? 4 : 1.6f) m.Block(wall, Dark, at, 4.2f, 0.09f, 2.4f, 0.09f);
                foreach (var up in new[] { 4.2f, 5.35f }) m.Block(wall, Dark, wall.Length / 2, up, wall.Length, 0.08f, 0.06f);
            }

            var stack = V(-7, 0, 2.4f);
            m.Shape.Lathe(stack, Vector3.up, new[] { (0f, 1.7f), (NamedStackTop - 1, 0.85f), (NamedStackTop - 1, 1), (NamedStackTop, 1), (NamedStackTop, 0.6f) }, m.Far ? 8 : 18, Brownstone);
        }
    }
}
