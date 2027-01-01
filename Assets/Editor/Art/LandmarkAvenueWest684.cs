using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 684: red brick with a slate mansard to the avenue behind a black cornice, and arched windows down the
    /// north wall, which looks out over the one-storey shops.
    public static partial class LandmarkArt
    {
        const float West684Cornice = 10.8f, West684Top = 13.9f;

        static void AvenueWest684(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 0);
            var north = Group2Edge(outline, 1);
            foreach (var wall in new[] { north, Group2Edge(outline, 2), Group2Edge(outline, 3) })
            {
                m.Face(wall, Brick, 0, wall.Length, 0, West684Top);
                m.Block(wall, Brownstone, wall.Length / 2, West684Top, wall.Length, 0.18f, 0.26f, -0.1f);
            }
            var bay = (north.Length - 0.8f) / 6;
            for (var i = 0; i < 6; i++)
                foreach (var sill in new[] { 5.6f, 8.4f, 11.3f })
                    Group2Segmental(m, north, 0.4f + bay * (i + 0.5f), sill, sill + 1.5f, 0.45f, 0.18f, Brick, 0.22f, Sash);

            // Street storey: the same stone piers and grey canopy as its neighbour.
            m.Face(front, Brownstone, 0, front.Length, 0, 4.7f);
            var half = front.Length / 2;
            Group2Shop(m, front, 0.6f, half - 0.3f, 3.6f, Trim, 3, 2);
            Group2Shop(m, front, half + 0.3f, front.Length - 0.6f, 3.6f, Trim, 3);
            m.Block(front, Accent, half, 4.05f, front.Length - 0.9f, 0.65f, 0.12f);
            foreach (var along in new[] { 0.3f, half, front.Length - 0.3f })
            {
                if (m.Far) m.Block(front, Brownstone, along, 2.25f, 0.55f, 4.5f, 0.2f);
                else
                    for (var course = 0; course < 8; course++) m.Block(front, Brownstone, along, 0.3f + course * 0.56f, 0.6f, 0.5f, 0.22f);
            }
            Group2Band(m, front, Metal, 4.55f, 4.85f, 0.8f);

            m.Face(front, Brick, 0, front.Length, 4.7f, West684Cornice);
            var pitch = (front.Length - 0.5f) / 4;
            for (var i = 0; i < 4; i++)
                foreach (var sill in new[] { 5.5f, 8.3f })
                    Group2Window(m, front, 0.25f + pitch * (i + 0.5f), sill, 0.85f, 1.75f, Brownstone, Sash);
            Group2Band(m, front, Trim, West684Cornice - 0.35f, West684Cornice, 0.24f);
            Group2Band(m, front, Trim, West684Cornice, West684Cornice + 0.4f, 0.65f);
            if (!m.Far)
                for (var along = 0.3f; along < front.Length; along += 0.42f) m.Block(front, Trim, along, West684Cornice - 0.45f, 0.14f, 0.24f, 0.3f);

            // The mansard leans back from the cornice, with a run of dormers standing out of it.
            const float foot = West684Cornice + 0.4f, head = 13.7f, back = -0.9f;
            m.Panel(Slate, front.Out + Vector3.up * 0.35f, front.P(0, foot, 0.1f), front.P(front.Length, foot, 0.1f), front.P(front.Length, head, back), front.P(0, head, back));
            Group2Band(m, new Wall(front.P(0, 0, back), front.P(front.Length, 0, back), front.Out), Metal, head - 0.05f, head + 0.2f, 0.24f);
            var dormer = (front.Length - 0.3f) / 5;
            for (var i = 0; i < 5; i++)
            {
                var along = 0.15f + dormer * (i + 0.5f);
                m.Block(front, Trim, along, 12.3f, 1.05f, 1.5f, 0.55f, -0.55f);
                m.Face(front, Glass, along - 0.4f, along + 0.4f, 11.7f, 12.95f, 0.02f);
                if (m.Far) continue;
                m.Block(front, Metal, along, 13.12f, 1.2f, 0.12f, 0.75f, -0.62f);
                m.Face(front, Sash, along - 0.025f, along + 0.025f, 11.7f, 12.95f, 0.035f);
                m.Face(front, Sash, along - 0.4f, along + 0.4f, 12.3f, 12.36f, 0.037f);
            }

            foreach (var at in new[] { 0.3f, 0.7f }) m.Shape.Box(V(-2.5f, West684Top + 0.4f, Mathf.Lerp(outline[3].y, outline[2].y, at)), V(0.7f, 1.2f, 0.6f), 0, Brick, 0);
            // The roof runs from the head of the mansard to the back wall.
            var x = outline[0].x + back;
            Group2Roof(m, Metal, head, new Vector2(x, outline[0].y), new Vector2(x, outline[1].y), outline[2], outline[3]);
        }
    }
}
