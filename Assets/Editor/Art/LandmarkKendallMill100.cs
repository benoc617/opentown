using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Three storeys of red mill brick on the Hampshire Street corner, segment-headed windows between piers,
    /// black awnings, a tall bell tower with a green cap and a low turret at the far corner.
    public static partial class LandmarkArt
    {
        const float Mill100Top = 13.4f;

        static void KendallMill100(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                m.Face(wall, Brick, 0, wall.Length, 0, Mill100Top);
                GroupCCornice(m, wall, Mill100Top);
                // The short steps at the far corner are inside the turret.
                if (wall.Length < 4) continue;
                // Hampshire Street's face starts beyond the tower.
                var from = i == 0 ? 3.1f : 0;
                var bays = i == 0 ? 6 : Mathf.Max(1, Mathf.RoundToInt(wall.Length / 1.95f));
                var bay = (wall.Length - from) / bays;
                var half = Mathf.Min(0.6f, bay * 0.32f);
                var pavilion = i == 10 || i == 11;
                for (var pier = 0; pier <= bays && !m.Far; pier++)
                    m.Block(wall, Brick, Mathf.Clamp(from + bay * pier, 0.16f, wall.Length - 0.16f), (Mill100Top - 0.9f) / 2, 0.3f, Mill100Top - 0.9f, 0.18f);
                for (var b = 0; b < bays; b++)
                {
                    var at = from + bay * (b + 0.5f);
                    if (m.Far)
                    {
                        m.Face(wall, Glass, at - half, at + half, pavilion ? 5.4f : 1, 11.6f, 0.2f);
                        continue;
                    }
                    GroupCWindow(m, wall, at, 5.4f, 8.1f, half, 0.25f, 2, 2);
                    GroupCWindow(m, wall, at, 9.3f, 11.7f, half, 0.25f, 2, 2);
                    if (pavilion) continue;
                    if (i == 1 && b == 2)
                    {
                        m.Face(wall, Dark, at - 0.55f, at + 0.55f, 0, 4.1f, 0.05f);
                        m.Face(wall, Sash, at - 0.5f, at + 0.5f, 2.9f, 3, 0.07f);
                        continue;
                    }
                    GroupCWindow(m, wall, at, 1, 4.1f, half, 0.25f, 2, 2);
                    if (i == 0) Mill100Awning(m, wall, at, half + 0.12f);
                    m.Face(wall, Stone, at - 0.08f, at + 0.08f, 4.7f, 5, 0.06f);
                }
                if (!pavilion) continue;
                // The one-storey glazed room built out towards the plaza.
                m.Face(wall, Glass, 0.3f, wall.Length - 0.3f, 0.3f, 3.8f, 0.55f);
                m.Block(wall, Trim, wall.Length / 2, 4.15f, wall.Length - 0.3f, 0.7f, 0.7f);
                m.Block(wall, Trim, wall.Length / 2, 0.15f, wall.Length - 0.3f, 0.3f, 0.6f);
                if (!m.Far)
                    for (var at = 0.4f; at < wall.Length - 0.3f; at += 1.1f) m.Block(wall, Trim, at, 2.05f, 0.09f, 3.7f, 0.1f, 0.52f);
            }
            GroupCRoof(m, Slate, outline, Mill100Top - 0.35f);
            m.Shape.Box(V(-4, Mill100Top + 0.4f, 2), V(4, 1.5f, 3), 0, White, 0);
            Mill100Tower(m, outline);
            Mill100Turret(m);
        }

        static void Mill100Awning(Maker m, Wall wall, float at, float half)
        {
            const float top = 3.9f, low = 3.05f, reach = 0.7f;
            m.Panel(Dark, wall.Out + Vector3.up, wall.P(at - half, top, 0.18f), wall.P(at + half, top, 0.18f), wall.P(at + half, low, reach), wall.P(at - half, low, reach));
            m.Face(wall, Dark, at - half, at + half, low - 0.25f, low, reach);
            foreach (var side in new[] { -1f, 1f })
                m.Panel(Dark, wall.Along * side, wall.P(at + side * half, top, 0.18f), wall.P(at + side * half, low, reach), wall.P(at + side * half, low, 0.18f));
        }

        static void Mill100Tower(Maker m, Vector2[] outline)
        {
            const float half = 1.6f, top = 22.8f;
            var along = (outline[1] - outline[0]).normalized;
            var front = new Vector2(-along.y, along.x);
            var middle = outline[0] + along * 1.5f - front * (half - 0.2f);
            foreach (var wall in GroupCTower(middle, front, half))
            {
                var centre = wall.Length / 2;
                m.Face(wall, Brick, 0, wall.Length, 0, top);
                foreach (var at in new[] { 0.22f, wall.Length - 0.22f }) m.Block(wall, Brick, at, top / 2, 0.44f, top, 0.16f);
                foreach (var up in new[] { 4.7f, 14.2f, 18.9f }) m.Block(wall, Brick, centre, up, wall.Length, 0.4f, 0.18f);
                GroupCCornice(m, wall, top);
                // The long sunk panel under the bell openings.
                foreach (var side in new[] { -0.95f, 0.95f }) m.Block(wall, Brick, centre + side, 16.55f, 0.22f, 3.5f, 0.12f);
                foreach (var up in new[] { 14.9f, 18.2f }) m.Block(wall, Brick, centre, up, 2.1f, 0.24f, 0.13f);
                foreach (var side in new[] { -0.62f, 0.62f })
                {
                    GroupCWindow(m, wall, centre + side, 19.3f, 21.9f, 0.36f, 0.36f, 1, 1);
                    // The entry arches at the foot.
                    GroupCWindow(m, wall, centre + side, 0.1f, 3.6f, 0.5f, 0.5f, 1, 1, 0.19f);
                    if (m.Far) m.Face(wall, Glass, centre + side - 0.36f, centre + side + 0.36f, 19.3f, 21.9f, 0.2f);
                }
            }
            GroupCCap(m, GroupCTower(middle, front, half), top, 2.3f);
        }

        static void Mill100Turret(Maker m)
        {
            const float half = 1.45f, top = 16.8f;
            var front = new Vector2(0.97f, 0.25f);
            var middle = new Vector2(5.6f, 1);
            foreach (var wall in GroupCTower(middle, front, half))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, top);
                GroupCCornice(m, wall, top);
                foreach (var side in new[] { -0.75f, 0, 0.75f })
                {
                    GroupCWindow(m, wall, wall.Length / 2 + side, 14.1f, 15.5f, 0.24f, 0.24f, 1, 1);
                    if (m.Far) m.Face(wall, Glass, wall.Length / 2 + side - 0.24f, wall.Length / 2 + side + 0.24f, 14.1f, 15.5f, 0.05f);
                }
            }
            GroupCCap(m, GroupCTower(middle, front, half), top, 1.7f);
        }
    }
}
