using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Maria Baldwin House: a blue-grey clapboard pair over a brick footing, white trim and one porch
    /// with two flights up to it.
    public static partial class LandmarkArt
    {
        static void NamedBaldwinHouse(Maker m, Vector2[] outline)
        {
            const float Base = 1.9f, Eave = 7.7f;
            var local = NamedGroup3Frame(m, outline, 0.289f, -0.957f);
            foreach (var each in Maker.Round(local))
            {
                var wall = NamedGroup3Ordered(each);
                m.Face(wall, Brick, 0, wall.Length, 0, Base);
                NamedGroup3Boards(m, wall, 0, wall.Length, Base, Eave);
                if (!m.Far) m.Block(wall, White, wall.Length / 2, Base, wall.Length + 0.1f, 0.18f, 0.16f);
                if (!m.Far) m.Block(wall, White, wall.Length / 2, Eave - 0.15f, wall.Length + 0.1f, 0.5f, 0.14f);
                m.Block(wall, White, wall.Length / 2, Eave + 0.22f, wall.Length + 0.6f, 0.24f, 0.62f);
                if (!m.Far) foreach (var along in new[] { 0.08f, wall.Length - 0.08f }) m.Block(wall, White, along, (Base + Eave) / 2, 0.16f, Eave - Base, 0.1f);
                var front = wall.Out.z < -0.9f && wall.Length > 8;
                // Only the side toward -x shows in any picture.
                if (wall.Out.x < -0.8f && wall.Length > 2.5f) NamedGroup3Rows(m, wall, 2.4f, 0.75f, 1.5f, White, White, 2.8f, 5.4f);
            }
            Group3Roof(m, local, Eave + 0.3f);

            var face = ChurchWall(Vector3.back, -11.6f);
            const float Mid = -2.35f;
            foreach (var at in new[] { -3.9f, -2.35f, -0.75f, 0.75f, 2.35f, 3.9f })
                NamedGroup3Sash(m, face, Mid + at, 5.4f, 0.8f, 1.5f, White, White);
            foreach (var at in new[] { -3.9f, -2.5f, 2.5f, 3.9f })
                NamedGroup3Sash(m, face, Mid + at, 2.8f, 0.8f, 1.6f, White, White);
            foreach (var at in new[] { -0.8f, 0.8f })
            {
                m.Face(face, Dark, Mid + at - 0.4f, Mid + at + 0.4f, Base + 0.1f, 4.5f, 0.05f);
                if (!m.Far) m.Face(face, Glass, Mid + at - 0.22f, Mid + at + 0.22f, 2.9f, 4.2f, 0.07f);
                foreach (var side in new[] { -0.55f, 0.55f }) m.Face(face, White, Mid + at + side - 0.08f, Mid + at + side + 0.08f, Base, 4.65f, 0.08f);
                NamedGroup3Steps(m, ChurchWall(Vector3.back, -12.5f), Stone, Mid + at, 1.25f, Base, 1.2f);
            }
            // The porch: floor, its footing, three Ionic columns and a flat white roof.
            NamedGroup3Box(m, Brick, Mid - 1.9f, Mid + 1.9f, 0, Base - 0.2f, -12.45f, -11.6f);
            NamedGroup3Box(m, White, Mid - 1.95f, Mid + 1.95f, Base - 0.2f, Base, -12.55f, -11.6f);
            NamedGroup3Box(m, White, Mid - 2, Mid + 2, 4.75f, 5.1f, -12.6f, -11.6f);
            NamedGroup3Box(m, White, Mid - 2.12f, Mid + 2.12f, 5.1f, 5.24f, -12.72f, -11.6f);
            foreach (var x in new[] { -1.75f, 0f, 1.75f })
            {
                m.Shape.Tube(0.11f, White, m.Far ? 4 : 10, V(Mid + x, Base, -12.35f), V(Mid + x, 4.75f, -12.35f));
                if (!m.Far) NamedGroup3Box(m, White, Mid + x - 0.18f, Mid + x + 0.18f, 4.6f, 4.75f, -12.53f, -12.17f);
            }
            if (m.Far) return;
            foreach (var x in new[] { -1.45f, -0.18f, 0.18f, 1.45f })
            {
                m.Shape.Tube(0.05f, White, 5, V(Mid + x, Base + 0.9f, -12.5f), V(Mid + x, 1, -13.65f), V(Mid + x, 0, -13.65f));
                for (var step = 1; step < 5; step++)
                {
                    var along = step / 5f;
                    var z = Mathf.Lerp(-12.5f, -13.65f, along);
                    m.Shape.Tube(0.025f, White, 4, V(Mid + x, Base * (1 - along), z), V(Mid + x, Mathf.Lerp(Base + 0.9f, 1, along), z));
                }
            }
            m.Block(face, Lens, Mid - 1.9f, 3.9f, 0.14f, 0.3f, 0.14f);
        }
    }
}
