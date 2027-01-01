using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Kennedy Building: four brick storeys with three verdigris bays over a green-fasciaed shopfront.
    /// Metal is the verdigris, Accent its darker panels, Brownstone the stone trim.
    public static partial class LandmarkArt
    {
        static void NamedKennedy(Maker m, Vector2[] outline)
        {
            const float Base = 4.8f, Top = 18.4f, Storey = 3.35f;
            var front = NamedGroup2Edge(outline, 8);
            var length = front.Length;

            foreach (var i in Enumerable.Range(0, outline.Length).Where(i => i != 8))
            {
                var wall = NamedGroup2Edge(outline, i);
                m.Face(wall, Brick, 0, wall.Length, 0, Top - 0.4f);
                m.Block(wall, Brownstone, wall.Length / 2, Top - 0.35f, wall.Length, 0.2f, 0.14f);
                // Only the ends of the two sides show any windows; the rest is unseen and left blank.
                if (i != 7 && i != 9) continue;
                var at = i == 7 ? wall.Length - 1.4f : 1.4f;
                if (Vector3.Distance(wall.P(at, 0), front.P(front.Length / 2, 0)) > wall.Length) at = wall.Length - at;
                for (var floor = 0; floor < 4; floor++) NamedGroup2Window(m, wall, at, 5.5f + floor * Storey, 0.7f, 1.7f, Brownstone, Dark, 1);
            }
            // The court notch leaves two wings and the front range.
            NamedGroup2Lid(m, Dark, Top - 0.5f, -8.5f, 0, -8.1f, -1.7f);
            NamedGroup2Lid(m, Dark, Top - 0.5f, -8.45f, 0, 0.75f, 7.95f);
            NamedGroup2Lid(m, Dark, Top - 0.5f, 0, 9.45f, -8.25f, 8.8f);
            if (!m.Far)
            foreach (var x in new[] { -5f, 2.5f })
            foreach (var z in new[] { -8.1f, 8.3f })
                m.Shape.Box(V(x, Top + 0.6f, z - Mathf.Sign(z) * 0.4f), V(0.7f, 2, 0.6f), 0, Brick, 0);

            m.Face(front, Brick, 0, length, Base, Top);
            m.Block(front, Brownstone, length / 2, Top - 0.5f, length, 0.24f, 0.18f);
            m.Block(front, Brownstone, length / 2, Top, length, 0.2f, 0.2f, -0.06f);
            for (var floor = 0; floor < 4; floor++)
            {
                var sill = 5.5f + floor * Storey;
                foreach (var at in new[] { 0.245f, 0.325f, 0.62f, 0.705f })
                    NamedGroup2Window(m, front, length * at, sill, 0.9f, 1.95f, Brownstone, Dark, 1);
                if (!m.Far) m.Block(front, Brownstone, length / 2, sill + 2.35f, length, 0.1f, 0.06f);
            }
            foreach (var (at, half) in new[] { (0.09f, 1.35f), (0.47f, 1.7f), (0.86f, 1.45f) }) NamedKennedyBay(m, front, length * at, half, Base, Storey);

            var middle = length * 0.47f;
            m.Face(front, Brick, middle - 2, middle + 2, Top, Top + 1.3f, 0.02f);
            m.Panel(Brick, front.Out, front.P(middle - 1.3f, Top + 1.3f, 0.02f), front.P(middle + 1.3f, Top + 1.3f, 0.02f), front.P(middle, Top + 2.6f, 0.02f));
            foreach (var side in new[] { -1f, 1f })
            {
                ChurchRail(m, Brownstone, front.P(middle + side * 1.4f, Top + 1.25f, 0.06f), front.P(middle, Top + 2.68f, 0.06f), 0.14f, 0.18f);
                m.Block(front, Brownstone, middle + side * 1.65f, Top + 1.36f, 0.75f, 0.14f, 0.2f, -0.06f);
            }
            foreach (var at in new[] { 0.2f, middle - 2.15f, middle + 2.15f, length - 0.2f })
            {
                m.Block(front, Brick, at, Top + 0.6f, 0.4f, 1.4f, 0.35f, -0.2f);
                ChurchFill(m, front, Brownstone, at, Top + 1.3f, Top + 1.35f, 0.24f, 1.7f, 0.16f);
            }

            NamedKennedyShops(m, front);
        }

        /// A three-sided oriel, a window to each face of each floor.
        static void NamedKennedyBay(Maker m, Wall wall, float along, float half, float foot, float storey)
        {
            const float Proud = 0.75f;
            var head = foot + storey * 4 + 0.35f;
            Vector3[] Plan(float grow, float up) => new[]
            {
                wall.P(along - half - grow, up), wall.P(along - half * 0.55f - grow / 2, up, Proud + grow),
                wall.P(along + half * 0.55f + grow / 2, up, Proud + grow), wall.P(along + half + grow, up),
            };
            void Ring(ArtSlot slot, float low, float high, float grow)
            {
                Vector3[] a = Plan(grow, low), b = Plan(grow, high);
                for (var i = 0; i < 3; i++)
                    m.Panel(slot, Vector3.Cross(Vector3.up, a[i + 1] - a[i]), a[i], a[i + 1], b[i + 1], b[i]);
                m.Panel(slot, Vector3.up, b);
                m.Panel(slot, Vector3.down, a);
            }
            Ring(Metal, foot, head, 0);
            Ring(Metal, head, head + 0.3f, 0.2f);
            if (!m.Far)
            {
                Ring(Accent, head + 0.3f, head + 0.75f, 0.05f);
                Ring(Metal, head + 0.75f, head + 0.9f, 0.14f);
            }
            var plan = Plan(0, 0);
            for (var floor = 0; floor < 4; floor++)
            {
                var sill = foot + 0.75f + floor * storey;
                if (floor > 0 && !m.Far) Ring(Metal, sill - 0.95f, sill - 0.75f, 0.12f);
                for (var i = 0; i < 3; i++)
                {
                    var face = new Wall(plan[i], plan[i + 1], Vector3.Cross(plan[i + 1] - plan[i], Vector3.up));
                    if (Vector3.Dot(face.Out, wall.Out) < 0) face = new Wall(plan[i], plan[i + 1], -face.Out);
                    var wide = face.Length - (i == 1 ? 0.35f : 0.25f);
                    NamedGroup2Window(m, face, face.Length / 2, sill, wide, 2.05f, Metal, Dark, i == 1 ? 2 : 1);
                    if (!m.Far) m.Face(face, Accent, 0.12f, face.Length - 0.12f, sill - 0.65f, sill - 0.2f, 0.02f);
                }
            }
        }

        static void NamedKennedyShops(Maker m, Wall front)
        {
            var length = front.Length;
            m.Face(front, Dark, 0, length, 0, 4.8f);
            for (var i = 0; i < 6; i++)
            {
                var from = length * i / 6 + 0.25f;
                var to = length * (i + 1) / 6 - 0.25f;
                var door = i == 4;
                m.Face(front, door ? ArtSlot.Door : Glass, door ? from + 0.6f : from, door ? to - 0.6f : to, door ? 0.05f : 0.7f, 3.1f, 0.05f);
                if (m.Far) continue;
                foreach (var at in new[] { from, (from + to) / 2, to }) m.Block(front, Accent, at, 1.6f, 0.08f, 3.1f, 0.08f, 0.04f);
                if (!door) m.Block(front, Accent, (from + to) / 2, 0.65f, to - from, 0.14f, 0.12f, 0.04f);
            }
            for (var i = 0; i <= 6; i++) m.Block(front, Accent, Mathf.Clamp(length * i / 6, 0.22f, length - 0.22f), 1.7f, 0.44f, 3.4f, 0.22f);
            m.Block(front, Metal, length / 2, 4.05f, length, 1.25f, 0.45f);
            m.Block(front, Metal, length / 2, 4.75f, length + 0.2f, 0.2f, 0.65f);
            m.Block(front, Metal, length / 2, 3.42f, length + 0.1f, 0.14f, 0.55f);
            for (var at = 0.8f; !m.Far && at < length; at += 1.55f) m.Face(front, Accent, at - 0.6f, at + 0.6f, 3.72f, 4.42f, 0.44f);
            var entrance = length * 0.75f;
            foreach (var at in new[] { length * 0.34f, length * 0.6f, entrance })
                m.Block(front, Metal, at, 4.25f, 0.5f, 1.7f, 0.6f);
            ChurchGable(m, front, Metal, entrance - 1.2f, entrance + 1.2f, 4.75f, 5.9f, 0.62f);
            foreach (var side in new[] { -1f, 1f })
                ChurchRail(m, Accent, front.P(entrance + side * 1.3f, 4.78f, 0.62f), front.P(entrance, 5.98f, 0.62f), 0.14f, 0.2f);
        }
    }
}
