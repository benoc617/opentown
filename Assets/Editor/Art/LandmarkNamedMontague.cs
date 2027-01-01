using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Montague house: pale yellow clapboard under a grey mansard with dormers, and a two-storey bay wing
    /// at the south end with a railed deck on it. Drawn square and then turned to its outline.
    public static partial class LandmarkArt
    {
        const float MontagueBase = 1.1f, MontagueEave = 7.6f, MontagueRoof = 10.6f, MontagueWing = 7.2f;

        static void NamedMontague(Maker m, Vector2[] outline)
        {
            var up = (outline[1] - outline[0]).normalized;
            ChurchFrame(m, up);
            // The outline in that frame: the main block, then the wing, which is set back from the front.
            const float left = -3.55f, right = 3.9f, south = -1.25f, north = 6.25f, wingLeft = -0.45f, wingRight = 4.25f, wingSouth = -5.05f;

            var front = NamedGroup1Wall(Vector3.left, left, south, north);
            var back = NamedGroup1Wall(Vector3.right, right, south, north);
            var far = NamedGroup1Wall(Vector3.forward, north, left, right);
            var near = NamedGroup1Wall(Vector3.back, south, left, right);
            foreach (var wall in new[] { front, back, far, near })
            {
                MontagueStorey(m, wall, MontagueEave);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, MontagueEave - 0.2f, wall.Length + 0.5f, 0.4f, 0.28f);
                NamedGroup1Teeth(m, wall, Sash, MontagueEave - 0.55f, 0.55f, V(0.14f, 0.3f, 0.2f));
            }
            foreach (var wall in new[] { front, far })
            {
                var bays = Mathf.FloorToInt(wall.Length / 2.2f);
                for (var i = 0; i < bays; i++)
                {
                    var along = wall.Length * (i + 0.5f) / bays;
                    var door = wall.Out == front.Out && i == 1;
                    if (door)
                    {
                        NamedGroup1Glazing(m, wall, along, MontagueBase, 1.2f, 2.7f, Sash, 2, 0.78f);
                        NamedGroup1Block(m, wall, Sash, along, MontagueBase + 3, 1.9f, 0.18f, 0.8f);
                        for (var step = 0; step < 4; step++)
                            NamedGroup1Block(m, wall, Brownstone, along, MontagueBase - 0.14f - step * 0.27f, 1.7f, 0.27f, 0.3f, step * 0.28f);
                    }
                    else NamedGroup1Window(m, wall, along, MontagueBase + 0.8f, 0.85f, 1.9f, Sash, Sash);
                    NamedGroup1Window(m, wall, along, 5, 0.85f, 1.8f, Sash, Sash);
                }
            }
            // The rear and the wall over the wing are unseen or half hidden: a plain pair of windows.
            foreach (var along in new[] { 1.8f, 5.6f }) NamedGroup1Window(m, back, along, 5, 0.85f, 1.8f, Sash, Sash);

            MontagueMansard(m, left, right, south, north);
            foreach (var wall in new[] { front, far, near })
                for (var i = 0; i < (wall.Length > 6 ? 2 : 1); i++)
                    MontagueDormer(m, wall, wall.Length * (wall.Length > 6 ? 0.28f + i * 0.44f : 0.5f));
            foreach (var z in new[] { 0.4f, 4.4f })
            {
                m.Shape.Box(V(0.8f, MontagueRoof + 0.5f, z), V(0.6f, 1.5f, 0.8f), 0, Brick, 0);
                m.Shape.Box(V(0.8f, MontagueRoof + 1.3f, z), V(0.76f, 0.14f, 0.96f), 0, Brownstone, 0);
            }

            var wing = NamedGroup1Wall(Vector3.left, wingLeft, wingSouth, south);
            var end = NamedGroup1Wall(Vector3.back, wingSouth, wingLeft, wingRight);
            var rear = NamedGroup1Wall(Vector3.right, wingRight, wingSouth, south);
            foreach (var wall in new[] { wing, end, rear })
            {
                MontagueStorey(m, wall, MontagueWing);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, 4.3f, wall.Length + 0.3f, 0.34f, 0.2f);
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, MontagueWing, wall.Length + 0.4f, 0.24f, 0.24f);
                // The deck's railing.
                NamedGroup1Block(m, wall, Sash, wall.Length / 2, MontagueWing + 1, wall.Length, 0.09f, 0.09f);
                if (m.Far) continue;
                for (var at = 0.1f; at < wall.Length; at += 0.22f) NamedGroup1Quad(m, wall, Sash, at, MontagueWing, 0.06f, 1, 0.03f);
            }
            foreach (var wall in new[] { wing, end })
            {
                for (var i = -1; i <= 1; i++) NamedGroup1Window(m, wall, wall.Length / 2 + i * 1.05f, MontagueBase + 0.8f, 0.82f, 1.9f, Sash, Sash);
                foreach (var side in new[] { -0.8f, 0.8f }) NamedGroup1Window(m, wall, wall.Length / 2 + side, 5, 0.8f, 1.7f, Sash, Sash);
            }
            m.Panel(Metal, Vector3.up, V(wingLeft, MontagueWing, wingSouth), V(wingRight, MontagueWing, wingSouth), V(wingRight, MontagueWing, south), V(wingLeft, MontagueWing, south));
        }

        /// Boards from a brick footing, with corner boards.
        static void MontagueStorey(Maker m, Wall wall, float top)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, MontagueBase);
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(0, MontagueBase), wall.P(wall.Length, MontagueBase), wall.P(wall.Length, top), wall.P(0, top));
            foreach (var at in new[] { 0.1f, wall.Length - 0.1f }) NamedGroup1Block(m, wall, Sash, at, (MontagueBase + top) / 2, 0.22f, top - MontagueBase, 0.08f);
        }

        static void MontagueMansard(Maker m, float left, float right, float south, float north)
        {
            const float over = 0.25f, inset = 0.8f, shoulder = MontagueRoof - 0.3f;
            Vector3[] Ring(float grow, float y) => new[] { V(left - grow, y, south - grow), V(right + grow, y, south - grow), V(right + grow, y, north + grow), V(left - grow, y, north + grow) };
            Vector3[] low = Ring(over, MontagueEave), high = Ring(-inset, shoulder);
            Vector3[] outs = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            for (var i = 0; i < 4; i++)
                m.Panel(Slate, outs[i] * 2 + Vector3.up, low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i]);
            m.Panel(Slate, Vector3.up, Ring(-inset - 0.6f, MontagueRoof)[0], Ring(-inset - 0.6f, MontagueRoof)[1], Ring(-inset - 0.6f, MontagueRoof)[2], Ring(-inset - 0.6f, MontagueRoof)[3]);
            var top = Ring(-inset - 0.6f, MontagueRoof);
            for (var i = 0; i < 4; i++)
                m.Panel(Slate, outs[i] * 0.4f + Vector3.up, high[i], high[(i + 1) % 4], top[(i + 1) % 4], top[i]);
            if (!m.Far)
                for (var i = 0; i < 4; i++) m.Shape.Tube(0.07f, Sash, 4, high[i], high[(i + 1) % 4]);
        }

        static void MontagueDormer(Maker m, Wall wall, float along)
        {
            const float half = 0.6f, foot = 8, head = 9.4f, back = -0.9f;
            var face = new Wall(wall.P(0, 0, -0.05f), wall.P(wall.Length, 0, -0.05f), wall.Out);
            m.Face(face, Sash, along - half, along + half, foot, head);
            NamedGroup1Glazing(m, face, along, foot + 0.15f, 0.8f, 1.1f, Sash, 2, 0.5f);
            ChurchGable(m, face, Sash, along - half - 0.1f, along + half + 0.1f, head, head + 0.55f, 0.02f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Panel(Sash, wall.Along * side, face.P(along + side * half, foot), face.P(along + side * half, head), face.P(along + side * half, head, back), face.P(along + side * half, foot, back));
                m.Panel(Slate, wall.Along * side + Vector3.up, face.P(along + side * (half + 0.15f), head - 0.05f, 0.12f), face.P(along, head + 0.62f, 0.12f), face.P(along, head + 0.62f, back - 0.3f), face.P(along + side * (half + 0.15f), head - 0.05f, back - 0.3f));
            }
        }
    }
}
