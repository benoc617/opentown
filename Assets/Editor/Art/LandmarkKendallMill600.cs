using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Building 600, the infill between 500 and 700: a black loading dock at the street (Accent), and over it a
    /// wall of pale metal panels (Trim) set back between two big ducts. Its long sides are against its neighbours.
    public static partial class LandmarkArt
    {
        static void KendallMill600(Maker m, Vector2[] outline)
        {
            const float Top = 23, Dock = 6.6f, Back = -1.4f;
            var walls = Maker.Round(outline);
            foreach (var i in new[] { 0, 2 }) m.Face(walls[i], Paint, 0, walls[i].Length, 0, Top, 0.02f);

            var end = walls[3];
            var length = end.Length;
            var scale = length / 7.8f;
            m.Face(end, Accent, 0, length, 0, Dock, 0.02f);
            // From the south: a door, the ribbed pier, the big roller door, a door and a louvred bay.
            m.Face(end, Dark, 0.15f * scale, 1.15f * scale, 0.1f, 2.9f, 0.05f);
            m.Block(end, Accent, 1.95f * scale, Dock * 0.43f, 1.35f * scale, Dock * 0.86f, 0.3f);
            GroupDLouvre(m, end, 2.75f * scale, 5.25f * scale, 0.1f, 4.1f, 0.05f);
            m.Face(end, Dark, 5.45f * scale, 6.25f * scale, 0.1f, 2.6f, 0.05f);
            GroupDLouvre(m, end, 6.4f * scale, 7.65f * scale, 0.1f, 4.4f, 0.05f);
            GroupDLedge(m, end, Accent, 0, length, 4.5f, Dock, 0.35f);
            if (!m.Far)
            {
                for (var at = 0.12f; at < length; at += 0.28f) m.Face(end, Dark, at, at + 0.07f, 4.65f, Dock - 0.15f, 0.36f);
                for (var at = 1.4f; at < 2.6f; at += 0.24f) m.Face(end, Dark, at * scale, at * scale + 0.06f, 0.2f, 4.4f, 0.29f);
                m.Shape.Tube(0.04f, Sash, 4, end.P(0, Dock + 1.05f, 0.3f), end.P(length, Dock + 1.05f, 0.3f));
                for (var at = 0.1f; at < length; at += 0.95f) m.Shape.Tube(0.03f, Sash, 4, end.P(at, Dock, 0.3f), end.P(at, Dock + 1.05f, 0.3f));
                m.Shape.Tube(0.1f, Gilt, 8, end.P(5.35f * scale, 0, 0.5f), end.P(5.35f * scale, 1.2f, 0.5f));
            }

            // The panelled wall and its windows, set back behind the dock's roof.
            m.Panel(Chrome, Vector3.up, end.P(0, Dock - 0.05f, 0), end.P(length, Dock - 0.05f, 0), end.P(length, Dock - 0.05f, Back), end.P(0, Dock - 0.05f, Back));
            var panels = new Wall(end.P(0, 0, Back), end.P(length, 0, Back), end.Out);
            m.Face(panels, Trim, 0, length, Dock - 0.05f, Top - 0.2f);
            if (!m.Far)
            {
                for (var at = 0.75f; at < length - 0.3f; at += 0.97f) m.Face(panels, Metal, at, at + 0.025f, Dock, Top - 0.3f, 0.012f);
                for (var up = Dock + 1.1f; up < Top - 0.4f; up += 1.1f) m.Face(panels, Metal, 0, length, up, up + 0.025f, 0.014f);
            }
            var middle = length / 2;
            foreach (var sill in new[] { 7.3f, 11.4f, 15.5f })
                foreach (var side in new[] { -1f, 1f })
                    GroupDWindow(m, panels, middle + side * 1.15f - 0.9f, middle + side * 1.15f + 0.9f, sill, 2.1f, 3, 3, false);
            for (var i = 0; i < 4; i++) GroupDWindow(m, panels, 1.15f + i * 1.5f, 1.15f + i * 1.5f + 1, 19.9f, 1.4f, 2, 2, false);

            // The exhaust ducts up both sides and over the parapet.
            var sides = m.Far ? 5 : 10;
            m.Shape.Tube(0.48f, Metal, sides, end.P(length - 0.7f, Dock + 0.6f, 0.4f), end.P(length - 0.7f, Dock + 1.5f, Back + 0.6f), end.P(length - 0.7f, Top + 1.6f, Back + 0.6f));
            foreach (var at in new[] { 0.35f, 0.85f })
                m.Shape.Tube(0.17f, Metal, sides, end.P(at, Dock, Back + 0.25f), end.P(at, Top + 1.2f, Back + 0.25f));

            // The far end, plain windows.
            var rear = walls[1];
            m.Face(rear, Paint, 0, rear.Length, 0, Top - 0.2f, 0.02f);
            var floors = new GroupDFloor[5];
            for (var i = 0; i < floors.Length; i++) floors[i] = new GroupDFloor(1.6f + 4.2f * i, 2.6f, 3, 3);
            GroupDBays(m, rear, 0, rear.Length, 3, floors, Top);

            // The roof stops at the panelled wall, not over the dock.
            var roof = (Vector2[])outline.Clone();
            var inward = new Vector2(end.Out.x, end.Out.z) * Back;
            roof[0] += inward;
            roof[3] += inward;
            GroupDRoof(m, roof, Top);
            GroupDPlant(m, walls[0], 24, 14, 1.2f, 4.5f, Top - 0.5f, 2.4f);
        }
    }
}
