using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The long brick factory turned to housing: five storeys of segment-headed windows over a low ground row,
    /// piers and a corbelled cornice along Green Street. Accent is the darker brick of the window heads.
    public static partial class LandmarkArt
    {
        const float BiscuitTop = 22.5f;

        static void NamedBiscuitWorks(Maker m, Vector2[] outline)
        {
            // Sill, springing and rise of each row.
            var rows = new[] { (0.5f, 1.9f, 0.3f), (4.1f, 7.1f, 0.35f), (9f, 11.8f, 0.35f), (13.5f, 15.9f, 0.3f), (17.7f, 19.9f, 0.3f) };
            foreach (var wall in Maker.Round(outline))
            {
                m.Face(wall, Brick, 0, wall.Length, 0, BiscuitTop);
                if (!m.Far) m.Block(wall, Trim, wall.Length / 2, BiscuitTop + 0.15f, wall.Length + 0.2f, 0.35f, 0.25f);
                if (wall.Length < 2.4f) continue;
                var green = wall.Out.x > 0.9f;
                var bays = Mathf.Max(1, Mathf.RoundToInt(wall.Length / 2.6f));
                var bay = wall.Length / bays;
                // The blank brick end on a concrete base, north on Green Street.
                bool Blank(float along) => green && wall.P(along, 0).z > 27;
                for (var i = 0; i < bays; i++)
                {
                    var at = bay * (i + 0.5f);
                    if (Blank(at))
                    {
                        m.Face(wall, Stone, bay * i, bay * (i + 1), 0, 5, 0.03f);
                        continue;
                    }
                    var wide = Mathf.Min(1.35f, bay - 0.9f);
                    if (m.Far)
                    {
                        m.Face(wall, Glass, at - wide / 2, at + wide / 2, 4.1f, 20.1f, 0.05f);
                        continue;
                    }
                    foreach (var (sill, spring, rise) in rows) BiscuitWindow(m, wall, at, sill, spring, wide / 2, rise);
                }
                if (!green) continue;
                for (var i = 0; i <= bays; i++)
                {
                    var at = Mathf.Clamp(bay * i, 0.2f, wall.Length - 0.2f);
                    if (!Blank(at)) m.Block(wall, Brick, at, BiscuitTop / 2, 0.42f, BiscuitTop, 0.18f);
                }
                m.Block(wall, Brick, wall.Length / 2, BiscuitTop - 0.6f, wall.Length, 0.55f, 0.3f);
                if (!m.Far)
                    for (var at = 0.3f; at < wall.Length; at += 0.55f) m.Block(wall, Brick, at, BiscuitTop - 1.05f, 0.26f, 0.35f, 0.24f);
            }
            NamedRiverRoof(m, Slate, outline, BiscuitTop);
            m.Shape.Box(V(3, BiscuitTop + 1.4f, 25), V(5, 2.8f, 6), 0, Brick, 0, unit: new Vector2(Walls.Bay, Walls.Storey));
        }

        static void BiscuitWindow(Maker m, Wall wall, float along, float sill, float spring, float half, float rise)
        {
            m.Panel(Glass, wall.Out, wall.P(along - half, sill, 0.04f), wall.P(along - half, spring, 0.04f), wall.P(along - half / 2, spring + rise * 0.75f, 0.04f), wall.P(along, spring + rise, 0.04f),
                wall.P(along + half / 2, spring + rise * 0.75f, 0.04f), wall.P(along + half, spring, 0.04f), wall.P(along + half, sill, 0.04f));
            foreach (var side in new[] { -1f, 1f })
                m.Panel(Accent, wall.Out, wall.P(along + side * (half + 0.14f), spring, 0.06f), wall.P(along + side * (half + 0.1f), spring + 0.4f, 0.06f), wall.P(along, spring + rise + 0.4f, 0.06f), wall.P(along, spring + rise, 0.06f));
            m.Face(wall, Stone, along - half - 0.1f, along + half + 0.1f, sill - 0.2f, sill, 0.08f);
            m.Face(wall, Sash, along - half, along + half, (sill + spring) / 2, (sill + spring) / 2 + 0.08f, 0.06f);
            m.Face(wall, Sash, along - 0.03f, along + 0.03f, sill, spring + rise, 0.065f);
        }
    }
}
