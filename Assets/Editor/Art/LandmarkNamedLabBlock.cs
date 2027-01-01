using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The five-storey red brick laboratory block: a two-storey arcade to the streets, three floors of windows
    /// over a stone course, and garage shutters on the alley. Metal is the window frames, Paint the shutters.
    public static partial class LandmarkArt
    {
        const float LabTop = 21.4f, LabBand = 10.3f;

        static void NamedLabBlock(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = NamedGroup2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, LabTop);
                m.Block(wall, Stone, wall.Length / 2, LabBand, wall.Length + 0.16f, 0.36f, 0.2f);
                m.Block(wall, Stone, wall.Length / 2, LabTop + 0.05f, wall.Length + 0.16f, 0.24f, 0.24f, -0.08f);
                m.Block(wall, Brownstone, wall.Length / 2, 0.25f, wall.Length + 0.1f, 0.5f, 0.1f);
                if (wall.Length < 5) continue;
                var across = Mathf.RoundToInt(wall.Length / 1.65f);
                if (m.Far)
                {
                    for (var floor = 0; floor < 3; floor++) m.Face(wall, Glass, 0.5f, wall.Length - 0.5f, 11.4f + floor * 3.4f, 13.25f + floor * 3.4f, 0.03f);
                    continue;
                }
                for (var bay = 0; bay < across; bay++)
                for (var floor = 0; floor < 3; floor++)
                    NamedGroup2Window(m, wall, wall.Length * (bay + 0.5f) / across, 11.4f + floor * 3.4f, 1.05f, 1.85f, Stone, Metal);
            }
            NamedGroup2Lid(m, Dark, LabTop - 0.1f, -11.2f, 20.8f, -6.05f, 13.9f);
            NamedGroup2Lid(m, Dark, LabTop - 0.1f, -9.6f, 20.7f, -8, -6.05f);
            m.Shape.Box(V(3, LabTop + 1.1f, 3), V(14, 2.4f, 9), 0, Metal, 0);

            var avenue = NamedGroup2Edge(outline, 2);
            NamedLabGlazing(m, avenue, 2.4f, 3.8f, 9);
            foreach (var at in new[] { 6.9f, 11.7f, 16.5f }) NamedLabArch(m, avenue, at, 2.05f);
            NamedLabGlazing(m, avenue, 20.3f, 2.4f, 9);
            m.Block(avenue, Brick, avenue.Length - 0.3f, 4.6f, 0.6f, 9.2f, 0.6f);
            m.Block(avenue, Metal, 20.3f, 4.2f, 3.2f, 0.25f, 1);

            var street = NamedGroup2Edge(outline, 1);
            for (var i = 0; i < 6; i++) NamedLabArch(m, street, street.Length * (i + 0.5f) / 6, 2.05f);
            m.Block(street, Metal, street.Length * 0.92f, 4.3f, 4.6f, 0.15f, 2.2f);

            var west = NamedGroup2Edge(outline, 0);
            foreach (var at in new[] { 0.2f, 0.5f, 0.8f }) NamedLabArch(m, west, west.Length * at, 2.2f);

            var alley = NamedGroup2Edge(outline, 3);
            var length = alley.Length;
            var count = Mathf.RoundToInt(length / 3.4f);
            for (var bay = 0; bay < count; bay++) NamedGroup2Window(m, alley, length * (bay + 0.5f) / count, 5.9f, 2.1f, 2.8f, Stone, Metal, 2, 2);
            foreach (var at in new[] { 0.34f, 0.52f })
            {
                m.Face(alley, Paint, length * at - 2, length * at + 2, 0, 4.3f, 0.05f);
                m.Block(alley, Metal, length * at, 4.5f, 4.3f, 0.45f, 0.4f);
                if (!m.Far)
                    for (var up = 0.4f; up < 4.2f; up += 0.4f) m.Face(alley, Metal, length * at - 2, length * at + 2, up, up + 0.04f, 0.06f);
            }
            NamedLabGlazing(m, alley, length - 4, 5, 4.6f);
            foreach (var at in new[] { 0.2f, 0.43f, 0.66f, 0.76f })
            {
                m.Block(alley, Accent, length * at, 5.4f, 0.65f, 4, 0.08f, 0.35f);
                foreach (var up in new[] { 3.4f, 7.4f }) m.Block(alley, Dark, length * at, up, 0.85f, 0.1f, 0.5f);
            }
            m.Face(alley, ArtSlot.Door, 2.2f, 3.4f, 0.05f, 2.6f, 0.05f);
        }

        static void NamedLabGlazing(Maker m, Wall wall, float along, float width, float height)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, 0.1f, height, 0.04f);
            if (m.Far) return;
            var lights = Mathf.Max(2, Mathf.RoundToInt(width / 1.1f));
            foreach (var i in Enumerable.Range(0, lights + 1)) m.Block(wall, Metal, along - width / 2 + width * i / lights, height / 2, 0.1f, height, 0.08f, 0.02f);
            for (var up = 1.6f; up < height + 0.1f; up += 1.5f) m.Block(wall, Metal, along, Mathf.Min(up, height), width, 0.1f, 0.08f, 0.02f);
        }

        static void NamedLabArch(Maker m, Wall wall, float along, float half)
        {
            NamedGroup2Arch(m, wall, Glass, along, 0.5f, 7.6f, half, 1.4f, Stone, 0.28f, 0.04f);
            if (m.Far) return;
            foreach (var x in new[] { -1f, -0.34f, 0.34f, 1f })
                m.Face(wall, Metal, along + x * half - 0.05f, along + x * half + 0.05f, 0.5f, Mathf.Abs(x) < 0.5f ? 8.85f : 7.6f, 0.07f);
            foreach (var up in new[] { 2.6f, 4.3f, 5.9f, 7.6f }) m.Face(wall, Metal, along - half, along + half, up - 0.06f, up + 0.06f, 0.075f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Brick, along + side * (half + 0.3f), 4.9f, 0.4f, 9.8f, 0.24f);
        }
    }
}
