using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// A narrow gabled house and a four-storey clapboard block over one black shopfront. Metal is the green
    /// trim, Paint the grey cornice.
    public static partial class LandmarkArt
    {
        static void AvenueSidingPair(Maker m, Vector2[] outline)
        {
            const float Low = 6.5f, Peak = 8.4f, High = 11.9f, Fascia = 3.5f;
            var front = Group1Front(outline, 1);
            var split = front.Length * 0.4f;

            foreach (var wall in Group1Others(outline, front)) Group1Siding(m, wall, 0, wall.Length, 0, Low);
            Group1Roof(m, outline, Low - 0.3f);
            m.Face(front, Dark, 0, front.Length, 0, Fascia);

            // The tall part, over the north end and back to the rear.
            const float back = 11.2f;
            var face = new Wall(front.P(split, 0), front.P(front.Length, 0), front.Out);
            var north = new Wall(front.P(front.Length, 0), front.P(front.Length, 0, -back), front.Along);
            var rear = new Wall(front.P(front.Length, 0, -back), front.P(split + 0.6f, 0, -back), -front.Out);
            var south = new Wall(front.P(split + 0.6f, 0, -back), front.P(split, 0), -front.Along);
            Group1Siding(m, face, 0, face.Length, Fascia, High);
            foreach (var wall in new[] { north, rear, south }) Group1Siding(m, wall, 0, wall.Length, Low - 0.3f, High);
            m.Panel(Dark, Vector3.up, north.P(0, High - 0.15f), north.P(back, High - 0.15f), rear.P(rear.Length, High - 0.15f), south.P(south.Length, High - 0.15f));
            Group1Cornice(m, face, Paint, High - 0.5f, 0.5f, 0.4f, 0.3f);
            foreach (var along in new[] { 0.08f, face.Length - 0.08f }) m.Block(face, Metal, along, (Fascia + High) / 2, 0.14f, High - Fascia, 0.08f);

            foreach (var at in new[] { 0.16f, 0.41f }) Group1Window(m, face, face.Length * at, 4.15f, face.Length * 0.16f, 1.65f, Metal, 1, Metal);
            Group1Window(m, face, face.Length * 0.76f, 4.15f, face.Length * 0.4f, 1.65f, Metal, 3, Metal);
            for (var i = 0; i < 4; i++)
                foreach (var sill in new[] { 6.85f, 9.35f }) Group1Window(m, face, face.Length * (i + 0.5f) / 4, sill, face.Length * 0.16f, 1.35f, Metal, 1, Metal);

            // The gabled house.
            Group1Siding(m, front, 0, split, Fascia, Low);
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, front.Out, front.P(0, Low), front.P(split, Low), front.P(split / 2, Peak));
            const float deep = -4.5f;
            foreach (var (edge, side) in new[] { (-0.15f, -1f), (split + 0.05f, 1f) })
            {
                m.Panel(Slate, front.Along * side + Vector3.up, front.P(edge, Low - 0.05f, 0.25f), front.P(split / 2, Peak + 0.1f, 0.25f), front.P(split / 2, Peak + 0.1f, deep), front.P(edge, Low - 0.05f, deep));
                m.Shape.Tube(0.09f, Metal, 4, front.P(edge, Low - 0.08f, 0.27f), front.P(split / 2, Peak + 0.08f, 0.27f));
            }
            m.Panel(Siding, -front.Out, front.P(0, Low, deep), front.P(split, Low, deep), front.P(split / 2, Peak, deep));
            m.Band(new Wall(front.P(0, 0), front.P(split, 0), front.Out), Metal, Low, 0.14f, 0.16f);
            Group1Window(m, front, split / 2, 4.2f, split * 0.7f, 1.55f, Metal, 3, Metal);

            // One black shopfront under both, with its awnings.
            Group1Shop(m, front, 0.15f, split - 0.1f, 2.8f, Dark, split * 0.7f);
            Group1Shop(m, front, split + 0.15f, front.Length - 0.15f, 2.8f, Dark, split + 0.7f);
            m.Block(front, Dark, front.Length / 2, 3.2f, front.Length, 0.55f, 0.4f);
            m.Block(front, White, front.Length / 2, 2.9f, front.Length, 0.07f, 0.42f);
        }
    }
}
