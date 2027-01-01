using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The one-storey row of small shops, each painted its own colour. Accent is the bright blue one, Metal the
    /// green awnings, Paint the grey, White the white.
    public static partial class LandmarkArt
    {
        static void AvenueEast729(Maker m, Vector2[] outline)
        {
            const float Top = 5.2f, Head = 3;
            var front = Group1Front(outline, -1);
            foreach (var wall in Group1Others(outline, front))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, Top);
                m.Band(wall, Stone, Top, 0.12f, 0.14f);
            }
            Group1Roof(m, outline, Top - 0.35f);

            // North to south: where each ends, its paint, its awning (if any) and where its door is.
            var shops = new (float end, ArtSlot paint, ArtSlot? awning, float door, float top)[]
            {
                (0.2f, White, null, 0.5f, 5.2f), (0.4f, Trim, Dark, 0.25f, 4.9f), (0.6f, Brick, Metal, 0.75f, 5.35f),
                (0.79f, Paint, null, 0.5f, 5), (1, Accent, Metal, 0.48f, 5.2f),
            };
            var from = 0f;
            foreach (var (end, paint, awning, door, top) in shops)
            {
                float left = from * front.Length, right = end * front.Length, middle = (left + right) / 2, width = right - left;
                from = end;
                m.Face(front, paint, left, right, 0, top, 0.01f);
                Group1Shop(m, front, left + 0.3f, right - 0.3f, Head, awning == null ? Dark : Sash, left + width * door);
                foreach (var along in new[] { left + 0.14f, right - 0.14f }) m.Block(front, paint, along, Head / 2, 0.28f, Head, 0.16f);
                var shop = new Wall(front.P(left, 0), front.P(right, 0), front.Out);
                Group1Cornice(m, shop, paint, top - 0.6f, 0.4f, 0.36f, 0.34f);
                if (paint == White) m.Block(front, Accent, middle, 3.65f, width * 0.85f, 0.75f, 0.1f, 0.02f);
                else if (awning == null) m.Block(front, Dark, middle, 3.65f, width * 0.8f, 0.6f, 0.08f, 0.02f);
                if (awning is { } cloth)
                {
                    Vector3 P(float along, float up, float proud) => front.P(along, up, proud);
                    m.Panel(cloth, Vector3.up + front.Out, P(left + 0.05f, 3.85f, 0.04f), P(right - 0.05f, 3.85f, 0.04f), P(right - 0.05f, 3.35f, 0.9f), P(left + 0.05f, 3.35f, 0.9f));
                    m.Panel(cloth, front.Out, P(left + 0.05f, 2.98f, 0.9f), P(right - 0.05f, 2.98f, 0.9f), P(right - 0.05f, 3.35f, 0.9f), P(left + 0.05f, 3.35f, 0.9f));
                    m.Panel(cloth, -front.Along, P(left + 0.05f, 3.85f, 0.04f), P(left + 0.05f, 3.35f, 0.9f), P(left + 0.05f, 2.98f, 0.9f), P(left + 0.05f, 3.1f, 0.04f));
                    m.Panel(cloth, front.Along, P(right - 0.05f, 3.85f, 0.04f), P(right - 0.05f, 3.35f, 0.9f), P(right - 0.05f, 2.98f, 0.9f), P(right - 0.05f, 3.1f, 0.04f));
                }
                if (m.Far) continue;
                // Goosenecks over the sign.
                foreach (var place in new[] { 0.25f, 0.75f })
                {
                    var along = left + width * place;
                    m.Shape.Tube(0.025f, Dark, 5, front.P(along, top - 0.1f, 0.1f), front.P(along, top + 0.25f, 0.4f), front.P(along, top - 0.05f, 0.7f));
                    m.Shape.Lathe(front.P(along, top - 0.22f, 0.7f), Vector3.up, new[] { (0f, 0.16f), (0.16f, 0.05f), (0.2f, 0f) }, 8, White);
                }
            }
        }
    }
}
