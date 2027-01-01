using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Zion Pentecostal: a white clapboard house turned church, gable to the front, with a little arched porch
    /// on a wooden deck. Trim is the brown woodwork, Red the painted base, Accent the deck's new timber.
    public static partial class LandmarkArt
    {
        static void NamedZionPentecostal(Maker m, Vector2[] outline)
        {
            // The first edge is the gable front.
            ChurchFrame(m, -new Vector2(outline[0].x + outline[1].x, outline[0].y + outline[1].y).normalized);
            const float X = 3.06f, Z = 3.2f, Base = 1, Eave = 7, Apex = 9.8f;

            foreach (var (outward, plane, half) in new[] { (Vector3.back, -Z, X), (Vector3.forward, Z, X), (Vector3.left, -X, Z), (Vector3.right, X, Z) })
            {
                var wall = ChurchWall(outward, plane);
                m.Face(wall, Red, -half, half, 0, Base);
                NamedGroup2Boards(m, wall, -half, half, Base, Eave);
                foreach (var along in new[] { -half + 0.06f, half - 0.06f }) m.Block(wall, White, along, (Base + Eave) / 2, 0.12f, Eave - Base, 0.05f);
            }
            var front = ChurchWall(Vector3.back, -Z);
            var back = ChurchWall(Vector3.forward, Z);
            foreach (var wall in new[] { front, back }) NamedGroup2BoardGable(m, wall, -X, X, Eave, Apex);
            NamedGroup2Pitch(m, -X, X, -Z, Z, Eave, Apex, Trim);

            foreach (var x in new[] { -1.7f, -0.2f, 1.5f }) NamedGroup2Window(m, front, x, 4.4f, 0.75f, 1.5f, Trim, Sash, 1);
            foreach (var x in new[] { -0.8f, 0.8f }) NamedGroup2Window(m, front, x, 7.1f, 0.6f, 1, Trim, Sash, 1);
            NamedGroup2Window(m, front, -1.7f, 1.8f, 0.8f, 1.65f, Trim, Sash, 1);

            // The back and the right side are unseen and left blank.
            var side = ChurchWall(Vector3.left, -X);
            foreach (var z in new[] { -1.9f, -0.35f, 1.9f })
                foreach (var sill in new[] { 2f, 4.8f })
                    NamedGroup2Window(m, side, z, sill, 0.65f, 1.4f, Trim, Sash, 1);

            const float Mid = 0.75f, Half = 1.05f, Proud = 0.75f, Floor = 1.25f;
            var porch = ChurchWall(Vector3.back, -Z - Proud);
            NamedGroup2Boards(m, porch, Mid - Half, Mid + Half, Base, 3.9f);
            m.Face(porch, Red, Mid - Half, Mid + Half, 0, Base);
            NamedGroup2BoardGable(m, porch, Mid - Half, Mid + Half, 3.9f, 5.1f);
            foreach (var edge in new[] { -1f, 1f })
                NamedGroup2Boards(m, ChurchWall(Vector3.right * edge, Mid + edge * Half), -Z - Proud, -Z, 0, 3.9f);
            NamedGroup2Pitch(m, Mid - Half, Mid + Half, -Z - Proud, -Z, 3.9f, 5.1f, Trim, 0.15f);
            m.Face(porch, ArtSlot.Door, Mid - 0.65f, Mid + 0.65f, Floor, 3.35f, 0.04f);
            NamedGroup2Arch(m, porch, Glass, Mid, 3.4f, 3.45f, 0.65f, 0.65f, Trim, 0.12f, 0.04f);
            if (!m.Far)
            {
                foreach (var x in new[] { -0.68f, 0, 0.68f }) m.Block(porch, Trim, Mid + x, (Floor + 3.4f) / 2, 0.08f, 3.4f - Floor, 0.06f, 0.04f);
                foreach (var angle in new[] { -0.8f, 0, 0.8f })
                    ChurchRail(m, Sash, porch.P(Mid, 3.45f, 0.08f), porch.P(Mid + Mathf.Sin(angle) * 0.62f, 3.45f + Mathf.Cos(angle) * 0.62f, 0.08f), 0.04f, 0.04f);
            }

            const float Near = -Z - Proud - 1.1f, DeckRight = 2.3f;
            m.Shape.Box(V((DeckRight - 0.6f) / 2, Floor / 2, (Near - Z - Proud) / 2), V(DeckRight + 0.6f, Floor - 0.08f, 1.1f), 0, Red, 0);
            m.Shape.Box(V((DeckRight - 0.6f) / 2, Floor, (Near - Z - Proud) / 2), V(DeckRight + 0.7f, 0.1f, 1.2f), 0, Accent, 0);
            for (var x = -0.55f; x <= DeckRight; x += m.Far ? 1.4f : 0.2f)
                m.Shape.Box(V(x, Floor + 0.5f, Near + 0.05f), V(0.07f, 0.9f, 0.07f), 0, Accent, 0);
            m.Shape.Box(V((DeckRight - 0.6f) / 2, Floor + 0.98f, Near + 0.05f), V(DeckRight + 0.7f, 0.1f, 0.14f), 0, Accent, 0);
            for (var step = 0; step < 5; step++)
            {
                var high = Floor - (step + 1) * Floor / 6;
                m.Shape.Box(V(DeckRight + 0.14f + step * 0.27f, high / 2, (Near - Z - Proud) / 2), V(0.28f, high, 1.1f), 0, Accent, 0);
            }
            m.Shape.Tube(0.05f, Accent, 4, V(DeckRight, Floor + 1, Near), V(DeckRight + 1.35f, 1.1f, Near), V(DeckRight + 1.35f, 0, Near));
        }
    }
}
