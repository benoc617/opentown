using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The old factory block on Landsdowne Street: a pale stone base, five floors of wide steel windows
    /// between piers (grey on the north, tan brick on the east), banded brick corners, and a glass lobby
    /// along the north. Paint is the grey piers, Metal the lobby's frames.
    public static partial class LandmarkArt
    {
        const float NamedAmenitiesBase = 7.2f, NamedAmenitiesRoof = 27.6f;

        static void NamedAmenitiesBlock(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                // Only the Landsdowne Street and avenue sides were pictured.
                if (i == 3) continue;
                NamedGroup4Walled(m, walls[i], Brick, 0, NamedAmenitiesRoof);
                if (i == 1) NamedAmenitiesFace(m, walls[i], 0, walls[i].Length, 5, Paint);
                else if (i == 2) NamedAmenitiesFace(m, walls[i], 0, walls[i].Length, 2, Paint);
                else if (i == 4) NamedAmenitiesCorner(m, walls[i], 0, walls[i].Length);
                else if (i == 5)
                {
                    // The avenue face, with the corner pavilion at its north (right) end.
                    var pavilion = walls[i].Length - 6;
                    NamedAmenitiesFace(m, walls[i], 0, pavilion, 6, Brick);
                    NamedAmenitiesCorner(m, walls[i], pavilion, walls[i].Length);
                }
                else NamedGroup4Band(m, walls[i], Stone, NamedAmenitiesRoof - 0.2f, 0.4f, 0.2f);
            }

            // The tall wall behind the lobby stands back from the outline, which the lobby fills.
            var back = new Wall(V(12.15f, 0, 16.8f), V(-11.5f, 0, 17.4f), V(0.025f, 0, 1));
            NamedGroup4Walled(m, back, Brick, 0, NamedAmenitiesRoof);
            NamedAmenitiesFace(m, back, 0, back.Length, 5, Paint);
            m.Face(new Wall(V(12.15f, 0, 19.68f), V(12.15f, 0, 16.8f), Vector3.left), Brick, 0, 2.88f, 0, NamedAmenitiesRoof);
            m.Face(new Wall(V(-11.5f, 0, 17.4f), V(-11.5f, 0, 20.5f), Vector3.right), Brick, 0, 3.1f, 0, NamedAmenitiesRoof);
            NamedAmenitiesLobby(m);

            // The roof and its parapet follow the set-back wall, not the outline the lobby fills.
            var roof = outline.Take(4).Concat(new Vector2[] { new(-11.5f, 17.4f), new(12.15f, 16.8f) }).Concat(outline.Skip(4)).ToArray();
            NamedGroup4Roof(m, roof, NamedAmenitiesRoof - 0.6f, Slate);
            NamedGroup4Parapet(m, NamedGroup4Walls(roof), Brick, Stone, NamedAmenitiesRoof - 0.6f, NamedAmenitiesRoof);
            m.Shape.Box(V(-18, NamedAmenitiesRoof + 1, 5), V(14, 3.4f, 26), 0, Metal, 0);
            m.Shape.Box(V(8, NamedAmenitiesRoof + 0.6f, 3), V(12, 2.4f, 10), 0, Paint, 0);
        }

        static void NamedAmenitiesFoot(Maker m, Wall wall, float from, float to, int bays)
        {
            m.Face(wall, Stone, from, to, 0, NamedAmenitiesBase, 0.05f);
            NamedGroup4Pier(m, wall, Stone, (from + to) / 2, NamedAmenitiesBase - 0.25f, NamedAmenitiesBase + 0.25f, to - from, 0.4f);
            NamedGroup4Pier(m, wall, Paint, (from + to) / 2, 0, 1, to - from, 0.14f);
            var bay = (to - from) / bays;
            var raised = new Wall(wall.P(0, 0, 0.06f), wall.P(wall.Length, 0, 0.06f), wall.Out);
            foreach (var along in NamedGroup4Bays(from, to, bays))
                NamedGroup4Silled(m, raised, along, 2, bay - 1.2f, 3.6f, Stone, Sash, 4, true);
        }

        static void NamedAmenitiesFace(Maker m, Wall wall, float from, float to, int bays, ArtSlot pier)
        {
            NamedAmenitiesFoot(m, wall, from, to, bays);
            var bay = (to - from) / bays;
            foreach (var along in NamedGroup4Bays(from, to, bays))
                for (var floor = 0; floor < 5; floor++)
                {
                    var sill = 8.4f + floor * 3.8f;
                    NamedGroup4Window(m, wall, along, sill, bay - 0.9f, 2.7f, Sash, 6, 0.34f, 0.67f);
                    if (!m.Far) m.Block(wall, Stone, along, sill - 0.2f, bay - 0.8f, 0.4f, 0.14f);
                }
            for (var i = 0; i <= bays; i++)
                NamedGroup4Pier(m, wall, pier, Mathf.Clamp(from + i * bay, from + 0.4f, to - 0.4f), NamedAmenitiesBase, NamedAmenitiesRoof, 0.8f, 0.25f);
            NamedGroup4Pier(m, wall, Stone, (from + to) / 2, NamedAmenitiesRoof - 1.1f, NamedAmenitiesRoof - 0.75f, to - from, 0.4f);
        }

        /// A corner pavilion: banded tan brick standing above the rest, with narrow paired windows.
        static void NamedAmenitiesCorner(Maker m, Wall wall, float from, float to)
        {
            var front = new Wall(wall.P(from, 0, 0.3f), wall.P(to, 0, 0.3f), wall.Out);
            var width = front.Length;
            const float top = NamedAmenitiesRoof + 1.2f;
            NamedGroup4Walled(m, front, Brick, 0, top);
            foreach (var (end, side) in new[] { (from, -1f), (to, 1f) })
                m.Panel(Brick, wall.Along * side, wall.P(end, 0), wall.P(end, 0, 0.3f), wall.P(end, top, 0.3f), wall.P(end, top));
            NamedAmenitiesFoot(m, front, 0, width, Mathf.Max(1, Mathf.RoundToInt(width / 5)));
            for (var floor = 0; floor < 5; floor++)
            {
                var sill = 8.4f + floor * 3.8f;
                foreach (var side in new[] { -0.8f, 0.8f }) NamedGroup4Silled(m, front, width / 2 + side, sill, 1.25f, 2.7f, Stone, Sash, 2, true);
                if (m.Far) continue;
                foreach (var up in new[] { sill - 0.6f, sill + 1.4f })
                foreach (var (a, b) in new[] { (0f, width / 2 - 1.6f), (width / 2 + 1.6f, width) })
                    if (b > a) NamedGroup4Quad(m, front, Stone, (a + b) / 2, up, b - a, 0.35f, 0.03f);
            }
            NamedGroup4Band(m, front, Stone, NamedAmenitiesRoof - 0.9f, 0.35f, 0.4f);
            if (!m.Far) m.Block(front, Stone, width / 2, top, width + 0.2f, 0.4f, 0.6f, -0.35f);
        }

        static void NamedAmenitiesLobby(Maker m)
        {
            const float top = 8;
            var wall = new Wall(V(12.15f, 0, 20.3f), V(-11.5f, 0, 20.9f), V(0.025f, 0, 1));
            NamedGroup4Window(m, wall, wall.Length / 2, 0.15f, wall.Length, top - 1.1f, Metal, 13, 0.16f, 0.32f, 0.48f, 0.64f, 0.82f);
            m.Face(wall, Metal, 0, wall.Length, 0, 0.15f, 0.05f);
            m.Face(wall, Metal, 0, wall.Length, top - 0.95f, top, 0.08f);
            m.Panel(Metal, Vector3.up, wall.P(0, top, 0.08f), wall.P(wall.Length, top, 0.08f), V(-11.5f, top, 17.4f), V(12.15f, top, 16.8f));
            var door = wall.Length * 0.42f;
            m.Shape.Lathe(wall.P(door, 0, 0), Vector3.up, new[] { (0f, 1.25f), (2.7f, 1.25f) }, m.Far ? 6 : 14, Glass);
            m.Shape.Lathe(wall.P(door, 0, 0), Vector3.up, new[] { (2.7f, 1.4f), (3.3f, 1.4f), (3.3f, 0f) }, m.Far ? 6 : 14, Metal);
            foreach (var side in new[] { -2.2f, 2.2f }) NamedGroup4Window(m, wall, door + side, 0.15f, 1.1f, 2.6f, Metal, 1);
        }
    }
}
