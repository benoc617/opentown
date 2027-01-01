using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The two-storey block south of the supermarket: a yellow stucco front with a dentilled cornice and a
    /// roll-up door, and at its south end a lower red brick house with a dark green pub front.
    public static partial class LandmarkArt
    {
        static void AvenueYellowBlock(Maker m, Vector2[] outline)
        {
            const float Roof = 9.1f, PubRoof = 7.4f;
            var front = Group3Front(outline, true, out var others);
            // The yellow part takes all but the last five and a bit real metres.
            var split = front.Length - 3.4f;
            var yellow = new Wall(front.Start, front.P(split, 0), front.Out);
            var pub = new Wall(front.P(split, 0), front.P(front.Length, 0), front.Out);
            Group3Plain(m, others, Brick, PubRoof, Stone);
            Group3Roof(m, outline, PubRoof - 0.25f);

            m.Face(yellow, Paint, 0, split, 0, Roof);
            foreach (var along in new[] { 0.25f, split - 0.25f }) m.Block(yellow, Paint, along, Roof / 2, 0.5f, Roof, 0.16f);
            // The upper floor above the pub house's roof has a back and sides of its own.
            var depth = -front.Out * 6;
            Vector3 a = yellow.Start, b = yellow.P(split, 0);
            foreach (var wall in new[] { new Wall(b, b + depth, pub.Along), new Wall(b + depth, a + depth, -front.Out), new Wall(a + depth, a, -pub.Along) })
                m.Face(wall, Paint, 0, wall.Length, PubRoof - 0.3f, Roof - 0.15f);
            var rise = Vector3.up * (Roof - 0.25f);
            m.Panel(Bark, Vector3.up, a + rise, b + rise, b + depth + rise, a + depth + rise);

            var bay = (split - 1) / 3;
            for (var i = 0; i < 3; i++)
            {
                var middle = 0.5f + bay * (i + 0.5f);
                foreach (var side in new[] { -1f, 1f })
                    Group3Window(m, yellow, middle + side * bay * 0.2f, 5.25f, bay * 0.34f, 1.75f, Sash, Stone, 1, 0);
                m.Block(yellow, Stone, middle, 7.18f, bay * 0.86f, 0.22f, 0.16f);
            }
            m.Block(yellow, Stone, split / 2, 4.75f, split - 1, 0.18f, 0.22f);
            Group3Cornice(m, yellow, Stone, 7.95f, 0.55f, 0.34f, 0.26f);
            m.Block(yellow, Paint, split / 2, Roof - 0.25f, split, 0.5f, 0.1f);
            m.Block(yellow, Stone, split / 2, Roof + 0.02f, split + 0.06f, 0.14f, 0.24f);

            // Glass entry, the white roll-up door, a narrow door and a pier with a blank plaque.
            Group3Shop(m, yellow, 0.55f, split * 0.46f, 3.4f, Trim, 3, 1, 0.3f);
            float from = split * 0.5f, to = split * 0.8f;
            m.Face(yellow, White, from, to, 0, 3.3f, 0.05f);
            if (!m.Far)
                for (var up = 0.3f; up < 3.2f; up += 0.3f) m.Block(yellow, White, (from + to) / 2, up, to - from, 0.05f, 0.04f, 0.07f);
            m.Block(yellow, Stone, (from + to) / 2, 3.44f, to - from + 0.2f, 0.24f, 0.18f);
            m.Face(yellow, White, to + 0.12f, to + 0.62f, 0, 2.4f, 0.06f);
            m.Block(yellow, Stone, split - 0.65f, 2, 0.45f, 1.1f, 0.04f, 0.15f);
            m.Block(yellow, Trim, split / 2, 0.15f, 0.2f, 0.3f, 0.06f);
            foreach (var along in new[] { 0.25f, split - 0.25f }) m.Block(yellow, Trim, along, 0.2f, 0.52f, 0.4f, 0.2f);

            // The pub: green timber front, lime doors, brick over it and one arched window.
            var wide = pub.Length;
            m.Face(pub, Brick, 0, wide, 0, PubRoof);
            m.Block(pub, Accent, wide / 2, 2.05f, wide, 4.1f, 0.12f);
            m.Block(pub, Accent, wide / 2, 4.22f, wide + 0.06f, 0.18f, 0.3f);
            foreach (var at in new[] { 0.42f, 0.92f })
            {
                m.Face(pub, Leaf, at - 0.22f, at + 0.22f, 0, 2.5f, 0.125f);
                if (!m.Far) m.Face(pub, Glass, at - 0.14f, at + 0.14f, 1.4f, 2.2f, 0.135f);
            }
            var window = new Wall(pub.P(0, 0, 0.12f), pub.P(wide, 0, 0.12f), pub.Out);
            Group3Window(m, window, wide - 0.95f, 1.05f, 1.6f, 1.75f, Accent, Accent, 4, 0);
            m.Block(window, Trim, wide - 0.95f, 3.45f, 1.5f, 0.45f, 0.04f);
            m.ArchWindow(pub, wide * 0.65f, 4.9f, 6.35f, 0.42f, Brownstone, 0.18f);
            Group3Cornice(m, pub, Brick, PubRoof - 0.4f, 0.45f, 0.24f, 0.24f);
        }
    }
}
