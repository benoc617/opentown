using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Building 700: six storeys of painted concrete with its end on Cardinal Medeiros Avenue, louvres in some
    /// street windows and a loading platform in the forecourt it shares with 1400.
    public static partial class LandmarkArt
    {
        static void KendallMill700(Maker m, Vector2[] outline)
        {
            const float Top = 25;
            var floors = new GroupDFloor[6];
            for (var i = 0; i < floors.Length; i++) floors[i] = new GroupDFloor(1.9f + 4 * i, i == 5 ? 2.1f : 2.9f, 4, i == 5 ? 2 : 4);
            var walls = Maker.Round(outline);
            foreach (var wall in walls) m.Face(wall, Paint, 0, wall.Length, 0, Top - 0.2f, 0.02f);

            var end = walls[3];
            var bay = end.Length / 5;
            GroupDBays(m, end, 0, end.Length, 5, floors, Top);
            for (var i = 0; i < 2; i++) GroupDLouvre(m, end, bay * i + 0.33f, bay * (i + 1) - 0.33f, 3.6f, 4.75f);
            GroupDLedge(m, end, White, 0, end.Length, 0, 0.4f, GroupDPierOut + 0.08f);
            if (!m.Far)
                // The old brick-filled panels under the street windows.
                for (var i = 0; i < 5; i++)
                {
                    float left = bay * i + 0.45f, right = bay * (i + 1) - 0.45f;
                    GroupDLedge(m, end, White, left, right, 1.15f, 1.23f, 0.08f);
                    GroupDLedge(m, end, White, left, right, 0.55f, 0.61f, 0.08f);
                }

            // The forecourt side: a blank bay at the corner, then windows as far as 1400 leaves them showing.
            var north = walls[0];
            GroupDPier(m, north, 0.25f, GroupDPierWide, 0, Top);
            GroupDBays(m, north, 2.6f, 11.2f, 4, floors, Top, first: 1);
            GroupDWindow(m, north, 3, 4.8f, 1.9f, 2.6f, 3, 3);
            m.Face(north, Dark, 6.4f, 7.5f, 1.15f, 3.7f, 0.05f);
            m.Block(north, Stone, 7.4f, 0.575f, 5.6f, 1.15f, 1.2f);
            m.Block(north, Accent, 7, 4.1f, 2.4f, 0.16f, 0.9f);
            if (!m.Far)
            {
                foreach (var (up, proud) in new[] { (4.5f, 0.45f), (5.1f, 0.55f) })
                    m.Shape.Tube(0.14f, Metal, 8, north.P(2.8f, up, proud), north.P(11, up, proud));
                m.Shape.Tube(0.18f, Metal, 8, north.P(9.4f, 1.15f, 0.55f), north.P(9.4f, 5.1f, 0.55f));
                for (var at = 4.7f; at <= 10.1f; at += 1.35f) m.Shape.Tube(0.035f, Gilt, 4, north.P(at, 1.15f, 1.1f), north.P(at, 2.2f, 1.1f));
                m.Shape.Tube(0.035f, Gilt, 4, north.P(4.7f, 2.2f, 1.1f), north.P(10.1f, 2.2f, 1.1f));
            }

            // The far end and the court past 600.
            GroupDBays(m, walls[1], 0, walls[1].Length, 5, floors, Top);
            GroupDBays(m, walls[2], 0, 13, 5, floors, Top);

            GroupDRoof(m, outline, Top);
            // The penthouse and plant along the roof.
            GroupDPlant(m, north, 16, 11, 2.5f, 6, Top - 0.5f, 3.4f);
            GroupDPlant(m, north, 44, 16, 3, 5, Top - 0.5f, 2.2f);
        }
    }
}
