using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Temple Beth Shalom: buff brick, one great arch holding three doors, three tall windows and two round
    /// ones, under a shallow gabled parapet.
    public static partial class LandmarkArt
    {
        static void NamedTempleBethShalom(Maker m, Vector2[] outline)
        {
            const float Shoulder = 12.1f, Apex = 13.6f, Floor = 1.3f, Mid = 0.4f, Half = 4.3f;
            var local = NamedGroup3Frame(m, outline, 0.192f, -0.981f);
            foreach (var each in Maker.Round(local))
            {
                var wall = NamedGroup3Ordered(each);
                if (wall.Out.z < -0.9f) continue;
                m.Face(wall, Brick, 0, wall.Length, 0, Shoulder - 0.6f);
                m.Block(wall, Stone, wall.Length / 2, Shoulder - 0.65f, wall.Length + 0.1f, 0.2f, 0.16f);
                // The back and the side toward +x are in no picture.
                if (wall.Out.z > 0.9f || wall.Out.x > 0.8f) continue;
                for (var i = 0; i < 4; i++)
                {
                    var along = wall.Length * (i + 0.5f) / 4;
                    NamedGroup3Sash(m, wall, along, 1.6f, 0.8f, 1.5f, Sash, Stone);
                    NamedGroup3Arched(m, wall, along, 5, 8.4f, 0.45f, 0.65f, Stone, Sash);
                }
            }
            Group3Roof(m, local, Shoulder - 1);

            var face = ChurchWall(Vector3.back, -6.2f);
            m.Face(face, Brick, Mid - Half, Mid + Half, 0, Shoulder);
            ChurchGable(m, face, Brick, Mid - Half, Mid + Half, Shoulder, Apex);
            m.Face(ChurchWall(Vector3.forward, -5.9f), Brick, Mid - Half, Mid + Half, Shoulder - 1, Shoulder);
            ChurchGable(m, ChurchWall(Vector3.forward, -5.9f), Brick, Mid - Half, Mid + Half, Shoulder, Apex);
            foreach (var side in new[] { -1f, 1f })
            {
                ChurchRail(m, Stone, face.P(Mid + side * Half, Shoulder, 0), face.P(Mid, Apex + 0.1f, 0), 0.42f, 0.22f);
                ChurchRail(m, Brownstone, face.P(Mid + side * Half, Shoulder - 0.4f, 0.02f), face.P(Mid, Apex - 0.35f, 0.02f), 0.14f, 0.14f);
                m.Block(face, Stone, Mid + side * (Half - 0.15f), Shoulder / 2, 0.36f, Shoulder, 0.16f);
                if (!m.Far)
                    for (var i = 1; i < 10; i++)
                        m.Block(face, Brownstone, Mid + side * (Half - i * Half / 10), Mathf.Lerp(Shoulder, Apex, i / 10f) - 0.65f, 0.18f, 0.24f, 0.12f);
            }

            // The great arch and what it holds.
            NamedGroup3Ring(m, face, Stone, Mid, 8.6f, 2.35f, 3, 0.34f, 0.2f);
            NamedGroup3Ring(m, face, Brownstone, Mid, 8.6f, 2.15f, 2.75f, 0.2f, 0.12f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(face, Stone, Mid + side * 2.5f, 5, 0.38f, 7.2f, 0.2f);
                NamedGroup3Disc(m, face, Stone, Mid + side * 0.75f, 10.15f, 0.55f, 0.68f, 0.06f);
                NamedGroup3Disc(m, face, Glass, Mid + side * 0.75f, 10.15f, 0.4f, 0.5f, 0.08f);
                // Narrow windows in the wings.
                NamedGroup3Sash(m, face, Mid + side * 3.4f, 3.6f, 0.65f, 1.6f, Sash, Stone);
                NamedGroup3Arched(m, face, Mid + side * 3.4f, 6.4f, 8.8f, 0.34f, 0.6f, Stone, Sash);
                m.Block(face, Dark, Mid + side * 2.9f, 3.9f, 0.22f, 0.5f, 0.24f);
            }
            foreach (var x in new[] { -1.4f, 0f, 1.4f })
            {
                NamedGroup3Arched(m, face, Mid + x, 5.1f, 7.9f, 0.52f, 0.85f, Stone, Sash);
                if (!m.Far)
                    foreach (var up in new[] { 5.8f, 6.5f, 7.2f }) m.Face(face, Sash, Mid + x - 0.52f, Mid + x + 0.52f, up - 0.025f, up + 0.025f, 0.065f);
                m.Face(face, ArtSlot.Door, Mid + x - 0.5f, Mid + x + 0.5f, Floor, 3.9f, 0.05f);
                m.Block(face, Stone, Mid + x, 4.15f, 1.25f, 0.34f, 0.18f);
                if (!m.Far) m.Block(face, Dark, Mid + x, 2.6f, 0.04f, 2.6f, 0.04f, 0.05f);
            }
            foreach (var x in new[] { -0.7f, 0.7f }) m.Block(face, Stone, Mid + x, 4.4f, 0.24f, 6.2f, 0.16f);
            m.Block(face, Stone, Mid, 4.65f, 4.4f, 0.3f, 0.2f);
            m.Block(face, Stone, Mid, Floor / 2, Half * 2, Floor, 0.08f);
            NamedGroup3Steps(m, face, Stone, Mid, 4.6f, Floor, 1.5f);
            if (m.Far) return;
            foreach (var x in new[] { -2.35f, -0.7f, 0.7f, 2.35f })
                m.Shape.Tube(0.035f, Dark, 5, V(Mid + x, 0, -7.65f), V(Mid + x, 0.9f, -7.65f), V(Mid + x, 2.2f, -6.3f));
        }
    }
}
