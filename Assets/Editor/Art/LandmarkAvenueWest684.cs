using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 684: red brick over a dark green timber shopfront (Trim), a slate mansard behind a cornice to the
    /// avenue, and arched windows down the north wall, which looks out over the one-storey shops.
    public static partial class LandmarkArt
    {
        const float West684Cornice = 9.8f, West684Top = 13.1f;

        static void AvenueWest684(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 0);
            var north = Group2Edge(outline, 1);
            foreach (var wall in new[] { north, Group2Edge(outline, 2), Group2Edge(outline, 3) })
            {
                m.Face(wall, Brick, 0, wall.Length, 0, West684Top);
                m.Block(wall, Brownstone, wall.Length / 2, West684Top, wall.Length, 0.18f, 0.26f, -0.1f);
            }
            var bay = (north.Length - 0.8f) / 7;
            for (var i = 0; i < 7; i++)
                foreach (var sill in new[] { 5.3f, 7.9f, 10.5f })
                    Group2Segmental(m, north, 0.4f + bay * (i + 0.5f), sill, sill + 1.5f, 0.45f, 0.18f, Brick, 0.22f, Sash);

            var length = front.Length;
            var half = length / 2;
            m.Face(front, Trim, 0, length, 0, 4.5f);
            Group2Shop(m, front, 0.25f, length - 0.25f, 3.25f, Trim, 8, 5);
            foreach (var along in new[] { 0.14f, length * 0.25f, half, length * 0.75f, length - 0.14f })
                m.Block(front, Trim, along, 1.8f, 0.24f, 3.6f, 0.2f);
            m.Block(front, Trim, half, 3.95f, length, 0.65f, 0.14f);
            Group2Band(m, front, Trim, 4.3f, 4.55f, 0.35f);
            if (!m.Far)
            {
                for (var i = 0; i < 24; i++) m.Block(front, Trim, 0.25f + (length - 0.5f) * (i + 0.5f) / 24, 2.85f, 0.04f, 0.65f, 0.07f);
                foreach (var at in new[] { 0.12f, 0.37f, 0.63f, 0.88f }) m.Block(front, Metal, length * at, 3.45f, 0.14f, 0.12f, 0.22f, 0.1f);
            }

            m.Face(front, Brick, 0, length, 4.5f, West684Cornice);
            var pitch = (length - 0.3f) / 6;
            for (var i = 0; i < 6; i++)
                foreach (var sill in new[] { 5.3f, 7.75f })
                {
                    var along = 0.15f + pitch * (i + 0.5f);
                    Group2Segmental(m, front, along, sill, sill + 1.55f, 0.33f, 0.13f, Brick, 0.18f, Sash);
                    if (!m.Far) m.Block(front, Brownstone, along, sill - 0.08f, 0.94f, 0.16f, 0.22f);
                }
            Group2Band(m, front, Trim, West684Cornice - 0.35f, West684Cornice, 0.24f);
            Group2Band(m, front, Trim, West684Cornice, West684Cornice + 0.4f, 0.6f);
            if (!m.Far)
                for (var along = 0.3f; along < length; along += 0.42f) m.Block(front, Trim, along, West684Cornice - 0.45f, 0.14f, 0.24f, 0.3f);

            const float foot = West684Cornice + 0.4f, head = 12.65f, back = -0.8f;
            m.Panel(Slate, front.Out + Vector3.up * 0.35f, front.P(0, foot, 0.1f), front.P(length, foot, 0.1f), front.P(length, head, back), front.P(0, head, back));
            Group2Band(m, new Wall(front.P(0, 0, back), front.P(length, 0, back), front.Out), Trim, head - 0.05f, West684Top, 0.22f);
            for (var i = 0; i < 6; i++)
            {
                var along = 0.15f + pitch * (i + 0.5f);
                m.Block(front, Trim, along, 11.35f, 0.88f, 1.4f, 0.55f, -0.5f);
                m.Face(front, Glass, along - 0.32f, along + 0.32f, 10.75f, 11.9f, 0.065f);
                if (m.Far) continue;
                m.Block(front, Trim, along, 12.1f, 1, 0.12f, 0.7f, -0.55f);
                m.Face(front, Sash, along - 0.025f, along + 0.025f, 10.75f, 11.9f, 0.08f);
                m.Face(front, Sash, along - 0.32f, along + 0.32f, 11.3f, 11.36f, 0.082f);
            }

            foreach (var at in new[] { 0.3f, 0.7f }) m.Shape.Box(V(-2.5f, West684Top + 0.4f, Mathf.Lerp(outline[3].y, outline[2].y, at)), V(0.7f, 1.2f, 0.6f), 0, Brick, 0);
            var x = outline[0].x + back;
            Group2Roof(m, Metal, head, new Vector2(x, outline[0].y), new Vector2(x, outline[1].y), outline[2], outline[3]);
        }
    }
}
