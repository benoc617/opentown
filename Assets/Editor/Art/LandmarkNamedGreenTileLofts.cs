using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Four storeys of lofts clad in green tiles, with glass walls at both ends. Paint and Accent are the two
    /// greens of the cladding.
    public static partial class LandmarkArt
    {
        const float TileTop = 15.4f, TileStorey = 3.6f;

        static void NamedGreenTileLofts(Maker m, Vector2[] outline)
        {
            foreach (var wall in Maker.Round(outline))
            {
                var glazed = Mathf.Abs(wall.Out.x) > 0.9f;
                var street = wall.Out.z > 0.9f;
                m.Face(wall, Paint, 0, wall.Length, 0, TileTop);
                m.Block(wall, Trim, wall.Length / 2, TileTop + 0.15f, wall.Length + 0.2f, 0.35f, 0.2f);
                // Tiles of the darker green scattered over the cladding.
                if (!m.Far)
                {
                    var columns = Mathf.FloorToInt(wall.Length / 1.1f);
                    for (var i = 0; i < columns; i++)
                        for (var row = 0; row < 17; row++)
                            if ((i * 5 + row * 3 + i * row) % 7 < 2)
                                m.Face(wall, Accent, wall.Length * i / columns, wall.Length * (i + 1f) / columns, row * 0.9f, row * 0.9f + 0.9f, 0.015f);
                }
                if (glazed)
                {
                    float from = 1.1f, to = wall.Length - 2.4f;
                    m.Face(wall, Glass, from, to, 3.6f, 14.6f, 0.05f);
                    var lights = Mathf.RoundToInt((to - from) / 1.4f);
                    for (var i = 0; i <= lights; i++) m.Block(wall, Metal, from + (to - from) * i / lights, 9.1f, i % 3 == 0 ? 0.24f : 0.08f, 11, 0.14f);
                    foreach (var up in new[] { 3.6f, 6, 7.2f, 9.6f, 10.8f, 13.2f, 14.6f }) m.Block(wall, Metal, (from + to) / 2, up, to - from, 0.12f, 0.12f);
                    for (var at = 2f; at < to - 1; at += 2.7f) NamedRiverPane(m, wall, at, 0.1f, 1.8f, 2.8f, Metal);
                }
                else if (street)
                {
                    var bays = Mathf.RoundToInt(wall.Length / 3.1f);
                    for (var i = 0; i < bays; i++)
                    {
                        var at = wall.Length * (i + 0.5f) / bays;
                        for (var floor = 1; floor < 4; floor++)
                            NamedRiverPane(m, wall, at + (floor % 2 == 0 ? 0.25f : -0.15f), floor * TileStorey + 0.6f, i % 3 == 1 ? 1.8f : 1.1f, 2.4f, Metal);
                        NamedRiverPane(m, wall, at, 0.1f, i % 2 == 0 ? 1 : 1.7f, 2.9f, Trim, 0.1f, i % 2 == 0 ? ArtSlot.Door : Glass);
                    }
                    // The tall louvred slot near one end.
                    var slot = wall.Length - 1.7f;
                    m.Face(wall, Accent, slot, slot + 1.1f, 3.6f, TileTop - 0.6f, 0.08f);
                    if (!m.Far)
                        for (var at = 0.12f; at < 1.1f; at += 0.24f) m.Face(wall, Trim, slot + at, slot + at + 0.07f, 3.8f, TileTop - 0.8f, 0.1f);
                }
            }
            NamedRiverRoof(m, Slate, outline, TileTop);
            // The thin roof slab reaching out over each glass end.
            foreach (var x in new[] { -15.6f, 15.6f }) m.Shape.Box(V(x, TileTop - 0.25f, 0), V(1.3f, 0.2f, 14), 0, Metal, 0);
            m.Shape.Box(V(-3, TileTop + 0.9f, -1), V(8, 1.8f, 6), 0, Metal, 0);
        }
    }
}
