using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 502: a low stone-faced pavilion under a sloping glass roof, with a brick block at its north end.
    /// Accent is the glass of the roof.
    public static partial class LandmarkArt
    {
        const float GlassEave = 3.5f, GlassRidge = 5.2f, GlassDeep = 2.8f, GlassPier = 1.6f;

        static void AvenueGlassRoof(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            var length = front.Length - GlassPier;
            foreach (var wall in walls.Where(wall => !Group4Same(wall, front)))
            {
                var side = Mathf.Abs(wall.Out.z) > 0.7f;
                // Seen from outside, the front is at a south wall's right end and a north wall's left.
                var south = wall.Out.z < 0;
                float Along(float back) => south ? wall.Length - back : back;
                if (!side)
                {
                    m.Face(wall, Brick, 0, wall.Length, 0, GlassRidge);
                    continue;
                }
                m.Panel(Brick, wall.Out, wall.P(Along(0), 0), wall.P(Along(GlassDeep), 0), wall.P(Along(GlassDeep), GlassRidge), wall.P(Along(0), GlassEave));
                m.Panel(Brick, wall.Out, wall.P(Along(GlassDeep), 0), wall.P(Along(wall.Length), 0), wall.P(Along(wall.Length), GlassRidge), wall.P(Along(GlassDeep), GlassRidge));
            }
            var corners = walls.Select(wall => wall.Start).ToArray();
            var rear = front.Out * -GlassDeep;
            Vector3 P(float along, float up, float back = 0) => front.P(along, up, -back);
            m.Shape.Cap(corners.Select(c => (Vector3.Dot(c - front.Start, front.Out) > -1 ? c + rear : c) + Vector3.up * (GlassRidge - 0.3f)).ToArray(), Vector3.up, Paint);

            // The stone front.
            m.Face(front, Stone, 0, length, 0, GlassEave);
            var door = length * 0.52f;
            foreach (var (from, to) in new[] { (0.35f, door - 0.95f), (door + 0.95f, length - 0.3f) })
            {
                Group4Glazing(m, front, (from + to) / 2, 0.8f, to - from, 1.75f, Dark, 3);
                m.Block(front, Stone, (from + to) / 2, 0.72f, to - from + 0.16f, 0.16f, 0.18f);
            }
            Group4Glazing(m, front, door, 0.1f, 1.5f, 2.5f, Dark, 2, 0.8f);
            // The little bowed board over the door.
            m.Panel(White, front.Out, P(door - 0.95f, 2.7f, -0.2f), P(door + 0.95f, 2.7f, -0.2f), P(door + 0.8f, 3.05f, -0.2f), P(door + 0.3f, 3.2f, -0.2f), P(door - 0.3f, 3.2f, -0.2f), P(door - 0.8f, 3.05f, -0.2f));
            m.Block(front, Dark, door, 2.68f, 2, 0.08f, 0.26f);
            m.Block(front, Brownstone, length / 2, GlassEave, length, 0.2f, 0.3f);

            // The glass roof and its bars.
            var normal = Vector3.up * GlassDeep + front.Out * (GlassRidge - GlassEave);
            m.Panel(Accent, normal, P(0, GlassEave + 0.08f), P(length, GlassEave + 0.08f), P(length, GlassRidge, GlassDeep), P(0, GlassRidge, GlassDeep));
            var lift = normal.normalized * 0.03f;
            for (var i = 0; i <= 10 && !m.Far; i++)
            {
                var at = Mathf.Lerp(0.03f, length - 0.03f, i / 10f);
                m.Panel(Sash, normal, P(at - 0.03f, GlassEave + 0.08f) + lift, P(at + 0.03f, GlassEave + 0.08f) + lift, P(at + 0.03f, GlassRidge, GlassDeep) + lift, P(at - 0.03f, GlassRidge, GlassDeep) + lift);
            }
            m.Shape.Box(P(length / 2, GlassRidge + 0.08f, GlassDeep + 0.1f), V(length, 0.24f, 0.3f), 0, Dark, 0, front.Turn);

            // The brick block, its own front and top.
            var pier = new Wall(P(length, 0, -0.08f), P(front.Length, 0, -0.08f), front.Out);
            const float High = 5.6f;
            m.Face(pier, Brick, 0, GlassPier, 0, High);
            foreach (var (at, way) in new[] { (0f, -1f), (GlassPier, 1f) })
                m.Panel(Brick, pier.Along * way, pier.P(at, 0), pier.P(at, High), pier.P(at, High, -GlassDeep), pier.P(at, 0, -GlassDeep));
            m.Panel(Brick, -front.Out, pier.P(0, 0, -GlassDeep), pier.P(GlassPier, 0, -GlassDeep), pier.P(GlassPier, High, -GlassDeep), pier.P(0, High, -GlassDeep));
            m.Panel(Paint, Vector3.up, pier.P(0, High), pier.P(GlassPier, High), pier.P(GlassPier, High, -GlassDeep), pier.P(0, High, -GlassDeep));
            m.Block(pier, Brownstone, GlassPier / 2, High - 0.08f, GlassPier, 0.16f, 0.12f);
            m.Face(pier, ArtSlot.Door, 0.35f, 1.25f, 0.05f, 2.3f, 0.02f);
        }
    }
}
