using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Number 589: four storeys of orange brick, four windows a floor with dark red stone heads, over a navy
    /// shopfront. The wall that shows above its southern neighbour is painted.
    public static partial class LandmarkArt
    {
        static void AvenueEast589(Maker m, Vector2[] outline)
        {
            const float Roof = 16;
            var front = Group3Front(outline, true, out var others);
            var width = front.Length;
            var south = others.First(w => w.Out.z < -0.9f);
            Group3Plain(m, others, Brick, Roof, Brownstone);
            Group3Mural(m, south, 8.9f, Roof - 0.25f, 14);
            Group3Roof(m, outline, Roof - 0.35f);
            m.Face(front, Brick, 0, width, 0, Roof);

            // Navy shopfront: the wide window, then the recessed door and its panel at the south end.
            var door = width - 1.25f;
            Group3Shop(m, front, 0.22f, door - 0.1f, 3.4f, Paint, 4, 1, 0.5f);
            Group3Shop(m, front, door + 0.1f, width - 0.22f, 3.4f, Paint, 1, 0, 0.35f);
            foreach (var along in new[] { 0.11f, door, width - 0.11f }) m.Block(front, Paint, along, 1.75f, 0.24f, 3.5f, 0.2f);
            m.Block(front, Paint, width / 2, 3.95f, width, 1.05f, 0.18f);
            m.Block(front, Paint, width / 2, 4.55f, width + 0.08f, 0.18f, 0.32f);
            m.Block(front, Trim, (door - 0.2f) / 2, 3.95f, door - 0.8f, 0.6f, 0.04f, 0.17f);

            var bay = (width - 0.5f) / 4;
            for (var floor = 0; floor < 3; floor++)
            {
                var sill = 5.65f + floor * 3.05f;
                for (var i = 0; i < 4; i++)
                {
                    var along = 0.25f + bay * (i + 0.5f);
                    Group3Window(m, front, along, sill, 0.86f, 2.1f, Sash, Brownstone, 1, floor == 2 ? 0.34f : 0.12f);
                    // The lower two floors have a keystone standing up out of each head.
                    if (floor < 2 && !m.Far) m.Block(front, Brownstone, along, sill + 2.34f, 0.24f, 0.44f, 0.16f);
                }
            }
            if (!m.Far)
                for (var along = 0.15f; along < width; along += 0.24f) m.Block(front, Brick, along, 14.85f, 0.12f, 0.22f, 0.12f);
            m.Block(front, Brick, width / 2, 15.06f, width, 0.2f, 0.16f);
            m.Block(front, Brick, width / 2, 15.62f, width, 0.2f, 0.12f);
            m.Block(front, Brownstone, width / 2, Roof - 0.06f, width + 0.06f, 0.16f, 0.24f);
            // The blade sign, blank, and the downpipe beside it.
            m.Block(front, Accent, width - 0.12f, 5.7f, 0.06f, 1.3f, 0.55f, 0.12f);
            m.Shape.Tube(0.05f, Metal, 4, front.P(width - 0.06f, 4.6f, 0.08f), front.P(width - 0.06f, Roof + 0.5f, 0.08f));
        }
    }
}
