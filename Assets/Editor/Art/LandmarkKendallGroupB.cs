using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    public static partial class LandmarkArt
    {
        /// The outline pushed out by `by` all round, corners mitred.
        static Vector2[] GroupBGrow(Vector2[] outline, float by)
        {
            var walls = Maker.Round(outline);
            return outline.Select((p, i) =>
            {
                Vector3 a = walls[(i + walls.Length - 1) % walls.Length].Out, b = walls[i].Out;
                var push = (a + b) * (by / Mathf.Max(0.3f, 1 + Vector3.Dot(a, b)));
                return p + new Vector2(push.x, push.z);
            }).ToArray();
        }

        /// A level face between two walls' worth of points: a strip from the inner line out to the outer.
        static void GroupBLedge(Maker m, ArtSlot slot, Wall inner, Wall outer, float up, Vector3 facing) =>
            m.Panel(slot, facing, inner.P(0, up), inner.P(inner.Length, up), outer.P(outer.Length, up), outer.P(0, up));

        /// A window set back in its bay, with a splayed fin down its left side. The wall below the sill and above
        /// the head is the caller's.
        static void GroupBWindow(Maker m, Wall wall, float from, float to, float sill, float head, float pier, float fin, float depth, ArtSlot surround, ArtSlot finSlot)
        {
            float a = from + pier, b = to - pier, glass = a + fin;
            m.Face(wall, surround, from, a, sill, head);
            m.Face(wall, surround, b, to, sill, head);
            m.Panel(finSlot, wall.Out * fin + wall.Along * depth, wall.P(a, sill), wall.P(glass, sill, -depth), wall.P(glass, head, -depth), wall.P(a, head));
            m.Face(wall, Glass, glass, b, sill, head, -depth);
            m.Panel(surround, -wall.Along, wall.P(b, sill), wall.P(b, sill, -depth), wall.P(b, head, -depth), wall.P(b, head));
            m.Panel(surround, Vector3.up, wall.P(a, sill), wall.P(b, sill), wall.P(b, sill, -depth), wall.P(glass, sill, -depth));
            m.Panel(surround, Vector3.down, wall.P(a, head), wall.P(b, head), wall.P(b, head, -depth), wall.P(glass, head, -depth));
        }

        /// A stretch of glazing with mullions and transoms laid over it as flat strips.
        static void GroupBCurtain(Maker m, Wall wall, float from, float to, float low, float high, float bay, ArtSlot frame, float proud, params float[] transoms)
        {
            m.Face(wall, Glass, from, to, low, high, proud);
            if (m.Far || to - from < 0.3f) return;
            var count = Mathf.Max(1, Mathf.RoundToInt((to - from) / bay));
            for (var i = 0; i <= count; i++)
            {
                var x = Mathf.Lerp(from, to, i / (float)count);
                m.Face(wall, frame, Mathf.Max(from, x - 0.05f), Mathf.Min(to, x + 0.05f), low, high, proud + 0.03f);
            }
            foreach (var up in transoms) m.Face(wall, frame, from, to, up - 0.05f, up + 0.05f, proud + 0.035f);
        }

        /// A `Block` up close, only its face at a distance.
        static void GroupBBand(Maker m, Wall wall, ArtSlot slot, float along, float up, float width, float height, float depth, float proud = 0)
        {
            if (m.Far) m.Face(wall, slot, along - width / 2, along + width / 2, up - height / 2, up + height / 2, proud + depth);
            else m.Block(wall, slot, along, up, width, height, depth, proud);
        }

        static float GroupBChance(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1);
    }
}
