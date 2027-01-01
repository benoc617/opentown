using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// One Kendall Square's building 500: a six-storey painted concrete mill, its narrow end on Cardinal
    /// Medeiros Avenue. Building 600 hides most of one long side and the low 400 the foot of the other.
    public static partial class LandmarkArt
    {
        static void KendallMill500(Maker m, Vector2[] outline)
        {
            const float Top = 25;
            var floors = new GroupDFloor[6];
            for (var i = 0; i < floors.Length; i++) floors[i] = new GroupDFloor(1.5f + 4 * i, i == 5 ? 2.2f : 2.9f, 4, i == 5 ? 2 : 4);
            var walls = Maker.Round(outline);
            foreach (var wall in walls) m.Face(wall, Paint, 0, wall.Length, 0, Top - 0.2f, 0.02f);

            // Cardinal Medeiros: the southern bay has a door and a vent at the street in place of a window.
            var end = walls[3];
            var bay = end.Length / 5;
            GroupDBays(m, end, bay, end.Length, 4, floors, Top);
            GroupDBays(m, end, 0, bay, 1, floors, Top, first: 1);
            GroupDPier(m, end, 0.25f, GroupDPierWide, 0, 5);
            m.Face(end, ArtSlot.Door, bay / 2 - 0.55f, bay / 2 + 0.55f, 0, 2.7f, 0.05f);
            GroupDLouvre(m, end, 0.35f, bay - 0.35f, 3.5f, 4.4f);
            GroupDLedge(m, end, White, 0, end.Length, 0, 0.35f, GroupDPierOut + 0.06f);

            // The far end and, above 400's roof, the south side.
            GroupDBays(m, walls[1], 0, walls[1].Length, 4, floors, Top);
            var south = walls[2];
            GroupDBays(m, south, 0, south.Length, 22, floors, Top, first: 1);
            // The court past 600's end.
            var north = walls[0];
            GroupDBays(m, north, 54, north.Length, 4, floors, Top);

            GroupDRoof(m, outline, Top);
            GroupDPlant(m, south, 22, 12, 3, 5, Top - 0.5f, 3);
            GroupDPlant(m, south, 46, 7, 3.5f, 4, Top - 0.5f, 2);
        }
    }
}
