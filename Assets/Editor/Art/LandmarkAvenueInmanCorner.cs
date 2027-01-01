using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The stone block on the Inman Street corner: buff rock-faced stone banded in brownstone, a round corner
    /// turret under a tiled cone and a green copper oriel. Brick is the plain south side, Metal the copper.
    public static partial class LandmarkArt
    {
        const float InmanEave = 14.4f, InmanTurret = 1.35f;
        static readonly float[] InmanSills = { 5.3f, 8.55f, 11.65f };

        static void AvenueInmanCorner(Maker m, Vector2[] outline)
        {
            var front = Group1Front(outline, -1);
            var north = front;
            foreach (var wall in Group1Others(outline, front))
            {
                if (wall.Out.z > 0.9f)
                {
                    north = wall;
                    continue;
                }
                m.Face(wall, Brick, 0, wall.Length, 0, InmanEave);
                m.Band(wall, Brownstone, InmanEave + 0.05f, 0.2f, 0.2f);
                if (wall.Out.z < -0.9f) InmanSouth(m, wall);
            }
            Group1Roof(m, outline, InmanEave - 0.2f);

            foreach (var wall in new[] { front, north })
            {
                m.Face(wall, Brownstone, 0, wall.Length, 0, 4.2f);
                m.Face(wall, Stone, 0, wall.Length, 4.2f, InmanEave);
                Group1Cornice(m, wall, Brownstone, 4.15f, 0.4f, 0.4f);
                if (!m.Far)
                    foreach (var up in new[] { 7.7f, 10.85f }) m.Band(wall, Brownstone, up, 0.22f, 0.18f);
                Group1Cornice(m, wall, Brownstone, InmanEave - 0.45f, 0.5f, 0.45f, 0.4f);
                InmanRail(m, wall);
                if (m.Far) continue;
                // The chequered courses under two of the bands.
                foreach (var up in new[] { 7.3f, 10.45f })
                    for (var along = 0.2f; along < wall.Length; along += 0.9f)
                    {
                        m.Block(wall, Brownstone, along, up + 0.12f, 0.27f, 0.22f, 0.05f);
                        m.Block(wall, Brownstone, along + 0.45f, up - 0.1f, 0.27f, 0.22f, 0.05f);
                    }
            }

            // The avenue front: two windows each side of the oriel.
            var length = front.Length;
            foreach (var (place, arched) in new[] { (0.337f, false), (0.493f, true), (0.79f, false), (0.915f, false) })
            {
                var along = place * length;
                if (arched)
                {
                    m.ArchWindow(front, along, 5.1f, 6.5f, 0.68f, Brownstone, 0.34f);
                    for (var floor = 1; floor < 3; floor++) Group1Window(m, front, along, InmanSills[floor], 0.9f, 1.75f, Trim, 1, Brownstone);
                }
                else
                    foreach (var sill in InmanSills) Group1Window(m, front, along, sill, 0.9f, 1.75f, Trim, 1, Brownstone);
            }
            InmanOriel(m, front, 0.644f * length);

            var piers = new[] { 0.17f, 0.34f, 0.5f, 0.655f, 0.82f, 0.985f };
            for (var i = 0; i + 1 < piers.Length; i++)
            {
                float from = piers[i] * length + 0.22f, to = piers[i + 1] * length - 0.22f;
                Group1Shop(m, front, from, to, 3.2f, Trim, i == 2 ? (from + to) / 2 : -1);
                m.Block(front, i > 2 ? Paint : Dark, (from + to) / 2, 3.55f, to - from, 0.45f, 0.08f, 0.06f);
            }
            if (!m.Far)
                foreach (var place in piers) m.Block(front, Brownstone, place * length, 2, 0.4f, 4, 0.2f);

            // Inman Street: three great arches below and four windows a floor.
            for (var i = 0; i < 3; i++) m.ArchWindow(north, (north.Length - 2.8f) * (i + 0.5f) / 3, 0.55f, 2.3f, 1.25f, Brownstone, 0.4f);
            for (var i = 0; i < 5; i++)
                foreach (var sill in InmanSills) Group1Window(m, north, 0.9f + (north.Length - 3.6f) * i / 4, sill, 0.85f, 1.75f, Trim, 1, Brownstone);

            InmanCorner(m, front);
        }

        static void InmanRail(Maker m, Wall wall)
        {
            m.Band(wall, Metal, InmanEave + 0.85f, 0.1f, 0.12f);
            if (m.Far) return;
            for (var along = 0.15f; along < wall.Length; along += 0.48f) m.Block(wall, Metal, along, InmanEave + 0.45f, 0.07f, 0.75f, 0.07f);
            for (var along = 0.15f; along < wall.Length; along += 3.2f) m.Block(wall, Stone, along, InmanEave + 0.5f, 0.3f, 1, 0.24f);
        }

        /// The turret stands on the corner the front wall starts from.
        static void InmanCorner(Maker m, Wall front)
        {
            var middle = front.P(0.75f, 0, -0.75f);
            var sides = m.Far ? 8 : 14;
            Group1Drum(m, middle, InmanTurret, sides, Brownstone, 0, 4.2f);
            var shaft = Group1Drum(m, middle, InmanTurret, sides, Stone, 4.2f, 17);
            foreach (var up in m.Far ? new[] { InmanEave - 0.25f, 16.85f } : new[] { 4.2f, 7.6f, 10.75f, InmanEave - 0.25f, 15.4f, 16.85f })
                Group1Drum(m, middle, InmanTurret + 0.16f, sides, Brownstone, up, up + 0.28f);
            foreach (var wall in shaft)
            {
                // Only the faces that stand clear of the two walls have windows.
                var out_ = Vector3.Dot(wall.Out, front.Out - front.Along);
                if (out_ < 0.9f) continue;
                if (!m.Far || out_ > 1.3f) m.Face(wall, Glass, wall.Length * 0.1f, wall.Length * 0.9f, 15.75f, 16.6f, 0.05f);
                if (out_ < 1.25f) continue;
                foreach (var sill in InmanSills) Group1Window(m, wall, wall.Length / 2, sill, wall.Length * 0.95f, 1.75f, Trim);
            }
            var peak = middle + Vector3.up * 20.2f;
            foreach (var wall in shaft)
                m.Panel(Slate, wall.Out * 3 + Vector3.up * InmanTurret, wall.P(-0.08f, 17.1f, 0.22f), wall.P(wall.Length + 0.08f, 17.1f, 0.22f), peak);
            m.Shape.Tube(0.08f, Metal, 4, peak - Vector3.up * 0.2f, peak + Vector3.up * 0.9f);
        }

        /// A three-faced copper bay carried up through three floors to a little cap above the roof.
        static void InmanOriel(Maker m, Wall wall, float along)
        {
            const float wide = 1.15f, narrow = 0.68f, proud = 0.75f;
            Wall[] Faces(float grow) => new[]
            {
                new Wall(wall.P(along - wide - grow, 0), wall.P(along - narrow - grow / 2, 0, proud + grow), wall.Out * 0.5f - wall.Along),
                new Wall(wall.P(along - narrow - grow / 2, 0, proud + grow), wall.P(along + narrow + grow / 2, 0, proud + grow), wall.Out),
                new Wall(wall.P(along + narrow + grow / 2, 0, proud + grow), wall.P(along + wide + grow, 0), wall.Out * 0.5f + wall.Along),
            };
            void Ring(float grow, float low, float high)
            {
                foreach (var face in Faces(grow)) m.Face(face, Metal, 0, face.Length, low, high);
                foreach (var (up, normal) in new[] { (low, Vector3.down), (high, Vector3.up) })
                    m.Panel(Metal, normal, wall.P(along - wide - grow, up), wall.P(along - narrow - grow / 2, up, proud + grow), wall.P(along + narrow + grow / 2, up, proud + grow), wall.P(along + wide + grow, up));
            }
            Ring(0, 4.55f, 15.3f);
            foreach (var up in m.Far ? new[] { 15.3f } : new[] { 4.4f, 7.55f, 8.15f, 10.7f, 11.3f, 13.7f, 14.5f, 15.3f }) Ring(0.14f, up, up + 0.2f);
            Ring(-0.25f, 15.5f, 15.9f);
            foreach (var face in Faces(0))
                foreach (var sill in InmanSills) Group1Window(m, face, face.Length / 2, sill, face.Length - 0.22f, 1.75f, Trim);
        }

        /// The side away from the corner: plain brick, a few windows and the iron fire escape.
        static void InmanSouth(Maker m, Wall wall)
        {
            foreach (var place in new[] { 0.3f, 0.7f })
                foreach (var sill in InmanSills) Group1Window(m, wall, wall.Length * place, sill, 0.9f, 1.7f, Trim, 1, Stone);
            if (m.Far) return;
            for (var floor = 0; floor < 3; floor++)
            {
                var up = InmanSills[floor] - 0.25f;
                float at = wall.Length * 0.3f;
                m.Block(wall, Dark, at, up, 2.6f, 0.08f, 0.9f);
                m.Block(wall, Dark, at, up + 0.95f, 2.6f, 0.05f, 0.05f, 0.85f);
                for (var i = 0; i <= 6; i++) m.Block(wall, Dark, at - 1.28f + i * 0.426f, up + 0.48f, 0.04f, 0.95f, 0.04f, 0.85f);
                if (floor > 0)
                    m.Shape.Tube(0.05f, Dark, 4, wall.P(at - 1, InmanSills[floor - 1] - 0.2f, 0.6f), wall.P(at + 1, up, 0.6f));
            }
        }
    }
}
