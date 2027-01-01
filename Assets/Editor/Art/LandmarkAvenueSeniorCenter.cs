using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The senior center: three tall brick storeys of paired white windows over a glazed street floor under a
    /// green canopy. Accent is the green, Stone the cornice and quoins.
    public static partial class LandmarkArt
    {
        static void AvenueSeniorCenter(Maker m, Vector2[] outline)
        {
            const float Top = 15;
            var front = Group1Front(outline, 1);
            var scale = front.Length / 21.3f;

            m.Face(front, Brick, 0, front.Length, 0, Top);
            foreach (var wall in Group1Others(outline, front))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, Top - 0.4f);
                m.Band(wall, Stone, Top - 0.35f, 0.14f, 0.16f);
                // Only the long side toward the post office is seen to have windows.
                if (wall.Out.z > -0.9f || wall.Length < 12) continue;
                for (var i = 0; i < 6; i++)
                    foreach (var sill in new[] { 5.8f, 10.1f }) Group1Window(m, wall, wall.Length * (i + 0.5f) / 6, sill, 1, 2.2f, Sash, 2, Stone);
            }
            Group1Roof(m, outline, Top - 0.6f);

            var at = new[] { 2.05f, 4.16f, 6.45f, 8.8f, 11.6f, 14.1f, 16.8f, 19.05f };
            for (var i = 0; i < at.Length; i++)
            {
                var width = (i == 0 || i == at.Length - 1 ? 1.45f : 1.8f) * scale;
                Group1Window(m, front, at[i] * scale, 5.6f, width, 2.8f, Sash, 2, Stone);
                Group1Window(m, front, at[i] * scale, 9.9f, width, 2.65f, Sash, 2, Stone);
            }
            m.Band(front, Stone, 4.75f, 0.2f, 0.14f);
            Group1Cornice(m, front, Stone, 13.3f, 0.6f, 0.45f, 0.32f);
            m.Band(front, Stone, 13.0f, 0.14f, 0.14f);
            m.Band(front, Stone, Top, 0.16f, 0.2f);

            // The street floor: glass either side of a middle pier, lights over it, and the entrance at the right.
            foreach (var (from, to, door) in new[] { (0.35f, 0.47f * front.Length, -1f), (0.53f * front.Length, front.Length - 0.75f, 0.84f * front.Length) })
            {
                Group1Shop(m, front, from, to, 3, Sash, door);
                m.Face(front, Glass, from, to, 3.2f, 3.9f, 0.04f);
                m.Block(front, Accent, (from + to) / 2, 3.1f, to - from, 0.22f, 0.12f);
                if (m.Far) continue;
                for (var along = from; along <= to; along += 0.42f) m.Block(front, Sash, along, 3.55f, 0.06f, 0.7f, 0.06f, 0.03f);
            }
            m.Block(front, Accent, front.Length / 2 - 0.2f, 4.15f, front.Length - 0.9f, 0.4f, 0.4f);
            // The canopy swelling out over the doors, with its blank board.
            m.Block(front, Accent, 0.82f * front.Length, 4.15f, 0.26f * front.Length, 0.42f, 0.55f, 0.35f, 0.18f);
            m.Block(front, Paint, 0.82f * front.Length, 4.62f, 0.23f * front.Length, 0.42f, 0.08f, 0.45f);

            if (m.Far) return;
            for (var up = 4.95f; up < 12.9f; up += 0.46f)
                m.Block(front, Stone, front.Length - (Mathf.RoundToInt((up - 4.95f) / 0.46f) % 2 == 0 ? 0.3f : 0.2f), up, Mathf.RoundToInt((up - 4.95f) / 0.46f) % 2 == 0 ? 0.55f : 0.35f, 0.3f, 0.09f);
            for (var i = 0; i < 9; i++) m.Block(front, Stone, 0.25f + (front.Length - 0.5f) * i / 8, Top + 0.2f, 0.16f, 0.24f, 0.16f, -0.12f);
        }
    }
}
