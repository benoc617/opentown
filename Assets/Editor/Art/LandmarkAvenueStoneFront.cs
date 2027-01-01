using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The single-storey limestone shopfront beside the Odd Fellows: a pier between two tall windows, a
    /// frieze and a parapet raised in the middle.
    public static partial class LandmarkArt
    {
        const float StoneFrontTop = 5.4f;

        static void AvenueStoneFront(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            foreach (var wall in walls)
                m.Face(wall, Group4Same(wall, front) ? Stone : Brick, 0, wall.Length, 0, Group4Same(wall, front) ? StoneFrontTop : 5);
            Group4Roof(m, walls, Paint, Brick, 4.5f, 5);

            var length = front.Length;
            var middle = length / 2;
            var bay = (length - 2.1f) / 2;
            foreach (var at in new[] { 0.7f + bay / 2, length - 0.7f - bay / 2 })
            {
                Group4Glazing(m, front, at, 0.5f, bay - 0.15f, 3.2f, Dark, 3, 0.76f);
                m.Block(front, Dark, at, 0.25f, bay, 0.5f, 0.1f);
                m.Block(front, Stone, at, 3.85f, bay + 0.2f, 0.24f, 0.18f);
            }
            foreach (var at in new[] { 0.35f, middle, length - 0.35f })
            {
                m.Block(front, Stone, at, 1.95f, 0.66f, 3.9f, 0.26f);
                m.Block(front, Brownstone, at, 0.2f, 0.76f, 0.4f, 0.32f);
                m.Block(front, Stone, at, 3.82f, 0.82f, 0.22f, 0.36f);
                m.Block(front, Stone, at, 4.35f, 0.5f, 0.6f, 0.18f);
            }
            // A blank board where the sign hangs.
            m.Block(front, Dark, 0.7f + bay / 2, 4.35f, 2.2f, 0.4f, 0.1f);
            m.Block(front, Stone, middle, 4.8f, length, 0.2f, 0.36f);
            Group4Teeth(m, front, Stone, 4.64f, 0.34f, V(0.16f, 0.14f, 0.22f));
            m.Block(front, Stone, middle, StoneFrontTop - 0.05f, length, 0.18f, 0.26f);
            m.Block(front, Stone, middle, StoneFrontTop + 0.25f, 2.8f, 0.5f, 0.2f, -0.12f);
            m.Block(front, Stone, middle, StoneFrontTop + 0.56f, 1.5f, 0.16f, 0.26f, -0.15f);
        }
    }
}
