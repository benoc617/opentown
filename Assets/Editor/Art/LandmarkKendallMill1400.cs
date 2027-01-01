using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Building 1400: the long five-storey painted concrete front on Binney Street, with two small gables, a
    /// tower with louvred openings and under it a two-storey way through lined in timber (Door). The sign over
    /// the way through is a blank board.
    public static partial class LandmarkArt
    {
        const float KendallMill1400Top = 21, KendallMill1400Tower = 25.6f, KendallMill1400Way = 8.4f;

        static void KendallMill1400(Maker m, Vector2[] outline)
        {
            const float Top = KendallMill1400Top;
            var floors = new[]
            {
                new GroupDFloor(1.3f, 2.9f, 2, 2), new GroupDFloor(5.4f, 2.6f, 4, 3), new GroupDFloor(9.2f, 2.5f, 4, 3),
                new GroupDFloor(13, 2.5f, 4, 3), new GroupDFloor(17.4f, 2.1f, 4, 2),
            };
            var walls = Maker.Round(outline);
            // The way through is between these distances along the eastern stretch of the front.
            const float From = 11.5f, To = 22.84f;
            var front = walls[3];
            for (var i = 0; i < walls.Length; i++)
                if (i != 3) m.Face(walls[i], Paint, 0, walls[i].Length, 0, Top - 0.2f, 0.02f);
            m.Face(front, Paint, 0, From, 0, Top - 0.2f, 0.02f);
            m.Face(front, Paint, From, To, KendallMill1400Way, Top - 0.2f, 0.02f);
            m.Face(front, Paint, To, front.Length, 0, Top - 0.2f, 0.02f);

            var west = walls[2];
            GroupDBays(m, west, 0, west.Length, 17, floors, Top);
            GroupDBays(m, front, 0, From, 5, floors, Top);
            GroupDBays(m, front, From, 20.5f, 4, floors, Top, first: 2);
            var bay = (front.Length - 20.5f) / 5;
            GroupDBays(m, front, 20.5f, To, 1, floors, Top, first: 2);
            GroupDBays(m, front, 20.5f + bay, front.Length, 4, floors, Top);

            // The band over the fourth storey and the base course.
            GroupDLedge(m, west, White, 0, west.Length, 16.2f, 16.55f, GroupDPierOut + 0.1f);
            GroupDLedge(m, front, White, 0, front.Length, 16.2f, 16.55f, GroupDPierOut + 0.1f);
            GroupDLedge(m, west, White, 0, west.Length, 0, 0.4f, GroupDPierOut + 0.05f);
            GroupDLedge(m, front, White, 0, From, 0, 0.4f, GroupDPierOut + 0.05f);
            GroupDLedge(m, front, White, To, front.Length, 0, 0.4f, GroupDPierOut + 0.05f);

            // The end toward Cardinal Medeiros: a blank strip with the downpipe between two and one window bays.
            var end = walls[1];
            GroupDBays(m, end, 0, 2.5f, 1, floors, Top);
            GroupDBays(m, end, 4.3f, end.Length, 2, floors, Top);
            // The eastern end and the short stretch of the back that shows.
            GroupDBays(m, walls[4], 0, walls[4].Length, 3, floors, Top);
            GroupDBays(m, walls[5], 0, 12, 5, floors, Top);

            GroupDRoof(m, outline, Top);
            if (!m.Far)
                foreach (var (wall, at) in new[] { (west, 9.2f), (west, 27.7f), (front, 9.2f), (front, 27.18f), (end, 3.4f) })
                    m.Shape.Tube(0.09f, Sash, 6, wall.P(at, 0, GroupDPierOut + 0.1f), wall.P(at, Top - 0.3f, GroupDPierOut + 0.1f));

            foreach (var at in new[] { 4.6f, 27.2f }) KendallMill1400Gable(m, front, at);
            KendallMill1400Stair(m, front, From, 20.5f);
            KendallMill1400Passage(m, front, From, To);
            GroupDPlant(m, west, 17, 14, 2, 4, Top - 0.5f, 2.2f);
        }

        static void KendallMill1400Gable(Maker m, Wall wall, float along)
        {
            const float Half = 2.4f, Proud = GroupDPierOut + 0.04f;
            const float Foot = KendallMill1400Top - 0.25f, Peak = KendallMill1400Top + 1.9f;
            m.Panel(Paint, wall.Out, wall.P(along - Half, Foot, Proud), wall.P(along + Half, Foot, Proud), wall.P(along, Peak, Proud));
            m.Panel(Paint, -wall.Out, wall.P(along - Half, Foot, -0.1f), wall.P(along + Half, Foot, -0.1f), wall.P(along, Peak, -0.1f));
            foreach (var side in new[] { -1f, 1f })
            {
                var normal = wall.Along * side * (Peak - Foot) + Vector3.up * Half;
                m.Panel(White, normal, wall.P(along + side * (Half + 0.15f), Foot, Proud + 0.12f), wall.P(along, Peak + 0.18f, Proud + 0.12f),
                    wall.P(along, Peak + 0.18f, -0.15f), wall.P(along + side * (Half + 0.15f), Foot, -0.15f));
            }
            m.Panel(Dark, wall.Out, wall.P(along, Foot + 0.35f, Proud + 0.02f), wall.P(along + 0.45f, Foot + 0.8f, Proud + 0.02f),
                wall.P(along, Foot + 1.25f, Proud + 0.02f), wall.P(along - 0.45f, Foot + 0.8f, Proud + 0.02f));
        }

        /// The tower: one storey above the roof, four louvred openings to the street.
        static void KendallMill1400Stair(Maker m, Wall wall, float from, float to)
        {
            const float Foot = KendallMill1400Top - 0.5f, High = KendallMill1400Tower, Deep = 6, Proud = 0.2f;
            var middle = (from + to) / 2;
            var face = new Wall(wall.P(from, 0, Proud), wall.P(to, 0, Proud), wall.Out);
            m.Block(wall, Paint, middle, (Foot + High) / 2, to - from, High - Foot, Deep, Proud - Deep);
            var bay = face.Length / 4;
            for (var i = 0; i < 4; i++) GroupDLouvre(m, face, bay * i + 0.4f, bay * (i + 1) - 0.4f, 21.5f, 24, 0.03f);
            for (var i = 0; i <= 4; i++) GroupDPier(m, face, bay * i, GroupDPierWide, Foot, High - 0.2f, 0.18f);
            GroupDLedge(m, face, White, -0.15f, face.Length + 0.15f, High - 0.25f, High + 0.1f, 0.28f);
        }

        /// The way through: concrete columns in front of a deep opening lined with timber slats.
        static void KendallMill1400Passage(Maker m, Wall wall, float from, float to)
        {
            const float Head = KendallMill1400Way, Deep = -3.2f;
            m.Face(wall, Dark, from, to, 0, Head, Deep);
            m.Panel(ArtSlot.Door, Vector3.down, wall.P(from, Head, 0), wall.P(to, Head, 0), wall.P(to, Head, Deep), wall.P(from, Head, Deep));
            foreach (var (at, side) in new[] { (from, 1f), (to, -1f) })
                m.Panel(ArtSlot.Door, wall.Along * side, wall.P(at, 0, 0), wall.P(at, Head, 0), wall.P(at, Head, Deep), wall.P(at, 0, Deep));
            // The timber screen at the eastern end, and the glass doors beyond.
            m.Face(wall, ArtSlot.Door, to - 2.6f, to, 0, Head, -0.4f);
            m.Face(wall, Glass, from + 2.5f, from + 6.5f, 0, 3.2f, Deep + 0.05f);
            if (!m.Far)
            {
                for (var at = to - 2.5f; at < to; at += 0.3f) m.Face(wall, Dark, at, at + 0.06f, 0.1f, Head - 0.1f, -0.38f);
                for (var at = from + 0.5f; at < to - 2.8f; at += 0.6f) m.Face(wall, ArtSlot.Door, at, at + 0.12f, 4, Head, Deep + 0.06f);
                for (var at = from + 2.5f; at <= from + 6.5f; at += 1) m.Face(wall, Sash, at - 0.04f, at + 0.04f, 0, 3.2f, Deep + 0.07f);
            }
            foreach (var at in new[] { from + 0.2f, from + 3.2f, from + 6.2f, to - 2.7f, to - 0.2f })
                m.Block(wall, Paint, at, Head / 2, 0.45f, Head, 0.45f, -0.3f);
            m.Block(wall, Paint, (from + to) / 2, 4.35f, to - from, 0.35f, 0.3f, -0.25f);
            m.Block(wall, Sash, (from + to) / 2, 4.9f, to - from - 2.2f, 0.55f, 0.12f, GroupDPierOut);
        }
    }
}
