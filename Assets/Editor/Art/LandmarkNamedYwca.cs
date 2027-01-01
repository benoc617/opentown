using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The tan stucco (Paint) association house: deep eaves, arched windows and two stone balconies on the
    /// Temple Street end, and on Bishop Allen Drive a round bay beside the entrance stair and an iron fire
    /// escape (Dark).
    public static partial class LandmarkArt
    {
        const float YwcaEave = 12.8f, YwcaBase = 2.2f, YwcaSecond = 6, YwcaThird = 9.6f;

        static void NamedYwca(Maker m, Vector2[] outline)
        {
            var walls = NamedGroup1Walls(outline);
            foreach (var wall in walls)
            {
                m.Face(wall, Paint, 0, wall.Length, 0, YwcaEave);
                NamedGroup1Block(m, wall, Stone, wall.Length / 2, YwcaBase, wall.Length + 0.1f, 0.22f, 0.12f);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, YwcaThird - 0.25f, wall.Length + 0.06f, 0.18f, 0.1f);
                // The deep eave.
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, YwcaEave - 0.35f, wall.Length + 0.2f, 0.4f, 0.22f);
                if (wall.Length > 2) NamedGroup1Block(m, wall, Slate, wall.Length / 2, YwcaEave + 0.05f, wall.Length + 0.9f, 0.24f, 0.75f);
                NamedGroup1Teeth(m, wall, Trim, YwcaEave - 0.18f, 0.9f, V(0.14f, 0.18f, 0.55f));

                var end = Vector3.Dot(wall.Out, Vector3.back) > 0.9f && wall.Length > 10;
                if (wall.Length < 2.4f) continue;
                if (end)
                {
                    YwcaTempleEnd(m, wall);
                    continue;
                }
                var bays = Mathf.Max(1, Mathf.FloorToInt(wall.Length / 2.4f));
                for (var i = 0; i < bays; i++)
                {
                    var along = wall.Length * (i + 0.5f) / bays;
                    if (!m.Far) NamedGroup1Glazing(m, wall, along, 0.45f, 1.1f, 1.25f, Sash);
                    NamedGroup1Window(m, wall, along, 3.1f, 1.1f, 2.1f, Sash, Sash);
                    NamedGroup1Window(m, wall, along, 6.9f, 1.1f, 1.9f, Sash, Sash);
                    NamedGroup1Window(m, wall, along, 10.2f, 0.9f, 1.4f, Sash, Sash);
                }
            }
            NamedGroup1Roof(m, walls, outline, Slate, Paint, YwcaEave + 0.15f, YwcaEave);
            // The attic storey set back over the middle, and its two chimneys.
            m.Shape.Box(V(-5.3f, YwcaEave + 0.6f, -2.7f), V(9, 1.2f, 16), 0, Paint, 0);
            m.Shape.Box(V(-5.3f, YwcaEave + 1.3f, -2.7f), V(9.5f, 0.22f, 16.5f), 0, Slate, 0);
            foreach (var at in new[] { V(-1.6f, 0, -6.4f), V(-2.2f, 0, 5.5f) })
            {
                m.Shape.Box(at + Vector3.up * (YwcaEave + 1.7f), V(0.8f, 3.4f, 1), 0, Paint, 0);
                m.Shape.Box(at + Vector3.up * (YwcaEave + 3.6f), V(0.9f, 0.6f, 1.1f), 0, Brick, 0);
                m.Shape.Tube(0.2f, Brick, m.Far ? 4 : 8, at + Vector3.up * (YwcaEave + 3.8f), at + Vector3.up * (YwcaEave + 4.5f));
            }
            YwcaBay(m);
            YwcaStair(m);
            YwcaEscape(m);
        }

        static void YwcaTempleEnd(Maker m, Wall wall)
        {
            var mid = wall.Length / 2;
            foreach (var at in new[] { -4.6f, -2.3f, 0, 2.3f, 4.6f })
            {
                if (!m.Far) NamedGroup1Glazing(m, wall, mid + at, 0.45f, 1, 1.25f, Sash);
                NamedGroup1Window(m, wall, mid + at, 3, 1.1f, 2.3f, Sash, Sash);
                NamedGroup1Window(m, wall, mid + at, 10.15f, 0.9f, 1.45f, Sash, Sash);
                if (Mathf.Abs(at) < 3) NamedGroup1Arch(m, wall, mid + at, 6.7f, 8.3f, 0.62f, 0.62f, 0.16f, Sash, Sash);
                else NamedGroup1Window(m, wall, mid + at, 6.9f, 1, 1.9f, Sash, Sash);
            }
            foreach (var at in new[] { -1.15f, 1.15f })
            {
                NamedGroup1Block(m, wall, Stone, mid + at, YwcaSecond + 0.3f, 2, 0.2f, 0.8f);
                NamedGroup1Block(m, wall, Stone, mid + at, YwcaSecond + 1.25f, 2, 0.14f, 0.16f, 0.66f);
                if (m.Far) continue;
                for (var post = -0.9f; post <= 0.91f; post += 0.3f) NamedGroup1Block(m, wall, Stone, mid + at + post, YwcaSecond + 0.8f, 0.1f, 0.8f, 0.1f, 0.68f);
                foreach (var side in new[] { -0.7f, 0.7f }) NamedGroup1Block(m, wall, Stone, mid + at + side, YwcaSecond - 0.05f, 0.18f, 0.5f, 0.45f);
            }
        }

        /// The round bay that stands in the notch of the drive front.
        static void YwcaBay(Maker m)
        {
            const float x = -0.4f, z = -2.7f, radius = 2.7f, top = 10.4f;
            var sides = m.Far ? 5 : 9;
            Vector3 On(int i, float r, float up) => V(x + Mathf.Sin(i * Mathf.PI / sides) * r, up, z - Mathf.Cos(i * Mathf.PI / sides) * r);
            for (var i = 0; i < sides; i++)
            {
                var wall = new Wall(On(i, radius, 0), On(i + 1, radius, 0), On(i, radius, 0) + On(i + 1, radius, 0) - V(x, 0, z) * 2);
                m.Face(wall, Paint, 0, wall.Length, 0, top);
                foreach (var (up, height) in new[] { (YwcaBase, 0.22f), (top - 0.5f, 0.16f), (top, 0.34f) }) NamedGroup1Block(m, wall, Sash, wall.Length / 2, up, wall.Length + 0.1f, height, 0.14f);
                m.Panel(Slate, Vector3.up, On(i, radius, top + 0.1f), On(i + 1, radius, top + 0.1f), V(x, top + 0.5f, z));
                if (i % 3 != 1 && !m.Far) continue;
                var width = Mathf.Min(0.85f, wall.Length - 0.14f);
                NamedGroup1Window(m, wall, wall.Length / 2, 3.1f, width, 2, Sash, Sash);
                NamedGroup1Arch(m, wall, wall.Length / 2, 6.8f, 8.3f, width / 2, width / 2, 0.1f, Sash, Sash);
            }
        }

        static void YwcaStair(Maker m)
        {
            const float z = 1.5f, foot = 4.3f, head = 2.25f;
            for (var step = 0; step < 8; step++)
            {
                var x = foot - (foot - head) * step / 8;
                m.Shape.Box(V((x + head) / 2, 0.14f + step * 0.27f, z), V(x - head + 0.05f, 0.27f, 1.7f), 0, Stone, 0);
            }
            foreach (var side in new[] { -0.9f, 0.9f })
                m.Shape.Tube(0.045f, Dark, m.Far ? 3 : 6, V(foot, 0, z + side), V(foot, 1, z + side), V(head, 3.1f, z + side));
            var wall = NamedGroup1Wall(Vector3.right, 2.22f, 0.4f, 2.7f);
            NamedGroup1Arch(m, wall, wall.Length / 2, YwcaBase, 4.6f, 0.75f, 0.75f, 0.18f, Sash, ArtSlot.Door, null, ArtSlot.Door);
        }

        static void YwcaEscape(Maker m)
        {
            var wall = NamedGroup1Wall(Vector3.right, 2.1f, -10.2f, -5.9f);
            foreach (var up in new[] { YwcaBase + 0.5f, YwcaSecond + 0.4f, YwcaThird + 0.4f })
            {
                NamedGroup1Block(m, wall, Dark, wall.Length / 2, up, wall.Length, 0.1f, 1);
                NamedGroup1Block(m, wall, Dark, wall.Length / 2, up + 1, wall.Length, 0.07f, 0.06f, 0.94f);
                for (var at = 0.05f; !m.Far && at < wall.Length; at += 0.43f) NamedGroup1Quad(m, wall, Dark, at, up, 0.05f, 1, 0.97f);
                if (!m.Far) m.Shape.Tube(0.05f, Dark, 4, wall.P(wall.Length - 0.4f, up, 0.6f), wall.P(0.4f, up - 3.2f, 0.6f));
            }
            if (m.Far) return;
            foreach (var at in new[] { 0.1f, wall.Length - 0.1f })
                m.Shape.Tube(0.06f, Dark, m.Far ? 3 : 4, wall.P(at, 0, 0.95f), wall.P(at, YwcaThird + 1.4f, 0.95f));
        }
    }
}
