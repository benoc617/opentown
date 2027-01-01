using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Union Baptist: white boards over a red brick ground storey with four piers at the door, black pointed
    /// windows and a square tower on the right. +X is the right of someone facing it.
    public static partial class LandmarkArt
    {
        static void NamedUnionBaptist(Maker m, Vector2[] outline)
        {
            var edge = outline[3] - outline[2];
            ChurchFrame(m, new Vector2(edge.y, -edge.x).normalized);
            const float Half = 3.95f, Near = -6.3f, Back = 6.28f, Brickwork = 3.8f, Eave = 8.6f, Ridge = 11.5f;

            var front = ChurchWall(Vector3.back, Near);
            m.Face(front, Brick, -Half, Half, 0, Brickwork);
            // The front rises past the roof: a low shoulder on the left, then the clipped gable.
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, front.Out, front.P(-Half, Brickwork), front.P(1.3f, Brickwork),
                front.P(1.3f, 11), front.P(0.55f, 11.9f), front.P(-1.5f, 11.9f), front.P(-2.4f, 10.4f), front.P(-Half, 8.4f));
            foreach (var (from, to) in new[] { (new Vector2(-Half - 0.1f, 8.35f), new Vector2(-2.4f, 10.4f)), (new Vector2(-2.4f, 10.4f), new Vector2(-1.5f, 11.9f)),
                         (new Vector2(-1.5f, 11.9f), new Vector2(0.55f, 11.9f)), (new Vector2(0.55f, 11.9f), new Vector2(1.3f, 11)) })
                ChurchRail(m, Trim, front.P(from.x, from.y, 0.06f), front.P(to.x, to.y, 0.06f), 0.18f, 0.22f);
            m.Block(front, White, -2.4f, 7.3f, 0.45f, 7, 0.3f);
            m.Block(front, Trim, -2.4f, 10.9f, 0.55f, 0.18f, 0.4f);

            ChurchLancet(m, front, -0.5f, 7.3f, 8.1f, 1.15f, Trim, 0.14f, 3, Trim, 1.25f);
            for (var i = 0; i < 5; i++) ChurchLancet(m, front, -1.7f + i * 0.55f, 4.5f, 5.35f, 0.18f, Trim, 0.08f, 0, Trim);
            ChurchLancet(m, front, -3.2f, 4.7f, 6.9f, 0.4f, Trim, 0.12f, 1, Trim);

            m.Face(front, ArtSlot.Door, -1.15f, 0.25f, 0.3f, 2.75f, 0.06f);
            m.Face(front, Dark, -1.2f, 0.3f, 2.75f, 3.45f, 0.06f);
            if (!m.Far)
            {
                m.Block(front, Dark, -0.45f, 1.5f, 0.05f, 2.4f, 0.03f, 0.06f);
                m.Block(front, Stone, -0.45f, 0.15f, 1.8f, 0.3f, 0.45f);
                m.Block(front, White, -0.45f, Brickwork + 0.05f, 3.6f, 0.22f, 0.14f);
            }
            foreach (var x in new[] { -2.25f, -1.35f, 0.45f, 1.35f })
            {
                m.Block(front, Brick, x, 2.55f, 0.36f, 5.1f, 0.35f);
                if (m.Far) continue;
                m.Block(front, Brownstone, x, 5.2f, 0.48f, 0.22f, 0.45f);
                m.Block(front, Brick, x, 5.5f, 0.22f, 0.4f, 0.2f, 0.06f);
                ChurchFill(m, front, Brownstone, x, 5.7f, 5.72f, 0.2f, 1.7f, 0.3f);
            }
            foreach (var x in new[] { -1.8f, 0.9f }) ChurchLancet(m, front, x, 1.1f, 2.3f, 0.23f, Stone, 0.1f, 1, Trim);
            m.Face(front, Stone, 2.1f, 3.1f, 2.1f, 2.6f, 0.04f);
            if (!m.Far)
            foreach (var x in new[] { -3.7f, 1.45f, 3.7f }) m.Block(front, Brick, x, Brickwork / 2, 0.4f, Brickwork, 0.24f);

            const float Left = 1.3f, Top = 14.4f, Deep = 2.65f;
            var tower = NamedGroup2Tower(m, (Left + Half) / 2, Near + Deep / 2 - 0.04f, Deep / 2, Eave - 0.4f, Top);
            NamedGroup2Boards(m, front, Left, Half, Brickwork, Eave);
            foreach (var wall in tower)
            {
                if (wall.Out.z > 0.5f || wall.Out.x < -0.5f) continue;
                var centre = wall.Length / 2;
                foreach (var at in new[] { -0.3f, 0.3f }) ChurchLancet(m, wall, centre + at, 9.4f, 11.7f, 0.24f, Trim, 0.1f, 0, Trim);
                foreach (var along in new[] { 0.18f, wall.Length - 0.18f }) m.Block(wall, White, along, 11.5f, 0.32f, 5.4f, 0.12f);
            }
            foreach (var wall in tower) m.Block(wall, Trim, wall.Length / 2, Top, wall.Length + 0.3f, 0.24f, 0.24f);
            NamedGroup2Lid(m, Slate, Top + 0.13f, Left, Half, Near, Near + Deep);
            ChurchLancet(m, front, 2.6f, 5.2f, 6.2f, 0.36f, Trim, 0.12f, 1, Trim);

            // The parking side: a row of tall windows over lower ones. The other side is against its neighbour.
            foreach (var side in new[] { -1f, 1f })
            {
                var wall = ChurchWall(Vector3.right * side, side * Half);
                m.Face(wall, Brick, Near, Back, 0, Brickwork);
                NamedGroup2Boards(m, wall, Near, Back, Brickwork, Eave);
                if (side < 0) continue;
                for (var z = -2.6f; z < 5.5f; z += 1.55f)
                {
                    ChurchLancet(m, wall, z, 4.5f, 6.9f, 0.36f, Trim, 0.1f, 1, Trim);
                    if (!m.Far) NamedGroup2Window(m, wall, z, 1.1f, 0.7f, 1.5f, Stone, Trim, 1);
                }
                ChurchLancet(m, wall, -5, 4.6f, 5.8f, 0.3f, Trim, 0.1f, 0, Trim);
            }
            var rear = ChurchWall(Vector3.forward, Back);
            m.Face(rear, Brick, -Half, Half, 0, Brickwork);
            NamedGroup2Boards(m, rear, -Half, Half, Brickwork, Eave);
            NamedGroup2BoardGable(m, rear, -Half, Half, Eave, Ridge);
            ChurchRoof(m, true, -Half - 0.25f, Half + 0.25f, Near + 0.1f, Back + 0.2f, Eave - 0.15f, Ridge);
        }
    }
}
