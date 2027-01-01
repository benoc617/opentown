using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// First Reformed Presbyterian: a tan clapboard chapel, steep gable to the street, a hooded porch at the
    /// left and three lancets under one head beside it. Accent is its paler trim.
    public static partial class LandmarkArt
    {
        static void NamedReformedChurch(Maker m, Vector2[] outline)
        {
            const float Eave = 6.6f, Apex = 12.4f, Footing = 1.1f, Left = -3.1f, Right = 4.9f, Back = 6.4f, Mid = (Left + Right) / 2;
            var local = NamedGroup3Frame(m, outline, -0.158f, 0.987f);
            foreach (var each in Maker.Round(local))
            {
                var wall = NamedGroup3Ordered(each);
                m.Face(wall, Stone, 0, wall.Length, 0, Footing);
                NamedGroup3Boards(m, wall, 0, wall.Length, Footing, Eave);
                m.Block(wall, Accent, wall.Length / 2, Footing, wall.Length + 0.08f, 0.14f, 0.12f);
                if (!m.Far) foreach (var along in new[] { 0.08f, wall.Length - 0.08f }) m.Block(wall, Accent, along, (Footing + Eave) / 2, 0.16f, Eave - Footing, 0.08f);
                if (Mathf.Abs(wall.Out.x) < 0.8f || wall.Length < 5) continue;
                var bays = Mathf.FloorToInt(wall.Length / 3);
                for (var i = 0; i < bays; i++) NamedGroup3Arched(m, wall, wall.Length * (i + 0.5f) / bays, 2.2f, 4.8f, 0.42f, 0.75f, Accent, Accent);
            }
            var front = ChurchWall(Vector3.back, -9.9f);
            var rear = ChurchWall(Vector3.forward, Back);
            foreach (var wall in new[] { front, rear }) NamedGroup3Gable(m, wall, Left, Right, Eave, Apex);
            ChurchRoof(m, true, Left - 0.35f, Right + 0.35f, -10.25f, Back + 0.25f, Eave - 0.48f, Apex + 0.08f);
            foreach (var x in new[] { Left - 0.35f, Right + 0.35f })
                ChurchRail(m, Accent, front.P(x, Eave - 0.54f, 0.3f), front.P(Mid, Apex + 0.04f, 0.3f), 0.18f, 0.24f);

            // Three lancets under one head.
            NamedGroup3Fill(m, front, Accent, 2.65f, 2.3f, 5.5f, 1.4f, 1.9f, 0.03f);
            NamedGroup3Ring(m, front, Accent, 2.65f, 5.5f, 1.4f, 1.9f, 0.16f, 0.14f);
            foreach (var x in new[] { -0.82f, 0f, 0.82f }) NamedGroup3Arched(m, front, 2.65f + x, 2.6f, x == 0 ? 5.9f : 5.2f, 0.32f, 0.65f, Accent, Accent, 0.08f);
            m.Block(front, Accent, 2.65f, 2.3f, 3, 0.16f, 0.2f);
            NamedGroup3Arched(m, front, Mid, 8.4f, 9.4f, 0.4f, 0.75f, Accent, Accent);
            m.Block(front, White, 4.45f, 3.4f, 0.55f, 0.85f, 0.08f);

            // The porch: arched double door under a gabled hood on posts, and the steps up to it.
            const float Porch = -1.35f, Floor = 1.2f;
            NamedGroup3Fill(m, front, ArtSlot.Door, Porch, Floor, 3.5f, 0.75f, 0.9f, 0.05f);
            NamedGroup3Ring(m, front, Accent, Porch, 3.5f, 0.75f, 0.9f, 0.16f, 0.16f);
            if (!m.Far) m.Block(front, Dark, Porch, 2.75f, 0.04f, 3.1f, 0.04f, 0.06f);
            var hood = ChurchWall(Vector3.back, -11.1f);
            NamedGroup3Gable(m, hood, Porch - 1.5f, Porch + 1.5f, 4.5f, 6.2f);
            ChurchRoof(m, true, Porch - 1.65f, Porch + 1.65f, -11.25f, -9.9f, 4.4f, 6.32f);
            foreach (var x in new[] { -1.4f, 1.4f })
            {
                ChurchRail(m, Accent, hood.P(Porch + x * 1.18f, 4.35f, 0.14f), hood.P(Porch, 6.28f, 0.14f), 0.16f, 0.16f);
                NamedGroup3Box(m, Accent, Porch + x - 0.08f, Porch + x + 0.08f, Floor, 4.6f, -11.08f, -10.92f);
                m.Block(hood, Accent, Porch + x * 0.75f, 4.35f, 0.6f, 0.14f, 0.12f, -0.1f);
            }
            NamedGroup3Box(m, Stone, Porch - 1.55f, Porch + 1.55f, 0, Floor, -11.15f, -9.9f);
            NamedGroup3Steps(m, hood, Stone, Porch, 2.1f, Floor, 1.2f);
            if (m.Far) return;
            foreach (var x in new[] { -1.1f, 1.1f })
                m.Shape.Tube(0.035f, Dark, 5, V(Porch + x, 0, -12.3f), V(Porch + x, 0.9f, -12.3f), V(Porch + x, 2.1f, -11.15f));
        }
    }
}
