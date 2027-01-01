using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Number 581: a supermarket in a two-storey block. A cream terracotta upper floor of four bays, paired
    /// windows and swags, over a grey panelled front with a black section at the south end.
    public static partial class LandmarkArt
    {
        static void AvenueEast581(Maker m, Vector2[] outline)
        {
            const float Roof = 8.7f, Band = 3.6f, Sill = 5.5f, Head = 7.4f;
            var front = Group3Front(outline, true, out var others);
            var width = front.Length;
            Group3Plain(m, others, Brick, Roof - 0.4f, Stone);
            Group3Roof(m, outline, Roof - 0.65f);
            m.Face(front, Paint, 0, width, 0, Roof);

            var bay = width / 4;
            for (var i = 0; i < 4; i++)
            {
                var middle = bay * (i + 0.5f);
                foreach (var side in new[] { -1f, 1f })
                    Group3Window(m, front, middle + side * bay * 0.22f, Sill, bay * 0.37f, Head - Sill, Sash, Paint, 1, 0.12f);
                if (m.Far) continue;
                // The frieze's panel, its swags and medallion.
                foreach (var up in new[] { 7.65f, 8.3f }) m.Block(front, Paint, middle, up, bay - 0.4f, 0.08f, 0.1f);
                foreach (var side in new[] { -1f, 1f })
                {
                    Vector3 At(float t) => front.P(middle + side * Mathf.Lerp(0.12f, bay / 2 - 0.34f, t), 8.1f - Mathf.Sin(t * Mathf.PI) * 0.26f, 0.05f);
                    m.Shape.Tube(0.045f, White, 4, At(0), At(0.25f), At(0.5f), At(0.75f), At(1));
                }
                m.Block(front, Accent, middle, 8.05f, 0.2f, 0.34f, 0.09f, 0, 0.04f);
            }
            for (var i = 0; i <= 4; i++)
            {
                var along = Mathf.Clamp(bay * i, 0.13f, width - 0.13f);
                m.Block(front, Paint, along, (Band + Roof) / 2, 0.26f, Roof - Band - 0.1f, 0.14f);
                if (m.Far) continue;
                m.Block(front, Paint, along, 7.52f, 0.34f, 0.14f, 0.2f);
                foreach (var side in new[] { -0.05f, 0.05f }) m.Block(front, Paint, along + side, 6.4f, 0.04f, 1.9f, 0.18f);
            }
            m.Block(front, Paint, width / 2, Sill - 0.22f, width, 0.14f, 0.24f);
            Group3Cornice(m, front, Paint, Roof - 0.22f, 0.3f, 0.28f);

            // North to south: the bakery's window, the supermarket's doors, then the black gym front.
            var dark = width * 0.68f;
            m.Block(front, Metal, dark / 2, (Band + Sill - 0.3f) / 2, dark, Sill - 0.3f - Band, 0.16f);
            if (!m.Far)
            {
                for (var along = 1.1f; along < dark - 0.3f; along += 1.1f) m.Block(front, Trim, along, 4.4f, 0.025f, 1.55f, 0.02f, 0.135f);
                m.Block(front, Trim, dark / 2, 4.45f, dark, 0.025f, 0.02f, 0.135f);
            }
            m.Block(front, White, dark * 0.7f, 4.45f, 2.4f, 0.75f, 0.06f, 0.15f);
            m.Block(front, Metal, 0.45f, Band / 2, 0.9f, Band, 0.16f);
            Group3Shop(m, front, 0.9f, dark * 0.56f, 3.2f, Trim, 3, -1);
            m.Block(front, Trim, (0.9f + dark * 0.56f) / 2, 3.4f, dark * 0.56f - 0.9f, 0.4f, 0.14f);
            Group3Shop(m, front, dark * 0.59f, dark - 0.15f, 3.45f, Chrome, 3, 1, 0.15f);
            m.Block(front, Metal, dark * 0.575f, Band / 2, 0.22f, Band, 0.2f);

            m.Block(front, Trim, (dark + width) / 2, 4.35f, width - dark - 0.1f, 1.8f, 0.2f);
            m.Block(front, Dark, (dark + width) / 2, 4.5f, width - dark - 0.9f, 0.95f, 0.05f, 0.18f);
            m.Block(front, Trim, (dark + width) / 2, 3.35f, width - dark, 0.28f, 0.42f);
            Group3Shop(m, front, dark + 0.1f, width - 0.15f, 3.2f, Trim, 3, 1, 0.2f);
        }
    }
}
