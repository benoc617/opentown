using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Clinton Apartments: a long brick front on Harvard Street with two white doorways.
    public static partial class LandmarkArt
    {
        static void NamedClintonApartments(Maker m, Vector2[] outline)
        {
            var local = NamedGroup3Frame(m, outline, -0.977f, -0.211f);
            foreach (var wall in Maker.Round(local))
            {
                var across = NamedGroup3Ordered(wall);
                if (wall.Out.z < -0.9f && wall.Length > 20)
                {
                    // Placed by their own X along the front, doors at negative width.
                    var bays = new[] { (-17.9f, 1.2f), (-15.4f, 0.75f), (-13f, 1.2f), (-10.2f, -1f), (-7.4f, 1.2f), (-5f, 0.75f), (-2.6f, 1.2f), (0f, 1.2f), (2.7f, -1f), (5.5f, 1.2f), (7.9f, 0.75f), (10.3f, 1.2f), (12.8f, 1.2f), (15.1f, 0.75f), (17.1f, 1.2f) };
                    var start = across.Start.x;
                    NamedGroup3Flats(m, across, bays.Select(bay => (bay.Item1 - start, bay.Item2)));
                }
                else NamedGroup3Flats(m, across, across.Length > 2 && across.Out.z < 0.8f ? NamedGroup3Even(across, 2.8f) : Enumerable.Empty<(float, float)>());
            }
            Group3Roof(m, local, NamedGroup3FlatsRoof - 0.4f);
            if (m.Far) return;
            foreach (var x in new[] { -12f, 1f, 11f }) NamedGroup3Box(m, Brick, x - 0.5f, x + 0.5f, 12, 13.6f, 0, 1);
        }
    }
}
