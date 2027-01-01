using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Four storeys of brown brick in four bays on the Temple Street end: broad windows with red-brown joinery
    /// between piers, a black shopfront with pale sign boards.
    public static partial class LandmarkArt
    {
        static void AvenueWest698(Maker m, Vector2[] outline)
        {
            const float Top = 15.2f, Shop = 4.1f;
            var front = Group1Front(outline, 1);
            m.Face(front, Brick, 0, front.Length, 0, Top);
            foreach (var wall in Group1Others(outline, front))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, Top - 0.3f);
                m.Band(wall, Stone, Top - 0.3f, 0.14f, 0.16f);
                // The Temple Street side is all brick but for one window near the back.
                if (wall.Out.z < -0.9f) Group1Window(m, wall, wall.Length * (wall.Along.x < 0 ? 0.8f : 0.2f), 8.3f, 0.9f, 1.7f, Dark, 1, Stone);
            }
            Group1Roof(m, outline, Top - 0.5f);

            var bay = (front.Length - 0.5f) / 4;
            for (var i = 0; i < 4; i++)
            {
                var along = 0.25f + bay * (i + 0.5f);
                var width = bay - 0.9f;
                foreach (var (sill, height, frame, lights) in new[] { (4.75f, 2.35f, Red, 2), (8.25f, 2.2f, Red, 2), (11.6f, 1.85f, Dark, 3) })
                {
                    Group1Window(m, front, along, sill, width, height, frame, lights, Stone, false);
                    m.Block(front, frame == Red ? Red : Brick, along, sill + height + 0.2f, width + 0.1f, 0.3f, 0.1f);
                }
            }
            for (var i = 0; i <= 4; i++) m.Block(front, Brick, 0.25f + bay * i, (Shop + 14.1f) / 2, 0.5f, 14.1f - Shop, 0.14f);
            Group1Cornice(m, front, Stone, 14.0f, 0.4f, 0.3f, 0.36f);
            m.Band(front, Stone, Top, 0.16f, 0.2f);
            m.Band(front, Stone, Shop + 0.2f, 0.22f, 0.22f);

            // Two shopfronts either side of a brick pier, under a black fascia.
            var middle = front.Length / 2;
            foreach (var (from, to, door) in new[] { (0.45f, middle - 0.35f, 0.24f), (middle + 0.35f, front.Length - 0.45f, 0.82f) })
            {
                Group1Shop(m, front, from, to, 3.05f, Dark, door * front.Length);
                m.Block(front, Dark, (from + to) / 2, 3.6f, to - from + 0.2f, 1, 0.14f);
                m.Block(front, White, (from + to) / 2, 3.45f, (to - from) * 0.85f, 0.5f, 0.06f, 0.14f);
            }
            foreach (var along in new[] { 0.22f, middle, front.Length - 0.22f }) m.Block(front, Stone, along, Shop / 2, 0.46f, Shop, 0.2f);

            m.Shape.Tube(0.05f, Metal, 4, front.P(1.2f, Top - 0.4f, -0.6f), front.P(1.2f, Top + 2.2f, -0.6f));
            m.Shape.Box(front.P(1.2f, Top + 2.1f, -0.6f), V(0.6f, 0.3f, 0.3f), 0, Dark, 0);
        }
    }
}
