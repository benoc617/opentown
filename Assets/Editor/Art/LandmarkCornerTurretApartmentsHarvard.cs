using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A four-floor brick apartment house on a raised basement, with a round tower on the corner, shallow bays,
    /// pale stone heads and a deep green cornice (Metal). Brownstone is the buff stone.
    public static partial class LandmarkArt
    {
        const float TurretWater = 1.35f, TurretRoof = 15;
        static readonly float[] TurretSills = { 2.2f, 5.4f, 8.5f, 11.4f };

        static void CornerTurretApartmentsHarvard(Maker m, Vector2[] outline)
        {
            var ring = CornerBRing(outline);
            var harvard = CornerBEdge(outline, 19);
            var inman = CornerBEdge(outline, 15);
            var near = CornerBEdge(outline, 18);

            for (var i = 0; i < ring.Length; i++)
            {
                var wall = CornerBEdge(outline, i);
                CornerBFill(m, wall, Brick, 0, wall.Length, 0, TurretRoof - 0.3f);
                if (i >= 15) TurretTrim(m, wall, true);
                else if (!m.Far) m.Band(wall, Metal, TurretRoof - 0.4f, 0.5f, 0.4f);
            }

            var look = (harvard.Out + near.Out).normalized;
            const float Radius = 2.4f;
            var centre = ring[19] - look * (Radius - 1);
            var tower = CornerBArc(centre, Radius, look, 112, m.Far ? 6 : 13);
            for (var i = 0; i < tower.Length; i++)
            {
                var wall = tower[i];
                CornerBFill(m, wall, Brick, 0, wall.Length, 0, TurretRoof + 0.5f);
                TurretTrim(m, wall, false);
                if (!m.Far) m.Band(wall, Metal, TurretRoof + 0.05f, 0.5f, 0.75f);
                m.Band(wall, Metal, TurretRoof + 0.45f, 0.3f, 1);
                if (m.Far ? i == 1 || i == 2 || i == 4 : i == 2 || i == 6 || i == 10) TurretColumn(m, wall, wall.Length / 2, Mathf.Min(1.1f, wall.Length + 0.25f));
            }
            var rim = tower.Select(w => w.Start).Append(tower[^1].P(tower[^1].Length, 0)).ToArray();
            CornerBCap(m, Dark, TurretRoof + 0.55f, rim);

            // Harvard Street: the wall runs away from the tower at its start or its end.
            bool Starts(Wall wall) => Vector3.Distance(wall.Start, ring[19]) < Vector3.Distance(wall.P(wall.Length, 0), ring[19]);
            float From(Wall wall, float d) => Starts(wall) ? d : wall.Length - d;
            TurretColumn(m, harvard, From(harvard, 3.5f), 1.1f);
            TurretBay(m, harvard, From(harvard, 6.1f), 3.4f);
            TurretColumn(m, harvard, From(harvard, 8.75f), 1.1f);
            TurretBay(m, harvard, From(harvard, 11.2f), 3);

            TurretColumn(m, near, From(near, 3.5f), 1.1f);
            TurretColumn(m, near, From(near, 5.3f), 1.1f);
            TurretBay(m, inman, From(inman, 2.4f), 3.4f);
            TurretDoor(m, inman, From(inman, 6.4f));
            TurretBay(m, inman, From(inman, 10.5f), 3.4f);

            // The side toward the courtyard, glimpsed from Harvard Street.
            foreach (var (edge, count) in new[] { (0, 1), (4, 1), (10, 2) })
            {
                var wall = CornerBEdge(outline, edge);
                for (var i = 0; i < count; i++) TurretColumn(m, wall, wall.Length * (i + 0.5f) / count, 1.1f);
            }

            CornerBCap(m, Dark, TurretRoof - 0.35f, ring);
        }

        static void TurretTrim(Maker m, Wall wall, bool cornice)
        {
            if (m.Far)
            {
                if (cornice) m.Band(wall, Metal, TurretRoof - 0.5f, 1, 0.8f);
                return;
            }
            m.Band(wall, Brownstone, TurretWater, 0.3f, 0.22f);
            m.Band(wall, Brownstone, 4.75f, 0.24f, 0.18f);
            m.Band(wall, Brick, 0.6f, 0.2f, 0.1f);
            m.Band(wall, Metal, TurretRoof - 1, 0.3f, 0.24f);
            if (!cornice) return;
            m.Band(wall, Metal, TurretRoof - 0.45f, 0.3f, 0.6f);
            m.Band(wall, Metal, TurretRoof - 0.12f, 0.36f, 1.05f);
            for (var along = 0.3f; along < wall.Length; along += 0.75f) m.Block(wall, Metal, along, TurretRoof - 0.72f, 0.2f, 0.28f, 0.42f);
        }

        /// A window on each floor and the basement's under them.
        static void TurretColumn(Maker m, Wall wall, float along, float width)
        {
            for (var floor = 0; floor < 4; floor++)
            {
                var height = floor == 0 ? 2.1f : 1.9f - floor * 0.08f;
                CornerBWindow(m, wall, along, TurretSills[floor], width, height, Trim, Brownstone, 1, 0.3f, false);
                if (!m.Far) m.Block(wall, Brownstone, along, TurretSills[floor] + height + 0.24f, 0.24f, 0.48f, 0.14f);
            }
            if (!m.Far) CornerBFill(m, wall, Glass, along - width / 2, along + width / 2, 0.15f, 0.95f, 0.04f);
        }

        /// A shallow canted bay the full height, its cornice breaking forward with it.
        static void TurretBay(Maker m, Wall wall, float middle, float wide)
        {
            const float Proud = 0.65f;
            var plan = new[] { wall.P(middle - wide / 2, 0), wall.P(middle - wide / 2 + 0.7f, 0, Proud), wall.P(middle + wide / 2 - 0.7f, 0, Proud), wall.P(middle + wide / 2, 0) };
            for (var i = 0; i < 3; i++)
            {
                var face = CornerBLine(plan[i], plan[i + 1]);
                CornerBFill(m, face, Brick, 0, face.Length, 0, TurretRoof);
                TurretTrim(m, face, true);
                TurretColumn(m, face, face.Length / 2, i == 1 ? 1.3f : 0.6f);
            }
            CornerBCap(m, Dark, TurretRoof + 0.06f, plan);
        }

        /// The stone door case: piers, a round arch and steps.
        static void TurretDoor(Maker m, Wall wall, float along)
        {
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Brownstone, along + side * 1.15f, 2.2f, 0.6f, 4.4f, 0.24f);
            m.ArchWindow(wall, along, 0.9f, 3, 0.75f, Brownstone, 0.4f, Dark);
            m.Block(wall, Brownstone, along, 4.4f, 3.1f, 0.36f, 0.4f);
            foreach (var side in new[] { -0.38f, 0.38f }) m.Face(wall, ArtSlot.Door, along + side - 0.34f, along + side + 0.34f, 0.9f, 2.95f, 0.08f);
            for (var step = 0; step < 4; step++) m.Block(wall, Stone, along, (0.9f - step * 0.22f) / 2, 2.4f, 0.9f - step * 0.22f, 0.3f, step * 0.3f);
            foreach (var sill in new[] { 5.4f, 8.5f, 11.4f }) CornerBWindow(m, wall, along, sill, 1.1f, 1.7f, Trim, Brownstone, 2, 0.3f, false);
        }
    }
}
