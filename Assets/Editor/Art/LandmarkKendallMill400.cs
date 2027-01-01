using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The low loading range between the mill blocks: black ribbed metal, a deep open dock on Cardinal Medeiros
    /// Avenue with red steel overhead and yellow guard rails, and a railed roof. Paint is the dock's walls.
    public static partial class LandmarkArt
    {
        const float Mill400Top = 6.4f, Mill400Head = 4.5f;

        static void KendallMill400(Maker m, Vector2[] outline)
        {
            var walls = Maker.Round(outline);
            for (var i = 0; i < walls.Length; i++)
            {
                var wall = walls[i];
                if (i != 2)
                {
                    m.Face(wall, Trim, 0, wall.Length, 0, Mill400Top);
                    Mill400Ribs(m, wall, 0, wall.Length, 0, Mill400Top);
                    if (i == 0)
                    {
                        m.Face(wall, Dark, 1.5f, 4.5f, 0, 3.6f, 0.08f);
                        m.Face(wall, Metal, 5.5f, 6.7f, 0, 2.8f, 0.08f);
                    }
                    continue;
                }
                Mill400Dock(m, wall);
            }
            GroupCRoof(m, Slate, outline, Mill400Top - 0.2f);
            m.Shape.Box(V(-2, Mill400Top + 0.4f, 0), V(4, 1.2f, 9), 0, Metal, 0, Quaternion.Euler(0, -15, 0));
        }

        static void Mill400Ribs(Maker m, Wall wall, float from, float to, float low, float high)
        {
            for (var at = from + 0.2f; at < to - 0.1f; at += m.Far ? 2.2f : 0.45f) m.Face(wall, Dark, at, at + 0.1f, low, high, 0.04f);
        }

        /// Seen from the street the wider panel of metal is on the left, which is the far end of the edge.
        static void Mill400Dock(Maker m, Wall wall)
        {
            const float deep = 7, from = 0.4f;
            var to = wall.Length - 1.9f;
            m.Face(wall, Trim, 0, from, 0, Mill400Head);
            m.Face(wall, Trim, to, wall.Length, 0, Mill400Head);
            m.Face(wall, Trim, 0, wall.Length, Mill400Head, Mill400Top, 0.06f);
            Mill400Ribs(m, wall, to, wall.Length, 0, Mill400Head);
            var ribs = new Wall(wall.P(0, 0, 0.06f), wall.P(wall.Length, 0, 0.06f), wall.Out);
            Mill400Ribs(m, ribs, 0, wall.Length, Mill400Head, Mill400Top);

            m.Panel(Stone, Vector3.up, wall.P(from, 0.06f), wall.P(to, 0.06f), wall.P(to, 0.06f, -deep), wall.P(from, 0.06f, -deep));
            m.Panel(Paint, wall.Along, wall.P(from, 0), wall.P(from, Mill400Head), wall.P(from, Mill400Head, -deep), wall.P(from, 0, -deep));
            m.Panel(Paint, -wall.Along, wall.P(to, 0), wall.P(to, Mill400Head), wall.P(to, Mill400Head, -deep), wall.P(to, 0, -deep));
            m.Face(wall, Paint, from, to, 0, Mill400Head, -deep);
            m.Panel(Dark, Vector3.down, wall.P(from, Mill400Head), wall.P(to, Mill400Head), wall.P(to, Mill400Head, -deep), wall.P(from, Mill400Head, -deep));
            m.Face(wall, Dark, from + 1.2f, from + 2.6f, 0.06f, 3, -deep + 0.05f);
            // The sign is a blank board.
            m.Block(wall, Dark, wall.Length / 2 - 0.3f, 5.1f, 3, 0.6f, 0.1f, 0.08f);

            Vector3 P(float along, float up, float proud) => wall.P(along, up, proud);
            if (!m.Far)
            {
                for (var back = 1.4f; back < deep; back += 1.7f)
                {
                    m.Shape.Box(P((from + to) / 2, Mill400Head - 0.22f, -back), V(to - from, 0.4f, 0.25f), 0, Red, 0, wall.Turn);
                    m.Shape.Box(P((from + to) / 2, Mill400Head - 0.48f, -back + 0.6f), V(2.4f, 0.08f, 0.18f), 0, Lens, 0, wall.Turn);
                }
                foreach (var at in new[] { from + 0.25f, to - 0.25f })
                {
                    m.Shape.Tube(0.07f, Accent, 6, P(at, 0, 0.5f), P(at, 1.1f, 0.5f), P(at, 1.1f, -1.2f), P(at, 0, -1.2f));
                    m.Shape.Tube(0.05f, Accent, 4, P(at, 1.1f, -1.2f), P(at, 1.1f, -deep + 0.5f));
                }
                for (var at = 0.15f; at <= wall.Length - 0.1f; at += (wall.Length - 0.3f) / 7) m.Shape.Tube(0.04f, Dark, 4, P(at, Mill400Top - 0.2f, -0.15f), P(at, Mill400Top + 1.1f, -0.15f));
            }
            foreach (var up in new[] { 0.45f, 0.75f, 1.1f })
                m.Shape.Tube(0.035f, Dark, 4, P(0, Mill400Top + up, -0.15f), P(wall.Length, Mill400Top + up, -0.15f));
        }
    }
}
