using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Planting and street furniture, each with a plainer version for distance where
    /// there are many of them.
    public static class PropArt
    {
        public static void All()
        {
            foreach (var (name, make) in new (string, Action<Sculpt, bool>)[]
                     {
                         ("Broadleaf", (s, far) => Broadleaf(s, far, false)), ("TallTree", (s, far) => Broadleaf(s, far, true)), ("Conifer", Conifer),
                         ("Palm", Palm), ("Shrub", Shrub), ("StreetLamp", StreetLamp), ("Hydrant", Hydrant), ("Bin", Bin), ("Manhole", Manhole),
                     })
            {
                (Mesh, ArtSlot[]) Made(bool far)
                {
                    var shape = new Sculpt();
                    make(shape, far);
                    var mesh = shape.Finish(out var slots);
                    return (mesh, slots);
                }
                ArtAssets.Model($"{ArtAssets.Folder}/Props/{name}.asset", Made(false), Made(true));
            }
        }

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        static Vector3 Scatter(System.Random dice)
        {
            while (true)
            {
                var point = V((float)dice.NextDouble() * 2 - 1, (float)dice.NextDouble() * 2 - 1, (float)dice.NextDouble() * 2 - 1);
                if (point.sqrMagnitude <= 1) return point;
            }
        }

        /// Leaf cards filling a rounded space, lit as though the whole crown were one surface.
        static void Crown(Sculpt shape, System.Random dice, Vector3 centre, Vector3 reach, int cards, float size)
        {
            for (var i = 0; i < cards; i++)
            {
                var spot = Scatter(dice);
                // Most sit near the outside, where leaves are.
                spot *= Mathf.Pow(spot.magnitude, -0.35f);
                var at = centre + Vector3.Scale(spot, reach);
                var turn = Quaternion.Euler((float)dice.NextDouble() * 120 - 60, (float)dice.NextDouble() * 360, (float)dice.NextDouble() * 360);
                var lit = (spot + Vector3.up * 0.45f).normalized;
                var half = size * (0.8f + (float)dice.NextDouble() * 0.4f) / 2;
                shape.Card(at, turn * Vector3.right * half, turn * Vector3.up * half, lit, Leaf);
            }
        }

        static void Trunk(Sculpt shape, bool far, float radius, params Vector3[] path)
        {
            for (var i = 0; i + 1 < path.Length; i++)
                shape.Tube(radius * (1 - 0.28f * i), Bark, far ? 5 : 10, path[i], path[i + 1]);
        }

        static void Broadleaf(Sculpt shape, bool far, bool tall)
        {
            var dice = new System.Random(tall ? 5 : 3);
            var top = tall ? 4.6f : 3.8f;
            Trunk(shape, far, 0.24f, V(0, 0, 0), V(0.05f, 2.1f, 0), V(0.0f, top, 0.05f));
            if (!far) shape.Lathe(V(0, 0.14f, 0), Vector3.up, new[] { (-0.14f, 0.38f), (0.06f, 0.27f), (0.14f, 0.23f) }, 10, Bark);
            var boughs = new[] { V(1.3f, 4.1f, 0.4f), V(-1.3f, 4.2f, -0.3f), V(0.2f, 4.0f, -1.3f), V(-0.3f, 4.1f, 1.3f), V(0.1f, top + 1.0f, 0) };
            foreach (var bough in boughs) shape.Tube(0.08f, Bark, far ? 3 : 6, V(0, 2.2f + bough.x * 0.1f, 0), bough * 0.55f + V(0, 1.4f, 0), bough);
            var height = tall ? 5.3f : 4.5f;
            Crown(shape, dice, V(0, height, 0), tall ? V(1.7f, 2.0f, 1.7f) : V(2.3f, 1.55f, 2.3f), far ? 36 : 150, far ? 1.9f : 1.15f);
            foreach (var bough in boughs.Take(4)) Crown(shape, dice, bough + V(0, 0.1f, 0), V(0.9f, 0.7f, 0.9f), far ? 4 : 18, far ? 1.5f : 0.95f);
        }

        static void Conifer(Sculpt shape, bool far)
        {
            var dice = new System.Random(9);
            Trunk(shape, far, 0.2f, V(0, 0, 0), V(0, 2.6f, 0), V(0, 5.6f, 0));
            var tiers = far ? 6 : 13;
            for (var tier = 0; tier < tiers; tier++)
            {
                var up = tier / (tiers - 1f);
                float y = Mathf.Lerp(1.3f, 5.7f, up), reach = Mathf.Lerp(1.9f, 0.3f, up);
                var boughs = far ? 5 : 8;
                for (var i = 0; i < boughs; i++)
                {
                    var turn = Quaternion.Euler(0, i * 360f / boughs + tier * 47 + (float)dice.NextDouble() * 20, 0);
                    var out_ = turn * V(0, -0.34f, 1).normalized;
                    var side = turn * Vector3.right * reach * (far ? 0.72f : 0.52f);
                    shape.Card(V(0, y, 0) + out_ * reach * 0.55f, side, out_ * reach * 0.6f, (out_ + Vector3.up * 1.2f).normalized, Leaf);
                }
            }
            for (var i = 0; i < 3; i++)
            {
                var turn = Quaternion.Euler(0, i * 60, 0);
                shape.Card(V(0, 5.95f, 0), turn * Vector3.right * 0.32f, Vector3.up * 0.55f, turn * V(0, 0.6f, 1).normalized, Leaf);
            }
        }

        static void Palm(Sculpt shape, bool far)
        {
            // The trunk leans a little further with every length, ringed where old fronds dropped.
            var top = Vector3.zero;
            for (var joint = 0; joint < 6; joint++)
            {
                var next = top + Quaternion.Euler(0, 0, -joint * 3.5f) * Vector3.up * 1.05f;
                var radius = 0.2f - joint * 0.016f;
                var axis = next - top;
                shape.Lathe((top + next) / 2, axis.normalized, new[] { (-axis.magnitude / 2, radius), (axis.magnitude * 0.42f, radius * 0.9f), (axis.magnitude / 2, radius * 1.12f) }, far ? 6 : 12, Bark);
                top = next;
            }
            for (var leaf = 0; leaf < 11; leaf++)
            {
                var turn = Quaternion.Euler(0, leaf * 360f / 11, 0);
                var rise = 0.55f + leaf % 3 * 0.3f;
                var steps = far ? 3 : 7;
                var rows = new Vector3[steps + 1][];
                for (var i = 0; i <= steps; i++)
                {
                    var t = i / (float)steps;
                    var spine = top + turn * V(0, rise * t * 2.2f - t * t * 2.3f, t * 3.1f);
                    var side = turn * Vector3.right * 0.62f;
                    rows[i] = new[] { spine - side - Vector3.up * 0.22f, spine, spine + side - Vector3.up * 0.22f };
                }
                for (var i = 0; i < steps; i++)
                {
                    // Each length of the frond is two cards folded along the spine, taking its share of the picture.
                    shape.Strip(rows[i], rows[i + 1], i / (float)steps, (i + 1) / (float)steps, Leaf);
                }
            }
            for (var nut = 0; nut < 3; nut++) shape.Box(top + Quaternion.Euler(0, nut * 120, 0) * V(0.18f, -0.2f, 0), V(0.24f, 0.26f, 0.24f), 0.11f, Bark, 2);
        }

        static void Shrub(Sculpt shape, bool far)
        {
            var dice = new System.Random(13);
            Crown(shape, dice, V(0, 0.42f, 0), V(0.62f, 0.42f, 0.5f), far ? 16 : 60, far ? 0.62f : 0.42f);
        }

        static void StreetLamp(Sculpt shape, bool far)
        {
            var around = far ? 6 : 10;
            shape.Lathe(V(0, 0, 0), Vector3.up, new[] { (0f, 0.19f), (0.12f, 0.17f), (0.16f, 0.12f), (0.55f, 0.1f), (0.6f, 0.085f), (5.2f, 0.055f), (5.24f, 0f) }, around, Dark);
            shape.Tube(0.045f, Dark, far ? 4 : 8, V(0, 5.0f, 0), V(0, 5.45f, 0.2f), V(0, 5.55f, 0.6f), V(0, 5.5f, 1.05f));
            shape.Box(V(0, 5.44f, 1.2f), V(0.3f, 0.14f, 0.52f), 0.07f, Dark, 1);
            shape.Box(V(0, 5.37f, 1.24f), V(0.22f, 0.05f, 0.34f), 0.025f, Lens, 1);
        }

        static void Hydrant(Sculpt shape, bool far)
        {
            var around = far ? 8 : 12;
            shape.Lathe(V(0, 0, 0), Vector3.up, new[] { (0f, 0.19f), (0.07f, 0.19f), (0.08f, 0.13f), (0.5f, 0.12f), (0.52f, 0.17f), (0.57f, 0.17f), (0.6f, 0.12f), (0.7f, 0.09f), (0.74f, 0f) }, around, Red);
            shape.Tube(0.07f, Red, around, V(-0.19f, 0.38f, 0), V(0.19f, 0.38f, 0));
            shape.Tube(0.09f, Red, around, V(0, 0.34f, 0), V(0, 0.34f, 0.19f));
            foreach (var cap in new[] { V(-0.2f, 0.38f, 0), V(0.2f, 0.38f, 0) }) shape.Box(cap, V(0.04f, 0.06f, 0.06f), 0.015f, Metal, 1);
            shape.Box(V(0, 0.34f, 0.2f), V(0.07f, 0.07f, 0.04f), 0.015f, Metal, 1);
            shape.Box(V(0, 0.76f, 0), V(0.05f, 0.05f, 0.05f), 0.012f, Metal, 1);
        }

        static void Bin(Sculpt shape, bool far)
        {
            var around = far ? 8 : 14;
            shape.Lathe(V(0, 0, 0), Vector3.up, new[] { (0f, 0.25f), (0.06f, 0.27f), (0.82f, 0.3f), (0.84f, 0.33f), (0.9f, 0.33f), (0.96f, 0.26f), (1.0f, 0.14f), (0.96f, 0.12f), (0.9f, 0f) }, around, Trim);
            if (far) return;
            for (var slat = 0; slat < 16; slat++)
            {
                var turn = Quaternion.Euler(0, slat * 22.5f, 0);
                shape.Tube(0.012f, Metal, 4, turn * V(0, 0.08f, 0.28f), turn * V(0, 0.8f, 0.308f));
            }
        }

        static void Manhole(Sculpt shape, bool far)
        {
            var around = far ? 10 : 24;
            shape.Lathe(V(0, 0, 0), Vector3.up, new[] { (0f, 0.46f), (0.012f, 0.45f), (0.012f, 0.39f), (0.006f, 0.385f), (0.006f, 0f) }, around, Metal);
            if (far) return;
            for (var i = -3; i <= 3; i++) shape.Box(V(i * 0.09f, 0.008f, 0), V(0.03f, 0.008f, 0.62f - Mathf.Abs(i) * 0.08f), 0.002f, Dark, 0);
        }
    }
}
