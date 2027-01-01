using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Helpers shared by the first batch of corner buildings.
    public static partial class LandmarkArt
    {
        /// The wall along one edge of the outline (from that vertex to the next), running left to right as seen from outside.
        static Wall CornerAWall(Vector2[] outline, int edge)
        {
            var wall = Maker.Round(outline)[edge];
            return Vector3.Dot(wall.Along, Vector3.Cross(wall.Out, Vector3.up)) > 0 ? wall : new Wall(wall.P(wall.Length, 0), wall.Start, wall.Out);
        }

        /// A stretch of band or course. Far off it is only a painted strip.
        static void CornerABand(Maker m, Wall wall, ArtSlot slot, float from, float to, float low, float high, float proud)
        {
            if (m.Far) m.Face(wall, slot, from, to, low, high, proud);
            else m.Block(wall, slot, (from + to) / 2, (low + high) / 2, to - from, high - low, proud);
        }

        /// A window: a surround, the glass in so many lights and a meeting rail, then a sill and a lintel.
        static void CornerAPane(Maker m, Wall wall, float along, float sill, float width, float height, ArtSlot frame, int lights = 1, ArtSlot? stone = null, bool rail = true)
        {
            float from = along - width / 2, to = along + width / 2;
            if (m.Far)
            {
                m.Face(wall, Glass, from, to, sill, sill + height, 0.06f);
                return;
            }
            m.Face(wall, frame, from - 0.07f, to + 0.07f, sill - 0.07f, sill + height + 0.07f, 0.03f);
            m.Face(wall, Glass, from, to, sill, sill + height, 0.045f);
            for (var i = 1; i < lights; i++) m.Face(wall, frame, from + width * i / lights - 0.04f, from + width * i / lights + 0.04f, sill, sill + height, 0.06f);
            if (rail) m.Face(wall, frame, from, to, sill + height * 0.52f - 0.035f, sill + height * 0.52f + 0.035f, 0.065f);
            if (stone is not { } slot) return;
            m.Block(wall, slot, along, sill - 0.14f, width + 0.2f, 0.14f, 0.16f);
            m.Block(wall, slot, along, sill + height + 0.18f, width + 0.22f, 0.24f, 0.08f);
        }
    }
}
