using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// 515, on the corner: four storeys of cream stone (White: it is dressed smooth) with paired windows under a green copper cornice.
    /// Accent, Paint and Door are the blank boards in the street storey's windows.
    public static partial class LandmarkArt
    {
        const float East515Top = 16.6f;

        static void AvenueEast515(Maker m, Vector2[] outline)
        {
            var walls = Group4Walls(outline);
            var front = Group4Facing(walls, Vector3.left);
            var side = Group4Facing(walls, Vector3.forward);
            foreach (var wall in walls)
            {
                m.Face(wall, White, 0, wall.Length, 0, East515Top - 0.4f);
                if (Group4Same(wall, front) || Group4Same(wall, side))
                    East515Front(m, wall, Group4Same(wall, front));
                else
                    m.Block(wall, White, wall.Length / 2, East515Top - 0.5f, wall.Length, 0.2f, 0.1f);
            }
            Group4Roof(m, walls, Paint, White, East515Top - 1, East515Top - 0.4f);
        }

        static void East515Front(Maker m, Wall wall, bool avenue)
        {
            var length = wall.Length;
            var bays = avenue ? 7 : 6;
            var pitch = (length - 0.4f) / bays;
            for (var i = 0; i < bays; i++)
            {
                var at = 0.2f + pitch * (i + 0.5f);
                Group4Glazing(m, wall, at, 5.6f, pitch - 0.6f, 2, Dark, 2);
                if (!m.Far) m.Block(wall, White, at, 5.5f, pitch - 0.45f, 0.14f, 0.14f);
                foreach (var off in new[] { -0.55f, 0.55f })
                    foreach (var sill in new[] { 9.3f, 12.55f })
                    {
                        Group4Glazing(m, wall, at + off, sill, 0.82f, 1.95f, Dark, 1);
                        if (!m.Far) m.Block(wall, White, at + off, sill - 0.07f, 0.98f, 0.12f, 0.14f);
                    }
            }
            East515Street(m, wall, avenue);

            m.Block(wall, White, length / 2, 4.75f, length, 0.45f, 0.36f);
            m.Block(wall, White, length / 2, 8.35f, length, 0.3f, 0.24f);
            m.Block(wall, White, length / 2, 8.75f, length, 0.14f, 0.34f);
            m.Block(wall, White, length / 2, 14.95f, length, 0.18f, 0.14f);
            // The copper cornice.
            m.Block(wall, Metal, length / 2, 15.45f, length + 0.2f, 0.4f, 0.24f);
            Group4Teeth(m, wall, Metal, 15.8f, 0.38f, V(0.18f, 0.3f, 0.42f));
            m.Block(wall, Metal, length / 2, 16.12f, length + 0.5f, 0.34f, 0.66f);
            m.Block(wall, Metal, length / 2, 16.45f, length + 0.6f, 0.32f, 0.5f);
        }

        /// Rusticated piers with boarded windows between, and the deep dark entrances.
        static void East515Street(Maker m, Wall wall, bool avenue)
        {
            // Left to right: a door at the corner end, boards and windows, the main recess, a last window.
            var fills = avenue
                ? new[] { ArtSlot.Door, Paint, Accent, Paint, Accent, Dark, ArtSlot.Door }
                : new[] { Accent, Dark, Paint, Accent, Paint, Accent };
            var pitch = (wall.Length - 0.4f) / fills.Length;
            for (var i = 0; i < fills.Length; i++)
            {
                var at = 0.2f + pitch * (i + 0.5f);
                var width = pitch - 0.7f;
                var entrance = fills[i] == Dark;
                Group4Quad(m, wall, fills[i] == ArtSlot.Door ? Trim : fills[i], at, entrance ? 0.05f : 0.75f, width, entrance ? 3.75f : 3.05f, 0.02f);
                if (m.Far) continue;
                if (fills[i] == ArtSlot.Door) Group4Glazing(m, wall, at, 0.15f, width - 0.4f, 2.8f, ArtSlot.Door, 2, 0.75f);
                else if (!entrance)
                {
                    foreach (var off in new[] { -width / 2, 0, width / 2 }) Group4Quad(m, wall, Dark, at + off, 0.75f, 0.07f, 3.05f, 0.04f);
                    Group4Quad(m, wall, Dark, at, 3.76f, width, 0.07f, 0.042f);
                }
            }
            for (var i = 0; i <= fills.Length; i++)
            {
                var at = Mathf.Clamp(0.2f + pitch * i, 0.36f, wall.Length - 0.36f);
                m.Block(wall, White, at, 2.25f, 0.7f, 4.5f, 0.24f);
                m.Block(wall, Brownstone, at, 0.35f, 0.76f, 0.7f, 0.3f);
                if (m.Far) continue;
                foreach (var up in new[] { 1.45f, 2.35f, 3.25f }) Group4Quad(m, wall, Accent, at, up, 0.7f, 0.05f, 0.235f);
            }
            m.Block(wall, White, wall.Length / 2, 4.15f, wall.Length, 0.5f, 0.2f);
        }
    }
}
