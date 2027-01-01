using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The big mill block: tall windows between deep piers on Cardinal Medeiros Avenue, four floors to the
    /// court under a green standing-seam mansard with rooflights, and a square stair tower over the door.
    public static partial class LandmarkArt
    {
        const float Mill200Eave = 14.6f, Mill200Top = 17;

        static void KendallMill200(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                m.Face(wall, Brick, 0, wall.Length, 0, Mill200Eave);
                GroupCCornice(m, wall, Mill200Eave);
                // Edge 4 is behind the tower.
                if (wall.Length < 4 || i == 4) continue;
                var avenue = i == 10;
                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / (avenue ? 2.9f : 2.55f)));
                var bay = wall.Length / bays;
                var half = Mathf.Min(avenue ? 1 : 0.75f, bay * 0.35f);
                // The long east side stands behind the low loading range.
                var foot = i == 0 ? 6.2f : 0;
                for (var pier = 0; pier <= bays && !m.Far; pier++)
                    m.Block(wall, Brick, Mathf.Clamp(bay * pier, 0.28f, wall.Length - 0.28f), (foot + Mill200Eave - 0.9f) / 2, avenue ? 0.8f : 0.4f, Mill200Eave - 0.9f - foot, avenue ? 0.34f : 0.18f);
                for (var b = 0; b < bays; b++)
                {
                    var at = bay * (b + 0.5f);
                    if (m.Far)
                    {
                        m.Face(wall, Glass, at - half, at + half, i == 0 ? 8 : 1, 13.6f, 0.05f);
                        continue;
                    }
                    if (avenue)
                    {
                        GroupCWindow(m, wall, at, 0.7f, 2.5f, half + 0.05f, 0.55f, 3, 1);
                        foreach (var sill in new[] { 3.5f, 9.4f })
                        {
                            GroupCWindow(m, wall, at, sill, sill + 4.4f, half, 0.3f, 4, 3);
                            m.Face(wall, Sash, at - half, at + half, sill + 2.65f, sill + 2.85f, 0.075f);
                        }
                        continue;
                    }
                    for (var floor = i == 0 ? 2 : 0; floor < 4; floor++)
                    {
                        var sill = 0.9f + floor * 3.55f;
                        GroupCWindow(m, wall, at, sill, sill + 2.4f, half, 0.25f, 2, 2);
                    }
                }
            }
            Mill200Roof(m, outline);
            Mill200Tower(m);
        }

        static void Mill200Roof(Maker m, Vector2[] o)
        {
            // The long block is a plain quadrilateral; the tower's wing has a flat roof at the eaves.
            var foot = new[] { o[0], o[1], o[2], o[10] };
            GroupCRoof(m, Slate, new[] { o[3], o[4], o[5], o[6], o[7], o[8], o[9] }, Mill200Eave - 0.05f);
            var top = new Vector2[4];
            var middle = (foot[0] + foot[1] + foot[2] + foot[3]) / 4;
            Vector2 Inward(int i)
            {
                Vector2 edge = (foot[(i + 1) % 4] - foot[i]).normalized, normal = new(-edge.y, edge.x);
                return Vector2.Dot(middle - foot[i], normal) > 0 ? normal : -normal;
            }
            for (var i = 0; i < 4; i++)
            {
                Vector2 a = Inward((i + 3) % 4), b = Inward(i);
                top[i] = foot[i] + (a + b) * (1.7f / (1 + Vector2.Dot(a, b)));
            }
            GroupCRoof(m, Slate, top, Mill200Top);
            for (var i = 0; i < 4; i++)
            {
                var j = (i + 1) % 4;
                Vector3 a = GroupCPoint(foot[i], Mill200Eave), b = GroupCPoint(foot[j], Mill200Eave), c = GroupCPoint(top[j], Mill200Top), d = GroupCPoint(top[i], Mill200Top);
                var normal = Vector3.Cross(b - a, d - a).normalized;
                if (normal.y < 0) normal = -normal;
                m.Panel(Metal, normal, a, b, c, d);
                if (m.Far) continue;
                m.Shape.Tube(0.08f, Metal, 4, d, c);
                var length = Vector3.Distance(a, b);
                var along = (b - a) / length;
                // A point on the slope, so far along the eave and so far up it.
                Vector3 On(float at, float up) => a + along * at + Vector3.Lerp(Vector3.zero, Vector3.Lerp(d - a, c - (a + along * length), at / length), up) + normal * 0.04f;
                for (var at = 1.8f; at < length - 1.8f; at += 0.7f) m.Panel(Trim, normal, On(at, 0), On(at + 0.05f, 0), On(at + 0.05f, 1), On(at, 1));
                for (var at = 3.5f; at < length - 3.5f; at += 2.55f)
                    foreach (var pane in new[] { -0.44f, 0.44f })
                    {
                        Vector3 Proud(float x, float up) => On(at + pane + x, up) + normal * 0.04f;
                        m.Panel(White, normal, Proud(-0.42f, 0.25f), Proud(0.42f, 0.25f), Proud(0.42f, 0.72f), Proud(-0.42f, 0.72f));
                        m.Panel(Glass, normal, Proud(-0.34f, 0.3f) + normal * 0.02f, Proud(0.34f, 0.3f) + normal * 0.02f, Proud(0.34f, 0.67f) + normal * 0.02f, Proud(-0.34f, 0.67f) + normal * 0.02f);
                    }
            }
            var plant = Vector2.Lerp(middle, (top[0] + top[3]) / 2, 0.35f);
            m.Shape.Box(GroupCPoint(plant, Mill200Top + 0.8f), V(5, 1.6f, 9), 0, White, 0, Quaternion.Euler(0, -15, 0));
        }

        static void Mill200Tower(Maker m)
        {
            const float half = 2.7f, top = 23;
            var front = new Vector2(-0.965f, -0.261f);
            var middle = new Vector2(-9.4f, -2.5f);
            var walls = GroupCTower(middle, front, half);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                var centre = wall.Length / 2;
                m.Face(wall, Brick, 0, wall.Length, 0, top);
                GroupCCornice(m, wall, top);
                m.Block(wall, Trim, centre, 4.7f, wall.Length + 0.2f, 0.35f, 0.4f);
                foreach (var side in new[] { -1.05f, 1.05f })
                {
                    for (var floor = 0; floor < 5; floor++)
                    {
                        var sill = 5.6f + floor * 3.45f;
                        // Below the main eaves the back of the tower is inside the building.
                        if (i == 2 && sill < Mill200Top) continue;
                        GroupCWindow(m, wall, centre + side, sill, sill + 2.3f, 0.52f, 0.2f, 2, 3);
                    }
                    if (m.Far) m.Face(wall, Glass, centre + side - 0.52f, centre + side + 0.52f, i == 2 ? 18 : 5.6f, 21.6f, 0.05f);
                    if (i == 0) GroupCWindow(m, wall, centre + side, 0.1f, 3.5f, 0.7f, 0.45f, 2, 1);
                }
            }
            GroupCCap(m, walls, top, 3.2f);
        }
    }
}
