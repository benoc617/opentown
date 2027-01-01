using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The apartments the map spells "Propect": two brick wings and a back range round a garden court that
    /// opens on Harvard Street.
    public static partial class LandmarkArt
    {
        static void NamedPropectApartments(Maker m, Vector2[] outline)
        {
            var local = NamedGroup3Frame(m, outline, -0.985f, -0.17f);
            foreach (var wall in Maker.Round(local))
            {
                var across = NamedGroup3Ordered(wall);
                var middle = wall.P(wall.Length / 2, 0);
                var court = Mathf.Abs(middle.x) < 6 && middle.z < 6;
                // The back is in no picture.
                if (across.Length < 2.6f || across.Out.z > 0.8f) NamedGroup3Flats(m, across, Enumerable.Empty<(float, float)>());
                else if (court && wall.Length > 15)
                    NamedGroup3Flats(m, across, new[] { (1.5f, 1.2f), (4f, 0.75f), (6.4f, 1.2f), (9.8f, -1f), (13.2f, 1.2f), (15.6f, 0.75f), (18.1f, 1.2f) });
                else if (court)
                    NamedGroup3Flats(m, across, new[] { (1.3f, 1.2f), (across.Length / 2, -1f), (across.Length - 1.3f, 1.2f) });
                else
                {
                    NamedGroup3Flats(m, across, NamedGroup3Even(across, 2.7f).Select(bay => (bay.Item1, across.Length < 7 ? 1f : bay.Item2)));
                    // The blank stone tablet on each wing's end.
                    if (wall.Out.z < -0.9f) m.Block(across, Stone, across.Length / 2, 4.2f, 0.7f, 0.9f, 0.1f);
                }
            }
            Group3Roof(m, local, NamedGroup3FlatsRoof - 0.4f);
            if (m.Far) return;
            foreach (var x in new[] { -8.5f, 8.4f }) NamedGroup3Box(m, Brick, x - 0.5f, x + 0.5f, 12, 13.6f, -4, -3);
            // The paths across the court.
            NamedGroup3Box(m, Stone, -0.8f, 0.8f, 0.01f, 0.05f, -15, 4.6f);
        }
    }
}
