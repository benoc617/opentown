using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The castle-like fireproof warehouse on the avenue at Vassar Street. Brownstone is its sills and heads,
    /// Stone the granite base and copings, White the new square windows, Gilt the blue glass slabs by the railway.
    public static partial class LandmarkArt
    {
        // Real metres: the merlons' tops, the roof behind them and the sills of the four floors of small windows.
        const float StoreTop = 22.9f, StoreRoof = 21.4f;
        static readonly float[] StoreSills = { 8.4f, 11.4f, 14.4f, 17.2f };

        static void KendallStorageWarehouse(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                // The corner tower stands where these three were.
                if (i >= 7 && i <= 9) continue;
                var wall = walls[i];
                // The pier on Vassar Street stands above the parapet either side of it.
                var top = i >= 11 && i <= 13 ? 24.3f : StoreTop;
                m.Face(wall, Brick, 0, wall.Length, 0, top - 0.6f);
                StoreCourses(m, wall, 0, wall.Length);
                StoreParapet(m, wall, 0, wall.Length, top);
            }
            StoreRoofOver(m, outline);
            // Plant on the new roof, set well back behind the battlements.
            foreach (var (x, z) in new[] { (-38f, 16f), (-6f, 4f), (20f, -2f) })
                if (!m.Far)
                m.Shape.Box(V(x, StoreRoof + 0.7f, z), V(6, 1.4f, 3.2f), 0, Metal, 0, Quaternion.Euler(0, 18, 0));

            StoreEnd(m, walls[6]);
            StoreVassar(m, walls);
            StoreRail(m, walls);

            foreach (var along in new[] { 7f, 11.5f })
                foreach (var sill in StoreSills)
                    StoreSmall(m, walls[0], along, sill);
        }

        static void StoreCourses(Maker m, Wall wall, float from, float to)
        {
            StoreLedge(m, wall, Stone, from, to, 0, 0.95f, 0.14f);
            if (m.Far) return;
            StoreLedge(m, wall, Brick, from, to, 6.2f, 6.65f, 0.24f);
            StoreLedge(m, wall, Brownstone, from, to, 7.05f, 7.2f, 0.12f);
        }

        /// A course standing out of a wall: its face, top and underside.
        static void StoreLedge(Maker m, Wall wall, ArtSlot slot, float from, float to, float low, float high, float depth)
        {
            m.Face(wall, slot, from, to, low, high, depth);
            if (m.Far) return;
            m.Panel(slot, Vector3.up, wall.P(from, high), wall.P(to, high), wall.P(to, high, depth), wall.P(from, high, depth));
            if (low > 0) m.Panel(slot, Vector3.down, wall.P(from, low), wall.P(to, low), wall.P(to, low, depth), wall.P(from, low, depth));
        }

        /// Corbels carrying a band, and battlements on it.
        static void StoreParapet(Maker m, Wall wall, float from, float to, float top)
        {
            const float Out = 0.28f, Back = -0.35f;
            float low = top - 1.5f, high = top - 0.6f;
            m.Face(wall, Brick, from, to, low, high, Out);
            if (!m.Far) m.Panel(Brick, Vector3.down, wall.P(from, low), wall.P(to, low), wall.P(to, low, Out), wall.P(from, low, Out));
            m.Panel(Brick, Vector3.up, wall.P(from, high, Back), wall.P(to, high, Back), wall.P(to, high, Out), wall.P(from, high, Out));
            if (!m.Far) m.Panel(Brick, -wall.Out, wall.P(from, StoreRoof, Back), wall.P(to, StoreRoof, Back), wall.P(to, high, Back), wall.P(from, high, Back));
            if (m.Far) return;

            var length = to - from;
            var corbels = Mathf.Max(1, Mathf.RoundToInt(length / 0.9f));
            for (var i = 0; i < corbels; i++)
            {
                var at = from + length * (i + 0.5f) / corbels;
                m.Face(wall, Brick, at - 0.16f, at + 0.16f, low - 0.5f, low, 0.22f);
                m.Panel(Brick, Vector3.down, wall.P(at - 0.16f, low - 0.5f), wall.P(at + 0.16f, low - 0.5f), wall.P(at + 0.16f, low - 0.5f, 0.22f), wall.P(at - 0.16f, low - 0.5f, 0.22f));
            }

            var merlons = Mathf.Max(1, Mathf.RoundToInt(length / 1.25f));
            for (var i = 0; i < merlons; i++)
            {
                var at = from + length * (i + 0.5f) / merlons;
                float a = at - 0.34f, b = at + 0.34f;
                m.Face(wall, Brick, a, b, high, top, Out);
                m.Panel(Brick, -wall.Out, wall.P(a, high, -0.05f), wall.P(b, high, -0.05f), wall.P(b, top, -0.05f), wall.P(a, top, -0.05f));
                m.Panel(Stone, Vector3.up, wall.P(a, top, -0.05f), wall.P(b, top, -0.05f), wall.P(b, top, Out), wall.P(a, top, Out));
                foreach (var (x, way) in new[] { (a, -1f), (b, 1f) })
                    m.Panel(Brick, wall.Along * way, wall.P(x, high, -0.05f), wall.P(x, high, Out), wall.P(x, top, Out), wall.P(x, top, -0.05f));
            }
        }

        /// The flat roof, in strips between the outline's corners.
        static void StoreRoofOver(Maker m, Vector2[] outline)
        {
            var xs = outline.Select(p => p.x).OrderBy(x => x).ToArray();
            (float low, float high) Across(float x)
            {
                var zs = outline.Select((p, i) => (p, q: outline[(i + 1) % outline.Length]))
                    .Where(e => (e.p.x - x) * (e.q.x - x) < 0)
                    .Select(e => Mathf.Lerp(e.p.y, e.q.y, (x - e.p.x) / (e.q.x - e.p.x))).ToArray();
                return (zs.Min(), zs.Max());
            }
            for (var i = 0; i + 1 < xs.Length; i++)
            {
                float a = xs[i], b = xs[i + 1];
                if (b - a < 0.05f) continue;
                var (al, ah) = Across(a + 0.01f);
                var (bl, bh) = Across(b - 0.01f);
                m.Panel(Metal, Vector3.up, V(a, StoreRoof, al), V(b, StoreRoof, bl), V(b, StoreRoof, bh), V(a, StoreRoof, ah));
            }
        }

        // ---- Openings ----

        static void StoreQuad(Maker m, Wall wall, ArtSlot slot, float along, float sill, float width, float height, float proud) =>
            m.Face(wall, slot, along - width / 2, along + width / 2, sill, sill + height, proud);

        /// One of the old small, deep windows with a stone sill and a brick head.
        static void StoreSmall(Maker m, Wall wall, float along, float sill, float width = 0.7f, float height = 1.15f)
        {
            StoreQuad(m, wall, Dark, along, sill, width, height, 0.03f);
            if (m.Far) return;
            StoreQuad(m, wall, Glass, along + 0.05f, sill + 0.06f, width - 0.22f, height - 0.22f, 0.04f);
            StoreLedge(m, wall, Brownstone, along - width / 2 - 0.1f, along + width / 2 + 0.1f, sill - 0.16f, sill, 0.14f);
            StoreQuad(m, wall, Brownstone, along, sill + height, width + 0.16f, 0.2f, 0.07f);
        }

        /// The conversion's larger square panes, set beside and below the old ones.
        static void StoreNew(Maker m, Wall wall, float along, float sill)
        {
            if (m.Far) return;
            StoreQuad(m, wall, Dark, along, sill, 1.4f, 1.4f, 0.05f);
            StoreQuad(m, wall, White, along, sill + 0.07f, 1.26f, 1.26f, 0.065f);
        }

        static Vector3[] StoreArchRing(Wall wall, float along, float sill, float spring, float half, float rise, float proud, int steps) =>
            new[] { wall.P(along - half, sill, proud) }
                .Concat(Enumerable.Range(0, steps + 1).Select(i => wall.P(along - Mathf.Cos(i * Mathf.PI / steps) * half, spring + Mathf.Sin(i * Mathf.PI / steps) * rise, proud)))
                .Append(wall.P(along + half, sill, proud)).ToArray();

        /// The brick ring round an arched head.
        static void StoreRing(Maker m, Wall wall, float along, float spring, float half, float rise, float thick, float proud, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                Vector3 P(int step, float grow) => wall.P(along - Mathf.Cos(step * Mathf.PI / steps) * (half + grow), spring + Mathf.Sin(step * Mathf.PI / steps) * (rise + grow), proud);
                m.Panel(Brownstone, wall.Out, P(i, 0), P(i, thick), P(i + 1, thick), P(i + 1, 0));
            }
        }

        /// The little round-headed windows under the parapet.
        static void StoreAttic(Maker m, Wall wall, float along)
        {
            m.Panel(Dark, wall.Out, StoreArchRing(wall, along, 19.2f, 19.9f, 0.34f, 0.34f, 0.03f, m.Far ? 2 : 4));
            if (m.Far) return;
            StoreRing(m, wall, along, 19.9f, 0.34f, 0.34f, 0.18f, 0.07f, 4);
            StoreLedge(m, wall, Brownstone, along - 0.44f, along + 0.44f, 19.05f, 19.2f, 0.14f);
        }

        /// A street-storey window behind its iron grille.
        static void StoreGrille(Maker m, Wall wall, float along)
        {
            StoreQuad(m, wall, Dark, along, 2.1f, 0.9f, 2.3f, 0.03f);
            if (m.Far) return;
            foreach (var x in new[] { -0.3f, 0, 0.3f }) StoreQuad(m, wall, Metal, along + x, 2, 0.055f, 2.5f, 0.15f);
            foreach (var y in new[] { 2.25f, 3.2f, 4.15f }) StoreQuad(m, wall, Metal, along, y, 1.05f, 0.07f, 0.16f);
            StoreLedge(m, wall, Stone, along - 0.6f, along + 0.6f, 1.85f, 2.08f, 0.14f);
        }

        /// The great arched windows near the avenue, barred from sill to crown.
        static void StoreArched(Maker m, Wall wall, float along)
        {
            const float half = 1.35f, spring = 3.6f, rise = 1.25f;
            m.Panel(Dark, wall.Out, StoreArchRing(wall, along, 1.5f, spring, half, rise, 0.03f, m.Far ? 3 : 10));
            if (m.Far) return;
            StoreRing(m, wall, along, spring, half, rise, 0.4f, 0.07f, 10);
            for (var x = -1f; x <= 1; x += 0.4f) StoreQuad(m, wall, Metal, along + x, 1.5f, 0.06f, spring - 1.5f + rise * Mathf.Sqrt(1 - x * x / (half * half)), 0.1f);
            foreach (var y in new[] { 1.65f, 2.7f, 3.6f }) StoreQuad(m, wall, Metal, along, y, half * 2, 0.08f, 0.11f);
            StoreLedge(m, wall, Stone, along - half - 0.25f, along + half + 0.25f, 1.25f, 1.5f, 0.18f);
        }

        static void StoreEntrance(Maker m, Wall wall, float along, float width)
        {
            StoreQuad(m, wall, Dark, along, 0, width + 0.3f, 5.2f, 0.16f);
            StoreQuad(m, wall, Glass, along, 0.1f, width, 4.9f, 0.17f);
            if (m.Far) return;
            for (var i = 0; i <= 4; i++) StoreQuad(m, wall, Dark, along - width / 2 + width * i / 4, 0.1f, 0.08f, 4.9f, 0.19f);
            StoreQuad(m, wall, Dark, along, 2.9f, width, 0.14f, 0.19f);
            m.Block(wall, Dark, along, 3.6f, width + 0.8f, 0.16f, 0.9f);
        }

        /// A run of bays of small windows, some with a new pane beside them.
        static void StoreBays(Maker m, Wall wall, float from, float to, float pitch, bool renewed, bool grilles = true)
        {
            var count = Mathf.Max(1, Mathf.RoundToInt((to - from) / pitch));
            var bay = (to - from) / count;
            for (var i = 0; i < count; i++)
            {
                var along = from + bay * (i + 0.5f);
                if (m.Far && i % 3 != 1) continue;
                for (var floor = 0; floor < StoreSills.Length; floor += m.Far ? 2 : 1)
                {
                    StoreSmall(m, wall, along + (renewed ? 0.45f : 0), StoreSills[floor]);
                    if (renewed && (i + floor * 2) % 5 != 4) StoreNew(m, wall, along - 0.55f, StoreSills[floor] - 0.8f);
                }
                if (m.Far) continue;
                StoreAttic(m, wall, along);
                if (grilles) StoreGrille(m, wall, along);
            }
        }

        // ---- The avenue end: its tower, turret and arcade ----

        static void StoreEnd(Maker m, Wall end)
        {
            // The outline's end runs from the railway corner to the Vassar Street one.
            var corner = end.P(end.Length, 0) + end.Out * 0.2f - end.Along * -1.8f;
            var west = V(-0.933f, 0, 0.359f);
            var tower = StoreTurret(m, corner, corner + west * 5.6f, end.Along * -5.6f, 27.8f);
            foreach (var wall in tower)
                foreach (var at in new[] { 0.3f, 0.7f })
                {
                    var along = wall.Length * at;
                    var street = Vector3.Dot(wall.Out, end.Out) > 0.7f || wall.Out.z < -0.7f;
                    for (var y = street ? 8.4f : 23.4f; y < 25; y += 3)
                    {
                        m.Panel(Dark, wall.Out, StoreArchRing(wall, along, y, y + 0.95f, 0.36f, 0.36f, 0.03f, m.Far ? 2 : 4));
                        if (m.Far) continue;
                        StoreRing(m, wall, along, y + 0.95f, 0.36f, 0.36f, 0.18f, 0.07f, 4);
                        StoreLedge(m, wall, Brownstone, along - 0.46f, along + 0.46f, y - 0.16f, y, 0.14f);
                    }
                }

            var rail = V(-0.943f, 0, 0.334f);
            var other = end.P(0, 0) + end.Out * 0.18f - end.Along * 0.15f;
            var turret = StoreTurret(m, other + end.Along * 4, other + end.Along * 4 + rail * 4.2f, end.Along * -4, 25);
            foreach (var wall in turret)
            {
                if (Vector3.Dot(wall.Out, end.Out) < 0.7f && wall.Out.z < 0.7f) continue;
                foreach (var at in new[] { -1f, 0, 1 })
                    foreach (var sill in StoreSills)
                        StoreSmall(m, wall, wall.Length / 2 + at, sill, 0.6f);
                foreach (var at in new[] { -0.9f, 0, 0.9f }) StoreOculus(m, wall, wall.Length / 2 + at, 20.4f);
            }

            foreach (var at in new[] { 5.9f, 8.75f, 11.6f })
                foreach (var sill in StoreSills)
                    foreach (var side in new[] { -0.55f, 0.55f })
                        StoreSmall(m, end, at + side, sill);
            for (var i = 0; i < 8; i++) StoreOculus(m, end, 4.65f + i * 1.15f, 20.3f);

            StoreArcade(m, end);
        }

        static void StoreOculus(Maker m, Wall wall, float along, float up)
        {
            var steps = m.Far ? 5 : 10;
            Vector3 P(int i, float r, float proud) => wall.P(along + Mathf.Cos(i * Mathf.PI * 2 / steps) * r, up + Mathf.Sin(i * Mathf.PI * 2 / steps) * r, proud);
            m.Panel(Dark, wall.Out, Enumerable.Range(0, steps).Select(i => P(i, 0.4f, 0.03f)).ToArray());
            if (m.Far) return;
            for (var i = 0; i < steps; i++) m.Panel(Brownstone, wall.Out, P(i, 0.4f, 0.08f), P(i, 0.56f, 0.08f), P(i + 1, 0.56f, 0.08f), P(i + 1, 0.4f, 0.08f));
        }

        /// A square turret from the ground up, on a plan leaning with the building; its four faces.
        static Wall[] StoreTurret(Maker m, Vector3 corner, Vector3 inner, Vector3 across, float top)
        {
            var ring = new[] { corner, inner, inner + across, corner + across };
            var middle = (ring[0] + ring[2]) / 2;
            var walls = Enumerable.Range(0, 4).Select(i =>
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                var outward = Vector3.Cross(Vector3.up, b - a).normalized;
                if (Vector3.Dot(outward, (a + b) / 2 - middle) < 0) outward = -outward;
                return new Wall(a, b, outward);
            }).ToArray();
            foreach (var wall in walls)
            {
                m.Face(wall, Brick, 0, wall.Length, 0, top - 0.6f);
                StoreCourses(m, wall, 0, wall.Length);
                StoreParapet(m, wall, 0, wall.Length, top);
            }
            m.Panel(Metal, Vector3.up, ring.Select(p => p + Vector3.up * (top - 0.8f)).ToArray());
            foreach (var wall in walls.Where(w => w.Out.z < -0.7f))
            {
                m.Panel(Dark, wall.Out, StoreArchRing(wall, wall.Length / 2, 0.1f, 3.7f, 1.5f, 1.5f, 0.16f, m.Far ? 3 : 10));
                if (!m.Far) StoreRing(m, wall, wall.Length / 2, 3.7f, 1.5f, 1.5f, 0.45f, 0.2f, 10);
            }
            return walls;
        }

        /// Four great arches standing out from the avenue end, under a little battlemented cornice.
        static void StoreArcade(Maker m, Wall end)
        {
            const float Out = 0.8f, Pier = 0.95f, Spring = 3.8f, Head = 6.5f;
            var half = (end.Length - Pier * 5) / 8;
            var steps = m.Far ? 4 : 12;
            for (var i = 0; i <= 4; i++)
            {
                var from = i * (Pier + half * 2);
                m.Face(end, Brick, from, from + Pier, 0, Head, Out);
                StoreLedge(m, end, Stone, from - 0.08f, from + Pier + 0.08f, 0, 0.95f, Out + 0.12f);
                foreach (var (x, way) in new[] { (from, -1f), (from + Pier, 1f) })
                {
                    if (x < 0.1f || x > end.Length - 0.1f) continue;
                    m.Panel(Brick, end.Along * way, end.P(x, 0, 0.2f), end.P(x, 0, Out), end.P(x, Spring, Out), end.P(x, Spring, 0.2f));
                }
            }
            foreach (var x in new[] { 0, end.Length })
                m.Panel(Brick, end.Along * (x > 0 ? 1 : -1), end.P(x, 0), end.P(x, 0, Out), end.P(x, Head, Out), end.P(x, Head));

            for (var i = 0; i < 4; i++)
            {
                var middle = Pier + half + i * (Pier + half * 2);
                for (var step = 0; step < steps; step++)
                {
                    float a = step * Mathf.PI / steps, b = (step + 1) * Mathf.PI / steps;
                    float xa = middle - Mathf.Cos(a) * half, xb = middle - Mathf.Cos(b) * half, ya = Spring + Mathf.Sin(a) * half, yb = Spring + Mathf.Sin(b) * half;
                    m.Panel(Brick, end.Out, end.P(xa, ya, Out), end.P(xb, yb, Out), end.P(xb, Head, Out), end.P(xa, Head, Out));
                    var inward = end.Along * Mathf.Cos((a + b) / 2) + Vector3.down * Mathf.Sin((a + b) / 2);
                    m.Panel(Brick, inward, end.P(xa, ya, Out), end.P(xb, yb, Out), end.P(xb, yb, 0.2f), end.P(xa, ya, 0.2f));
                }
                if (!m.Far) StoreRing(m, end, middle, Spring, half, half, 0.4f, Out + 0.03f, 12);

                var back = m.Far ? 0.3f : 0.28f;
                if (i == 0)
                {
                    m.Panel(Brick, end.Out, StoreArchRing(end, middle, 0, Spring, half, half, back, steps));
                    foreach (var x in new[] { -0.8f, 0, 0.8f }) StoreQuad(m, end, Dark, middle + x, 2.6f, 0.55f, 1.6f, back + 0.02f);
                    continue;
                }
                m.Panel(i == 3 ? Dark : Glass, end.Out, StoreArchRing(end, middle, 0, Spring, half, half, back, steps));
                if (m.Far || i == 3) continue;
                foreach (var x in new[] { -0.5f, 0, 0.5f }) StoreQuad(m, end, Dark, middle + x * half * 1.4f, 0, 0.08f, Spring + half * 0.7f, back + 0.02f);
                StoreQuad(m, end, Dark, middle, Spring - 0.4f, half * 2, 0.16f, back + 0.03f);
                foreach (var way in new[] { -1f, 1f })
                    m.Panel(Dark, end.Out, end.P(middle - way * half * 0.8f, 0, back + 0.04f), end.P(middle - way * half * 0.8f + 0.18f, 0, back + 0.04f),
                        end.P(middle + way * 0.15f + 0.18f, Spring - 0.4f, back + 0.04f), end.P(middle + way * 0.15f, Spring - 0.4f, back + 0.04f));
            }

            StoreLedge(m, end, Brick, -0.1f, end.Length + 0.1f, Head, Head + 0.6f, Out + 0.2f);
            m.Face(end, Brownstone, 0, end.Length, Head + 0.6f, Head + 0.75f, Out);
            m.Panel(Brick, Vector3.up, end.P(0, Head + 0.6f), end.P(end.Length, Head + 0.6f), end.P(end.Length, Head + 0.6f, Out), end.P(0, Head + 0.6f, Out));
            if (m.Far) return;
            for (var at = 0.4f; at < end.Length - 0.2f; at += 0.9f)
                m.Block(end, Brick, at, Head + 0.9f, 0.45f, 0.4f, 0.25f, Out - 0.2f);
        }

        // ---- Vassar Street ----

        static void StoreVassar(Maker m, Wall[] walls)
        {
            var near = walls[10];
            StoreBays(m, near, 1.8f, near.Length, 2.75f, true, false);
            StoreArched(m, near, 3.4f);
            StoreArched(m, near, 7.5f);
            StoreGrille(m, near, 11);
            StoreGrille(m, near, 12.9f);
            StoreEntrance(m, near, 16.3f, 2.8f);

            StoreBays(m, walls[12], 0.2f, walls[12].Length - 0.2f, 3, false, false);

            var middle = walls[14];
            StoreBays(m, middle, 0.8f, 17, 3.6f, false);
            StoreBays(m, middle, 17, middle.Length - 0.5f, 3, true);

            var third = walls[16];
            StoreBays(m, third, 0.5f, 8, 3, true);
            StoreEntrance(m, third, 10, 2.2f);
            StoreBays(m, third, 12, third.Length - 0.4f, 3.2f, false);

            StoreBays(m, walls[18], 0.6f, walls[18].Length - 0.8f, 3.5f, false);
        }

        // ---- The railway side: brick bays between sheer slabs of new glass ----

        static void StoreRail(Maker m, Wall[] walls)
        {
            // Wall 5 runs toward the avenue and ends behind the turret.
            var near = walls[5];
            StoreGlass(m, near, 1, 11);
            StoreBays(m, near, 11, 18.5f, 2.5f, false);
            StoreGlass(m, near, 18.5f, 31);
            StoreBays(m, near, 31, near.Length - 4.4f, 1.9f, true);

            var recess = walls[3];
            StoreBays(m, recess, 0.5f, 4.5f, 2, false);
            StoreGlass(m, recess, 5, 15);
            StoreBays(m, recess, 15, recess.Length - 0.4f, 2, false);
            m.Block(recess, Brick, 2.5f, 23.2f, 1.7f, 5, 1.3f, -1.6f);
            m.Block(recess, Stone, 2.5f, 25.75f, 1.9f, 0.25f, 1.5f, -1.7f);

            var far_ = walls[1];
            StoreBays(m, far_, 1, 29, 3.5f, false);
            StoreGlass(m, far_, 30, far_.Length - 2);
        }

        static void StoreGlass(Maker m, Wall wall, float from, float to)
        {
            const float Out = 0.55f, Foot = 1, Head = 22.3f;
            m.Face(wall, Gilt, from, to, Foot, Head, Out);
            m.Panel(Dark, Vector3.up, wall.P(from, Head, -0.4f), wall.P(to, Head, -0.4f), wall.P(to, Head, Out), wall.P(from, Head, Out));
            if (m.Far) return;
            foreach (var (x, way) in new[] { (from, -1f), (to, 1f) })
                m.Panel(Dark, wall.Along * way, wall.P(x, Foot), wall.P(x, Foot, Out), wall.P(x, Head, Out), wall.P(x, Head));
            m.Panel(Dark, Vector3.down, wall.P(from, Foot), wall.P(to, Foot), wall.P(to, Foot, Out), wall.P(from, Foot, Out));
            var panes = Mathf.Max(1, Mathf.RoundToInt((to - from) / 1.6f));
            for (var i = 0; i <= panes; i++)
                StoreQuad(m, wall, Dark, Mathf.Lerp(from + 0.04f, to - 0.04f, i / (float)panes), Foot, 0.08f, Head - Foot, Out + 0.02f);
            for (var y = Foot; y < Head; y += 3.04f)
                m.Face(wall, Dark, from, to, y, y + 0.09f, Out + 0.03f);
        }
    }
}
