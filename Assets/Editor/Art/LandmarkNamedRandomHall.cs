using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Random Hall: four floors of tan brick on the avenue with three rounded bays, a stone ground floor and
    /// a dark bracketed cornice. The south wall is a blank painted party wall.
    public static partial class LandmarkArt
    {
        const float NamedRandomStone = 4.4f, NamedRandomRoof = 15.2f;

        static void NamedRandomHall(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup4Walls(outline);
            foreach (var wall in walls) NamedGroup4Walled(m, wall, Brick, 0, NamedRandomRoof);
            NamedGroup4Walled(m, new Wall(walls[1].P(0, 0, 0.03f), walls[1].P(walls[1].Length, 0, 0.03f), walls[1].Out), White, 0, NamedRandomRoof);
            NamedGroup4Roof(m, outline, NamedRandomRoof - 0.4f, Slate);
            NamedGroup4Parapet(m, walls, Brick, Trim, NamedRandomRoof - 0.4f, NamedRandomRoof);

            var front = walls[0];
            const float half = 1.75f;
            var bows = new[] { 1.85f, front.Length / 2, front.Length - 1.85f };
            foreach (var (from, to, door) in new[] { (bows[0] + half, bows[1] - half, false), (bows[1] + half, bows[2] - half, true) })
            {
                NamedRandomFace(m, new Wall(front.P(from, 0), front.P(to, 0), front.Out), 2, 1.1f, door, false);
                if (!door) continue;
                var at = to - 1.1f;
                for (var step = 0; step < (m.Far ? 0 : 3); step++) m.Block(front, Stone, at, 0.1f + step * 0.2f, 2, 0.2f, 1.2f - step * 0.35f);
                NamedGroup4Quad(m, front, Dark, at, 0.6f, 1.5f, 3, 0.1f);
                NamedGroup4Window(m, front, at, 0.6f, 1.1f, 2.6f, Accent, 2, 0.75f);
                m.Block(front, Stone, at, 3.85f, 1.9f, 0.35f, 0.4f);
            }
            foreach (var bow in bows)
            {
                var points = new[] { front.P(bow - half, 0), front.P(bow - half * 0.62f, 0, 0.75f), front.P(bow + half * 0.62f, 0, 0.75f), front.P(bow + half, 0) };
                for (var i = 0; i < 3; i++)
                {
                    var along = (points[i + 1] - points[i]).normalized;
                    var facet = new Wall(points[i], points[i + 1], Vector3.Cross(Vector3.up, along));
                    if (Vector3.Dot(facet.Out, front.Out) < 0) facet = new Wall(points[i], points[i + 1], -facet.Out);
                    NamedRandomFace(m, facet, 1, i == 1 ? 1.2f : 0.7f, false, true);
                }
                m.Panel(Trim, Vector3.up, points.Select(p => p + Vector3.up * (NamedRandomRoof + 0.1f)).ToArray());
            }
            NamedGroup4Band(m, walls[1], Trim, NamedRandomRoof, 0.3f, 0.2f);
        }

        /// One stretch or facet of the front: the stone floor, three of brick and the cornice.
        static void NamedRandomFace(Maker m, Wall wall, int windows, float width, bool door, bool faced)
        {
            if (faced) NamedGroup4Walled(m, wall, Brick, 0, NamedRandomRoof);
            m.Face(wall, Stone, 0, wall.Length, 0, NamedRandomStone, 0.02f);
            var bay = wall.Length / windows;
            for (var i = 0; i < windows; i++)
            {
                var along = bay * (i + 0.5f);
                var wide = Mathf.Min(width, bay - 0.3f);
                if (!door || i == 0) NamedGroup4Silled(m, wall, along, 1.7f, wide, 2, Stone, Sash, 1);
                foreach (var sill in new[] { 5.4f, 8.6f, 11.7f }) NamedGroup4Silled(m, wall, along, sill, wide, 1.9f, Stone, Sash, 1, true);
            }
            if (!m.Far)
            {
                NamedGroup4Band(m, wall, Stone, 0.35f, 0.7f, 0.14f);
                NamedGroup4Band(m, wall, Stone, NamedRandomStone, 0.35f, 0.25f);
                NamedGroup4Band(m, wall, Stone, 8.1f, 0.18f, 0.12f);
                NamedGroup4Band(m, wall, Trim, NamedRandomRoof - 0.75f, 0.5f, 0.2f);
            }
            NamedGroup4Band(m, wall, Trim, NamedRandomRoof - 0.15f, 0.4f, 0.6f);
            if (!m.Far)
                for (var along = 0.2f; along < wall.Length; along += 0.45f) m.Block(wall, Trim, along, NamedRandomRoof - 0.45f, 0.14f, 0.24f, 0.24f);
        }
    }
}
