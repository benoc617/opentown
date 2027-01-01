using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Rush Memorial AME Zion: yellow clapboard, a square tower with a cross and a little steeple on the left,
    /// a gabled house on the right. Red is the blank board over the door, Sash the white woodwork.
    public static partial class LandmarkArt
    {
        static void NamedRushMemorial(Maker m, Vector2[] outline)
        {
            // From the first back corner to the front: the map's third edge faces School Street.
            var edge = outline[3] - outline[2];
            var into = new Vector2(edge.y, -edge.x).normalized;
            if (Vector2.Dot(into, outline[2] + outline[3]) > 0) into = -into;
            ChurchFrame(m, into);
            const float Near = -6.6f, Left = -2.82f, Mid = 0.55f, Right = 5.12f, Eave = 7, Apex = 9.4f, TowerTop = 8.9f, TowerBack = -3.2f;

            var front = ChurchWall(Vector3.back, Near);
            NamedGroup2Boards(m, front, Mid, Right, 0, Eave);
            NamedGroup2BoardGable(m, front, Mid, Right, Eave, Apex);
            var rear = ChurchWall(Vector3.forward, 4.78f);
            NamedGroup2Boards(m, rear, -0.3f, Right, 0, Eave);
            NamedGroup2BoardGable(m, rear, Mid, Right, Eave, Apex);
            foreach (var (side, x, from, to) in new[] { (1f, Right, Near, 4.78f), (-1f, Left, Near, -1.5f), (-1f, -2.02f, -1.5f, 3.35f), (-1f, -0.3f, 3.35f, 4.78f) })
            {
                var wall = ChurchWall(Vector3.right * side, x);
                NamedGroup2Boards(m, wall, from, to, 0, Eave);
                // Only the parking side has been seen.
                if (side > 0) continue;
                for (var z = from + 1.2f; z < to - 0.6f; z += 2.4f)
                    foreach (var sill in new[] { 1.8f, 4.8f }) NamedGroup2Window(m, wall, z, sill, 0.85f, 1.5f, Sash, Sash);
            }
            foreach (var (x, z) in new[] { (Left, -1.5f), (-2.02f, 3.35f) }) NamedGroup2Boards(m, ChurchWall(Vector3.forward, z), x, x + 1.72f, 0, Eave);
            NamedGroup2Pitch(m, Mid, Right, Near, 4.78f, Eave, Apex, Sash);
            NamedGroup2Lid(m, Slate, Eave, Left, Mid, TowerBack, 3.35f);
            NamedGroup2Lid(m, Slate, Eave, -0.3f, Mid, 3.35f, 4.78f);

            foreach (var (sill, high) in new[] { (1.9f, 1.5f), (5f, 1.5f) })
                for (var i = 0; i < 4; i++) NamedGroup2Window(m, front, 1.65f + i * 0.72f, sill, 0.58f, high, Sash, Sash, 1);

            var proud = ChurchWall(Vector3.back, Near - 0.12f);
            var tower = NamedGroup2Tower(m, (Left + Mid) / 2, (Near - 0.12f + TowerBack) / 2, (Mid - Left) / 2, 0, TowerTop);
            foreach (var wall in tower)
                foreach (var along in new[] { 0.06f, wall.Length - 0.06f }) m.Block(wall, Sash, along, TowerTop / 2, 0.12f, TowerTop, 0.06f);
            const float cx = (Left + Mid) / 2, cz = (Near - 0.12f + TowerBack) / 2;
            NamedGroup2Pyramid(m, Slate, V(cx, TowerTop, cz), (Mid - Left) / 2 + 0.2f, 1.4f);
            m.Shape.Box(V(cx, TowerTop + 1.35f, cz), V(0.8f, 0.9f, 0.8f), 0, Slate, 0);
            NamedGroup2Pyramid(m, Slate, V(cx, TowerTop + 1.8f, cz), 0.5f, 1.3f);

            m.Block(proud, Sash, cx, 6, 0.12f, 1.4f, 0.08f);
            m.Block(proud, Sash, cx, 6.25f, 0.75f, 0.12f, 0.09f);
            m.Block(proud, Red, cx, 3.95f, 2, 0.8f, 0.1f);
            m.Face(proud, Sash, cx - 0.9f, cx + 0.9f, 1.15f, 3.5f, 0.03f);
            m.Face(proud, White, cx - 0.75f, cx + 0.75f, 1.15f, 3.35f, 0.05f);
            if (!m.Far) m.Block(proud, Dark, cx, 2.25f, 0.04f, 2.2f, 0.03f, 0.05f);
            for (var step = 0; step < 6; step++)
                m.Shape.Box(V(cx, (step + 1) * 0.095f, Near - 1.75f + step * 0.28f), V(2, (step + 1) * 0.19f, 0.3f), 0, Stone, 0);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f })
            {
                m.Shape.Tube(0.05f, Sash, 4, V(cx + side, 1.1f, Near - 1.75f), V(cx + side, 2.05f, Near - 0.15f));
                    for (var i = 0; i <= 5; i++) m.Shape.Tube(0.025f, Sash, 3, V(cx + side, 0.19f * i + 0.1f, Near - 1.75f + i * 0.31f), V(cx + side, 1.1f + 0.19f * i, Near - 1.75f + i * 0.31f));
            }
        }
    }
}
