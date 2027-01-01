using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Number 599: a narrow limestone front of four storeys, giant pilasters round the lower two, a cornice
    /// at each floor above and a low pediment.
    public static partial class LandmarkArt
    {
        static void AvenueEast599(Maker m, Vector2[] outline)
        {
            const float Parapet = 16.3f, Peak = 17.8f, Pier = 0.46f;
            var front = Group3Front(outline, true, out var others);
            var width = front.Length;
            Group3Plain(m, others, Brick, Parapet, Stone);
            Group3Roof(m, outline, Parapet - 0.3f);
            m.Face(front, Stone, 0, width, 0, Parapet);

            foreach (var along in new[] { Pier / 2, width - Pier / 2 })
            {
                m.Block(front, Stone, along, 4.3f, Pier, 8.6f, 0.22f);
                m.Block(front, Stone, along, 0.3f, Pier + 0.08f, 0.6f, 0.3f);
                m.Block(front, Stone, along, 8.82f, Pier + 0.1f, 0.18f, 0.34f);
                if (m.Far) continue;
                m.Block(front, Brownstone, along, 8.58f, Pier + 0.02f, 0.3f, 0.26f);
                foreach (var side in new[] { -1f, 1f }) m.Block(front, Stone, along + side * Pier * 0.42f, 8.55f, 0.13f, 0.36f, 0.32f, 0, 0.05f);
            }

            // The bank of glass between the pilasters, its blank sign board and the carved frieze over it.
            Group3Shop(m, front, Pier, width - Pier, 4.05f, Metal, 4, 2, 0.4f);
            m.Block(front, Trim, width / 2, 4.3f, width - Pier * 2, 0.34f, 0.1f);
            m.Block(front, Brownstone, width / 2, 4.95f, width - Pier * 2, 0.62f, 0.06f);
            m.Block(front, Stone, width / 2, 5.4f, width - Pier * 2, 0.2f, 0.2f);
            if (!m.Far)
                for (var along = Pier + 0.15f; along < width - Pier - 0.1f; along += 0.22f) m.Block(front, Stone, along, 4.95f, 0.11f, 0.3f, 0.07f, 0.05f, 0.03f);

            foreach (var (sill, height, inner) in new[] { (5.95f, 2.15f, Pier), (10.05f, 1.85f, 0.3f), (13.75f, 1.85f, 0.3f) })
            {
                var bay = (width - inner * 2) / 4;
                for (var i = 0; i < 4; i++)
                    Group3Window(m, front, inner + bay * (i + 0.5f), sill, bay - 0.2f, height, Sash, Stone, 1, 0.14f);
                if (m.Far) continue;
                for (var i = 0; i <= 4; i++)
                {
                    if (i is 0 or 4 && inner == Pier) continue;
                    var along = inner + bay * i;
                    m.Block(front, Stone, along, sill + height / 2, 0.13f, height, 0.14f);
                    m.Block(front, Stone, along, sill + height + 0.06f, 0.18f, 0.14f, 0.18f);
                }
            }

            Group3Cornice(m, front, Brownstone, 9, 0.9f, 0.42f, 0.2f);
            Group3Cornice(m, front, Brownstone, 12.35f, 1.05f, 0.5f, 0.24f);
            Group3Cornice(m, front, Stone, 15.75f, 0.4f, 0.26f);

            // The pediment, with the blank panel where a name was cut.
            const float Back = -0.4f;
            m.Panel(Stone, front.Out, front.P(0, Parapet), front.P(width, Parapet), front.P(width / 2, Peak));
            m.Panel(Stone, -front.Out, front.P(0, Parapet, Back), front.P(width, Parapet, Back), front.P(width / 2, Peak, Back));
            // The copings are solid, so no sky shows under them from the street.
            foreach (var end in new[] { 0f, width })
            {
                Vector3 foot = front.P(end, Parapet, -0.1f), top = front.P(width / 2, Peak, -0.1f), run = top - foot;
                var up = Vector3.Cross(front.Out, run).normalized;
                m.Shape.Box((foot + top) / 2, V(run.magnitude + 0.08f, 0.16f, 0.62f), 0, Brownstone, 0, Quaternion.LookRotation(front.Out, up.y < 0 ? -up : up));
            }
            m.Block(front, Brownstone, width / 2, 16.65f, width * 0.6f, 0.46f, 0.1f, 0.03f);
        }
    }
}
