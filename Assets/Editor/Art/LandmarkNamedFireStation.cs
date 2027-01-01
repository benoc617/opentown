using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Inman Square fire station: six engine doors between banded brick and cream piers, great arches
    /// over them with three lights each, an arcaded cornice and the eight-sided tower. Red is the doors' panels.
    public static partial class LandmarkArt
    {
        const float NamedFireEave = 15.4f, NamedFireTop = 16.2f;

        static void NamedFireStation(Maker m, Vector2[] outline)
        {
            var local = NamedGroup3Frame(m, outline, -0.988f, 0.157f);
            var walls = Maker.Round(local);
            // Edges 2 to 6 are the tower's foot, which the tower draws itself.
            for (var i = 7; i < walls.Length; i++)
            {
                var wall = NamedGroup3Ordered(walls[i]);
                m.Face(wall, Brick, 0, wall.Length, 0, NamedFireTop);
                if (!m.Far) m.Block(wall, Stone, wall.Length / 2, NamedFireTop - 0.1f, wall.Length, 0.24f, 0.16f);
                if (wall.Length > 2 && wall.Out.x < 0.8f) NamedGroup3Rows(m, wall, 1.5f, 0.65f, 1.9f, Dark, Stone, 2, 7.4f, 12);
            }
            Group3Roof(m, local, NamedFireEave);
            NamedFireFront(m, ChurchWall(Vector3.back, -4.6f));
            NamedFireSide(m, NamedGroup3Ordered(walls[1]));
            NamedFireTower(m);
        }

        /// A pier in bands of cream stone across the brick.
        static void NamedFirePier(Maker m, Wall wall, float along, float width, float top)
        {
            m.Block(wall, Brick, along, top / 2, width, top, 0.16f);
            if (m.Far) return;
            m.Block(wall, Stone, along, 0.5f, width + 0.08f, 1, 0.2f);
            m.Block(wall, Stone, along, top, width + 0.12f, 0.26f, 0.24f);
            for (var up = 1.5f; up < top - 0.4f; up += 0.9f) m.Face(wall, Stone, along - width / 2 - 0.03f, along + width / 2 + 0.03f, up, up + 0.42f, 0.15f);
        }

        /// The arcaded corbel table and the cornice over it.
        static void NamedFireCornice(Maker m, Wall wall)
        {
            if (!m.Far)
                for (var along = 0.18f; along < wall.Length; along += 0.4f)
                {
                    m.Block(wall, Brick, along, 14.95f, 0.14f, 0.55f, 0.16f);
                    NamedGroup3Ring(m, wall, Stone, along + 0.2f, 15.05f, 0.13f, 0.16f, 0.07f, 0.12f);
                }
            if (!m.Far) m.Block(wall, Brick, wall.Length / 2, 15.45f, wall.Length, 0.4f, 0.2f);
            m.Block(wall, Stone, wall.Length / 2, NamedFireTop - 0.4f, wall.Length + 0.3f, 0.3f, 0.5f);
            if (!m.Far) m.Block(wall, Brick, wall.Length / 2, NamedFireTop - 0.12f, wall.Length + 0.1f, 0.28f, 0.3f);
        }

        static void NamedFireFront(Maker m, Wall face)
        {
            const float From = -2.7f, Bay = 1.72f;
            var wall = new Wall(face.P(From, 0), face.P(8.9f, 0), face.Out);
            m.Face(wall, Brick, 0, wall.Length, 0, NamedFireTop);
            if (!m.Far) m.Block(wall, Stone, wall.Length / 2, 11.75f, wall.Length, 0.14f, 0.1f);
            NamedFireCornice(m, wall);
            for (var i = 0; i < 6; i++)
            {
                var along = Bay * (i + 0.5f) + 0.12f;
                // The engine door, its panes and its row of red panels.
                m.Face(wall, ArtSlot.Door, along - 0.68f, along + 0.68f, 0.05f, 4.5f, 0.04f);
                m.Face(wall, Glass, along - 0.6f, along + 0.6f, 2.15f, 3.9f, 0.05f);
                m.Face(wall, Red, along - 0.62f, along + 0.62f, 1.25f, 1.8f, 0.055f);
                if (!m.Far)
                {
                    foreach (var x in new[] { -0.34f, 0f, 0.34f }) m.Face(wall, ArtSlot.Door, along + x - 0.025f, along + x + 0.025f, 1.2f, 3.95f, 0.065f);
                    m.Face(wall, ArtSlot.Door, along - 0.62f, along + 0.62f, 3, 3.07f, 0.065f);
                }
                // Cream stone from the door head up into the arch.
                m.Face(wall, Stone, along - 0.7f, along + 0.7f, 4.5f, 6.6f, 0.04f);
                NamedGroup3Fill(m, wall, Stone, along, 6.6f, 9.4f, 0.7f, 1.6f, 0.045f);
                NamedGroup3Ring(m, wall, Stone, along, 9.4f, 0.7f, 1.6f, 0.13f, 0.12f);
                if (!m.Far) NamedGroup3Ring(m, wall, Brick, along, 9.4f, 0.84f, 1.75f, 0.12f, 0.06f);
                // Far off, each trio is one dark opening.
                if (m.Far)
                {
                    foreach (var (sill, head) in new[] { (7f, 9.4f), (12.2f, 13.8f) }) m.Face(wall, Glass, along - 0.6f, along + 0.6f, sill, head, 0.07f);
                    continue;
                }
                foreach (var x in new[] { -0.42f, 0f, 0.42f })
                {
                    var high = x == 0 ? 0.35f : 0;
                    NamedGroup3Fill(m, wall, Glass, along + x, 7, 9.1f + high, 0.16f, 0.3f, 0.07f);
                    // The third floor's own trios of small arched windows.
                    NamedGroup3Fill(m, wall, Glass, along + x, 12.2f, 13.6f, 0.15f, 0.28f, 0.05f);
                    NamedGroup3Ring(m, wall, Stone, along + x, 13.6f, 0.15f, 0.28f, 0.08f, 0.08f);
                    m.Face(wall, Sash, along + x - 0.16f, along + x + 0.16f, 8.2f, 8.27f, 0.08f);
                }
                m.Block(wall, Stone, along, 6.92f, 1.4f, 0.18f, 0.2f);
                m.Block(wall, Stone, along, 12.1f, 1.35f, 0.14f, 0.18f);
            }
            for (var i = 0; i <= 6; i++) NamedFirePier(m, wall, Bay * i + 0.12f, 0.32f, 9.4f);
            // The narrow end bay with its house door.
            var end = wall.Length - 0.55f;
            NamedFirePier(m, wall, wall.Length - 0.14f, 0.28f, 9.4f);
            m.Face(wall, ArtSlot.Door, end - 0.3f, end + 0.3f, 0.1f, 2.9f, 0.05f);
            foreach (var sill in new[] { 3.6f, 7.4f, 12.2f }) NamedGroup3Sash(m, wall, end, sill, 0.5f, 1.7f, Dark, Stone);
            if (m.Far) return;
            // Lamps on the piers, and the flag.
            foreach (var i in new[] { 1, 3, 5 }) m.Block(wall, Lens, Bay * i + 0.12f, 4.2f, 0.18f, 0.5f, 0.18f, 0.22f);
            m.Shape.Tube(0.04f, Metal, 5, wall.P(end, 7, 0.1f), wall.P(end, 8.6f, 1.3f));
            m.Block(wall, Red, end, 7.7f, 0.04f, 1, 0.7f, 0.55f);
        }

        /// The short face on Inman Street, with the hooded door beside the tower.
        static void NamedFireSide(Maker m, Wall wall)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, NamedFireTop);
            if (!m.Far) m.Block(wall, Stone, wall.Length / 2, 11.75f, wall.Length, 0.14f, 0.1f);
            NamedFireCornice(m, wall);
            // Seen from Inman Street the corner is on the right.
            foreach (var along in new[] { 0.72f, wall.Length - 0.2f }) NamedFirePier(m, wall, along, 0.34f, 9.4f);
            var window = (wall.Length + 0.52f) / 2;
            NamedGroup3Sash(m, wall, window, 2.2f, 0.72f, 2.4f, Dark, Stone);
            foreach (var (along, sill, spring) in new[] { (window, 7f, 9f), (0.38f, 7f, 9f), (window, 12.2f, 13.6f), (0.38f, 12.2f, 13.6f) })
                NamedGroup3Arched(m, wall, along, sill, spring, 0.24f, 0.42f, Stone, Sash, 0.12f);
            m.Face(wall, ArtSlot.Door, 0.08f, 0.6f, 0.9f, 3.7f, 0.05f);
            m.Block(wall, White, 0.34f, 4.1f, 0.8f, 0.34f, 0.65f);
            m.Panel(Slate, wall.Out + Vector3.up, wall.P(-0.06f, 4.27f, 0.68f), wall.P(0.74f, 4.27f, 0.68f), wall.P(0.74f, 4.8f, 0.02f), wall.P(-0.06f, 4.8f, 0.02f));
            NamedGroup3Steps(m, wall, Stone, 0.34f, 0.65f, 0.9f, 0.9f);
        }

        static void NamedFireTower(Maker m)
        {
            const float Top = 22.4f;
            Vector2[] ring = { new(-1.4f, -2.3f), new(-2.7f, -2.35f), new(-3.65f, -1.95f), new(-4.15f, -1), new(-4.15f, 0.65f), new(-3.65f, 1.1f), new(-2.4f, 1.35f), new(-1.4f, 1.35f) };
            foreach (var each in Maker.Round(ring))
            {
                var wall = NamedGroup3Ordered(each);
                var centre = wall.Length / 2;
                m.Face(wall, Brick, 0, wall.Length, 0, Top);
                if (!m.Far) m.Block(wall, Stone, centre, 0.5f, wall.Length + 0.08f, 1, 0.08f);
                if (!m.Far) foreach (var (up, slot) in new[] { (21.4f, Brick), (Top - 0.1f, Brick) }) m.Block(wall, slot, centre, up, wall.Length + 0.2f, 0.22f, 0.3f);
                foreach (var (up, slot, deep) in m.Far ? new[] { (Top + 0.08f, Metal, 0.5f) } : new[] { (18.1f, Stone, 0.26f), (Top + 0.08f, Metal, 0.5f) })
                    m.Block(wall, slot, centre, up, wall.Length + deep * 0.8f, 0.22f, deep);
                // Only the faces clear of the building have their openings.
                if (wall.Out.x > 0.3f || wall.Length < 0.8f) continue;
                foreach (var sill in new[] { 6.2f, 13 })
                    NamedGroup3Arched(m, wall, centre, sill, sill + 2.6f, 0.14f, 0.25f, Stone, Dark, 0.1f);
                var half = Mathf.Min(0.19f, wall.Length * 0.17f);
                foreach (var side in new[] { -1f, 1f })
                {
                    NamedGroup3Fill(m, wall, Dark, centre + side * (half + 0.06f), 18.5f, 20.4f, half, 0.4f, 0.04f);
                    if (!m.Far) NamedGroup3Ring(m, wall, White, centre + side * (half + 0.06f), 20.4f, half, 0.4f, 0.09f, 0.08f);
                }
                if (m.Far) continue;
                foreach (var x in new[] { -(half * 2 + 0.12f), 0f, half * 2 + 0.12f }) m.Block(wall, White, centre + x, 19.45f, 0.1f, 1.9f, 0.14f);
                m.Block(wall, White, centre, 18.75f, half * 4 + 0.3f, 0.4f, 0.1f);
            }
            var cap = ring.Select(p => V(p.x, Top, p.y)).ToArray();
            m.Panel(Bark, Vector3.up, cap);
        }
    }
}
