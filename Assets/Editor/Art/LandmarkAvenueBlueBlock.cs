using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The blue-grey block at Pearl Street: tall ground storey under a metal hood, two floors of wide white
    /// windows between flat pilasters, and a dark cornice with a crest over each.
    public static partial class LandmarkArt
    {
        const float BlueRoof = 19.6f;

        static void AvenueBlueBlock(Maker m, Vector2[] outline)
        {
            var front = Group3Front(outline, false, out var others);
            var side = others.First(w => w.Out.z < -0.9f);
            // From the corner round: the side street face ends where the avenue's begins.
            side = new Wall(side.Start.x < side.P(side.Length, 0).x ? side.Start : side.P(side.Length, 0), side.Start.x < side.P(side.Length, 0).x ? side.P(side.Length, 0) : side.Start, side.Out);
            Group3Plain(m, others.Where(w => w.Out.z > -0.9f), Brick, BlueRoof - 0.5f, Stone);
            Group3Roof(m, outline, BlueRoof - 0.7f);

            // Lights to each window, bay by bay, as the front has them.
            BlueFace(m, front, new[] { 3, 3, 2, 3, 3, 3 });
            BlueFace(m, side, new[] { 2, 2, 2, 2, 2, 2, 2, 2 });
            BlueGround(m, front, side);
        }

        static void BlueFace(Maker m, Wall wall, int[] lights)
        {
            var width = wall.Length;
            m.Face(wall, Paint, 0, width, 0, BlueRoof);
            var weight = lights.Sum(l => l + 1f);
            var at = 0.25f;
            foreach (var count in lights)
            {
                var bay = (width - 0.5f) * (count + 1) / weight;
                var middle = at + bay / 2;
                foreach (var sill in new[] { 8.7f, 13.9f })
                {
                    Group3Window(m, wall, middle, sill, bay - 0.55f, 2.7f, Sash, Paint, count, 0);
                    // The raised panel under the window above, or over the top one.
                    if (!m.Far) m.Block(wall, Paint, middle, sill == 8.7f ? 12.5f : 17.65f, bay - 0.7f, 1.1f, 0.05f);
                }
                at += bay;
                if (at > width - 0.5f) break;
                m.Block(wall, Paint, at, 13.35f, 0.3f, 10.9f, 0.12f);
                if (!m.Far) m.Block(wall, Trim, at, 17.7f, 0.16f, 0.95f, 0.04f, 0.1f);
            }
            foreach (var along in new[] { 0.15f, width - 0.15f }) m.Block(wall, Paint, along, 13.35f, 0.3f, 10.9f, 0.14f);
            m.Block(wall, Trim, width / 2, 6.9f, width, 2.4f, 0.14f);
            m.Block(wall, Trim, width / 2, 8.2f, width + 0.04f, 0.2f, 0.26f);
            Group3Cornice(m, wall, Metal, 18.5f, 1.1f, 0.5f, 0.7f);
            if (m.Far) return;
            at = 0.25f;
            for (var i = 0; i <= lights.Length; i++)
            {
                var along = Mathf.Clamp(at, 0.2f, width - 0.2f);
                m.Block(wall, Metal, along, 19.75f, 0.34f, 0.34f, 0.2f, 0.14f);
                m.Block(wall, Metal, along, 20.02f, 0.2f, 0.24f, 0.18f, 0.15f);
                if (i < lights.Length) at += (width - 0.5f) * (lights[i] + 1) / weight;
            }
        }

        /// The hood round both streets; on the avenue granite piers, doors and the red gate; on the corner
        /// the shop faced in wooden slats.
        static void BlueGround(Maker m, Wall front, Wall side)
        {
            foreach (var wall in new[] { front, side })
            {
                var width = wall.Length;
                m.Panel(Metal, wall.Out + Vector3.up * 1.6f, wall.P(0, 4.5f, 0.75f), wall.P(width, 4.5f, 0.75f), wall.P(width, 5.15f, 0.1f), wall.P(0, 5.15f, 0.1f));
                m.Panel(Metal, Vector3.down, wall.P(0, 4.05f, 0.75f), wall.P(width, 4.05f, 0.75f), wall.P(width, 4.05f), wall.P(0, 4.05f));
                m.Face(wall, Metal, 0, width, 4.05f, 4.5f, 0.75f);
                foreach (var end in new[] { 0f, width })
                    m.Panel(Metal, wall.Along * (end == 0 ? -1 : 1), wall.P(end, 4.05f), wall.P(end, 4.05f, 0.75f), wall.P(end, 4.5f, 0.75f), wall.P(end, 5.15f, 0.1f), wall.P(end, 5.15f));
                if (!m.Far)
                    for (var along = 0.4f; along < width; along += 1.1f) m.Shape.Tube(0.025f, Trim, 3, wall.P(along, 4.52f, 0.75f), wall.P(along, 5.17f, 0.11f));
            }

            // The front runs from the Pearl Street corner northward.
            var w = front.Length;
            void Pier(float along) => m.Block(front, Stone, along, 2.05f, 0.4f, 4.1f, 0.18f);
            BlueSlats(m, front, 0, 3.6f, new[] { 0.9f, 2.5f }, 0.5f);
            m.Face(front, Red, 3.7f, 5.1f, 0, 3.6f, 0.05f);
            if (!m.Far)
                for (var along = 3.8f; along < 5.1f; along += 0.22f) m.Block(front, Dark, along, 1.6f, 0.04f, 3.2f, 0.03f, 0.04f);
            Pier(5.3f);
            Group3Shop(m, front, 5.5f, w * 0.52f, 3.5f, Trim, 3, -1);
            Pier(w * 0.52f + 0.2f);
            Group3Shop(m, front, w * 0.52f + 0.4f, w * 0.64f, 3.4f, Chrome, 2, 0, 0.15f);
            Pier(w * 0.64f + 0.2f);
            Group3Shop(m, front, w * 0.64f + 0.4f, w - 0.4f, 3.5f, Trim, 4, 2);
            Pier(w - 0.2f);

            // The side street face runs from the back of the block to the corner.
            var tip = side.Length;
            BlueSlats(m, side, tip - 5, tip, new[] { tip - 1.4f, tip - 3.6f }, 0.8f);
            Group3Shop(m, side, tip - 9, tip - 6, 3.4f, Trim, 3, -1);
            m.Face(side, Dark, 2.6f, 4, 0, 3, 0.03f);
        }

        /// A run of upright slats with a door at its first opening and a window at its second.
        static void BlueSlats(Maker m, Wall wall, float from, float to, float[] openings, float half)
        {
            m.Face(wall, Accent, from, to, 0, 4.05f, 0.05f);
            if (!m.Far)
                for (var along = from + 0.08f; along < to; along += 0.24f) m.Block(wall, Accent, along, 2.02f, 0.11f, 4.05f, 0.05f, 0.05f);
            var raised = new Wall(wall.P(0, 0, 0.1f), wall.P(wall.Length, 0, 0.1f), wall.Out);
            Group3Shop(m, raised, openings[0] - half * 0.8f, openings[0] + half * 0.8f, 3, Trim, 2, 0, 0.1f);
            Group3Shop(m, raised, openings[1] - half, openings[1] + half, 3.1f, Trim, 2, -1, 0.9f);
        }
    }
}
