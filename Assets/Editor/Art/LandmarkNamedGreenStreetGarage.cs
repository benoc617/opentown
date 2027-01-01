using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The low concrete car park on Green Street with painted deck fronts, a stair tower at its north end and a
    /// two-storey front of ribbon windows on Franklin Street. Accent, Red and Leaf are the mural's colours.
    public static partial class LandmarkArt
    {
        const float GarageHead = 2.4f, GarageDeck = 4, GarageGap = 5.2f, GarageTop = 6.9f, GarageStairs = 17;

        static void NamedGreenStreetGarage(Maker m, Vector2[] outline)
        {
            const float east = 12.35f, west = -14.15f, south = -24.4f;
            var front = new Wall(V(east, 0, south), V(east, 0, GarageStairs), Vector3.right);
            // The decks: two painted concrete bands with the dark of the floors between.
            var back = new Wall(V(east - 0.9f, 0, south), V(east - 0.9f, 0, GarageStairs), Vector3.right);
            m.Face(back, Dark, 0, back.Length, 0, GarageTop - 0.2f);
            foreach (var (low, high) in new[] { (GarageHead, GarageDeck), (GarageGap, GarageTop) })
            {
                m.Face(front, Paint, 0, front.Length, low, high);
                m.Panel(Paint, Vector3.down, front.P(0, low), front.P(front.Length, low), back.P(back.Length, low), back.P(0, low));
                m.Panel(Paint, Vector3.up, front.P(0, high), front.P(front.Length, high), back.P(back.Length, high), back.P(0, high));
            }
            const int columns = 7;
            for (var i = 0; i <= columns; i++) m.Block(front, Paint, 0.35f + (front.Length - 0.7f) * i / columns, GarageTop / 2, 0.7f, GarageTop + 0.3f, 0.12f);

            // Distances along the front are from its south end. The way in is a little south of the middle.
            const float wayFrom = 19.5f, wayTo = 26.5f, shopFrom = 12.5f, shopTo = 17.5f;
            var bay = (front.Length - 0.7f) / columns;
            for (var from = 0.7f; from + 0.5f < front.Length; from += bay)
            {
                var to = Mathf.Min(from + bay - 0.7f, front.Length);
                if (from < wayTo && to > wayFrom || from < shopTo && to > shopFrom) continue;
                m.Face(front, Paint, from, to, 0, 0.9f);
                if (!m.Far)
                    for (var x = from; x < to; x += 0.35f) m.Face(front, Metal, x, x + 0.04f, 0.9f, GarageHead, 0.01f);
            }
            m.Face(front, Glass, shopFrom, shopTo, 0.5f, GarageHead, 0.02f);
            m.Face(front, Paint, shopFrom, shopTo, 0, 0.5f, 0.02f);
            if (!m.Far)
            {
                for (var x = shopFrom; x <= shopTo + 0.01f; x += (shopTo - shopFrom) / 3) m.Block(front, Metal, x, GarageHead / 2, 0.1f, GarageHead, 0.1f);
                m.Shape.Box(V(east - 0.3f, 0.12f, south + (wayFrom + wayTo) / 2), V(1.2f, 0.25f, 0.35f), 0, Leaf, 0);
            }

            // The mural: shards of colour toward each end, and a pair of great eyes between.
            foreach (var (from, to, first, second) in new[] { (0.7f, 11.5f, Red, Leaf), (31f, front.Length, Accent, Red) })
            {
                m.Face(front, first, from, to, GarageHead, GarageDeck, 0.02f);
                m.Face(front, Accent, from, to, GarageGap, GarageTop, 0.02f);
                if (m.Far) continue;
                for (var x = from; x + 2.2f <= to; x += 2.2f)
                {
                    m.Panel(second, front.Out, front.P(x, GarageHead, 0.035f), front.P(x + 1.4f, GarageDeck, 0.035f), front.P(x + 2.2f, GarageHead, 0.035f));
                    m.Panel(Leaf, front.Out, front.P(x, GarageTop, 0.035f), front.P(x + 2.2f, GarageTop, 0.035f), front.P(x + 0.7f, GarageGap, 0.035f));
                    m.Panel(Red, front.Out, front.P(x + 0.7f, GarageGap, 0.04f), front.P(x + 1.5f, GarageGap + 0.9f, 0.04f), front.P(x + 2.1f, GarageGap, 0.04f));
                }
            }
            m.Face(front, Trim, 11.5f, 31, GarageHead, GarageDeck, 0.02f);
            m.Face(front, Trim, 11.5f, 31, GarageGap, GarageTop, 0.02f);
            foreach (var at in new[] { 16.5f, 24f })
            {
                const float up = (GarageHead + GarageDeck) / 2;
                Vector3[] Almond(float wide, float high, float proud) => new[]
                {
                    front.P(at - wide, up, proud), front.P(at - wide * 0.5f, up + high * 0.8f, proud), front.P(at, up + high, proud), front.P(at + wide * 0.5f, up + high * 0.8f, proud),
                    front.P(at + wide, up, proud), front.P(at + wide * 0.5f, up - high * 0.7f, proud), front.P(at, up - high * 0.85f, proud), front.P(at - wide * 0.5f, up - high * 0.7f, proud),
                };
                m.Panel(White, front.Out, Almond(2.4f, 0.65f, 0.04f));
                NamedRiverDisc(m, front, Metal, at, up, 0.58f, 0.05f, m.Far ? 6 : 16);
                if (m.Far) continue;
                NamedRiverDisc(m, front, Dark, at, up, 0.26f, 0.06f, 12);
                NamedRiverDisc(m, front, White, at + 0.2f, up + 0.2f, 0.09f, 0.07f, 8);
                ChurchRail(m, Dark, front.P(at - 2.5f, up + 0.05f, 0.05f), front.P(at, up + 0.72f, 0.05f), 0.1f, 0.03f);
                ChurchRail(m, Dark, front.P(at, up + 0.72f, 0.05f), front.P(at + 2.5f, up + 0.05f, 0.05f), 0.1f, 0.03f);
                ChurchRail(m, Dark, front.P(at - 2.2f, GarageGap + 0.55f, 0.05f), front.P(at, GarageGap + 1.1f, 0.05f), 0.2f, 0.03f);
                ChurchRail(m, Dark, front.P(at, GarageGap + 1.1f, 0.05f), front.P(at + 2.5f, GarageGap + 0.75f, 0.05f), 0.2f, 0.03f);
            }

            // The stair tower, open to the street on its upper landings.
            var ring = new[] { new Vector2(9, GarageStairs), new Vector2(east, GarageStairs), new Vector2(east, 21.6f), new Vector2(9, 21.6f) };
            foreach (var wall in Maker.Round(ring))
            {
                m.Face(wall, Paint, 0, wall.Length, 0, 10.4f);
                if (wall.Out.x < 0.5f) continue;
                NamedRiverPane(m, wall, wall.Length / 2, 0.1f, 2.8f, 2.6f, Metal);
                foreach (var foot in new[] { 3.9f, 7.2f })
                {
                    m.Face(wall, Dark, wall.Length / 2 - 1.5f, wall.Length / 2 + 1.5f, foot, foot + 2.4f, 0.02f);
                    m.Block(wall, Metal, wall.Length / 2, foot + 1.05f, 3, 0.1f, 0.1f);
                    if (!m.Far)
                        for (var x = -1.45f; x <= 1.46f; x += 0.22f) m.Face(wall, Metal, wall.Length / 2 + x - 0.025f, wall.Length / 2 + x + 0.025f, foot, foot + 1.05f, 0.05f);
                }
            }
            NamedRiverRoof(m, Slate, ring, 10.4f);

            // The ends are unseen and plain. Franklin Street has two storeys of ribbon windows.
            var plainSouth = new Wall(V(west, 0, south), V(east, 0, south), Vector3.back);
            var plainNorth = new Wall(V(west, 0, 17), V(9, 0, 17), Vector3.forward);
            var franklin = new Wall(V(west, 0, south), V(west, 0, 17), Vector3.left);
            foreach (var wall in new[] { plainSouth, plainNorth, franklin }) m.Face(wall, Paint, 0, wall.Length, 0, GarageTop);
            foreach (var foot in new[] { 0.9f, 4.4f })
            {
                m.Face(franklin, Glass, 0.8f, franklin.Length - 0.8f, foot, foot + 1.9f, 0.03f);
                if (m.Far) continue;
                for (var x = 0.8f; x < franklin.Length - 0.7f; x += 1.33f) m.Block(franklin, Metal, x, foot + 0.95f, 0.07f, 1.9f, 0.08f);
                for (var x = 0.4f; x < franklin.Length; x += 5.7f) m.Block(franklin, Paint, x, foot + 1.2f, 0.6f, 3.4f, 0.3f);
                m.Block(franklin, Paint, franklin.Length / 2, foot + 2.5f, franklin.Length, 0.8f, 0.2f);
            }
            m.Block(franklin, Red, 27, 3.2f, 4.5f, 6.4f, 0.4f);
            m.Face(franklin, Glass, 26, 28, 0.1f, 2.8f, 0.4f);
            // The open roof deck inside its parapet.
            m.Panel(Slate, Vector3.up, V(west, GarageTop - 0.9f, south), V(east - 0.3f, GarageTop - 0.9f, south), V(east - 0.3f, GarageTop - 0.9f, 17), V(west, GarageTop - 0.9f, 17));
            foreach (var wall in new[] { plainSouth, plainNorth, franklin, front })
                m.Face(new Wall(wall.P(0, 0, -0.3f), wall.P(wall.Length, 0, -0.3f), -wall.Out), Paint, 0.3f, wall.Length - 0.3f, GarageTop - 0.9f, GarageTop);
        }
    }
}
