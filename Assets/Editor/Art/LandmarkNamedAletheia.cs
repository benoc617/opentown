using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Aletheia Church on Bishop Allen Drive: timber slats, a broad band of dark shingles, more slats and a
    /// ribbon window. Accent is the timber, Brownstone the shadow between the slats, Paint the stucco sides.
    public static partial class LandmarkArt
    {
        static void NamedAletheia(Maker m, Vector2[] outline)
        {
            const float Lower = 3.1f, Upper = 6, Top = 9.2f;
            var front = NamedGroup2Edge(outline, 0);
            var length = front.Length;

            for (var i = 1; i < 4; i++)
            {
                var wall = NamedGroup2Edge(outline, i);
                m.Face(wall, Paint, 0, wall.Length, 0, Top - 0.2f);
                m.Block(wall, Metal, wall.Length / 2, Top - 0.2f, wall.Length + 0.1f, 0.2f, 0.16f, -0.04f);
            }
            NamedGroup2Lid(m, Dark, Top - 0.4f, -12, 11.65f, -9.6f, 9.05f);
            m.Shape.Box(V(7, Top + 0.4f, 5.5f), V(1, 1.8f, 1), 0, Brick, 0);

            m.Face(front, Accent, 0, length, 0, Lower);
            m.Face(front, Accent, 0, length, Upper, Top);
            if (!m.Far)
                foreach (var (low, high) in new[] { (0f, Lower), (Upper, Top) })
                {
                    for (var up = low + 0.22f; up < high - 0.05f; up += 0.22f) m.Face(front, Brownstone, 0, length, up, up + 0.035f, 0.012f);
                    for (var at = 2.4f; at < length; at += 2.4f) m.Face(front, Brownstone, at, at + 0.04f, low, high, 0.014f);
                }

            m.Panel(Slate, front.Out, front.P(0, Lower, 0.16f), front.P(length, Lower, 0.16f), front.P(length, Upper, 0.16f), front.P(0, Upper, 0.16f));
            m.Panel(Slate, front.Out, front.P(0, Upper, 0.16f), front.P(2.2f, Upper, 0.16f), front.P(3.2f, Top, 0.16f), front.P(0, Top, 0.16f));
            m.Panel(Slate, Vector3.up, front.P(3.2f, Upper, 0), front.P(length, Upper, 0), front.P(length, Upper, 0.16f), front.P(3.2f, Upper, 0.16f));
            m.Panel(Dark, Vector3.down, front.P(0, Lower, 0), front.P(length, Lower, 0), front.P(length, Lower, 0.16f), front.P(0, Lower, 0.16f));
            m.Block(front, Metal, length / 2, Top + 0.02f, length + 0.2f, 0.2f, 0.3f, -0.04f);

            // Proud of the shingles, and of the ribbon's dark surround.
            var shingles = new Wall(front.P(0, 0, 0.17f), front.P(length, 0, 0.17f), front.Out);
            NamedGroup2Window(m, shingles, 1.3f, 6.5f, 1.5f, 1.7f, Metal, Metal, 1, 0);
            var ribbon = new Wall(front.P(0, 0, 0.04f), front.P(length, 0, 0.04f), front.Out);
            const float From = 11.2f;
            m.Face(front, Metal, From, length, 6.25f, 7.35f, 0.04f);
            for (var at = From + 0.8f; at < length - 0.4f; at += 1.75f) NamedGroup2Window(m, ribbon, at, 6.45f, 0.75f, 0.7f, Metal, White, 1, 0);

            foreach (var (from, to) in new[] { (0.2f, 3.6f), (length - 3.8f, length - 0.6f) })
            {
                m.Face(front, Glass, from, to, 0.05f, 2.9f, 0.03f);
                if (m.Far) continue;
                for (var i = 0; i <= 3; i++) m.Block(front, Metal, Mathf.Lerp(from, to, i / 3f), 1.5f, 0.08f, 3, 0.08f);
                m.Block(front, Metal, (from + to) / 2, 2.4f, to - from, 0.08f, 0.08f);
                m.Block(front, Metal, (from + to) / 2, 2.95f, to - from, 0.12f, 0.14f);
            }
            m.Block(front, Dark, 5.4f, 3.1f, 1.1f, 0.6f, 0.14f, 0.16f);
            foreach (var at in new[] { 5.15f, 5.65f }) m.Block(front, Brownstone, at, 3.1f, 0.34f, 0.34f, 0.06f, 0.28f);
        }
    }
}
