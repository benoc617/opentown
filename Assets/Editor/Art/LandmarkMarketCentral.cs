using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    public static partial class LandmarkArt
    {
        // Heights are real metres. The white slab's floors run on down the strip to the street; the brick
        // slab's sit out of step with them, as in the photographs.
        static readonly float[] MarketWhiteRows = Enumerable.Range(0, 12).Select(i => 55.6f - i * 2.95f).ToArray();
        static readonly float[] MarketStripRows = Enumerable.Range(12, 5).Select(i => 55.6f - i * 2.95f).ToArray();
        static readonly float[] MarketBrickRows = Enumerable.Range(0, 12).Select(i => 58.2f - i * 3f).ToArray();
        static readonly float[] MarketPodiumRows = { 9.6f, 13f, 16.4f, 19.8f };
        static readonly float[] MarketBackRows = Enumerable.Range(0, 6).Select(i => 5.9f + i * 2.95f).ToArray();

        /// Massachusetts Avenue is the -X side, and the tower's north-west end is +Z.
        static void MarketCentral(Maker m, Vector2[] outline)
        {
            const float Podium = 22f, BrickTop = 60.8f, CrownFoot = 57.4f, Top = 63.1f;
            var front = outline.Min(p => p.x);
            var north = outline.Max(p => p.y);
            // The tower's white face, the brick slab standing a little forward of it, and its back.
            var (white, brick, back) = (front + 1f, front + 0.7f, -2f);
            const float South = -2f, Split = 17.4f, Step = 22.8f, Middle = -10f, Strip = 4.5f;
            var rear = outline[3].x;

            static Wall Front(float x, float left, float right) => new(V(x, 0, left), V(x, 0, right), Vector3.left);
            static Wall Back(float x, float left, float right) => new(V(x, 0, left), V(x, 0, right), Vector3.right);
            static Wall South_(float z, float left, float right) => new(V(left, 0, z), V(right, 0, z), Vector3.back);
            static Wall North_(float z, float left, float right) => new(V(left, 0, z), V(right, 0, z), Vector3.forward);

            // ---- The brick podium on the avenue ----
            var podium = Front(front, north, Strip);
            var eleven = new (float, float)[] { (.078f, .076f), (.146f, .036f), (.243f, .072f), (.392f, .072f), (.46f, .036f), (.552f, .072f), (.617f, .036f), (.716f, .072f), (.783f, .036f), (.857f, .036f), (.925f, .072f) };
            MarketGrid(m, podium, Brick, 7.4f, Podium, eleven, MarketPodiumRows, 2.2f, Sash);
            foreach (var at in new[] { .328f, .66f }) MarketFluted(m, podium, podium.Length * at, 0.9f, MarketPodiumRows, 2.2f);
            MarketShops(m, podium, new[] { 0f, .04f, .28f, .323f, .476f, .52f, .803f, .843f, .96f, 1f });
            var podiumSide = North_(north, back, front);
            MarketGrid(m, podiumSide, Brick, 0, Podium, MarketEven(5), MarketPodiumRows, 2.2f, Sash);
            m.Face(South_(Strip, front, white), Brick, 0, white - front, 0, Podium);
            MarketRoof(m, Trim, Podium - 0.3f, front, white, Strip, north);

            // ---- The tower: the brick slab at the north-west ----
            var slab = Front(brick, north, Split);
            var four = new (float, float)[] { (.14f, .25f), (.43f, .14f), (.69f, .145f), (.86f, .11f) };
            MarketGrid(m, slab, Brick, Podium, BrickTop, four, MarketBrickRows, 1.75f, Sash);
            var slabSide = North_(north, back, brick);
            MarketGrid(m, slabSide, Brick, Podium, BrickTop, MarketEven(4), MarketBrickRows, 1.75f, Sash);
            var slabBack = Back(back, Step, north);
            MarketGrid(m, slabBack, Brick, Podium, BrickTop, new (float, float)[] { (.24f, .26f), (.7f, .4f) }, MarketBrickRows, 1.75f, Sash);
            m.Face(South_(Split, brick, Middle), Brick, 0, Middle - brick, Podium, BrickTop);
            m.Face(Back(Middle, Split, Step), Brick, 0, Step - Split, CrownFoot, BrickTop);
            m.Face(South_(Step, Middle, back), Brick, 0, back - Middle, CrownFoot, BrickTop);
            MarketRoof(m, Trim, BrickTop - 0.5f, brick, Middle, Split, north);
            MarketRoof(m, Trim, BrickTop - 0.5f, Middle, back, Step, north);
            if (!m.Far)
            {
                // Grey stone between floors in patches, and one pair of windows in a frame of its own.
                foreach (var row in new[] { 0, 1, 2, 5, 6, 10, 11 })
                foreach (var (at, width) in four.Take(row > 9 ? 4 : 2))
                    m.Block(slab, Paint, slab.Length * at, MarketBrickRows[row] - 1.5f, slab.Length * width, 1.1f, 0.1f, 0.22f);
                var boxed = MarketBrickRows[8];
                foreach (var up in new[] { boxed - 1.15f, boxed + 1.15f }) m.Block(slab, Paint, slab.Length * .26f, up, slab.Length * .52f, 0.35f, 0.55f);
                foreach (var at in new[] { 0.1f, slab.Length * .34f, slab.Length * .52f }) m.Block(slab, Paint, at, boxed, 0.25f, 2.3f, 0.5f);
            }

            // ---- The white slab ----
            var face = Front(white, Split, South);
            var eight = new (float, float)[] { (.087f, .083f), (.226f, .083f), (.353f, .083f), (.482f, .074f), (.579f, .04f), (.689f, .074f), (.802f, .062f), (.93f, .115f) };
            MarketGrid(m, face, White, Podium, CrownFoot, eight, MarketWhiteRows, 1.75f, Dark);
            var side = South_(South, white, back);
            var six = new (float, float)[] { (.09f, .13f), (.27f, .08f), (.43f, .08f), (.58f, .045f), (.73f, .08f), (.91f, .13f) };
            MarketGrid(m, side, White, 0, CrownFoot, six, MarketWhiteRows.Concat(MarketStripRows).ToArray(), 1.75f, Dark);
            var behind = Back(back, South, Step);
            MarketGrid(m, behind, White, Podium, CrownFoot, MarketEven(8), MarketWhiteRows, 1.75f, Dark);
            var strip = Front(white, Strip, South);
            MarketGrid(m, strip, White, 7.4f, Podium, new (float, float)[] { (.17f, .2f), (.48f, .2f), (.82f, .26f) }, MarketStripRows, 1.75f, Dark);
            MarketEntrance(m, strip);
            MarketDarkFrame(m, side, side.Length * .58f, side.Length * .985f, MarketWhiteRows[2]);
            MarketDarkFrame(m, behind, behind.Length * .01f, behind.Length * .36f, MarketWhiteRows[2]);

            // The crown: a tall screen of fine ribs round the white slab's roof.
            foreach (var wall in new[] { face, side, behind, North_(Split, Middle, white), Back(Middle, Step, Split), North_(Step, back, Middle) })
                MarketCrown(m, wall, CrownFoot, Top);
            MarketRoof(m, Trim, CrownFoot, white, back, South, Split);
            MarketRoof(m, Trim, CrownFoot, Middle, back, Split, Step);
            foreach (var (x, z, w, d) in new[] { (-14f, 3f, 5f, 4f), (-7f, 9f, 6f, 7f), (-12f, 13f, 3f, 3f), (-6f, 18f, 3f, 4f) })
                m.Shape.Box(V(x, CrownFoot + 1.4f, z), V(w, 2.8f, d), 0, Metal, 0);

            // ---- The glass lounge wrapping the south corner, and the glazed floor at the back ----
            MarketLounge(m, Front(white, 6f, South - 0.9f), 0.9f);
            MarketLounge(m, South_(South, white, -9f), 0.9f);
            MarketLounge(m, Back(back, 6f, Step - 0.5f), 0.6f);

            // ---- The seven-storey block behind, and the south-east wing with its terrace ----
            const float Wing = -8f, WingFront = -13f;
            var behindLow = Back(rear, Wing, outline[3].y);
            MarketGrid(m, behindLow, Brick, 4.5f, Podium, MarketEven(10), MarketBackRows, 1.85f, Sash);
            MarketRearDoors(m, behindLow);
            MarketGrid(m, North_(outline[3].y, rear, back), Brick, 0, Podium, MarketEven(1), MarketBackRows, 1.85f, Sash);
            MarketRoof(m, Trim, Podium - 0.3f, back, rear, Wing, outline[3].y);
            MarketGrid(m, Back(back, outline[3].y, north), Brick, 0, Podium, MarketEven(2), MarketBackRows, 1.85f, Sash);

            var wingSouth = South_(Wing, WingFront, rear);
            MarketGrid(m, wingSouth, Brick, 7.4f, Podium, MarketEven(6), MarketPodiumRows, 2.2f, Sash);
            MarketShops(m, wingSouth, new[] { 0f, .05f, .32f, .37f, .63f, .68f, .95f, 1f });
            var wingFront = Front(WingFront, South, Wing);
            MarketGrid(m, wingFront, Brick, 7.4f, Podium, new (float, float)[] { (.31f, .22f), (.58f, .11f), (.81f, .2f) }, MarketPodiumRows, 2.2f, Sash);
            MarketFluted(m, wingFront, wingFront.Length * .11f, 0.75f, MarketPodiumRows, 2.2f);
            MarketShops(m, wingFront, new[] { 0f, .08f, .92f, 1f });
            MarketRoof(m, Leaf, Podium - 0.2f, WingFront, back, Wing, South);
            MarketRoof(m, Trim, Podium - 0.3f, back, rear, Wing, South);
            MarketTerrace(m, WingFront, rear, Wing, South, Podium);

            MarketCanopy(m, new[] { V(WingFront, 7.6f, Wing), V(rear, 7.6f, Wing), V(-12.5f, 7.6f, -13.5f) });
            MarketEast(m, outline);
        }

        static (float, float)[] MarketEven(int count) => Enumerable.Range(0, count).Select(i => ((i + 0.5f) / count, 0.56f / count)).ToArray();

        /// A wall with its windows left open in it, so that each sits in a deep reveal. Columns are the
        /// middle and width of each as a share of the wall; rows are the heights of their middles.
        static void MarketGrid(Maker m, Wall wall, ArtSlot skin, float low, float high, (float at, float width)[] columns, float[] rows, float tall, ArtSlot frame)
        {
            const float Depth = 0.22f;
            var holes = columns.Select(c => (from: wall.Length * (c.at - c.width / 2), to: wall.Length * (c.at + c.width / 2))).ToArray();
            var levels = rows.Where(r => r - tall / 2 > low && r + tall / 2 < high).OrderBy(r => r).ToArray();
            if (m.Far)
            {
                m.Face(wall, skin, 0, wall.Length, low, high);
                foreach (var row in levels)
                foreach (var (from, to) in holes)
                    m.Face(wall, Glass, from, to, row - tall / 2, row + tall / 2, 0.06f);
                return;
            }
            m.Face(wall, Glass, 0, wall.Length, low, high, 0.02f);
            // Only the start is carried round the corner: the wall before this one ends there.
            void Fill(float from, float to, float bottom, float top, float depth)
            {
                if (from <= 0.01f) from = -Depth + 0.02f;
                if (to - from > 0.02f && top - bottom > 0.02f) m.Block(wall, skin, (from + to) / 2, (bottom + top) / 2, to - from, top - bottom, depth);
            }
            var foot = low;
            foreach (var row in levels)
            {
                Fill(0, wall.Length, foot, row - tall / 2, Depth);
                foot = row + tall / 2;
            }
            Fill(0, wall.Length, foot, high, Depth);
            var edge = 0f;
            foreach (var (from, to) in holes)
            {
                Fill(edge, from, low, high, Depth - 0.015f);
                edge = to;
            }
            Fill(edge, wall.Length, low, high, Depth - 0.015f);
            foreach (var row in levels)
            foreach (var (from, to) in holes)
            {
                var (middle, width) = ((from + to) / 2, to - from);
                // Frames and bars are flat: there are hundreds of windows.
                float sill = row - tall / 2, head = row + tall / 2;
                if (frame == Sash)
                {
                    foreach (var up in new[] { sill, head - 0.1f }) m.Face(wall, frame, from, to, up, up + 0.1f, 0.07f);
                    foreach (var at in new[] { from, to - 0.1f }) m.Face(wall, frame, at, at + 0.1f, sill, head, 0.075f);
                }
                if (width < 0.9f) continue;
                var bar = middle + width * 0.08f;
                m.Face(wall, frame, bar - 0.04f, bar + 0.04f, sill, head, 0.08f);
                m.Face(wall, frame, bar, to, row - tall * 0.18f, row - tall * 0.18f + 0.07f, 0.085f);
            }
        }

        static void MarketFluted(Maker m, Wall wall, float along, float width, float[] rows, float tall)
        {
            if (m.Far) return;
            foreach (var row in rows)
            {
                m.Block(wall, Paint, along, row, width, tall, 0.26f);
                for (var i = -1; i <= 1; i++) m.Block(wall, Paint, along + i * width * 0.3f, row, width * 0.14f, tall, 0.34f);
            }
        }

        /// The double-height base: brick piers in pairs of shares, and black shopfronts between them with a
        /// blank sign band and a thin canopy.
        static void MarketShops(Maker m, Wall wall, float[] piers)
        {
            for (var i = 0; i + 1 < piers.Length; i += 2)
            {
                float from = wall.Length * piers[i], to = wall.Length * piers[i + 1];
                m.Block(wall, Brick, (from + to) / 2, 3.7f, to - from, 7.4f, 0.34f);
            }
            m.Block(wall, Brick, wall.Length / 2, 7.15f, wall.Length, 0.5f, 0.3f);
            for (var i = 1; i + 1 < piers.Length; i += 2)
            {
                float from = wall.Length * piers[i], to = wall.Length * piers[i + 1];
                var (middle, width) = ((from + to) / 2, to - from);
                m.Face(wall, Glass, from, to, 0, 6.9f, 0.05f);
                m.Block(wall, Dark, middle, 3.85f, width, 0.9f, 0.22f);
                m.Block(wall, Dark, middle, 3.25f, width - 0.1f, 0.12f, 0.9f);
                m.Block(wall, Dark, middle, 4.8f, width, 0.5f, 0.14f);
                if (m.Far) continue;
                var panes = Mathf.Max(2, Mathf.RoundToInt(width / 1.1f));
                for (var pane = 0; pane <= panes; pane++)
                {
                    var at = from + width * pane / panes;
                    m.Block(wall, Dark, at, 1.6f, 0.09f, 3.2f, 0.16f);
                    m.Block(wall, Dark, at, 5.9f, 0.09f, 2f, 0.16f);
                }
                foreach (var up in new[] { 0.15f, 2.5f, 6.85f }) m.Block(wall, Dark, middle, up, width, 0.12f, 0.16f);
            }
        }

        /// Under the white strip: pale piers, a glazed way in and its canopy.
        static void MarketEntrance(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Face(wall, Glass, 0, length, 0, 6.9f, 0.03f);
            foreach (var at in new[] { 0.2f, length * .45f, length - 0.25f }) m.Block(wall, White, at, 3.7f, 0.5f, 7.4f, 0.3f);
            m.Block(wall, White, length / 2, 7.1f, length, 0.6f, 0.28f);
            m.Block(wall, Dark, length * .23f, 3.6f, length * .4f, 0.18f, 1.1f);
            m.Block(wall, Dark, length * .72f, 3.9f, length * .5f, 0.8f, 0.2f);
            if (m.Far) return;
            for (var at = 0.7f; at < length - 0.4f; at += 0.9f) m.Block(wall, Dark, at, 3.4f, 0.07f, 6.8f, 0.1f);
            m.Block(wall, Dark, length / 2, 5.1f, length, 0.12f, 0.12f);
        }

        static void MarketRearDoors(Maker m, Wall wall)
        {
            var length = wall.Length;
            m.Face(wall, Brick, 0, length, 0, 4.5f, 0.2f);
            // The pale-framed way in, and the shop beside it.
            var door = length * .41f;
            m.Face(wall, Glass, door - 1.7f, door + 1.7f, 0, 3.6f, 0.23f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, White, door + side * 1.95f, 2.15f, 0.55f, 4.3f, 0.7f);
            m.Block(wall, White, door, 4.15f, 4.45f, 0.55f, 0.7f);
            var shop = length * .64f;
            m.Face(wall, Glass, shop - 3.2f, shop + 3.2f, 0, 3.2f, 0.23f);
            m.Block(wall, Dark, shop, 3.65f, 6.6f, 0.9f, 0.35f);
            if (m.Far) return;
            for (var i = -3; i <= 3; i++) m.Block(wall, Dark, shop + i * 1.06f, 1.6f, 0.08f, 3.2f, 0.3f);
            for (var i = -1; i <= 1; i++) m.Block(wall, Dark, door + i * 0.95f, 1.5f, 0.09f, 3f, 0.3f);
            m.Block(wall, Dark, door, 3.05f, 3.4f, 0.14f, 0.5f);
        }

        static void MarketDarkFrame(Maker m, Wall wall, float from, float to, float row)
        {
            var middle = (from + to) / 2;
            foreach (var up in new[] { row - 1.2f, row + 1.2f }) m.Block(wall, Accent, middle, up, to - from, 0.4f, 0.5f);
            foreach (var at in new[] { from, to }) m.Block(wall, Accent, at, row, 0.35f, 2.8f, 0.48f);
        }

        static void MarketCrown(Maker m, Wall wall, float foot, float top)
        {
            m.Face(wall, White, 0, wall.Length, foot, top, 0.1f);
            if (m.Far) return;
            m.Block(wall, White, wall.Length / 2, foot + 0.15f, wall.Length, 0.3f, 0.34f);
            for (var at = 0.25f; at < wall.Length; at += 0.42f) m.Block(wall, White, at, (foot + top) / 2, 0.16f, top - foot, 0.1f, 0.1f);
            var posts = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 3.2f));
            for (var i = 0; i <= posts; i++) m.Block(wall, White, wall.Length * i / posts, (foot + top) / 2, 0.22f, top - foot, 0.24f, 0.1f);
        }

        /// The projecting room in its dark metal frame, along a wall and so far out from it.
        static void MarketLounge(Maker m, Wall wall, float out_)
        {
            var (length, middle) = (wall.Length, wall.Length / 2);
            m.Face(wall, Glass, 0, length, 22f, 25.4f, out_);
            foreach (var up in new[] { 21.8f, 25.55f }) m.Block(wall, Accent, middle, up, length, 0.5f, out_ + 0.15f);
            foreach (var at in new[] { 0.12f, length - 0.12f }) m.Block(wall, Accent, at, 23.7f, 0.24f, 3.6f, out_ + 0.1f);
            if (m.Far) return;
            for (var at = 1.15f; at < length - 0.5f; at += 1.15f) m.Block(wall, Accent, at, 23.7f, 0.08f, 3.4f, 0.1f, out_);
        }

        static void MarketRoof(Maker m, ArtSlot slot, float up, float x0, float x1, float z0, float z1) =>
            m.Panel(slot, Vector3.up, V(x0, up, z0), V(x1, up, z0), V(x1, up, z1), V(x0, up, z1));

        /// Thin railing round the wing's roof, and the slatted timber pergola on it.
        static void MarketTerrace(Maker m, float x0, float x1, float z0, float z1, float roof)
        {
            var corners = new[] { V(x0, roof + 1.1f, z1), V(x0, roof + 1.1f, z0), V(x1, roof + 1.1f, z0), V(x1, roof + 1.1f, z1) };
            m.Shape.Tube(0.05f, Dark, 4, corners);
            for (var side = 0; side < 3 && !m.Far; side++)
            {
                var length = Vector3.Distance(corners[side], corners[side + 1]);
                for (var at = 0f; at <= length; at += 1.2f)
                {
                    var post = Vector3.MoveTowards(corners[side], corners[side + 1], at);
                    m.Shape.Box(post - Vector3.up * 0.55f, V(0.07f, 1.1f, 0.07f), 0, Dark, 0);
                }
            }
            float left = x0 + 1.5f, right = x1 - 5, near = z0 + 0.8f, far = z1 - 0.8f;
            foreach (var x in new[] { left, (left + right) / 2, right })
            {
                foreach (var z in new[] { near, far }) m.Shape.Box(V(x, roof + 1.5f, z), V(0.18f, 3f, 0.18f), 0, Dark, 0);
                m.Shape.Box(V(x, roof + 3.05f, (near + far) / 2), V(0.2f, 0.18f, far - near + 1.4f), 0, ArtSlot.Door, 0);
            }
            for (var x = left - 0.5f; x <= right + 0.5f; x += m.Far ? 2.2f : 0.6f)
                m.Shape.Box(V(x, roof + 3.25f, (near + far) / 2), V(m.Far ? 0.6f : 0.16f, 0.14f, far - near + 1.8f), 0, ArtSlot.Door, 0);
        }

        /// The glass canopy over the way between the two buildings.
        static void MarketCanopy(Maker m, Vector3[] ring)
        {
            m.Panel(Glass, Vector3.up, ring);
            m.Panel(Glass, Vector3.down, ring);
            m.Shape.Tube(0.14f, Metal, 4, ring[0], ring[1], ring[2], ring[0]);
            if (!m.Far)
                for (var i = 1; i < 6; i++) m.Shape.Tube(0.07f, Metal, 4, Vector3.Lerp(ring[0], ring[1], i / 6f), Vector3.Lerp(ring[0], ring[2], i / 6f));
            var post = ring[2] + Vector3.right * 0.6f + Vector3.forward * 0.4f;
            m.Shape.Box(V(post.x, post.y / 2, post.z), V(0.25f, post.y, 0.25f), 0, Metal, 0);
        }

        /// The separate seven-storey building on Columbia Street, in orange-brown and white panels.
        static void MarketEast(Maker m, Vector2[] outline)
        {
            const float Eave = 23f;
            var inner = new Vector2(-12.5f, -13.5f);
            var ring = new[] { outline[5], outline[6], outline[7], outline[8], outline[9], outline[10], inner };
            var rows = Enumerable.Range(0, 6).Select(i => 5.8f + i * 3f).ToArray();
            var count = 0;
            foreach (var wall in Maker.Round(ring))
            {
                var parts = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 5.5f));
                for (var i = 0; i < parts; i++)
                {
                    // Walls here go round the other way from the tower's, so each is turned to read left to right.
                    var a = wall.P(wall.Length * i / parts, 0);
                    var b = wall.P(wall.Length * (i + 1) / parts, 0);
                    if (Vector3.Dot(Vector3.Cross(Vector3.up, -wall.Out), b - a) < 0) (a, b) = (b, a);
                    var part = new Wall(a, b, wall.Out);
                    MarketGrid(m, part, count++ % 3 == 1 ? White : Red, 4.2f, Eave, new (float, float)[] { (.27f, .26f), (.73f, .34f) }, rows, 1.9f, Dark);
                    m.Face(part, Glass, 0, part.Length, 0, 4.2f, 0.04f);
                    m.Block(part, Dark, part.Length / 2, 3.9f, part.Length, 0.6f, 0.24f);
                    m.Block(part, White, 0.18f, 2.1f, 0.36f, 4.2f, 0.28f);
                }
            }
            MarketRoof(m, Trim, Eave - 0.3f, outline[5], outline[6], outline[7], outline[8], outline[9]);
            MarketRoof(m, Trim, Eave - 0.3f, outline[9], outline[10], inner, outline[5]);
            for (var i = 0; i < 7; i++)
                m.Shape.Box(V(9 + i * 2.8f, Eave + 0.4f, -15.2f + i * 0.35f), V(1.7f, 1.4f, 2.2f), 0, Metal, 0);
        }

        static void MarketRoof(Maker m, ArtSlot slot, float up, params Vector2[] ring) =>
            m.Panel(slot, Vector3.up, ring.Select(p => V(p.x, up, p.y)).ToArray());
    }
}
