using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A narrow single storey with a red timber pub front and a blank white signboard.
    public static partial class LandmarkArt
    {
        const float RedFrontTop = 4.4f;

        static void AvenueRedFront(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            foreach (var wall in walls.Where(wall => !Group4Same(wall, front))) m.Face(wall, Brick, 0, wall.Length, 0, RedFrontTop);
            Group4Roof(m, walls, Paint, Brick, RedFrontTop - 0.4f, RedFrontTop);

            var length = front.Length;
            var middle = length / 2;
            m.Face(front, Red, 0, length, 0, RedFrontTop);
            foreach (var side in new[] { -1f, 1f }) Group4Glazing(m, front, middle + side * (length / 2 - 1.05f), 0.9f, 1.5f, 1.85f, Trim, 3, 0.72f);
            m.Face(front, Dark, middle - 0.65f, middle + 0.65f, 0.05f, 2.75f, 0.02f);
            if (!m.Far)
            {
                foreach (var side in new[] { -0.3f, 0.3f }) Group4Glazing(m, front, middle + side, 1.1f, 0.52f, 1.5f, Red, 1, 0.5f);
                foreach (var at in new[] { 0.14f, middle - 0.75f, middle + 0.75f, length - 0.14f }) m.Block(front, Red, at, 1.5f, 0.24f, 3, 0.14f);
                foreach (var side in new[] { -1f, 1f })
                {
                    var at = middle + side * (length / 2 - 1.05f);
                    m.Block(front, Trim, at, 0.84f, 1.64f, 0.12f, 0.18f);
                    m.Block(front, Red, at, 0.42f, 1.3f, 0.5f, 0.06f);
                }
            }
            m.Block(front, Red, middle, 3.0f, length, 0.22f, 0.24f);
            m.Block(front, White, middle, 3.52f, length - 0.5f, 0.66f, 0.1f);
            m.Block(front, Red, middle, 4.02f, length, 0.18f, 0.22f);
            m.Block(front, Trim, middle, RedFrontTop - 0.02f, length, 0.14f, 0.3f);
        }
    }
}
