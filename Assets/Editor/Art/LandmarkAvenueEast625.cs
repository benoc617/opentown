using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 625 to 641: three storeys of red brick between stone quoins over a pale fascia, with a little green
    /// copper canopy (Metal) over the door. Paint is the fascia.
    public static partial class LandmarkArt
    {
        const float East625Fascia = 6.2f, East625Cornice = 14.2f, East625Top = 15.8f;

        static void AvenueEast625(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 0);
            var length = front.Length;
            for (var i = 1; i < outline.Length; i++)
            {
                var wall = Group2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, East625Top - 0.5f);
                m.Block(wall, Stone, wall.Length / 2, East625Top - 0.45f, wall.Length, 0.14f, 0.24f, -0.08f);
            }
            m.Face(front, Brick, 0, length, 0, East625Top);

            foreach (var (from, to, lights, door) in new[] { (0.03f, 0.2f, 3, 1), (0.23f, 0.34f, 2, -1), (0.37f, 0.52f, 3, -1), (0.76f, 0.97f, 4, 2) })
                Group2Shop(m, front, from * length, to * length, 4.2f, Trim, lights, door);
            foreach (var at in new[] { 0.015f, 0.215f, 0.355f, 0.54f, 0.75f, 0.985f }) m.Block(front, Brick, at * length, 2.3f, 0.34f, 4.6f, 0.16f);
            East625Entrance(m, front, 0.645f * length);
            Group2Band(m, front, Paint, 4.55f, East625Fascia - 0.15f, 0.22f);
            Group2Band(m, front, Stone, East625Fascia - 0.15f, East625Fascia + 0.1f, 0.34f);

            foreach (var at in new[] { 0.083f, 0.236f, 0.314f, 0.393f, 0.473f, 0.551f, 0.632f, 0.715f, 0.887f })
            {
                var along = at * length;
                foreach (var sill in new[] { 7.4f, 11.2f }) Group2Window(m, front, along, sill, 0.7f, 1.9f, Stone, Sash);
                if (!m.Far) m.Block(front, Stone, along, 10.15f, 0.75f, 0.5f, 0.07f);
            }
            // Quoins either side of the two end bays.
            foreach (var at in new[] { 0.22f, 0.155f * length, 0.825f * length, length - 0.22f })
            {
                if (m.Far) m.Block(front, Stone, at, (East625Fascia + East625Cornice) / 2, 0.38f, East625Cornice - East625Fascia, 0.08f);
                else
                    for (var course = 0; course < 16; course++) m.Block(front, Stone, at, East625Fascia + 0.35f + course * 0.5f, course % 2 == 0 ? 0.48f : 0.32f, 0.46f, 0.08f);
            }

            Group2Band(m, front, Stone, East625Cornice - 0.2f, East625Cornice + 0.15f, 0.26f);
            Group2Band(m, front, Stone, East625Cornice + 0.4f, East625Cornice + 0.7f, 0.6f);
            Group2Band(m, front, Stone, East625Top - 0.18f, East625Top, 0.28f);
            if (!m.Far)
            {
                for (var along = 0.2f; along < length; along += 0.4f) m.Block(front, Stone, along, East625Cornice + 0.28f, 0.16f, 0.24f, 0.36f);
                for (var i = 0; i < 9; i++) m.Block(front, Stone, length * (i + 0.5f) / 9, East625Top - 0.55f, 0.6f, 0.36f, 0.06f);
            }

            // Three raked flagpoles on carved brackets.
            foreach (var at in new[] { 0.315f, 0.473f, 0.632f })
            {
                m.Shape.Tube(0.05f, Sash, m.Far ? 3 : 6, front.P(at * length, 10.4f, 0.15f), front.P(at * length, 13.6f, 1.5f));
                if (!m.Far) m.Shape.Box(front.P(at * length, 10.2f, 0.14f), V(0.4f, 0.6f, 0.2f), 0.14f, Stone, 1, front.Turn);
            }
            Group2Roof(m, Accent, East625Top - 0.6f, outline);
        }

        static void East625Entrance(Maker m, Wall wall, float along)
        {
            const float half = 1.25f, deep = 0.75f, eave = 4.4f, peak = 5.75f;
            m.Face(wall, Glass, along - half + 0.1f, along + half - 0.1f, 0.1f, 3.4f, deep);
            foreach (var side in new[] { -1f, 1f })
                m.Panel(Glass, wall.Along * side, wall.P(along + side * (half - 0.1f), 0.1f, 0), wall.P(along + side * (half - 0.1f), 0.1f, deep), wall.P(along + side * (half - 0.1f), 3.4f, deep), wall.P(along + side * (half - 0.1f), 3.4f, 0));
            foreach (var at in new[] { -half + 0.1f, -0.45f, 0.45f, half - 0.1f }) m.Block(wall, Trim, along + at, 1.75f, 0.1f, 3.5f, 0.1f, deep - 0.03f);
            m.Block(wall, Accent, along, 3.85f, half * 2, 0.9f, deep + 0.06f);
            m.Block(wall, Metal, along, eave, half * 2 + 0.3f, 0.16f, deep + 0.35f);
            Vector3 a = wall.P(along - half - 0.15f, eave + 0.08f, deep + 0.3f), b = wall.P(along + half + 0.15f, eave + 0.08f, deep + 0.3f);
            Vector3 c = wall.P(along + half * 0.5f, peak, 0.05f), d = wall.P(along - half * 0.5f, peak, 0.05f);
            m.Panel(Metal, wall.Out + Vector3.up, a, b, c, d);
            m.Panel(Metal, -wall.Along + Vector3.up, a, d, wall.P(along - half - 0.15f, eave + 0.08f));
            m.Panel(Metal, wall.Along + Vector3.up, b, wall.P(along + half + 0.15f, eave + 0.08f), c);
            if (m.Far) return;
            foreach (var at in new[] { -0.6f, 0, 0.6f }) m.Shape.Tube(0.04f, Trim, 4, Vector3.Lerp(a, b, 0.5f + at / 2.8f), Vector3.Lerp(d, c, 0.5f + at / 1.25f * 0.5f));
        }
    }
}
