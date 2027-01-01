using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The two-storey corner at Pearl Street: a cream upper floor of ribbon windows that sweeps round the
    /// corner, over a brick ground floor with awnings.
    public static partial class LandmarkArt
    {
        const float PearlRoof = 10.3f, PearlBend = 2.6f;

        static void AvenuePearlCorner(Maker m, Vector2[] outline)
        {
            var front = Group3Front(outline, false, out var others);
            var corner = front.P(front.Length, 0);
            var side = others.First(w => w.Out.z > 0.8f && Vector3.Distance(w.Start.x > w.P(w.Length, 0).x ? w.Start : w.P(w.Length, 0), corner) < 0.2f);
            var far = side.Start.x < side.P(side.Length, 0).x ? side.Start : side.P(side.Length, 0);
            Group3Plain(m, others.Where(w => w.Start != side.Start), Brick, PearlRoof - 0.4f, Stone);

            // Both faces stop short of the outline's corner, and a curve joins them.
            var toward = (far - corner).normalized;
            Vector3 a = corner - front.Along * PearlBend, b = corner + toward * PearlBend;
            var steps = m.Far ? 2 : 5;
            var bow = Enumerable.Range(0, steps + 1).Select(i =>
            {
                var t = i / (float)steps;
                return (1 - t) * (1 - t) * a + 2 * t * (1 - t) * corner + t * t * b;
            }).ToArray();
            Vector2 Flat(Vector3 p) => new(p.x, p.z);
            var at = System.Array.FindIndex(outline, p => Vector2.Distance(p, Flat(corner)) < 0.2f);
            var rounded = outline.Take(at).Concat(bow.Select(Flat).Reverse()).Concat(outline.Skip(at + 1)).ToArray();
            // The bow has to join the ring in the outline's own direction.
            if (Vector2.Distance(outline[(at + outline.Length - 1) % outline.Length], Flat(a)) < Vector2.Distance(outline[(at + outline.Length - 1) % outline.Length], Flat(b)))
                rounded = outline.Take(at).Concat(bow.Select(Flat)).Concat(outline.Skip(at + 1)).ToArray();
            Group3Roof(m, rounded, PearlRoof - 0.6f);

            var avenue = new Wall(front.Start, a, front.Out);
            PearlUpper(m, avenue, 5);
            PearlGround(m, avenue);
            for (var i = 0; i < steps; i++)
            {
                var chord = bow[i + 1] - bow[i];
                var out_ = Vector3.Cross(chord, Vector3.up).normalized;
                if (Vector3.Dot(out_, (bow[i] + bow[i + 1]) / 2 - (a + b - corner)) < 0) out_ = -out_;
                var wall = new Wall(bow[i], bow[i + 1], out_);
                PearlUpper(m, wall, 1);
                // The corner doors, under a plain fascia.
                m.Face(wall, Paint, 0, wall.Length, 0, 5.4f);
                Group3Shop(m, wall, 0, wall.Length, 3.5f, Trim, 1, i == steps / 2 ? 0 : -1, 0.2f);
                m.Block(wall, Accent, wall.Length / 2, 4.15f, wall.Length + 0.03f, 0.9f, 0.16f);
            }

            var street = new Wall(b, far, side.Out);
            var cream = new Wall(b, b + toward * 8, side.Out);
            var tan = new Wall(b + toward * 8, far, side.Out);
            PearlUpper(m, cream, 4);
            PearlGround(m, cream);
            m.Face(tan, Brick, 0, tan.Length, 0, PearlRoof - 0.4f);
            m.Block(tan, Stone, tan.Length / 2, PearlRoof - 0.48f, tan.Length, 0.16f, 0.12f);
            var bays = Mathf.FloorToInt(street.Length / 2.6f);
            var pitch = tan.Length / (bays - 3);
            for (var i = 0; i < bays - 3; i++)
            {
                Group3Window(m, tan, pitch * (i + 0.5f), 6.5f, pitch * 0.72f, 2.1f, Sash, Stone, 2, 0);
                if (i % 2 == 0) Group3Window(m, tan, pitch * (i + 0.5f), 1, pitch * 0.5f, 2.1f, Sash, Stone, 1);
            }
        }

        static void PearlUpper(Maker m, Wall wall, int bays)
        {
            var width = wall.Length;
            m.Face(wall, Paint, 0, width, bays == 1 ? 5.4f : 3, PearlRoof);
            var pitch = width / bays;
            for (var i = 0; i < bays; i++)
                Group3Window(m, wall, pitch * (i + 0.5f), 6.6f, pitch - (bays == 1 ? 0.2f : 0.4f), 2.3f, Sash, Paint, bays == 1 ? 1 : 3, 0);
            Group3Cornice(m, wall, Paint, 9.25f, 0.5f, 0.3f);
            m.Block(wall, Metal, width / 2, PearlRoof - 0.07f, width + 0.04f, 0.14f, 0.16f);
        }

        /// Brick piers and stall risers, a sign band and a sloped awning.
        static void PearlGround(Maker m, Wall wall)
        {
            var width = wall.Length;
            var bays = Mathf.Max(1, Mathf.RoundToInt(width / 3.2f));
            var pitch = width / bays;
            for (var i = 0; i < bays; i++)
                Group3Shop(m, wall, pitch * i + 0.3f, pitch * (i + 1) - 0.3f, 3.15f, Trim, 3, i == bays - 2 ? 1 : -1, 0.75f);
            for (var i = 0; i <= bays; i++)
            {
                var along = Mathf.Clamp(pitch * i, 0.3f, width - 0.3f);
                m.Block(wall, Brick, along, 1.75f, 0.6f, 3.5f, 0.2f);
            }
            for (var i = 0; i < bays; i++)
            {
                m.Block(wall, Brick, pitch * (i + 0.5f), 0.36f, pitch - 0.6f, 0.72f, i == bays - 2 ? 0.02f : 0.16f);
                float from = pitch * i + 0.35f, to = pitch * (i + 1) - 0.35f;
                m.Panel(Accent, wall.Out + Vector3.up * 1.4f, wall.P(from, 2.9f, 0.8f), wall.P(to, 2.9f, 0.8f), wall.P(to, 3.55f, 0.1f), wall.P(from, 3.55f, 0.1f));
                m.Panel(Accent, Vector3.down, wall.P(from, 2.9f, 0.8f), wall.P(to, 2.9f, 0.8f), wall.P(to, 2.9f), wall.P(from, 2.9f));
                m.Face(wall, Accent, from, to, 2.65f, 2.9f, 0.8f);
                foreach (var end in new[] { from, to })
                    m.Panel(Accent, wall.Along * (end == from ? -1 : 1), wall.P(end, 2.9f), wall.P(end, 2.9f, 0.8f), wall.P(end, 3.55f, 0.1f));
            }
            m.Block(wall, Accent, width / 2, 4.15f, width, 0.9f, 0.16f);
        }
    }
}
