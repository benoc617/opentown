using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Essex Street corner: two tall storeys of salmon brick, arched windows in pale stone surrounds
    /// between pilasters that stand up through the parapet. Paint is the shop fascia, Accent the awning and
    /// the corner's blank board.
    public static partial class LandmarkArt
    {
        const float EssexShop = 4.2f, EssexFascia = 5.6f, EssexTop = 9.6f;

        static void AvenueEssexCorner(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 2);
            var side = Group2Edge(outline, 1);
            foreach (var wall in new[] { Group2Edge(outline, 0), Group2Edge(outline, 3) })
            {
                m.Face(wall, Brick, 0, wall.Length, 0, EssexTop);
                m.Block(wall, Stone, wall.Length / 2, EssexTop, wall.Length, 0.16f, 0.24f, -0.08f);
            }
            // The corner is the front's right hand end and the side's left.
            EssexFace(m, front, 6, i => i == 5);
            EssexFace(m, side, 12, i => i == 0);

            var pitch = front.Length / 6;
            var from = pitch + 0.25f;
            m.Panel(Accent, front.Out + Vector3.up, front.P(from, 4.1f, 0.15f), front.P(from + pitch - 0.5f, 4.1f, 0.15f), front.P(from + pitch - 0.5f, 3.35f, 1.1f), front.P(from, 3.35f, 1.1f));
            m.Face(front, Accent, from, from + pitch - 0.5f, 3.1f, 3.36f, 1.1f);
            Group2Roof(m, Metal, EssexTop - 0.7f, outline);
        }

        static void EssexFace(Maker m, Wall wall, int bays, System.Func<int, bool> corner)
        {
            m.Face(wall, Brick, 0, wall.Length, 0, EssexTop);
            var pitch = wall.Length / bays;
            for (var i = 0; i < bays; i++)
            {
                float left = pitch * i, middle = left + pitch / 2;
                var half = Mathf.Min(pitch / 2 - 0.45f, 0.95f);
                Group2Shop(m, wall, left + 0.3f, left + pitch - 0.3f, corner(i) ? 3.5f : EssexShop - 0.2f, Trim, 3, corner(i) || i == 2 ? 1 : -1);
                if (corner(i)) m.Block(wall, Accent, middle, 4.35f, 0.9f, 0.9f, 0.08f);
                else m.Face(wall, Paint, left, left + pitch, EssexShop, EssexFascia, 0.18f);
                Group2Segmental(m, wall, middle, 6.1f, 7.95f, half, 0.35f, Stone, 0.24f, Sash);
            }
            for (var i = 0; i <= bays; i++)
            {
                var along = Mathf.Clamp(pitch * i, 0.25f, wall.Length - 0.25f);
                m.Block(wall, Brick, along, EssexTop / 2 + 0.2f, 0.5f, EssexTop + 0.4f, 0.22f);
                if (m.Far) continue;
                m.Block(wall, Stone, along, EssexTop + 0.5f, 0.62f, 0.22f, 0.34f);
                m.Block(wall, Stone, along, 0.35f, 0.58f, 0.7f, 0.3f);
                m.Block(wall, Stone, along, EssexFascia + 0.1f, 0.6f, 0.22f, 0.3f);
                m.Block(wall, Stone, along, 8.75f, 0.56f, 0.18f, 0.28f);
            }
            Group2Band(m, wall, Stone, EssexFascia - 0.05f, EssexFascia + 0.18f, 0.24f);
            if (!m.Far) Group2Band(m, wall, Stone, 8.7f, 8.86f, 0.2f);
            Group2Band(m, wall, Stone, EssexTop - 0.12f, EssexTop + 0.08f, 0.26f);
        }
    }
}
