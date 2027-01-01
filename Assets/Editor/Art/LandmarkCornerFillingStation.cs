using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The filling station at Hampshire and Prospect: a flat canopy on four columns over the pumps and a low
    /// shop. Accent is the canopy's stripe, Paint the shop's walls; none of it in a company's colours.
    public static partial class LandmarkArt
    {
        const float CornerCanopyUnder = 4.7f, CornerCanopyTop = 5.9f;

        static void CornerFillingStation(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, White, 0, wall.Length, CornerCanopyUnder, CornerCanopyTop);
                CornerABand(m, wall, Accent, 0, wall.Length, CornerCanopyUnder + 0.18f, CornerCanopyUnder + 0.48f, 0.06f);
                CornerABand(m, wall, Trim, 0, wall.Length, CornerCanopyUnder + 0.08f, CornerCanopyUnder + 0.16f, 0.05f);
                CornerABand(m, wall, Metal, 0, wall.Length, CornerCanopyTop, CornerCanopyTop + 0.1f, 0.08f);
            }
            NamedRiverRoof(m, Sash, outline, CornerCanopyTop);
            NamedRiverRoof(m, Sash, outline, CornerCanopyUnder);

            var turn = Quaternion.Euler(0, 3.3f, 0);
            Vector3 At(float x, float up, float z) => turn * V(x, 0, z) + Vector3.up * up;
            foreach (var z in new[] { -3.6f, 5.8f })
            {
                foreach (var x in new[] { -2.1f, 1.7f })
                {
                    m.Shape.Tube(0.2f, White, m.Far ? 5 : 12, At(x, 0, z), At(x, CornerCanopyUnder, z));
                    // The pump island beside each column, with its pump.
                    m.Shape.Box(At(x, 0.08f, z), V(0.9f, 0.16f, 2.4f), 0, Stone, 0, turn);
                    var pump = z + (z > 0 ? -0.75f : 0.75f);
                    m.Shape.Box(At(x, 0.95f, pump), V(0.5f, 1.6f, 0.8f), m.Far ? 0 : 0.06f, White, m.Far ? 0 : 1, turn);
                    m.Shape.Box(At(x, 1.9f, pump), V(0.56f, 0.32f, 0.86f), 0, Accent, 0, turn);
                    if (m.Far) continue;
                    foreach (var side in new[] { -1f, 1f })
                    {
                        m.Shape.Box(At(x + side * 0.26f, 1.35f, pump), V(0.02f, 0.4f, 0.55f), 0, Dark, 0, turn);
                        m.Shape.Tube(0.03f, Dark, 5, At(x + side * 0.26f, 1.1f, pump + 0.3f), At(x + side * 0.4f, 0.5f, pump + 0.4f), At(x + side * 0.3f, 1, pump + 0.5f));
                    }
                }
                // Lamps set into the soffit.
                foreach (var x in new[] { -1.8f, 1.4f }) m.Shape.Box(At(x, CornerCanopyUnder - 0.03f, z * 0.7f), V(0.7f, 0.05f, 0.7f), 0, Lens, 0, turn);
            }

            // The concrete forecourt, over the map's grass.
            NamedRiverRoof(m, Stone, outline, 0.04f);

            // The shop stands under the east side of the canopy, glazed towards Hampshire Street.
            var shop = new[] { At(0.2f, 0, -0.4f), At(3, 0, -0.4f), At(3, 0, 3.8f), At(0.2f, 0, 3.8f) };
            const float high = 3.4f;
            for (var i = 0; i < 4; i++)
            {
                Vector3 a = shop[i], b = shop[(i + 1) % 4];
                var wall = new Wall(a, b, (a + b) / 2 - At(1.6f, 0, 1.7f));
                var normal = Vector3.Cross(Vector3.up, (b - a).normalized);
                wall = new Wall(a, b, Vector3.Dot(normal, wall.Out) > 0 ? normal : -normal);
                if (Vector3.Dot(wall.Along, Vector3.Cross(wall.Out, Vector3.up)) < 0) wall = new Wall(b, a, wall.Out);
                m.Face(wall, Paint, 0, wall.Length, 0, high);
                CornerABand(m, wall, Trim, 0, wall.Length, high - 0.1f, high + 0.08f, 0.1f);
                if (i != 3) continue;
                CornerAPane(m, wall, 1.15f, 0.7f, 1.7f, 1.8f, Metal, 3, rail: false);
                CornerOfficeDoor(m, wall, 2.75f, 0.45f);
                CornerAPane(m, wall, 3.75f, 0.7f, 0.6f, 1.8f, Metal, rail: false);
                m.Block(wall, White, wall.Length / 2, 2.98f, 2.8f, 0.45f, 0.08f);
            }
            m.Panel(Slate, Vector3.up, shop[0] + Vector3.up * high, shop[1] + Vector3.up * high, shop[2] + Vector3.up * high, shop[3] + Vector3.up * high);
        }
    }
}
