using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Helpers shared by the Massachusetts Avenue buildings of group 1.
    public static partial class LandmarkArt
    {
        /// The wall facing the avenue (`side` is the way it looks in X), running left to right as seen from it.
        static Wall Group1Front(Vector2[] outline, float side)
        {
            var wall = Maker.Round(outline).Where(w => w.Out.x * side > 0.9f).OrderByDescending(w => w.Length).First();
            var along = Vector3.Cross(wall.Out, Vector3.up);
            var end = wall.Start + wall.Along * wall.Length;
            return Vector3.Dot(wall.Along, along) > 0 ? wall : new Wall(end, wall.Start, wall.Out);
        }

        static Wall[] Group1Others(Vector2[] outline, Wall front)
        {
            var middle = front.P(front.Length / 2, 0);
            return Maker.Round(outline).Where(w => Vector3.Distance(w.P(w.Length / 2, 0), middle) > 0.05f).ToArray();
        }

        static void Group1Roof(Maker m, Vector2[] outline, float height) =>
            m.Shape.Cap(outline.Select(p => V(p.x, height, p.y)).ToArray(), Vector3.up, Dark);

        /// A window: its glass, and close to, a frame, a meeting rail and upright bars.
        static void Group1Window(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, int lights = 1, ArtSlot? stone = null, bool lintel = true)
        {
            m.Face(wall, Glass, along - width / 2, along + width / 2, sill, sill + height, 0.03f);
            if (m.Far) return;
            foreach (var side in new[] { -0.5f, 0.5f })
            {
                m.Block(wall, frame, along + side * (width - 0.05f), sill + height / 2, 0.07f, height, 0.08f, 0.02f);
                m.Block(wall, frame, along, sill + height / 2 + side * (height - 0.06f), width, 0.08f, 0.08f, 0.02f);
            }
            m.Block(wall, frame, along, sill + height * 0.55f, width, 0.06f, 0.05f, 0.02f);
            for (var i = 1; i < lights; i++) m.Block(wall, frame, along - width / 2 + width * i / lights, sill + height / 2, 0.05f, height, 0.05f, 0.02f);
            if (stone is not { } slot) return;
            m.Block(wall, slot, along, sill - 0.08f, width + 0.16f, 0.14f, 0.18f);
            if (lintel) m.Block(wall, slot, along, sill + height + 0.14f, width + 0.18f, 0.26f, 0.1f);
        }

        /// A stretch of glazed shopfront with a low stall riser, upright bars and a transom, and perhaps a door.
        static void Group1Shop(Maker m, Wall wall, float from, float to, float head, ArtSlot frame, float door = -1)
        {
            const float riser = 0.55f;
            m.Face(wall, Glass, from, to, riser, head, 0.04f);
            m.Face(wall, frame, from, to, 0, riser, 0.06f);
            if (m.Far) return;
            var bars = Mathf.Max(1, Mathf.RoundToInt((to - from) / 0.9f));
            for (var i = 0; i <= bars; i++) m.Block(wall, frame, Mathf.Lerp(from, to, i / (float)bars), (riser + head) / 2, 0.07f, head - riser, 0.08f, 0.03f);
            foreach (var up in new[] { riser, head - 0.62f, head }) m.Block(wall, frame, (from + to) / 2, up, to - from, 0.08f, 0.1f, 0.03f);
            if (door < 0) return;
            m.Face(wall, Dark, door - 0.42f, door + 0.42f, 0.05f, 2.4f, 0.09f);
            m.Face(wall, Glass, door - 0.3f, door + 0.3f, 0.3f, 2.25f, 0.1f);
            foreach (var side in new[] { -0.45f, 0.45f }) m.Block(wall, frame, door + side, 1.2f, 0.08f, 2.4f, 0.12f, 0.04f);
            m.Block(wall, frame, door, 2.42f, 0.98f, 0.08f, 0.12f, 0.04f);
        }

        /// A moulded cornice: two stepped bands, and close to, a row of dentils under them.
        static void Group1Cornice(Maker m, Wall wall, ArtSlot slot, float up, float height, float depth, float dentils = 0)
        {
            if (m.Far)
            {
                m.Band(wall, slot, up + height / 2, height, depth);
                return;
            }
            m.Band(wall, slot, up + height * 0.75f, height * 0.5f, depth);
            m.Band(wall, slot, up + height * 0.25f, height * 0.5f, depth * 0.55f);
            if (dentils <= 0) return;
            for (var along = dentils / 2; along < wall.Length; along += dentils)
                m.Block(wall, slot, along, up - 0.08f, dentils * 0.45f, 0.16f, depth * 0.5f);
        }

        static void Group1Siding(Maker m, Wall wall, float from, float to, float low, float high) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, low), wall.P(to, low), wall.P(to, high), wall.P(from, high));

        /// A faceted round of masonry.
        static Wall[] Group1Drum(Maker m, Vector3 middle, float radius, int sides, ArtSlot slot, float low, float high)
        {
            Vector3 P(int i) => middle + Quaternion.Euler(0, i * 360f / sides, 0) * Vector3.forward * radius;
            var walls = Enumerable.Range(0, sides).Select(i => new Wall(P(i), P(i + 1), (P(i) + P(i + 1)) / 2 - middle)).ToArray();
            foreach (var wall in walls) m.Face(wall, slot, 0, wall.Length, low, high);
            m.Panel(slot, Vector3.up, Enumerable.Range(0, sides).Select(i => P(i) + Vector3.up * high).ToArray());
            m.Panel(slot, Vector3.down, Enumerable.Range(0, sides).Select(i => P(i) + Vector3.up * low).ToArray());
            return walls;
        }
    }
}
