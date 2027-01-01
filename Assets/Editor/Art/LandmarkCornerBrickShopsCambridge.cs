using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Red brick with a black shopfront on Cambridge Street, turning into a browner front with pale awnings on
    /// Hampshire Street. Brownstone is that browner brick, Paint the papered glass, Accent the awnings.
    public static partial class LandmarkArt
    {
        static void CornerBrickShopsCambridge(Maker m, Vector2[] outline)
        {
            const float Ground = 4.4f, Roof = 11.9f, Front = 11.1f;
            var south = CornerBEdge(outline, 0);
            var east = CornerBEdge(outline, 1);
            var north = CornerBEdge(outline, 2);
            var west = CornerBEdge(outline, 3);
            var split = west.Length * 0.57f;

            foreach (var wall in new[] { south, east, north }) CornerBFill(m, wall, Brick, 0, wall.Length, 0, Roof);
            CornerBFill(m, west, Brick, split, west.Length, 0, Roof);
            CornerBFill(m, west, Brownstone, 0, split, 0, Front);
            m.Face(CornerBLine(west.P(split, 0, -3), west.P(split, 0)), Brick, 0, 3, Front - 0.3f, Roof);
            CornerBFill(m, west, Brick, 0, split, Front - 0.3f, Roof, -3);

            void Cornice(Wall wall)
            {
                m.Band(wall, Brick, Roof - 0.8f, 0.22f, 0.18f);
                m.Band(wall, Trim, Roof - 0.35f, 0.4f, 0.5f);
                m.Band(wall, Trim, Roof, 0.16f, 0.75f);
                if (!m.Far)
                    for (var along = 0.25f; along < wall.Length; along += 0.6f) m.Block(wall, Trim, along, Roof - 0.65f, 0.18f, 0.28f, 0.34f);
            }

            foreach (var wall in new[] { south, east, CornerBLine(west.P(split, 0), west.P(west.Length, 0)) }) Cornice(wall);

            void Upper(Wall wall, float along)
            {
                foreach (var sill in new[] { 5.3f, 8.35f }) CornerBWindow(m, wall, along, sill, 1.05f, 1.9f, Dark, Stone, 1, 0.3f);
            }

            for (var i = 0; i < 5; i++) Upper(south, south.Length * (i + 0.5f) / 5);
            for (var i = 0; i < 7; i++) Upper(east, east.Length * (i + 0.5f) / 7);
            for (var i = 0; i < 3; i++) Upper(west, split + (west.Length - split) * (i + 0.5f) / 3);

            void Black(Wall wall, float from, float to)
            {
                CornerBShop(m, wall, from, to, 0.35f, 3.75f, Dark, 1.15f);
                for (var at = from + 0.15f; at + 0.9f < to; at += 1.15f) CornerBFill(m, wall, Paint, at, at + 0.85f, 0.45f, 2.9f, 0.05f);
                m.Block(wall, Dark, (from + to) / 2, 4.15f, to - from + 0.2f, 0.6f, 0.2f);
            }

            Black(south, 1.6f, south.Length - 0.3f);
            CornerBDoor(m, south, 0.75f, 0.05f, 0.9f, Dark, Dark);
            m.Block(south, Dark, 0.15f, 5.2f, 0.12f, 3.2f, 0.7f, 0.05f);
            Black(west, split + 0.3f, west.Length - 0.3f);
            Black(east, 0.3f, 7);
            foreach (var at in new[] { 8.8f, 11.4f, 14 }) CornerBWindow(m, east, at, 1.3f, 1.4f, 2, Dark, Stone);

            var middle = (split + west.Length) / 2;
            var halfWide = (west.Length - split) / 2;
            CornerBShape(m, west, Brick, 0.01f, (middle - halfWide, Roof), (middle + halfWide, Roof), (middle, Roof + 1.4f));
            CornerBShape(m, new Wall(west.P(0, 0), west.P(west.Length, 0), -west.Out), Brick, 0.25f, (middle - halfWide, Roof), (middle + halfWide, Roof), (middle, Roof + 1.4f));
            foreach (var side in new[] { -1f, 1f }) m.Shape.Tube(0.14f, Trim, 4, west.P(middle + side * halfWide, Roof + 0.08f, 0.1f), west.P(middle, Roof + 1.48f, 0.1f));

            foreach (var at in new[] { split * 0.27f, split * 0.73f })
                foreach (var sill in new[] { 5.35f, 8.2f })
                    CornerBWindow(m, west, at, sill, split * 0.28f, 1.75f, Trim, Stone, 3, 0.28f);
            foreach (var up in new[] { 5.0f, 7.5f, 10.4f }) m.Band(new Wall(west.P(0, 0), west.P(split, 0), west.Out), Stone, up, 0.14f, 0.12f);
            m.Block(west, Stone, split / 2, Front + 0.08f, split + 0.2f, 0.22f, 0.4f, -0.1f);
            m.Block(west, Red, split / 2, 4.3f, split - 0.6f, 0.7f, 0.12f);
            CornerBShop(m, west, 0.3f, split * 0.38f, 0.5f, 3.2f, Dark);
            CornerBShop(m, west, split * 0.52f, split - 0.3f, 0.5f, 3.2f, Dark);
            CornerBDoor(m, west, split * 0.45f, 0.05f, 1.1f, Dark, Trim);
            for (var i = 0; i < 3; i++) CornerBAwning(m, west, Accent, 0.3f + (split - 0.6f) * i / 3 + 0.08f, 0.3f + (split - 0.6f) * (i + 1) / 3 - 0.08f, 3.7f, 0.65f, 1.15f);
            foreach (var along in new[] { 0.15f, split - 0.15f }) m.Block(west, Brownstone, along, Front / 2, 0.3f, Front, 0.14f);

            var ring = CornerBRing(outline);
            CornerBCap(m, Dark, Roof - 0.35f, ring[0], ring[1], ring[2], west.P(0, 0, -3), west.P(split, 0, -3), west.P(split, 0));
            CornerBCap(m, Dark, Front - 0.3f, ring[3], west.P(split, 0), west.P(split, 0, -3), west.P(0, 0, -3));
        }
    }
}
