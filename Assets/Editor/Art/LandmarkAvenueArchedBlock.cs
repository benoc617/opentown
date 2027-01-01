using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The five-storey apartment block at Douglass Street: red brick dressed in buff (Brownstone), paired
    /// windows in framed bays (single in the middle of the side), a top floor of arches and a deep bracketed cornice (Metal).
    public static partial class LandmarkArt
    {
        const float ArchedShops = 4.3f, ArchedTop = 18.4f;
        static readonly float[] ArchedSills = { 5.1f, 8.45f, 11.8f };

        static void AvenueArchedBlock(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            var south = Group4Facing(walls, Vector3.back);
            var north = Group4Facing(walls, Vector3.forward);
            foreach (var wall in walls) m.Face(wall, Brick, 0, wall.Length, 0, ArchedTop - 0.5f);
            Group4Roof(m, walls, Paint, Brick, ArchedTop - 1, ArchedTop - 0.5f);

            ArchedStreet(m, front);
            ArchedBays(m, front, 3);
            // Douglass Street: shops at the corner, then the flats' plainer windows.
            ArchedBays(m, south, 7, 3);
            ArchedSide(m, south);
            foreach (var wall in new[] { front, south }) ArchedCornice(m, wall);
            // The north wall shows only above the low roof next door.
            for (var i = 0; i < 4; i++)
                foreach (var sill in new[] { 8.45f, 11.8f, 15.1f })
                    Group4Window(m, north, north.Length * (i + 0.5f) / 4, sill, 0.9f, 1.8f, Stone, Trim);
            m.Block(north, Brownstone, north.Length / 2, ArchedTop - 0.55f, north.Length, 0.2f, 0.12f);
        }

        static void ArchedBays(Maker m, Wall wall, int bays, int single = -1)
        {
            var pitch = (wall.Length - 0.5f) / bays;
            var wide = Mathf.Min(2.0f, pitch - 0.35f);
            var each = wide / 2 - 0.32f;
            for (var i = 0; i < bays; i++)
            {
                var at = 0.25f + pitch * (i + 0.5f);
                foreach (var side in new[] { -1f, 1f })
                {
                    Group4Quad(m, wall, Brownstone, at + side * (wide / 2 - 0.08f), 4.7f, 0.16f, 9.5f, 0.04f);
                    if (i == single) continue;
                    foreach (var sill in ArchedSills) Group4Window(m, wall, at + side * (each / 2 + 0.07f), sill, each, 2, Stone, Trim);
                    Group4Arch(m, wall, at + side * 0.52f, 15.1f, 16.3f, 0.4f, 0.16f, Brownstone, Trim);
                }
                if (i == single)
                {
                    foreach (var sill in ArchedSills) Group4Window(m, wall, at, sill, each, 2, Stone, Trim);
                    Group4Arch(m, wall, at, 15.1f, 16.3f, 0.4f, 0.16f, Brownstone, Trim);
                }
                Group4Quad(m, wall, Brownstone, at, 14.04f, wide, 0.16f, 0.045f);
                if (m.Far) continue;
                // Diamonds laid in the brick between floors.
                foreach (var up in new[] { 7.75f, 11.1f })
                    foreach (var off in new[] { -0.45f, 0.45f })
                    {
                        var x = at + off * wide / 2;
                        m.Panel(Brownstone, wall.Out, wall.P(x - 0.3f, up, 0.03f), wall.P(x, up + 0.34f, 0.03f), wall.P(x + 0.3f, up, 0.03f), wall.P(x, up - 0.34f, 0.03f));
                        m.Panel(Brick, wall.Out, wall.P(x - 0.15f, up, 0.04f), wall.P(x, up + 0.17f, 0.04f), wall.P(x + 0.15f, up, 0.04f), wall.P(x, up - 0.17f, 0.04f));
                    }
            }
            m.Block(wall, Brownstone, wall.Length / 2, 14.6f, wall.Length, 0.2f, 0.2f);
        }

        static void ArchedCornice(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Block(wall, Brownstone, length / 2, 17.25f, length, 0.18f, 0.18f);
            Group4Teeth(m, wall, Brownstone, 17.43f, 0.3f, V(0.14f, 0.16f, 0.16f));
            m.Block(wall, Metal, length / 2, 17.65f, length + 0.2f, 0.3f, 0.2f);
            Group4Teeth(m, wall, Metal, 17.93f, 0.55f, V(0.2f, 0.3f, 0.52f));
            m.Block(wall, Metal, length / 2, 18.2f, length + 0.7f, 0.26f, 0.72f);
            m.Block(wall, Metal, length / 2, ArchedTop, length + 0.8f, 0.16f, 0.82f);
        }

        /// Two shopfronts either side of the arched door.
        static void ArchedStreet(Maker m, Wall front)
        {
            var length = front.Length;
            var middle = length / 2;
            var shop = middle - 1.2f;
            foreach (var at in new[] { 0.35f + shop / 2, length - 0.35f - shop / 2 })
            {
                Group4Glazing(m, front, at, 0.5f, shop - 0.1f, 2.9f, Dark, 2, 0.8f);
                m.Block(front, Dark, at, 0.25f, shop, 0.5f, 0.1f);
                m.Block(front, Dark, at, 3.7f, shop + 0.1f, 0.6f, 0.14f);
            }
            m.Block(front, Brownstone, middle, 1.95f, 1.7f, 3.9f, 0.1f);
            Group4Arch(m, front, middle, 0.15f, 2.6f, 0.55f, 0.24f, Brick, ArtSlot.Door);
            m.Face(front, ArtSlot.Door, middle - 0.5f, middle + 0.5f, 0.15f, 2.55f, 0.12f);
            if (!m.Far) Group4Quad(m, front, Glass, middle, 1.2f, 0.55f, 1.1f, 0.135f);
            foreach (var at in new[] { 0.2f, length - 0.2f }) m.Block(front, Brownstone, at, 2.05f, 0.4f, 4.1f, 0.18f);
            m.Block(front, Brownstone, middle, ArchedShops, length, 0.34f, 0.3f);
        }

        static void ArchedSide(Maker m, Wall wall)
        {
            var length = wall.Length;
            // The corner is at this wall's right end.
            foreach (var at in new[] { length - 1.8f, length - 4.7f })
            {
                Group4Glazing(m, wall, at, 0.6f, 2.4f, 2.8f, Dark, 2, 0.8f);
                m.Block(wall, Dark, at, 3.7f, 2.6f, 0.6f, 0.14f);
                m.Block(wall, Dark, at, 0.3f, 2.5f, 0.6f, 0.1f);
            }
            foreach (var at in new[] { 1.6f, 3.9f, 6.2f, 8.5f, 10.4f }.Where(at => at < length - 6.3f)) Group4Window(m, wall, at, 1.3f, 1, 2, Stone, Trim);
            m.Block(wall, Brownstone, length / 2, ArchedShops, length, 0.24f, 0.18f);
        }
    }
}
