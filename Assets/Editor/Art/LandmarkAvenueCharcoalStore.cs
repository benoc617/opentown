using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A store whose narrow charcoal front leads back to a deep brick room behind its neighbours.
    public static partial class LandmarkArt
    {
        const float CharcoalFront = 5.4f, CharcoalBack = 4.2f;

        static void AvenueCharcoalStore(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.right);
            foreach (var wall in walls.Where(wall => !Group4Same(wall, front)))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, CharcoalBack);
                if (!m.Far) m.Block(wall, Stone, wall.Length / 2, CharcoalBack, wall.Length, 0.12f, 0.06f);
            }
            // The outline is a T: each part is capped by itself.
            Vector3 At(int i) => V(outline[i].x, CharcoalBack - 0.1f, outline[i].y);
            m.Shape.Cap(new[] { At(0), At(4), At(5), At(6), At(7) }, Vector3.up, Metal);
            m.Shape.Cap(new[] { At(1), At(2), At(3), At(4) }, Vector3.up, Metal);

            var length = front.Length;
            var middle = length / 2;
            m.Face(front, Paint, 0, length, 0, CharcoalFront);
            m.Panel(Paint, -front.Out, front.P(0, CharcoalBack - 0.1f), front.P(length, CharcoalBack - 0.1f), front.P(length, CharcoalFront), front.P(0, CharcoalFront));
            m.Block(front, Dark, middle, CharcoalFront, length, 0.14f, 0.22f);
            m.Block(front, Accent, middle, 4.25f, length - 0.5f, 1.3f, 0.08f);
            // Glazed door on the right of a shop window.
            Group4Glazing(m, front, 1.2f, 0.6f, 1.9f, 2.45f, Dark, 2, 0.78f);
            Group4Glazing(m, front, length - 0.75f, 0.1f, 1, 2.95f, Dark, 1, 0.4f, 0.8f);
            m.Block(front, Dark, middle, 3.2f, length, 0.22f, 0.2f);
            if (!m.Far)
            {
                // Blank posters.
                foreach (var at in new[] { 0.75f, 1.65f }) Group4Quad(m, front, White, at, 1.1f, 0.6f, 0.85f, 0.065f);
                foreach (var at in new[] { 0.08f, length - 0.08f }) m.Block(front, Paint, at, 1.7f, 0.18f, 3.4f, 0.12f);
            }
            foreach (var at in new[] { 0.8f, length - 0.8f }) m.Shape.Box(front.P(at, CharcoalFront + 0.3f, -0.7f), V(0.5f, 0.6f, 0.5f), 0, Metal, 0, front.Turn);
        }
    }
}
