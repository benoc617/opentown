using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The gas company's block: two tall storeys of pale dressed stone, arched openings below and pedimented
    /// windows between pilasters above. Sash is the bronze joinery, Metal the greenish coping.
    public static partial class LandmarkArt
    {
        const float GasBand = 9.1f, GasFrieze = 14.6f, GasTop = 16.5f;

        static void AvenueGasLight(Maker m, Vector2[] outline)
        {
            var front = Group1Front(outline, -1);
            m.Face(front, Stone, 0, front.Length, 0, GasTop);
            GasCourses(m, front);
            foreach (var wall in Group1Others(outline, front))
            {
                m.Face(wall, Stone, 0, wall.Length, 0, GasTop);
                GasCourses(m, wall);
            }
            Group1Roof(m, outline, GasTop - 0.5f);

            var bay = front.Length / 6;
            for (var i = 0; i < 6; i++)
            {
                var along = bay * (i + 0.5f);
                if (i is 1 or 2 or 3) GasSquare(m, front, along, bay - 1.1f, i);
                else GasArch(m, front, along);
                GasWindow(m, front, along, i % 2 == 0);
            }
            for (var i = 0; i <= 6; i++)
            {
                var along = Mathf.Clamp(bay * i, 0.35f, front.Length - 0.35f);
                m.Block(front, Stone, along, (GasBand + 0.9f + GasFrieze) / 2, 0.55f, GasFrieze - GasBand - 0.9f, 0.18f);
                if (m.Far) continue;
                m.Block(front, Stone, along, GasFrieze - 0.25f, 0.8f, 0.4f, 0.3f);
                m.Block(front, Stone, along, GasBand + 1.05f, 0.75f, 0.35f, 0.26f);
                m.Block(front, Stone, along, 4.2f, 0.62f, 8.4f, 0.22f);
                m.Block(front, Stone, along, 0.5f, 0.74f, 1, 0.34f);
            }
            // The carved shield over the middle of the front.
            var shield = front.Length * 2 / 3;
            m.Block(front, Stone, shield, 8.15f, 0.7f, 0.85f, 0.25f, 0.1f, 0.25f);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f })
                m.Shape.Tube(0.14f, Stone, 6, front.P(shield + side * 0.35f, 8.4f, 0.15f), front.P(shield + side * 0.9f, 8.55f, 0.12f), front.P(shield + side * 1.25f, 7.9f, 0.08f));
        }

        static void GasCourses(Maker m, Wall wall)
        {
            Group1Cornice(m, wall, Stone, GasBand, 0.6f, 0.6f, 0.5f);
            Group1Cornice(m, wall, Stone, GasFrieze + 0.75f, 0.65f, 0.95f, 0.45f);
            m.Band(wall, Metal, GasTop, 0.16f, 0.3f);
            if (m.Far) return;
            m.Band(wall, Stone, 0.3f, 0.6f, 0.24f);
            m.Band(wall, Stone, GasBand + 0.75f, 0.2f, 0.2f);
            m.Band(wall, Stone, GasFrieze + 0.1f, 0.2f, 0.28f);
        }

        static void GasArch(Maker m, Wall wall, float along)
        {
            const float half = 1.28f, spring = 6.15f;
            m.ArchWindow(wall, along, 0.3f, spring, half, Stone, 0.36f);
            m.Block(wall, Sash, along, 3.6f, half * 2, 0.5f, 0.12f, 0.05f);
            if (m.Far) return;
            m.Block(wall, Stone, along, spring + half + 0.35f, 0.36f, 0.6f, 0.34f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Stone, along + side * (half + 0.3f), spring, 0.6f, 0.24f, 0.34f);
                m.Block(wall, Sash, along + side * 0.62f, 3.4f, 0.09f, 6, 0.08f, 0.05f);
            }
            for (var i = -4; i <= 4; i++) m.Block(wall, Sash, along + i * 0.28f, 4.65f, 0.05f, 1.6f, 0.05f, 0.08f);
            m.Block(wall, Sash, along, 5.45f, half * 2, 0.1f, 0.08f, 0.06f);
            m.Block(wall, Paint, along, 2.95f, 1.8f, 0.4f, 0.05f, 0.14f);
        }

        static void GasSquare(Maker m, Wall wall, float along, float width, int bay)
        {
            var half = width / 2;
            if (m.Far)
            {
                m.Face(wall, Glass, along - half, along + half, 0.55f, 4.75f, 0.04f);
                return;
            }
            Group1Shop(m, wall, along - half, along + half, 4.75f, Sash, bay == 3 ? along : -1);
            m.Block(wall, bay == 2 ? Red : Accent, along, 4.35f, width - 0.2f, 0.6f, 0.06f, 0.1f);
            m.Block(wall, Stone, along, 5.05f, width + 0.4f, 0.4f, 0.24f);
            // A sunk panel in the wall above.
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                m.Block(wall, Stone, along, 7 + side * 2, width - 0.3f, 0.12f, 0.08f);
                m.Block(wall, Stone, along + side * (width - 0.4f), 7, 0.12f, 2, 0.08f);
            }
        }

        static void GasWindow(Maker m, Wall wall, float along, bool pointed)
        {
            const float sill = 10.75f, height = 2.5f, width = 1.25f, head = sill + height;
            Group1Window(m, wall, along, sill, width, height, Sash, 2);
            if (!m.Far)
            {
                m.Block(wall, Stone, along, sill - 0.12f, width + 0.5f, 0.22f, 0.3f);
                foreach (var side in new[] { -1f, 1f }) m.Block(wall, Stone, along + side * (width / 2 + 0.12f), sill + height / 2, 0.22f, height, 0.14f);
                m.Block(wall, Stone, along, head + 0.22f, width + 0.65f, 0.22f, 0.3f);
            }
            const float foot = head + 0.33f, half = 1.0f;
            // The pediment: a triangle and a segment by turns.
            var ring = pointed
                ? new[] { wall.P(along - half, foot, 0.16f), wall.P(along, foot + 0.55f, 0.16f), wall.P(along + half, foot, 0.16f) }
                : new[] { wall.P(along - half, foot, 0.16f), wall.P(along - 0.65f, foot + 0.34f, 0.16f), wall.P(along, foot + 0.5f, 0.16f), wall.P(along + 0.65f, foot + 0.34f, 0.16f), wall.P(along + half, foot, 0.16f) };
            m.Panel(Stone, wall.Out, ring);
            if (m.Far) return;
            for (var i = 0; i + 1 < ring.Length; i++)
                m.Shape.Tube(0.08f, Stone, 4, ring[i] + wall.Out * 0.08f, ring[i + 1] + wall.Out * 0.08f);
        }
    }
}
