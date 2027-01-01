using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Temple Place: a flat-roofed block skinned in panels of three greys (Paint, Accent, Metal), its windows
    /// scattered among them, over a recessed dark ground storey with the garage way in.
    public static partial class LandmarkArt
    {
        const float TempleGround = 3.4f, TempleStorey = 3.55f, TempleTop = 21.6f;

        static void NamedTemplePlace(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup1Walls(outline);
            var greys = new[] { Paint, Accent, Metal, Paint, Accent };
            for (var face = 0; face < walls.Length; face++)
            {
                var wall = walls[face];
                var back = new Wall(wall.P(0, 0, -0.9f), wall.P(wall.Length, 0, -0.9f), wall.Out);
                m.Face(back, Dark, 0, wall.Length, 0, TempleGround);
                m.Panel(Dark, Vector3.down, wall.P(0, TempleGround), wall.P(wall.Length, TempleGround), back.P(wall.Length, TempleGround), back.P(0, TempleGround));
                for (var at = 0.25f; at < wall.Length; at += (wall.Length - 0.5f) / 4) NamedGroup1Block(m, wall, Metal, at, TempleGround / 2, 0.35f, TempleGround, 0.35f, -0.35f);
                for (var at = 1.2f; !m.Far && at < wall.Length - 1; at += 1.5f) NamedGroup1Quad(m, back, Glass, at, 0.5f, 1.2f, 2.2f, 0.03f);
                // The joints between panels are the dark wall behind them.
                if (!m.Far) m.Face(wall, Dark, 0, wall.Length, TempleGround, TempleTop);

                if (m.Far)
                {
                    for (var floor = 0; floor < 5; floor++)
                    {
                        var low = TempleGround + floor * TempleStorey;
                        m.Face(wall, floor % 2 == 0 ? Accent : Metal, 0, wall.Length, low, low + TempleStorey, 0.02f);
                        for (var at = 1.4f + floor % 2; at < wall.Length - 1; at += 3.1f) m.Face(wall, Glass, at - 0.55f, at + 0.55f, low + 0.9f, low + 2.9f, 0.05f);
                    }
                    m.Face(wall, Paint, 0, wall.Length, TempleGround + 5 * TempleStorey, TempleTop, 0.02f);
                    continue;
                }
                var columns = Mathf.RoundToInt(wall.Length / 0.72f);
                var column = wall.Length / columns;
                for (var floor = 0; floor < 5; floor++)
                {
                    var low = TempleGround + floor * TempleStorey;
                    for (var i = 0; i < columns; i++)
                    {
                        // Shifted from floor to floor so the windows read as scattered.
                        var shifted = i + floor * 3 + face * 2;
                        var window = shifted % 5 < 2;
                        var x = column * (i + 0.5f);
                        var grey = greys[(i * 7 + floor * 3 + face) % greys.Length];
                        if (window)
                        {
                            NamedGroup1Quad(m, wall, Glass, x, low + 0.75f, column - 0.03f, 2.15f, 0.04f);
                            NamedGroup1Quad(m, wall, grey, x, low + 0.04f, column - 0.06f, 0.66f, 0.03f);
                            NamedGroup1Quad(m, wall, greys[(i + floor) % 3], x, low + 2.95f, column - 0.06f, 0.56f, 0.03f);
                        }
                        else
                        {
                            var split = low + 1.2f + (i * 5 + floor) % 3 * 0.5f;
                            NamedGroup1Quad(m, wall, grey, x, low + 0.04f, column - 0.06f, split - low - 0.07f, 0.03f);
                            NamedGroup1Quad(m, wall, greys[(i * 3 + floor * 2 + 1) % greys.Length], x, split + 0.03f, column - 0.06f, low + TempleStorey - split - 0.07f, 0.03f);
                        }
                    }
                }
                m.Face(wall, Accent, 0, wall.Length, TempleGround + 5 * TempleStorey, TempleTop, 0.03f);
                NamedGroup1Block(m, wall, Metal, wall.Length / 2, TempleTop, wall.Length + 0.1f, 0.14f, 0.14f);
                NamedGroup1Block(m, wall, Metal, wall.Length / 2, TempleGround, wall.Length + 0.1f, 0.2f, 0.14f);
            }
            // The garage's yellow height bar on the street face.
            var street = NamedGroup1Wall(Vector3.back, -10.9f, -6.7f, 6.7f);
            NamedGroup1Block(m, street, Gilt, 2.6f, 2.8f, 3.4f, 0.22f, 0.12f);
            NamedGroup1Roof(m, walls, outline, Slate, Metal, TempleTop - 0.5f, TempleTop);
        }
    }
}
