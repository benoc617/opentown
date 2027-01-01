using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The three-storey clapboard house at Columbia and Main: a bay tower and a sunk doorway on the end, three
    /// decks of timber porches down the long side. Accent is the darker grey, Door the porches' timber.
    public static partial class LandmarkArt
    {
        const float CornerHouseBase = 1, CornerHouseStorey = 3.2f, CornerHouseEave = 10.6f, CornerHouseTop = 11.2f;

        static void CornerClapboardHouse(Maker m, Vector2[] outline)
        {
            for (var i = 0; i < outline.Length; i++)
            {
                var wall = CornerAWall(outline, i);
                m.Face(wall, Stone, 0, wall.Length, 0, CornerHouseBase);
                CornerHouseBoards(m, wall, Siding, 0, wall.Length, CornerHouseBase, CornerHouseTop);
                CornerABand(m, wall, Sash, 0, wall.Length, CornerHouseEave, CornerHouseEave + 0.35f, 0.12f);
                CornerABand(m, wall, Sash, 0, wall.Length, CornerHouseTop - 0.12f, CornerHouseTop + 0.05f, 0.28f);
            }
            NamedRiverRoof(m, Slate, outline, CornerHouseTop - 0.1f);

            // The end: the doorway on the left, the bay on the corner.
            var end = CornerAWall(outline, 8);
            const float door = 0.65f;
            CornerHouseBoards(m, end, Accent, 0, 1.3f, CornerHouseBase, CornerHouseEave, 0.03f);
            m.Face(end, ArtSlot.Door, 0.15f, 1.15f, 0.9f, 3.9f, 0.05f);
            m.Face(end, Dark, 0.35f, 0.95f, 0.95f, 3.2f, 0.07f);
            CornerABand(m, end, Sash, 0.05f, 1.25f, 3.9f, 4.15f, 0.2f);
            for (var step = 0; step < 4; step++) m.Block(end, Stone, door, 0.12f + step * 0.23f, 0.95f, 0.24f, 1.1f - step * 0.27f);
            foreach (var floor in new[] { 1, 2 }) CornerAPane(m, end, door, CornerHouseBase + 0.8f + floor * CornerHouseStorey, 0.6f, 1.7f, Sash);

            const float left = 1.35f, right = 3.5f, slant = 0.4f, out_ = 0.65f;
            var bay = new[] { end.P(left, 0), end.P(left + slant, 0, out_), end.P(right - slant, 0, out_), end.P(right, 0) };
            for (var i = 0; i < 3; i++)
            {
                var face = new Wall(bay[i], bay[i + 1], Vector3.Cross(Vector3.up, bay[i + 1] - bay[i]) * (Vector3.Dot(Vector3.Cross(Vector3.up, bay[i + 1] - bay[i]), end.Out) > 0 ? 1 : -1));
                m.Face(face, Stone, 0, face.Length, 0, CornerHouseBase);
                CornerHouseBoards(m, face, Siding, 0, face.Length, CornerHouseBase, CornerHouseTop);
                foreach (var (low, high, proud) in new[] { (4.05f, 4.3f, 0.14f), (7.25f, 7.5f, 0.14f), (CornerHouseEave, CornerHouseEave + 0.3f, 0.16f), (CornerHouseTop - 0.1f, CornerHouseTop + 0.15f, 0.34f) })
                    CornerABand(m, face, Sash, 0, face.Length, low, high, proud);
                if (!m.Far)
                    for (var along = 0.12f; along < face.Length; along += 0.3f) m.Block(face, Sash, along, CornerHouseTop - 0.25f, 0.09f, 0.3f, 0.24f);
                for (var floor = 0; floor < 3; floor++)
                {
                    var sill = CornerHouseBase + 0.75f + floor * CornerHouseStorey;
                    if (i == 1)
                        foreach (var at in new[] { -0.3f, 0.3f }) CornerAPane(m, face, face.Length / 2 + at, sill, 0.42f, 1.8f, Sash);
                }
                if (!m.Far) m.Block(face, Sash, 0.04f, (CornerHouseBase + CornerHouseEave) / 2, 0.1f, CornerHouseEave - CornerHouseBase, 0.05f);
            }
            m.Panel(Slate, Vector3.up, bay[0] + Vector3.up * CornerHouseTop, bay[1] + Vector3.up * CornerHouseTop, bay[2] + Vector3.up * CornerHouseTop, bay[3] + Vector3.up * CornerHouseTop);

            CornerHousePorch(m, CornerAWall(outline, 7), 0.6f, 2.4f);
            CornerHousePorch(m, CornerAWall(outline, 5), 0, 2.87f);
            foreach (var edge in new[] { 3, 1 })
            {
                var wall = CornerAWall(outline, edge);
                for (var floor = 0; floor < 3; floor++) CornerAPane(m, wall, wall.Length / 2, CornerHouseBase + 1 + floor * CornerHouseStorey, 0.55f, 1.4f, Sash);
                if (edge == 3) CornerHouseBoards(m, wall, Sash, 0, 0.35f, CornerHouseBase, CornerHouseEave, 0.03f);
            }
        }

        static void CornerHouseBoards(Maker m, Wall wall, ArtSlot slot, float from, float to, float low, float high, float proud = 0) =>
            m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), slot, wall.Out, wall.P(from, low, proud), wall.P(to, low, proud), wall.P(to, high, proud), wall.P(from, high, proud));

        static void CornerHousePorch(Maker m, Wall wall, float from, float to)
        {
            const float deep = 0.65f;
            m.Face(wall, ArtSlot.Door, from, to, CornerHouseBase, CornerHouseEave, 0.03f);
            for (var floor = 0; floor <= 3; floor++)
            {
                var up = CornerHouseBase + floor * CornerHouseStorey;
                m.Shape.Box(wall.P((from + to) / 2, up + (floor == 3 ? 0.1f : 0), deep / 2), V(to - from, 0.24f, deep), 0, Sash, 0, wall.Turn);
                if (floor == 3) break;
                m.Face(wall, Dark, from + 0.25f, from + 0.8f, up + 0.15f, up + 2.35f, 0.05f);
                m.Face(wall, Glass, to - 0.85f, to - 0.3f, up + 0.9f, up + 2.3f, 0.05f);
                m.Block(wall, Metal, (from + to) / 2, up + 1.1f, to - from, 0.08f, 0.06f, deep - 0.08f);
                if (m.Far) continue;
                for (var along = from + 0.15f; along < to; along += 0.17f) m.Block(wall, Metal, along, up + 0.6f, 0.035f, 0.95f, 0.035f, deep - 0.06f);
            }
            foreach (var along in new[] { from + 0.08f, (from + to) / 2, to - 0.08f })
                m.Block(wall, Sash, along, (CornerHouseBase + CornerHouseEave) / 2, 0.13f, CornerHouseEave - CornerHouseBase, 0.13f, deep - 0.13f);
        }
    }
}
