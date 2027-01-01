using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The JFK Apartments: eight floors of blue-grey boards with cream window towers standing out of them,
    /// and a dark canopy over the drive. Accent is the tan sunshades.
    public static partial class LandmarkArt
    {
        static void NamedJfkApartments(Maker m, Vector2[] outline)
        {
            const float Ground = 4.2f, Roof = 26.2f, Crown = 27.3f, Floor = 3.1f;
            var local = NamedGroup3Frame(m, outline, -0.154f, 0.988f);
            foreach (var wall in Maker.Round(local))
            {
                var middle = wall.P(wall.Length / 2, 0);
                var tower = middle.z < -3.95f || middle.z > 3.65f || Mathf.Abs(wall.Out.x) > 0.8f && Mathf.Abs(middle.x) > 14;
                var front = wall.Out.z < -0.8f;
                var top = tower && Mathf.Abs(middle.x) < 14.5f ? Crown : Roof;
                m.Face(wall, Paint, 0, wall.Length, 0, Ground);
                if (tower) m.Face(wall, Paint, 0, wall.Length, Ground, top);
                else NamedGroup3Boards(m, wall, 0, wall.Length, Ground, top);
                if (!m.Far) m.Block(wall, tower ? White : Dark, wall.Length / 2, top - 0.08f, wall.Length, 0.16f, 0.1f);
                // No picture shows the back: it is left plain.
                if (wall.Length < 1.6f || wall.Out.z > 0.8f) continue;

                // From far off a column of windows reads as one dark strip.
                if (m.Far)
                {
                    var glass = tower ? wall.Length - 0.55f : 1.3f;
                    m.Face(wall, Glass, (wall.Length - glass) / 2, (wall.Length + glass) / 2, 0.9f, Ground + 6 * Floor + 2.5f, 0.04f);
                    continue;
                }
                for (var floor = 0; floor < 7; floor++)
                {
                    var sill = Ground + 0.75f + floor * Floor;
                    if (tower) NamedGroup3Sash(m, wall, wall.Length / 2, sill, wall.Length - 0.55f, 1.75f, Sash, Sash, 0, front ? 3 : 2);
                    else if (wall.Length > 5)
                    {
                        // The long stretch right of the middle tower: a shaded column and a narrow one.
                        var left = NamedGroup3Ordered(wall);
                        NamedGroup3Sash(m, left, left.Length * 0.34f, sill, 1.6f, 1.6f, Sash, Sash, 0, 2);
                        NamedGroup3Sash(m, left, left.Length * 0.8f, sill, 0.7f, 1.4f, Sash, Sash, 0);
                        if (front && floor < 6) m.Block(left, Accent, left.Length * 0.34f, sill + 2, 2, 0.16f, 0.55f);
                    }
                    else NamedGroup3Sash(m, wall, wall.Length / 2, sill, Mathf.Min(1.3f, wall.Length - 0.6f), 1.6f, Sash, Sash, 0, 2);
                }
                var ground = wall.Length - 0.7f;
                NamedGroup3Sash(m, wall, wall.Length / 2, 0.9f, Mathf.Min(ground, 3.2f), 2.3f, Dark, White, 0, 2);
            }
            Group3Roof(m, local, Roof - 0.3f);
            // Each tower's own flat cap, above the rest of the roof.
            foreach (var (x0, x1, z0) in new[] { (-12.8f, -10.4f, -4.8f), (-8f, -5.6f, -5f), (-2.8f, -0.5f, -5.7f), (6.7f, 8.8f, -4.8f), (11.4f, 13.7f, -4.9f) })
            {
                m.Panel(Bark, Vector3.up, V(x0, Crown - 0.15f, z0), V(x1, Crown - 0.15f, z0), V(x1, Crown - 0.15f, -2.6f), V(x0, Crown - 0.15f, -2.6f));
                NamedGroup3Box(m, Paint, x0, x1, Roof - 0.3f, Crown - 0.16f, -2.75f, -2.6f);
            }

            // The way in, under the middle tower.
            var door = ChurchWall(Vector3.back, -5.75f);
            m.Face(door, Glass, -2.5f, -0.8f, 0.1f, 2.9f, 0.04f);
            m.Block(door, Dark, -1.65f, 1.5f, 0.1f, 2.8f, 0.1f);
            m.Block(door, Dark, -1.65f, 3, 2, 0.2f, 0.14f);
            m.Block(door, Accent, -1.65f, 3.55f, 1.8f, 0.55f, 0.06f);
            NamedGroup3Box(m, Trim, -2.9f, 12.2f, 4.35f, 4.85f, -8.6f, -3.9f);
            NamedGroup3Box(m, Accent, -2.95f, 12.25f, 4.85f, 4.93f, -8.65f, -3.9f);
            foreach (var x in new[] { -2.6f, 5f, 11.9f }) NamedGroup3Box(m, Dark, x - 0.1f, x + 0.1f, 0, 4.35f, -8.45f, -8.25f);
            if (m.Far) return;
            for (var x = -2f; x < 12; x += 1.4f) NamedGroup3Box(m, Dark, x - 0.04f, x + 0.04f, 4.22f, 4.35f, -8.6f, -3.9f);
            foreach (var x in new[] { -3f, -0.3f }) m.Block(door, Lens, x, 3.6f, 0.16f, 0.35f, 0.14f);
            // Rooftop plant.
            NamedGroup3Box(m, Metal, 1, 4.5f, Roof - 0.3f, Roof + 1.1f, -0.8f, 1.6f);
            NamedGroup3Box(m, Metal, -9, -7, Roof - 0.3f, Roof + 0.7f, -0.6f, 1.2f);
        }
    }
}
