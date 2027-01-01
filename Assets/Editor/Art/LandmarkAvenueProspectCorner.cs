using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Prospect Street corner: a three-storey clapboard house and a two-storey brick block over one run of
    /// cream stone shopfronts. Dark is the blank sign boards.
    public static partial class LandmarkArt
    {
        const float ProspectShop = 4.4f, ProspectEave = 9.3f, ProspectBrickTop = 8.7f;

        static void AvenueProspectCorner(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 0);
            var north = Group2Edge(outline, 1);
            var south = Group2Edge(outline, 3);
            var rear = Group2Edge(outline, 2);
            m.Face(south, Brick, 0, south.Length, 0, ProspectBrickTop - 0.2f);
            m.Face(rear, Brick, 0, rear.Length, 0, ProspectBrickTop - 0.2f);
            var split = front.Length * 0.57f;

            void Boards(Wall wall, float from, float to) =>
                m.Shape.Panel(new Vector2(Walls.Bay, Walls.Storey), Siding, wall.Out, wall.P(from, ProspectShop), wall.P(to, ProspectShop), wall.P(to, ProspectEave), wall.P(from, ProspectEave));

            Boards(front, 0, split);
            Boards(north, 0, north.Length);
            Boards(rear, 0, rear.Length);
            // The clapboard house stands above the brick block, so its south gable shows.
            var depth = north.Length;
            m.Face(new Wall(front.P(split, 0), front.P(split, 0, -depth), front.Along), Siding, 0, depth, ProspectBrickTop - 0.4f, ProspectEave);
            foreach (var along in new[] { 0.08f, split - 0.08f }) m.Block(front, Sash, along, (ProspectShop + ProspectEave) / 2, 0.16f, ProspectEave - ProspectShop, 0.08f);
            Group2Band(m, north, Sash, ProspectEave - 0.35f, ProspectEave, 0.3f);
            Group2Band(m, new Wall(front.P(0, 0), front.P(split, 0), front.Out), Sash, ProspectEave - 0.35f, ProspectEave, 0.3f);

            var pitch = split / 5;
            var flank = north.Length / 8;
            foreach (var sill in new[] { 5.05f, 7.25f })
            {
                for (var i = 0; i < 5; i++) Group2Window(m, front, pitch * (i + 0.5f), sill, 0.7f, 1.3f, Sash, Sash);
                for (var i = 0; i < 8; i++) Group2Window(m, north, flank * (i + 0.5f), sill, 0.9f, 1.3f, Sash, Sash);
            }

            // The brick block: tall windows under white hoods and a bracketed cornice.
            m.Face(front, Brick, split, front.Length, ProspectShop, ProspectBrickTop);
            var bay = (front.Length - split - 0.2f) / 5;
            for (var i = 0; i < 5; i++)
            {
                var along = split + 0.1f + bay * (i + 0.5f);
                Group2Window(m, front, along, 5.05f, 0.65f, 1.9f, Sash, Trim);
                if (!m.Far) m.Block(front, Sash, along, 7.24f, 1, 0.14f, 0.22f);
            }
            var cornice = new Wall(front.P(split, 0), front.P(front.Length, 0), front.Out);
            Group2Band(m, cornice, Sash, 7.75f, 8.1f, 0.24f);
            Group2Band(m, cornice, Sash, 8.4f, ProspectBrickTop, 0.65f);
            if (!m.Far)
                for (var along = 0.2f; along < cornice.Length; along += 0.38f) m.Block(cornice, Sash, along, 8.25f, 0.14f, 0.32f, 0.4f);

            // One run of shopfronts under both.
            m.Face(front, Stone, 0, front.Length, 0, ProspectShop);
            var scale = front.Length / 12.9f;
            foreach (var (from, to, lights, door) in new[] { (0.35f, 4.3f, 5, 2), (5.1f, 7.8f, 3, 1), (8.35f, 9.35f, 1, 0), (9.9f, 12.55f, 3, -1) })
            {
                Group2Shop(m, front, from * scale, to * scale, 3.15f, Trim, lights, door);
                var wide = (to - from) * scale * (door == 0 ? 0.9f : 0.75f);
                var middle = (from + to) / 2 * scale;
                m.Block(front, Dark, middle, 3.7f, wide, 0.48f, 0.08f, 0.04f);
                if (!m.Far)
                    foreach (var at in new[] { -0.3f, 0.3f }) m.Block(front, Dark, middle + at * wide, 4.12f, 0.16f, 0.12f, 0.3f, 0.06f);
            }
            foreach (var along in new[] { 0.17f, 4.7f, 8.1f, 9.6f, 12.73f }) m.Block(front, Stone, along * scale, 1.6f, 0.34f, 3.2f, 0.18f);
            Group2Band(m, front, Stone, 4.2f, 4.5f, 0.32f);

            // The corner shop carries on round into Prospect Street.
            m.Face(north, Stone, 0, north.Length, 0, ProspectShop);
            var corner = Vector3.Distance(north.Start, front.Start) < 1;
            for (var i = 0; i < 4; i++)
            {
                var from = corner ? 0.35f + i * 3 : north.Length - 0.35f - (i + 1) * 3;
                Group2Shop(m, north, from, from + 2.7f, 3.15f, Trim, 3, i == 2 ? 1 : -1);
                m.Block(north, Dark, from + 1.35f, 3.7f, 2, 0.48f, 0.08f, 0.04f);
            }
            Group2Band(m, north, Stone, 4.2f, 4.5f, 0.32f);

            // A low hip over the house; a flat roof behind the brick parapet.
            float x0 = outline[0].x, x1 = outline[2].x - 0.1f, z1 = outline[1].y, z0 = z1 - split;
            m.Hip(x0, x1, z0, z1 - 0.3f, ProspectEave, 1.2f, 0.3f);
            Group2Roof(m, Metal, ProspectBrickTop - 0.4f, outline[0], new Vector2(outline[0].x, z0), new Vector2(x1, z0), outline[3]);
        }
    }
}
