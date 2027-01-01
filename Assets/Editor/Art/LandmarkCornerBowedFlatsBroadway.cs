using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Three floors of cream boards over a brick shop storey with green awnings, and a round bay on the corner.
    /// Accent is the awnings.
    public static partial class LandmarkArt
    {
        static void CornerBowedFlatsBroadway(Maker m, Vector2[] outline)
        {
            const float Ground = 3.9f, Roof = 13.8f, Radius = 1.9f;
            var ring = CornerBRing(outline);
            var broadway = CornerBEdge(outline, 0);
            var columbia = CornerBEdge(outline, 1);
            var look = (broadway.Out + columbia.Out).normalized;
            var corner = ring[1];
            var centre = corner - look * (Radius - 0.8f);
            var bow = CornerBArc(centre, Radius, look, 100, m.Far ? 5 : 11);

            var walls = Enumerable.Range(0, ring.Length).Select(i => CornerBEdge(outline, i)).ToArray();
            foreach (var wall in walls.Concat(bow))
            {
                CornerBFill(m, wall, Brick, 0, wall.Length, 0, Ground);
                CornerBFill(m, wall, Siding, 0, wall.Length, Ground, Roof);
                m.Band(wall, Slate, Roof - 0.3f, 0.55f, 0.55f);
                if (m.Far) continue;
                m.Band(wall, White, Roof - 0.7f, 0.24f, 0.3f);
                m.Band(wall, White, Roof + 0.02f, 0.12f, 0.65f);
            }
            var sills = new[] { 4.65f, 7.65f, 10.6f };

            for (var i = 0; i < bow.Length; i++)
            {
                var wall = bow[i];
                if (!m.Far)
                    foreach (var up in new[] { Ground + 0.1f, 7.15f, 10.1f }) m.Band(wall, White, up, 0.12f, 0.1f);
                var glazed = m.Far ? i >= 1 && i <= 3 : i == 2 || i == 5 || i == 8;
                if (!glazed) continue;
                foreach (var sill in sills) CornerBWindow(m, wall, wall.Length / 2, sill, 0.9f, 1.75f, Sash, White, 1, 0.16f);
            }
            var crown = bow[bow.Length / 2];
            m.Block(crown, White, crown.Length / 2, 9.9f, 0.9f, 0.45f, 0.08f);

            void Row(Wall wall, float along, int pair)
            {
                foreach (var sill in sills)
                    for (var i = 0; i < pair; i++) CornerBWindow(m, wall, along + (i - (pair - 1) / 2f) * 0.95f, sill, 0.75f, 1.7f, Sash, White, 1, 0.14f, pair > 1);
            }
            // The edges run away from the corner: Broadway's wall starts there, Columbia Street's ends there.
            Row(broadway, 4.2f, 2);
            Row(broadway, 7.4f, 2);
            Row(columbia, columbia.Length - 3.6f, 2);
            var back = CornerBEdge(outline, 2);
            foreach (var at in new[] { 0.2f, 0.5f, 0.8f }) Row(back, back.Length * at, 1);
            var north = CornerBEdge(outline, 5);
            foreach (var at in new[] { 0.3f, 0.7f }) Row(north, north.Length * at, 1);

            foreach (var (wall, at) in new[] { (broadway, 5.8f), (columbia, columbia.Length - 3.6f) })
            {
                CornerBShape(m, wall, Siding, 0.04f, (at - 1.3f, Roof - 0.6f), (at + 1.3f, Roof - 0.6f), (at, Roof + 0.9f));
                foreach (var side in new[] { -1.4f, 1.4f }) m.Shape.Tube(0.11f, White, 4, wall.P(at + side, Roof - 0.55f, 0.2f), wall.P(at, Roof + 0.98f, 0.2f));
            }

            foreach (var wall in bow.Where((_, i) => m.Far ? i >= 1 && i <= 3 : i >= 1 && i <= 9))
                CornerBShop(m, wall, 0.03f, wall.Length - 0.03f, 0.8f, 2.85f, Dark, 2);
            CornerBDoor(m, crown, crown.Length / 2, 0.05f, 1, Dark, Dark);
            CornerBShop(m, broadway, 2, broadway.Length - 2, 0.8f, 2.85f, Dark);
            CornerBDoor(m, broadway, broadway.Length - 1, 0.05f, 0.9f, ArtSlot.Door, Trim);
            CornerBShop(m, columbia, 0.6f, columbia.Length - 2, 0.8f, 2.85f, Dark);
            foreach (var wall in bow.Where((_, i) => m.Far ? i >= 0 : i >= 1 && i <= 9))
                CornerBAwning(m, wall, Accent, -0.18f, wall.Length + 0.18f, 3.65f, 0.55f, 0.75f);
            CornerBAwning(m, broadway, Accent, 1.5f, broadway.Length, 3.65f, 0.55f, 0.75f);
            CornerBAwning(m, columbia, Accent, 0, columbia.Length - 1.5f, 3.65f, 0.55f, 0.75f);
            CornerBWindow(m, back, back.Length * 0.4f, 1.1f, 0.9f, 1.4f, Sash, Stone);

            CornerBCap(m, Dark, Roof - 0.1f, ring);
            CornerBCap(m, Dark, Roof - 0.08f, bow.Select(w => w.Start).Append(bow[^1].P(bow[^1].Length, 0)).ToArray());
            CornerBCap(m, White, Ground, bow.Select(w => w.Start).Append(bow[^1].P(bow[^1].Length, 0)).ToArray());
        }
    }
}
