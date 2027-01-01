using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    public static partial class LandmarkArt
    {
        const float PlazaBase = 5.4f, PlazaBand = 7.6f, PlazaShaft = 10f, PlazaStorey = 3f, PlazaParapet = 46f, PlazaTop = 50f;
        const float PlazaProud = 0.35f, PlazaRecess = -0.6f;

        /// A concrete egg-crate tower at the avenue (-X) end, stepping out over its base, and a low wing
        /// running back along Prospect Street (-Z).
        static void CentralPlaza(Maker m, Vector2[] outline)
        {
            var front = outline.Min(p => p.x) - 0.05f;
            var back = outline.Max(p => p.x);
            // The outline is a hair out of square, so the walls take its outermost sides.
            var south = outline.Min(p => p.y);
            var north = outline.Max(p => p.y);
            var end = front + 17.8f;

            var avenue = new Wall(V(front, 0, north), V(front, 0, south), Vector3.left);
            var prospect = new Wall(V(front, 0, south), V(end, 0, south), Vector3.back);
            var rear = new Wall(V(end, 0, south), V(end, 0, north), Vector3.right);
            var west = new Wall(V(end, 0, north), V(front, 0, north), Vector3.forward);
            foreach (var wall in new[] { avenue, prospect, west })
            {
                PlazaFoot(m, wall);
                PlazaCrate(m, wall);
            }
            PlazaFoot(m, rear);
            PlazaEndFace(m, rear);
            // Roof, plant and antennas.
            m.Panel(Metal, Vector3.up, V(front, PlazaTop - 0.6f, south), V(end, PlazaTop - 0.6f, south), V(end, PlazaTop - 0.6f, north), V(front, PlazaTop - 0.6f, north));
            var middle = V((front + end) / 2, PlazaTop, (south + north) / 2);
            m.Shape.Box(middle + V(0, 0.9f, 0), V(8, 3f, 7), 0, Metal, 0);
            m.Shape.Box(middle + V(5.5f, 0.1f, -3), V(2.6f, 1.4f, 2.6f), 0, Trim, 0);
            foreach (var (x, z, high) in new[] { (-3f, -2f, 5f), (-1.5f, 2.5f, 3.4f), (2.5f, 1.5f, 4.2f), (3f, -2.5f, 2.6f) })
                m.Shape.Tube(0.06f, Dark, 4, middle + V(x, 2.3f, z), middle + V(x, 2.3f + high, z));

            PlazaWing(m, end, back, south, north);
        }

        /// The base: shopfronts between square columns, a blank fascia, a dark band of windows set back, and
        /// the slanting soffit out to the shaft above it.
        static void PlazaFoot(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Face(wall, Glass, 0, length, 0, PlazaBase - 1, -0.35f);
            m.Block(wall, Trim, length / 2, PlazaBase - 0.5f, length, 1f, 0.5f, -0.45f);
            m.Face(wall, Dark, 0, length, PlazaBase, PlazaBand, PlazaRecess);
            if (!m.Far) m.Face(wall, Glass, 0, length, PlazaBase + 0.25f, PlazaBand - 0.15f, PlazaRecess + 0.03f);
            for (var bay = 0; bay <= 3; bay++)
            {
                var at = Mathf.Lerp(0.5f, length - 0.5f, bay / 3f);
                // Behind the soffit's lip, so the step out reads across the columns.
                m.Block(wall, Trim, at, PlazaShaft / 2, 0.7f, PlazaShaft, 0.5f, -0.5f);
            }
            m.Panel(Trim, wall.Out * (PlazaShaft - PlazaBand) + Vector3.down * (PlazaProud - PlazaRecess), wall.P(0, PlazaBand, PlazaRecess), wall.P(length, PlazaBand, PlazaRecess), wall.P(length, PlazaShaft, PlazaProud), wall.P(0, PlazaShaft, PlazaProud));
            if (m.Far) return;
            for (var at = 1.6f; at < length - 1; at += 1.25f)
            {
                m.Block(wall, Dark, at, (PlazaBase - 1) / 2, 0.08f, PlazaBase - 1, 0.1f, -0.36f);
                m.Block(wall, Dark, at, (PlazaBase + PlazaBand) / 2, 0.08f, PlazaBand - PlazaBase, 0.1f, PlazaRecess);
                // Ribs folding the soffit.
                m.Panel(Trim, wall.Along + Vector3.down * 0.01f, wall.P(at, PlazaBand, PlazaRecess), wall.P(at, PlazaShaft, PlazaRecess), wall.P(at, PlazaShaft, PlazaProud));
                m.Panel(Trim, -wall.Along, wall.P(at, PlazaBand, PlazaRecess), wall.P(at, PlazaShaft, PlazaRecess), wall.P(at, PlazaShaft, PlazaProud));
            }
            m.Block(wall, Dark, length / 2, 3.1f, length - 1, 0.14f, 0.18f, -0.36f);
        }

        /// The shaft: three bays of six tall narrow windows, thin ledges at each floor, heavier piers between
        /// the bays and solid ones at the corners.
        static void PlazaCrate(Maker m, Wall wall)
        {
            const float Corner = 0.8f, Pier = 0.45f, Fin = 0.22f;
            var length = wall.Length;
            var bay = (length - Corner * 2 - Pier * 2) / 3;
            var window = (bay - Fin * 5) / 6;
            m.Face(wall, Glass, 0, length, PlazaShaft, PlazaParapet, 0.02f);
            void Upright(float at, float width, float depth) => m.Block(wall, Trim, at, (PlazaShaft + PlazaParapet) / 2, width, PlazaParapet - PlazaShaft, depth);
            // Each wall carries its first pier round the corner.
            Upright((Corner - PlazaProud) / 2, Corner + PlazaProud, PlazaProud + 0.08f);
            Upright(length - Corner / 2, Corner, PlazaProud + 0.08f);
            for (var b = 0; b < 3; b++)
            {
                var start = Corner + b * (bay + Pier);
                if (b > 0) Upright(start - Pier / 2, Pier, PlazaProud + 0.08f);
                for (var i = 1; i < 6; i++)
                {
                    var at = start + i * (window + Fin) - Fin / 2;
                    if (m.Far) m.Face(wall, Trim, at - Fin / 2, at + Fin / 2, PlazaShaft, PlazaParapet, 0.08f);
                    else Upright(at, Fin, PlazaProud);
                }
            }
            var floors = Mathf.RoundToInt((PlazaParapet - PlazaShaft) / PlazaStorey);
            for (var floor = 0; floor <= floors; floor++)
            {
                var up = PlazaShaft + floor * PlazaStorey;
                if (m.Far)
                {
                    if (floor is > 0 && floor < floors) m.Face(wall, Trim, 0, length, up - 0.35f, up + 0.35f, 0.1f);
                    continue;
                }
                m.Block(wall, Trim, length / 2, up, length, 0.8f, PlazaProud - 0.05f);
                m.Block(wall, Trim, length / 2, up + 0.34f, length, 0.14f, PlazaProud + 0.08f);
            }
            PlazaCap(m, wall);
            if (!m.Far)
                for (var b = 0; b < 3; b++)
                    foreach (var share in new[] { 0.25f, 0.75f })
                        m.Face(wall, Dark, Corner + b * (bay + Pier) + bay * share - 0.12f, Corner + b * (bay + Pier) + bay * share + 0.12f, PlazaParapet + 1.6f, PlazaTop - 0.9f, PlazaProud + 0.02f);
        }

        /// The plain concrete band at the top.
        static void PlazaCap(Maker m, Wall wall) =>
            m.Block(wall, Trim, (wall.Length - PlazaProud) / 2, (PlazaParapet + PlazaTop) / 2, wall.Length + PlazaProud, PlazaTop - PlazaParapet, PlazaProud + 0.02f);

        /// The face over the wing: the same floors with paler glazing, a blank service strip and a short row
        /// of dark windows under the parapet. It is the least known side.
        static void PlazaEndFace(Maker m, Wall wall)
        {
            var length = wall.Length;
            var (from, to) = (length * 0.58f, length * 0.76f);
            m.Face(wall, Accent, 0, length, PlazaShaft, PlazaParapet, 0.02f);
            m.Block(wall, Trim, (from + to) / 2, (PlazaShaft + PlazaParapet) / 2, to - from, PlazaParapet - PlazaShaft, PlazaProud + 0.04f);
            for (var at = 0f; at <= length + 0.01f; at += (length - 0.01f) / 14)
                if (!m.Far) m.Block(wall, Trim, Mathf.Clamp(at, 0.11f, length - 0.11f), (PlazaShaft + PlazaParapet) / 2, 0.22f, PlazaParapet - PlazaShaft, PlazaProud);
            for (var up = PlazaShaft; up <= PlazaParapet; up += PlazaStorey)
                if (m.Far) m.Face(wall, Trim, 0, length, up - 0.35f, Mathf.Min(PlazaParapet, up + 0.35f), 0.1f);
                else m.Block(wall, Trim, length / 2, up, length, 0.62f, PlazaProud - 0.12f);
            PlazaCap(m, wall);
            for (var i = 0; i < 6; i++) m.Face(wall, Dark, 1.2f + i * 1.15f, 2f + i * 1.15f, PlazaParapet + 0.5f, PlazaParapet + 2.4f, PlazaProud + 0.03f);
        }

        /// The five-storey part along Prospect Street. Nothing shows its walls closely, so it is the tower's
        /// concrete with plain rows of windows.
        static void PlazaWing(Maker m, float from, float to, float south, float north)
        {
            const float Eave = 20f;
            var walls = new[]
            {
                new Wall(V(from, 0, south), V(to, 0, south), Vector3.back), new Wall(V(to, 0, south), V(to, 0, north), Vector3.right),
                new Wall(V(to, 0, north), V(from, 0, north), Vector3.forward),
            };
            foreach (var wall in walls)
            {
                var length = wall.Length;
                var bays = Mathf.Max(1, Mathf.RoundToInt(length / 3.9f));
                var bay = length / bays;
                m.Face(wall, Glass, 0, length, 0, PlazaBase - 1, -0.1f);
                m.Face(wall, Trim, 0, length, PlazaBase - 1, Eave);
                for (var i = 0; i <= bays; i++) m.Block(wall, Trim, Mathf.Clamp(i * bay, 0.35f, length - 0.35f), (PlazaBase - 1) / 2, 0.7f, PlazaBase - 1, 0.35f, -0.25f);
                for (var floor = 0; floor < 4; floor++)
                {
                    var sill = PlazaBase + 0.4f + floor * 3.4f;
                    for (var i = 0; i < bays; i++)
                    {
                        m.Face(wall, Glass, i * bay + 0.45f, (i + 1) * bay - 0.45f, sill, sill + 2.3f, 0.04f);
                        if (m.Far) continue;
                        for (var fin = 1; fin < 4; fin++) m.Block(wall, Trim, i * bay + 0.45f + fin * (bay - 0.9f) / 4, sill + 1.15f, 0.18f, 2.3f, 0.2f);
                    }
                    if (!m.Far) m.Block(wall, Trim, length / 2, sill - 0.2f, length, 0.24f, 0.3f);
                }
                m.Block(wall, Trim, length / 2, Eave - 0.4f, length, 0.8f, 0.25f);
            }
            m.Panel(Metal, Vector3.up, V(from, Eave - 0.3f, south), V(to, Eave - 0.3f, south), V(to, Eave - 0.3f, north), V(from, Eave - 0.3f, north));
            foreach (var (along, wide) in new[] { (0.25f, 3f), (0.55f, 5f), (0.8f, 2.2f) })
                m.Shape.Box(V(Mathf.Lerp(from, to, along), Eave + 0.3f, (south + north) / 2), V(wide, 1.4f, 4), 0, Metal, 0);
        }
    }
}
