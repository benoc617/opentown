using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The nineteen-storey apartment tower on Franklin Street: a tan striped base under grey metal panels in
    /// upright strips, red below each window, with a charcoal block on the south-west corner.
    public static partial class LandmarkArt
    {
        const float ManningBase = 8.4f, ManningStorey = 2.8f, ManningTop = 50.4f;

        static void NamedManningTower(Maker m, Vector2[] outline)
        {
            foreach (var wall in Maker.Round(outline))
            {
                m.Face(wall, Siding, 0, wall.Length, 0, ManningBase);
                m.Face(wall, Paint, 0, wall.Length, ManningBase, ManningTop);
                if (wall.Length < 2)
                    continue;
                m.Block(wall, Dark, wall.Length / 2, 0.25f, wall.Length, 0.5f, 0.06f);
                m.Block(wall, Metal, wall.Length / 2, ManningTop + 0.4f, wall.Length + 0.2f, 0.8f, 0.2f);
                if (!m.Far)
                {
                    // Upright panels of two other greys, and wider patches of darker boards in the base.
                    var strips = Mathf.FloorToInt(wall.Length / 0.75f);
                    for (var i = 0; i < strips; i++)
                    {
                        var shade = (i * 7 + 3) % 5;
                        if (shade > 1) continue;
                        m.Face(wall, shade == 0 ? Accent : White, wall.Length * i / strips, wall.Length * (i + 1f) / strips, ManningBase, ManningTop, 0.02f);
                    }
                    for (var at = 1.6f; at + 1.6f < wall.Length; at += 3.8f) m.Face(wall, Trim, at, at + 1.6f, 0.5f, ManningBase, 0.03f);
                    m.Block(wall, Metal, wall.Length / 2, ManningBase, wall.Length, 0.12f, 0.08f);
                }

                // The narrow west end has a column of windows near each corner; the long sides have more.
                var end = wall.Length < 13 && Mathf.Abs(wall.Out.x) > 0.9f;
                var columns = end ? 2 : Mathf.Max(1, Mathf.RoundToInt(wall.Length / 3.3f));
                for (var column = 0; column < columns; column++)
                {
                    var along = end ? (column == 0 ? 1.5f : wall.Length - 1.5f) : wall.Length * (column + 0.5f) / columns;
                    var wide = end || column % 2 == 0 ? 1.2f : 1.8f;
                    if (m.Far)
                    {
                        m.Face(wall, Glass, along - wide / 2, along + wide / 2, ManningBase + 0.8f, ManningTop - 0.6f, 0.1f);
                        continue;
                    }
                    for (var floor = 0; floor < 15; floor++)
                    {
                        var foot = ManningBase + floor * ManningStorey;
                        m.Face(wall, Red, along - wide / 2, along + wide / 2, foot + 0.3f, foot + 0.75f, 0.09f);
                        m.Face(wall, Dark, along - wide / 2 - 0.07f, along + wide / 2 + 0.07f, foot + 0.75f, foot + 2.45f, 0.08f);
                        m.Face(wall, Glass, along - wide / 2, along + wide / 2, foot + 0.82f, foot + 2.38f, 0.11f);
                    }
                }
                if (!end)
                    for (var at = 2.2f; at + 2 < wall.Length; at += 4.4f) NamedRiverPane(m, wall, at, 4.9f, 1.8f, 2.4f, Dark);
                else if (wall.Out.x < 0)
                {
                    NamedRiverPane(m, wall, wall.Length / 2, 0.1f, 1, 2.6f, Dark, 0.3f, Metal);
                    for (var at = 1.5f; at < wall.Length; at += wall.Length - 3) NamedRiverPane(m, wall, at, 4.9f, 1.4f, 2.2f, Dark);
                }
            }

            // The charcoal block standing out from the corner, and its windows.
            const float west = -9.15f, south = -8.25f;
            var side = new Wall(V(west, 0, south), V(-1.9f, 0, south), Vector3.back);
            var face = new Wall(V(west, 0, south), V(west, 0, -4), Vector3.left);
            foreach (var wall in new[] { side, face })
            {
                m.Face(wall, Metal, 0, wall.Length, ManningBase, 28);
                if (m.Far) continue;
                for (var floor = 0; floor < 7; floor++)
                    for (var at = 1.2f; at + 0.8f < wall.Length; at += 2.3f)
                        NamedRiverPane(m, wall, at, ManningBase + floor * ManningStorey + 0.8f, 1.5f, 1.6f, Dark, 0.07f);
            }
            m.Panel(Metal, Vector3.up, V(west, 28, south), V(-1.9f, 28, south), V(-1.9f, 28, -8.1f), V(west, 28, -8.1f));

            // The drive's canopy on two posts to the south, and the flat one over the north door.
            m.Shape.Box(V(-5.5f, 4.9f, -9.4f), V(6.4f, 0.45f, 2.6f), 0, White, 0);
            foreach (var x in new[] { -7.8f, -3.2f }) m.Shape.Tube(0.14f, White, m.Far ? 4 : 8, V(x, 0, -10.4f), V(x, 4.8f, -10.4f));
            m.Face(side, Glass, 0.4f, 6.8f, 0.4f, 4.2f, 0.05f);
            m.Shape.Box(V(-5.8f, 3.7f, 4.5f), V(5, 0.35f, 1.6f), 0, Accent, 0);
            var north = new Wall(V(-8.9f, 0, 3.75f), V(-3.6f, 0, 3.75f), Vector3.forward);
            m.Face(north, Glass, 0.5f, 4.8f, 0.1f, 3.4f, 0.06f);
            if (!m.Far)
                for (var at = 0.5f; at < 4.9f; at += 0.86f) m.Block(north, Dark, at, 1.75f, 0.08f, 3.3f, 0.08f, 0.05f);

            NamedRiverRoof(m, Dark, outline, ManningTop);
            m.Shape.Box(V(-3, ManningTop + 1.5f, -0.5f), V(7, 3, 4.5f), 0, Metal, 0);
        }
    }
}
