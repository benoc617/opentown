using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The meshes a Figure is made of, lofted ring by ring and shared by everyone who looks alike.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class FigureMesh
    {
        /// What a part of a mesh is made of; the figure chooses the material.
        public enum Paint { Skin, Top, Trim, Inner, Bottom, Belt, Shoe, Sole, Hair, Brow, Lips, White, Iris, Pupil, Hat, Band }

        public enum Bone
        {
            Hips, Torso, Head,
            LeftShoulder, LeftElbow, LeftHand, LeftHip, LeftKnee, LeftFoot,
            RightShoulder, RightElbow, RightHand, RightHip, RightKnee, RightFoot,
        }

        /// Each joint's parent (always listed before it) and where it sits from that parent.
        public static readonly (int parent, Vector3 at)[] Joints =
        {
            (-1, new(0, 0.93f, 0)), (0, Vector3.zero), (1, new(0, 0.562f, 0)),
            (1, new(-0.197f, 0.455f, 0)), (3, new(0, -0.27f, 0)), (4, new(0, -0.29f, 0.012f)), (0, new(-0.095f, -0.02f, 0)), (6, new(0, -0.42f, 0)), (7, new(0, -0.41f, 0)),
            (1, new(0.197f, 0.455f, 0)), (9, new(0, -0.27f, 0)), (10, new(0, -0.29f, 0.012f)), (0, new(0.095f, -0.02f, 0)), (12, new(0, -0.42f, 0)), (13, new(0, -0.41f, 0)),
        };

        /// Where each joint is in a figure standing straight, from between its feet.
        static Vector3 Rest(int joint) => Joints[joint].parent < 0 ? Joints[joint].at : Rest(Joints[joint].parent) + Joints[joint].at;

        public readonly struct Made
        {
            public readonly Mesh Mesh;
            /// The paint of each submesh.
            public readonly Paint[] Paints;
            public Made(Mesh mesh, Paint[] paints) => (Mesh, Paints) = (mesh, paints);
        }

        static readonly Dictionary<(int kind, int a, int b, int c, int d), Made> made = new();

        static Made Kept((int, int, int, int, int) key, Func<Made> make)
        {
            // A new town frees meshes nothing is showing, so a remembered one may be gone.
            if (!made.TryGetValue(key, out var held) || held.Mesh == null) made[key] = held = make();
            return held;
        }

        static int Sides(bool far) => far ? 6 : Picture.Chosen == Detail.Low ? 12 : 16;

        // ---- Lofting ----

        /// One cross-section: its middle, how far it reaches sideways, and how far each way along its other axis.
        struct Ring
        {
            public Vector3 At;
            public float Side, Front, Back;
        }

        static Ring R(float x, float y, float z, float side, float front, float back) => new() { At = new(x, y, z), Side = side, Front = front, Back = back };
        static Ring R(float x, float y, float z, float r) => R(x, y, z, r, r, r);

        class Loft
        {
            readonly List<Vector3> points = new();
            readonly List<BoneWeight> weights = new();
            readonly SortedDictionary<Paint, List<int>> faces = new();

            /// A skin through the rings. A ring repeated at another size leaves a crisp step, as at a hem.
            /// `forward` lofts rings that stand upright along +Z instead of level rings along Y.
            public void Skin(IReadOnlyList<Ring> rings, int sides, Func<Vector3, Paint> paint, Func<Vector3, BoneWeight> weigh = null,
                float square = 1, bool forward = false, float floor = float.MinValue, bool? down = null)
            {
                var start = points.Count;
                foreach (var ring in rings)
                    for (var i = 0; i < sides; i++)
                    {
                        var a = i * Mathf.PI * 2 / sides;
                        float c = Mathf.Cos(a), s = Mathf.Sin(a);
                        var across = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), square) * ring.Side;
                        var other = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), square) * (s > 0 ? ring.Front : ring.Back);
                        var point = ring.At + (forward ? new Vector3(across, other, 0) : new Vector3(across, 0, other));
                        point.y = Mathf.Max(point.y, floor);
                        points.Add(point);
                        weights.Add(weigh?.Invoke(point) ?? default);
                    }
                // Which way round faces point depends on which way the rings are walked.
                var way = rings[^1].At - rings[0].At;
                var outward = down is { } falling ? !falling : forward ? way.z < 0 : way.y > 0;
                for (var r = 0; r + 1 < rings.Count; r++)
                for (var i = 0; i < sides; i++)
                {
                    int a = start + r * sides + i, b = start + r * sides + (i + 1) % sides, c = a + sides, d = b + sides;
                    var into = paint((points[a] + points[b] + points[c] + points[d]) / 4);
                    Triangle(into, outward ? (a, c, b) : (a, b, c));
                    Triangle(into, outward ? (b, c, d) : (b, d, c));
                }
            }

            /// A skin over rows of `columns` points running up, closed round.
            public void Grid(IReadOnlyList<Vector3> grid, int columns, Paint paint)
            {
                var start = points.Count;
                points.AddRange(grid);
                weights.AddRange(new BoneWeight[grid.Count]);
                for (var a = start; a + columns < points.Count; a++)
                {
                    var b = (a - start) % columns == columns - 1 ? a + 1 - columns : a + 1;
                    Triangle(paint, (a, a + columns, b));
                    Triangle(paint, (b, a + columns, b + columns));
                }
            }

            void Triangle(Paint paint, (int a, int b, int c) corners)
            {
                var (a, b, c) = corners;
                if (Vector3.Cross(points[b] - points[a], points[c] - points[a]).sqrMagnitude < 1e-14f) return;
                if (!faces.TryGetValue(paint, out var list)) faces[paint] = list = new List<int>();
                list.Add(a);
                list.Add(b);
                list.Add(c);
            }

            /// A rounded lump: an ellipsoid of these half sizes.
            public void Blob(Vector3 centre, Vector3 half, Paint paint, int sides = 8, int bands = 5) =>
                Skin(Enumerable.Range(0, bands + 1).Select(i =>
                {
                    var a = i * Mathf.PI / bands;
                    var wide = Mathf.Max(0.02f, Mathf.Sin(a));
                    return R(centre.x, centre.y - Mathf.Cos(a) * half.y, centre.z, half.x * wide, half.z * wide, half.z * wide);
                }).ToArray(), sides, _ => paint);

            public Made Finish(string name, bool skinned)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(points);
                mesh.subMeshCount = faces.Count;
                var at = 0;
                foreach (var list in faces.Values) mesh.SetTriangles(list, at++);
                mesh.RecalculateNormals();
                if (skinned)
                {
                    mesh.boneWeights = weights.ToArray();
                    mesh.bindposes = Enumerable.Range(0, Joints.Length).Select(joint => Matrix4x4.Translate(-Rest(joint))).ToArray();
                }
                mesh.RecalculateBounds();
                return new Made(mesh, faces.Keys.ToArray());
            }
        }

        static BoneWeight To(Bone bone) => new() { boneIndex0 = (int)bone, weight0 = 1 };

        /// Shared between two bones, `share` of it the second.
        static BoneWeight Blend(Bone first, Bone second, float share)
        {
            share = Mathf.Clamp01(share);
            return share > 0.5f
                ? new BoneWeight { boneIndex0 = (int)second, weight0 = share, boneIndex1 = (int)first, weight1 = 1 - share }
                : new BoneWeight { boneIndex0 = (int)first, weight0 = 1 - share, boneIndex1 = (int)second, weight1 = share };
        }

        // ---- Body ----

        /// The profile between two heights, top first, widened by `swell` and no narrower than `least`.
        static IEnumerable<Ring> Span((float y, float x, float z, float side, float front, float back)[] profile, float from, float to, float swell, float least = 0)
        {
            Ring At(float y)
            {
                var i = 0;
                while (i < profile.Length - 2 && profile[i + 1].y > y) i++;
                var (a, b) = (profile[i], profile[i + 1]);
                var t = Mathf.InverseLerp(a.y, b.y, y);
                float Mix(float p, float q) => Mathf.Lerp(p, q, t);
                return R(Mix(a.x, b.x), y, Mix(a.z, b.z), Mathf.Max(least, Mix(a.side, b.side) + swell), Mathf.Max(least, Mix(a.front, b.front) + swell), Mathf.Max(least, Mix(a.back, b.back) + swell));
            }
            yield return At(from);
            foreach (var step in profile)
                if (step.y < from - 0.004f && step.y > to + 0.004f) yield return At(step.y);
            yield return At(to);
        }

        /// One run of a limb or trunk: painted and widened alike down to a height.
        readonly struct Run
        {
            public readonly float To, Swell, Least;
            public readonly Paint Paint;
            public Run(float to, Paint paint, float swell = 0, float least = 0) => (To, Paint, Swell, Least) = (to, paint, swell, least);
        }

        /// Lofts a profile in runs from its top down; where two runs differ in width a lip is left, in the wider one's paint.
        static void Runs(Loft loft, (float y, float x, float z, float side, float front, float back)[] profile, int sides, Func<Vector3, BoneWeight> weigh,
            Func<Vector3, Paint, Paint> over, params Run[] runs)
        {
            var from = profile[0].y;
            Ring last = default;
            Paint was = default;
            var wide = 0f;
            for (var i = 0; i < runs.Length; i++)
            {
                var run = runs[i];
                var rings = Span(profile, from, run.To, run.Swell, run.Least).ToArray();
                var paint = run.Paint;
                if (i > 0 && Mathf.Abs(wide - run.Swell) > 0.001f)
                {
                    var lip = wide > run.Swell ? was : paint;
                    loft.Skin(new[] { last, rings[0] }, sides, _ => lip, weigh, down: true);
                }
                loft.Skin(rings, sides, point => over?.Invoke(point, paint) ?? paint, weigh);
                (from, last, was, wide) = (run.To, rings[^1], paint, run.Swell);
            }
        }

        static readonly (float, float, float, float, float, float)[] trunk =
        {
            (1.59f, 0, 0.004f, 0.049f, 0.052f, 0.05f), (1.52f, 0, 0, 0.053f, 0.055f, 0.053f), (1.488f, 0, -0.004f, 0.07f, 0.06f, 0.066f), (1.465f, 0, -0.006f, 0.128f, 0.075f, 0.082f),
            (1.435f, 0, -0.006f, 0.184f, 0.094f, 0.096f), (1.4f, 0, -0.004f, 0.207f, 0.108f, 0.104f), (1.37f, 0, -0.002f, 0.193f, 0.116f, 0.106f), (1.33f, 0, 0, 0.174f, 0.122f, 0.106f), (1.27f, 0, 0, 0.16f, 0.121f, 0.102f),
            (1.18f, 0, 0, 0.142f, 0.1f, 0.09f), (1.09f, 0, 0, 0.134f, 0.094f, 0.086f), (1.01f, 0, 0, 0.145f, 0.1f, 0.097f), (0.94f, 0, -0.004f, 0.163f, 0.103f, 0.114f),
            (0.885f, 0, -0.004f, 0.13f, 0.082f, 0.09f), (0.85f, 0, 0, 0.06f, 0.05f, 0.056f), (0.838f, 0, 0, 0.002f, 0.002f, 0.002f),
        };

        static (float, float, float, float, float, float)[] Arm(int side)
        {
            var x = side * 0.197f;
            return new (float, float, float, float, float, float)[]
            {
                (1.42f, x - side * 0.025f, 0, 0.004f, 0.004f, 0.004f), (1.41f, x - side * 0.016f, 0, 0.026f, 0.03f, 0.03f), (1.388f, x - side * 0.006f, 0, 0.042f, 0.05f, 0.05f), (1.35f, x + side * 0.001f, 0, 0.047f, 0.052f, 0.05f),
                (1.29f, x + side * 0.002f, 0, 0.047f, 0.05f, 0.047f), (1.2f, x, 0, 0.042f, 0.046f, 0.043f), (1.14f, x, 0, 0.037f, 0.039f, 0.039f), (1.115f, x, 0, 0.037f, 0.037f, 0.041f),
                (1.085f, x, 0, 0.041f, 0.042f, 0.042f), (1.04f, x, 0, 0.041f, 0.044f, 0.04f), (0.96f, x, 0.003f, 0.03f, 0.034f, 0.032f), (0.885f, x, 0.007f, 0.021f, 0.027f, 0.026f), (0.86f, x, 0.009f, 0.02f, 0.026f, 0.025f),
            };
        }

        static (float, float, float, float, float, float)[] Leg(int side)
        {
            var x = side * 0.095f;
            return new (float, float, float, float, float, float)[]
            {
                (0.955f, x - side * 0.02f, 0, 0.04f, 0.04f, 0.05f), (0.91f, x - side * 0.006f, 0, 0.075f, 0.082f, 0.09f), (0.84f, x + side * 0.002f, 0, 0.084f, 0.087f, 0.092f), (0.72f, x, 0.002f, 0.07f, 0.074f, 0.072f),
                (0.58f, x, 0, 0.054f, 0.058f, 0.054f), (0.505f, x, 0, 0.048f, 0.056f, 0.046f), (0.45f, x, -0.002f, 0.048f, 0.048f, 0.05f), (0.37f, x, -0.006f, 0.054f, 0.048f, 0.067f),
                (0.28f, x, -0.004f, 0.044f, 0.041f, 0.052f), (0.16f, x, 0, 0.032f, 0.033f, 0.034f), (0.09f, x, 0, 0.031f, 0.033f, 0.036f), (0.055f, x, 0, 0.028f, 0.03f, 0.03f),
            };
        }

        static BoneWeight Trunk(Vector3 point) => point.y switch
        {
            > 1.5f => Blend(Bone.Torso, Bone.Head, (point.y - 1.5f) / 0.08f),
            _ => Blend(Bone.Hips, Bone.Torso, (point.y - 0.97f) / 0.14f),
        };

        /// A jacket standing open over a shirt: a V when zipped, otherwise open to the hem, with a lapel each side.
        static void Opening(Loft loft, bool zipped, float worn, bool far)
        {
            var low = zipped ? 1.22f : 0.95f;
            // Just proud of the trunk's front at each height.
            var chest = trunk.Select(ring => ring.Item1).Where(y => y > low && y < 1.45f).Append(low).Append(1.462f).OrderBy(y => y)
                .Select(y => Span(trunk, y, y, worn).First()).ToArray();
            float Half(float y) => zipped ? Mathf.Lerp(0.002f, 0.056f, Mathf.InverseLerp(low, 1.46f, y)) : Mathf.Lerp(0.02f, 0.058f, Mathf.InverseLerp(1.1f, 1.46f, y));
            Ring Strip(Ring at, float x, float wide, float out_) => R(x, at.At.y, at.At.z + at.Front + out_, wide, 0.004f, 0.012f);
            loft.Skin(chest.Select(at => Strip(at, 0, Half(at.At.y), 0)).ToArray(), far ? 4 : 8, _ => Paint.Inner, Trunk, 0.5f);
            foreach (var side in new[] { -1, 1 })
                loft.Skin(chest.Select(at => Strip(at, side * (Half(at.At.y) + 0.012f), at.At.y < 1.2f ? 0.007f : 0.015f, 0.003f)).ToArray(), 4, _ => Paint.Trim, Trunk);
        }

        /// The body below the head, dressed: a skinned mesh over the figure's joints. Bits of `trim` tuck a
        /// shirt in and zip a jacket up.
        public static Made Body(Style? top, Style? bottom, Style? shoes, int trim, bool far)
        {
            // Only the bit that shows on this shirt, so that meshes alike are made once.
            trim &= top == Style.Jacket ? 2 : top == Style.Dress ? 0 : 1;
            return Kept((0, (int?)top ?? -1, (int?)bottom ?? -1, (int?)shoes ?? -1, trim * 2 + (far ? 1 : 0)), () =>
            {
                var loft = new Loft();
                var sides = Sides(far);
                var jacket = top == Style.Jacket;
                var dress = top == Style.Dress;
                var longSleeve = jacket || top == Style.LongSleeve;
                // Nobody in this town goes without: with nothing chosen there are still shorts on.
                var lower = dress ? Paint.Top : Paint.Bottom;
                var upper = top == null ? Paint.Skin : Paint.Top;
                var tucked = !jacket && !dress && (trim & 1) == 0 && bottom is Style.Pants or Style.Shorts or Style.Skirt;
                var worn = jacket ? 0.016f : top == null ? 0 : 0.006f;

                // Neck, chest and hips.
                var runs = new List<Run> { new(1.492f, Paint.Skin) };
                if (top != null) runs.Add(new Run(1.462f, Paint.Trim, worn + 0.008f));
                if (dress) runs.Add(new Run(0.838f, Paint.Top, worn));
                else if (tucked)
                {
                    runs.Add(new Run(1.04f, upper, worn));
                    runs.Add(new Run(1.005f, Paint.Belt, worn + 0.003f));
                    runs.Add(new Run(0.838f, lower, 0.004f));
                }
                else
                {
                    var hem = jacket ? 0.93f : top == null ? 1.02f : 0.975f;
                    runs.Add(new Run(hem, upper, worn + (top == null ? 0 : 0.004f)));
                    runs.Add(new Run(0.838f, lower, 0.004f));
                }
                Runs(loft, trunk, sides, Trunk, null, runs.ToArray());
                if (jacket) Opening(loft, (trim & 2) == 0, worn, far);

                foreach (var side in new[] { -1, 1 })
                {
                    var (shoulder, elbow, hand, hip, knee, foot) = side < 0
                        ? (Bone.LeftShoulder, Bone.LeftElbow, Bone.LeftHand, Bone.LeftHip, Bone.LeftKnee, Bone.LeftFoot)
                        : (Bone.RightShoulder, Bone.RightElbow, Bone.RightHand, Bone.RightHip, Bone.RightKnee, Bone.RightFoot);

                    // Arm: the shoulder's cap stays partly with the chest, and the elbow bends over a few rings.
                    BoneWeight Arms(Vector3 point) => point.y > 1.3f ? Blend(shoulder, Bone.Torso, (point.y - 1.34f) / 0.12f) : Blend(shoulder, elbow, (1.15f - point.y) / 0.07f);
                    var sleeve = jacket ? 0.01f : 0.004f;
                    var arm = top == null ? new[] { new Run(0.86f, Paint.Skin) }
                        : longSleeve ? new[] { new Run(0.905f, Paint.Top, sleeve), new Run(0.875f, Paint.Trim, sleeve + 0.004f), new Run(0.86f, Paint.Skin) }
                        : new[] { new Run(1.235f, Paint.Top, 0.005f), new Run(1.215f, Paint.Trim, 0.007f), new Run(0.86f, Paint.Skin) };
                    Runs(loft, Arm(side), far ? 5 : sides * 3 / 4, Arms, null, arm);

                    // Hand: a curled mitten of fingers with the thumb apart from it.
                    float x = side * 0.197f, y = 0.825f, z = 0.012f, inward = -side;
                    loft.Skin(new[]
                    {
                        R(x, y + 0.05f, z, 0.019f, 0.025f, 0.025f), R(x, y + 0.02f, z + 0.002f, 0.019f, 0.036f, 0.034f), R(x + inward * 0.002f, y - 0.02f, z + 0.002f, 0.017f, 0.04f, 0.038f),
                        R(x + inward * 0.008f, y - 0.055f, z, 0.013f, 0.037f, 0.036f), R(x + inward * 0.017f, y - 0.08f, z, 0.01f, 0.029f, 0.029f), R(x + inward * 0.022f, y - 0.09f, z, 0.002f, 0.006f, 0.006f),
                    }, far ? 5 : 10, _ => Paint.Skin, _ => To(hand), 0.75f);
                    if (!far)
                        loft.Skin(new[]
                        {
                            R(x + inward * 0.004f, y + 0.025f, z + 0.022f, 0.012f), R(x + inward * 0.009f, y - 0.005f, z + 0.043f, 0.012f),
                            R(x + inward * 0.013f, y - 0.035f, z + 0.05f, 0.009f), R(x + inward * 0.015f, y - 0.048f, z + 0.05f, 0.002f),
                        }, 7, _ => Paint.Skin, _ => To(hand));

                    // Leg.
                    BoneWeight Legs(Vector3 point) => point.y > 0.7f ? Blend(hip, Bone.Hips, (point.y - 0.86f) / 0.11f) : Blend(hip, knee, (0.53f - point.y) / 0.08f);
                    var boots = shoes == Style.Boots;
                    var legs = new List<Run>();
                    var from = bottom switch { Style.Pants => 0.1f, Style.Shorts => 0.545f, _ => dress || bottom == Style.Skirt ? 0.955f : 0.79f };
                    if (bottom == Style.Pants) legs.Add(new Run(boots ? 0.31f : from, Paint.Bottom, 0.007f, 0.046f));
                    else if (from < 0.955f)
                    {
                        legs.Add(new Run(from + 0.022f, Paint.Bottom, 0.009f));
                        legs.Add(new Run(from, bottom == Style.Shorts ? Paint.Trim : Paint.Bottom, 0.012f));
                    }
                    // Under a skirt too, so that a leg coming through the cloth shows cloth.
                    else if (dress || bottom == Style.Skirt)
                    {
                        from = 0.68f;
                        legs.Add(new Run(from, lower, 0.002f));
                    }
                    if (boots)
                    {
                        if (bottom != Style.Pants) legs.Add(new Run(0.31f, Paint.Skin));
                        legs.Add(new Run(0.285f, Paint.Sole, 0.018f));
                        legs.Add(new Run(0.06f, Paint.Shoe, 0.012f, 0.044f));
                    }
                    else
                    {
                        if (bottom == Style.Pants) legs.Add(new Run(0.075f, Paint.Skin));
                        else
                        {
                            legs.Add(new Run(shoes != null ? 0.14f : 0.055f, Paint.Skin));
                            if (shoes != null) legs.Add(new Run(0.055f, Paint.Inner, 0.003f));
                        }
                    }
                    // The trim of a pair of shorts is the shirt's paint, so its hem takes the trousers' instead.
                    Runs(loft, Leg(side), sides * 7 / 8, Legs, (_, paint) => paint == Paint.Trim ? Paint.Bottom : paint, legs.ToArray());

                    // Foot: a shoe with a sole and a rounded toe, or bare toes.
                    x = side * 0.095f;
                    var bare = shoes == null;
                    var s = bare ? 0.85f : 1;
                    Ring Last(float at, float wide, float up, float down) => R(x, 0.05f * s, at * s, wide * s, up * s, down * s);
                    loft.Skin(new[]
                    {
                        Last(-0.078f, 0.004f, 0.004f, 0.004f), Last(-0.07f, 0.036f, 0.032f, 0.038f), Last(-0.04f, 0.048f, 0.052f, 0.05f), Last(0, 0.05f, 0.056f, 0.05f), Last(0.04f, 0.052f, 0.036f, 0.05f),
                        Last(0.1f, 0.055f, 0.016f, 0.05f), Last(0.145f, 0.05f, 0.006f, 0.05f), Last(0.172f, 0.034f, -0.008f, 0.046f), Last(0.182f, 0.004f, -0.028f, 0.032f),
                    }, far ? 6 : 12, point => bare ? Paint.Skin : point.y < 0.022f ? Paint.Sole : Paint.Shoe, _ => To(foot), 0.7f, true, 0);
                }

                // Skirts hang from the waist and go with the legs, more the further down they reach.
                if (dress || bottom == Style.Skirt)
                {
                    var hem = dress ? 0.5f : 0.6f;
                    var flare = dress ? 0.03f : 0;
                    var waist = tucked ? 1.035f : 1.01f;
                    var skirt = new[]
                    {
                        R(0, waist, 0, 0.15f + worn, 0.106f + worn, 0.102f + worn), R(0, 0.94f, -0.004f, 0.182f, 0.128f, 0.14f), R(0, 0.84f, 0, 0.192f + flare * 0.5f, 0.138f + flare * 0.5f, 0.142f + flare * 0.5f),
                        R(0, (0.84f + hem) / 2, 0, 0.2f + flare * 0.8f, 0.142f + flare * 0.8f, 0.146f + flare * 0.8f), R(0, hem, 0, 0.21f + flare, 0.148f + flare, 0.152f + flare),
                        // Turned back inside, so the hem isn't seen straight through.
                        R(0, hem + 0.12f, 0, 0.185f, 0.13f, 0.132f),
                    };
                    loft.Skin(skirt, sides, _ => lower, Hanging);
                }
                return loft.Finish("Body", true);
            });
        }

        static BoneWeight Hanging(Vector3 point)
        {
            var follow = Mathf.InverseLerp(0.97f, 0.8f, point.y) * 0.96f;
            var right = Mathf.Clamp01(point.x / 0.16f + 0.5f);
            // Heaviest first, as skinning with fewer bones expects.
            var pulls = new[] { (Bone.Hips, 1 - follow), (Bone.LeftHip, follow * (1 - right)), (Bone.RightHip, follow * right) }.OrderByDescending(pull => pull.Item2).ToArray();
            return new BoneWeight
            {
                boneIndex0 = (int)pulls[0].Item1, weight0 = pulls[0].Item2,
                boneIndex1 = (int)pulls[1].Item1, weight1 = pulls[1].Item2,
                boneIndex2 = (int)pulls[2].Item1, weight2 = pulls[2].Item2,
            };
        }

        // ---- Head ----

        /// Chin to crown, in the head's own space: height, half width, and how far forward and back the skin goes.
        static readonly (float y, float side, float front, float back)[] skull =
        {
            (0.042f, 0.004f, 0.082f, 0.068f), (0.048f, 0.028f, 0.096f, 0.03f), (0.066f, 0.05f, 0.1f, -0.012f), (0.092f, 0.065f, 0.099f, -0.048f), (0.12f, 0.073f, 0.097f, -0.076f),
            (0.15f, 0.079f, 0.096f, -0.095f), (0.175f, 0.081f, 0.093f, -0.104f), (0.196f, 0.082f, 0.101f, -0.106f), (0.222f, 0.08f, 0.097f, -0.102f), (0.248f, 0.07f, 0.082f, -0.09f),
            (0.268f, 0.052f, 0.058f, -0.068f), (0.281f, 0.03f, 0.03f, -0.042f), (0.286f, 0.002f, -0.004f, -0.008f),
        };

        static (float side, float front, float back) Skull(float y)
        {
            var i = 0;
            while (i < skull.Length - 2 && skull[i + 1].y < y) i++;
            var (a, b) = (skull[i], skull[i + 1]);
            var t = Mathf.InverseLerp(a.y, b.y, y);
            return (Mathf.Lerp(a.side, b.side, t), Mathf.Lerp(a.front, b.front, t), Mathf.Lerp(a.back, b.back, t));
        }

        static Ring SkullRing(float y, float side, float front, float back) => R(0, y, (front + back) / 2, side, (front - back) / 2, (front - back) / 2);

        /// Skull, ears, nose, mouth and brows; from far off, just a skull with two dark eyes.
        public static Made Head(bool far) => Kept((1, 0, 0, 0, far ? 1 : 0), () =>
        {
            var loft = new Loft();
            loft.Skin(skull.Where((_, i) => !far || i % 2 == 0).Select(s => SkullRing(s.y, s.side, s.front, s.back)).ToArray(), far ? 7 : Sides(false) + 4, _ => Paint.Skin, null, 0.9f);
            foreach (var side in new[] { -1, 1 })
            {
                if (far)
                {
                    loft.Blob(new(side * 0.031f, 0.167f, 0.091f), new(0.011f, 0.007f, 0.006f), Paint.Pupil, 4, 3);
                    continue;
                }
                loft.Blob(new(side * 0.083f, 0.152f, -0.008f), new(0.011f, 0.03f, 0.019f), Paint.Skin);
                // Brow and the upper lid's line, which is what shows when the eyes close.
                loft.Blob(new(side * 0.033f, 0.19f, 0.097f), new(0.022f, 0.0048f, 0.007f), Paint.Brow);
                loft.Blob(new(side * 0.032f, 0.1735f, 0.0935f), new(0.015f, 0.0021f, 0.0045f), Paint.Brow, 8, 3);
            }
            if (!far)
            {
                loft.Skin(new[]
                {
                    R(0, 0.18f, 0.089f, 0.006f, 0.005f, 0.005f), R(0, 0.152f, 0.095f, 0.008f, 0.012f, 0.01f), R(0, 0.132f, 0.099f, 0.013f, 0.019f, 0.01f),
                    R(0, 0.121f, 0.097f, 0.016f, 0.016f, 0.01f), R(0, 0.115f, 0.092f, 0.007f, 0.007f, 0.007f),
                }, 10, _ => Paint.Skin);
                loft.Blob(new(0, 0.0945f, 0.096f), new(0.022f, 0.0046f, 0.009f), Paint.Lips, 10, 4);
                loft.Blob(new(0, 0.0855f, 0.095f), new(0.018f, 0.0055f, 0.009f), Paint.Lips, 10, 4);
            }
            return loft.Finish("Head", false);
        });

        /// Whites, irises and pupils, apart from the head so they can blink.
        public static Made Eyes() => Kept((2, 0, 0, 0, 0), () =>
        {
            var loft = new Loft();
            foreach (var side in new[] { -1, 1 })
            {
                loft.Blob(new(side * 0.032f, 0.167f, 0.0915f), new(0.0135f, 0.0068f, 0.005f), Paint.White, 10, 5);
                loft.Blob(new(side * 0.031f, 0.167f, 0.0955f), new(0.0062f, 0.0062f, 0.0022f), Paint.Iris, 8, 4);
                loft.Blob(new(side * 0.031f, 0.167f, 0.0972f), new(0.0028f, 0.0028f, 0.0012f), Paint.Pupil, 6, 3);
            }
            return loft.Finish("Eyes", false);
        });

        /// A shell over the skull from a hairline that varies round the head, as thick as `thick` says.
        static void Shell(Loft loft, int columns, int rows, Func<float, float> hairline, Func<float, float, float> thick, Paint paint, float stretch = 0)
        {
            const float Top = 0.286f;
            var points = new List<Vector3>();
            for (var r = 0; r <= rows; r++)
            for (var i = 0; i < columns; i++)
            {
                var a = i * Mathf.PI * 2 / columns;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var y = Mathf.Lerp(hairline(a), Top, Mathf.Sin(r * Mathf.PI / 2 / rows));
                // Hair long enough to pass the ears hangs from there instead of following the jaw in.
                var (side, front, back) = Skull(Mathf.Max(y, 0.16f));
                // Thin at the edge, so a hairline reads as one.
                var out_ = thick(a, y) * (r == 0 ? 0.25f : 1);
                var (middle, deep) = ((front + back) / 2, (front - back) / 2);
                points.Add(new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.9f) * (side + out_), y + out_ * Mathf.InverseLerp(0.19f, Top, y) * (1 + stretch),
                    middle + Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.9f) * (deep + out_)));
            }
            var crown = Skull(Top);
            var peak = new Vector3(0, Top + thick(0, Top) * (1 + stretch) + 0.002f, (crown.front + crown.back) / 2);
            for (var i = 0; i < columns; i++) points.Add(peak);
            loft.Grid(points, columns, paint);
        }

        /// Where a hairline or hat line runs, given its height at the front, the sides and the back.
        static Func<float, float> Line(float front, float side, float back) => a =>
        {
            var s = Mathf.Sin(a);
            return s >= 0 ? Mathf.Lerp(side, front, Mathf.SmoothStep(0, 1, s * 1.4f - 0.1f)) : Mathf.Lerp(side, back, -s);
        };

        /// Hair in one of Looks.Cuts. Under a hat it lies flat and loses what would stick through. Null for bald.
        public static Made? Hair(int cut, bool hatted, bool far)
        {
            if (Looks.Cuts[cut] == "Bald") return null;
            return Kept((3, cut, hatted ? 1 : 0, 0, far ? 1 : 0), () =>
            {
                var loft = new Loft();
                var name = Looks.Cuts[cut];
                int columns = far ? 8 : name == "Curly" ? 28 : 20, rows = far ? 3 : name == "Curly" ? 10 : 6;
                Func<float, float, float> Even(float thickness) => (_, _) => hatted ? 0.006f : thickness;
                var cropped = Line(0.235f, 0.17f, 0.105f);
                switch (name)
                {
                    case "Long":
                        // Forward of the ears the hair stops at the brow; behind them it falls to the shoulders.
                        Shell(loft, columns, rows + 2, a => Mathf.Lerp(-0.035f, 0.234f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.1f, 0.75f, Mathf.Sin(a)))), (_, y) => y < 0.14f ? 0.022f : hatted ? 0.01f : 0.017f, Paint.Hair);
                        break;
                    case "Bob":
                        Shell(loft, columns, rows + 1, a => Mathf.Sin(a) > 0.45f ? 0.212f : 0.075f, (a, y) => y < 0.13f ? 0.028f : hatted ? 0.01f : 0.019f, Paint.Hair);
                        break;
                    case "Curly":
                        Shell(loft, columns, rows, Line(0.228f, 0.14f, 0.09f), (a, y) => hatted ? 0.008f : 0.027f + 0.01f * Mathf.Sin(a * 7) * Mathf.Sin(y * 150), Paint.Hair);
                        break;
                    default:
                        Shell(loft, columns, rows, cropped, Even(name == "Spiky" ? 0.008f : name == "Short" ? 0.013f : 0.01f), Paint.Hair);
                        break;
                }
                // The fall behind the neck, which the shell alone would show as two thin curtains from in front.
                if (name is "Long" or "Bob")
                {
                    var end = name == "Long" ? -0.03f : 0.085f;
                    loft.Skin(new[] { R(0, 0.19f, -0.05f, 0.08f, 0.035f, 0.045f), R(0, 0.12f, -0.055f, 0.09f, 0.035f, 0.048f), R(0, end + 0.03f, -0.058f, 0.092f, 0.022f, 0.045f), R(0, end, -0.06f, 0.07f, 0.012f, 0.03f) },
                        far ? 6 : 14, _ => Paint.Hair);
                }
                if (name == "Ponytail")
                {
                    loft.Skin(new[]
                    {
                        R(0, 0.2f, -0.095f, 0.02f), R(0, 0.19f, -0.13f, 0.034f), R(0, 0.14f, -0.15f, 0.036f),
                        R(0, 0.07f, -0.148f, 0.027f), R(0, 0.005f, -0.134f, 0.015f), R(0, -0.025f, -0.128f, 0.002f),
                    }, far ? 5 : 10, _ => Paint.Hair);
                    if (!far) loft.Blob(new(0, 0.193f, -0.122f), new(0.028f, 0.014f, 0.024f), Paint.Brow);
                }
                if (name == "Bun" && !hatted) loft.Blob(new(0, 0.258f, -0.092f), new(0.044f, 0.04f, 0.042f), Paint.Hair, far ? 6 : 12, far ? 4 : 8);
                if (name == "Spiky" && !hatted)
                    for (var i = 0; i < (far ? 5 : 16); i++)
                    {
                        var round = i * 2.4f;
                        var from = far ? 0.022f * i : 0.007f * i;
                        var root = new Vector3(Mathf.Cos(round) * (0.01f + from * 0.4f), 0.284f - from * from * 2.4f, -0.008f + Mathf.Sin(round) * (0.012f + from * 0.55f));
                        var tip = root + new Vector3(root.x * 0.6f, 0.052f, (root.z + 0.008f) * 0.6f + 0.012f);
                        var mid = Vector3.Lerp(root, tip, 0.5f);
                        loft.Skin(new[] { R(root.x, root.y - 0.008f, root.z, 0.022f), R(mid.x, mid.y, mid.z, 0.012f), R(tip.x, tip.y, tip.z, 0.001f) }, far ? 4 : 6, _ => Paint.Hair);
                    }
                return loft.Finish("Hair", false);
            });
        }

        public static Made Hat(Style style, bool far) => Kept((4, (int)style, 0, 0, far ? 1 : 0), () =>
        {
            var loft = new Loft();
            int columns = far ? 8 : 20, rows = far ? 3 : 6;
            var sides = far ? 8 : 20;
            if (style == Style.Beanie)
            {
                var edge = Line(0.22f, 0.18f, 0.13f);
                Shell(loft, columns, rows, a => edge(a) + 0.025f, (_, y) => 0.022f, Paint.Hat, 0.8f);
                Shell(loft, columns, 2, edge, (_, y) => y > 0.255f ? 0 : 0.029f - Mathf.InverseLerp(0.22f, 0.26f, y) * 0.02f, Paint.Band);
            }
            else
            {
                var edge = style == Style.Cap ? Line(0.222f, 0.19f, 0.155f) : Line(0.225f, 0.212f, 0.195f);
                Shell(loft, columns, rows, edge, (_, y) => 0.022f, Paint.Hat);
            }
            if (style == Style.Cap)
            {
                // The peak: a thin curved tongue out over the brow.
                Ring Peak(float z, float wide, float y) => R(0, y, z, wide, 0.006f, 0.006f);
                loft.Skin(new[] { Peak(0.095f, 0.07f, 0.23f), Peak(0.14f, 0.066f, 0.229f), Peak(0.175f, 0.048f, 0.223f), Peak(0.19f, 0.005f, 0.218f) }, far ? 6 : 14, _ => Paint.Hat, null, 0.8f, true);
                if (!far) loft.Blob(new(0, 0.31f, -0.008f), new(0.012f, 0.007f, 0.012f), Paint.Band);
            }
            if (style == Style.SunHat)
            {
                // Out from the crown, round the rim and back underneath.
                loft.Skin(new[]
                {
                    R(0, 0.23f, -0.006f, 0.098f, 0.12f, 0.12f), R(0, 0.212f, -0.006f, 0.17f, 0.185f, 0.185f), R(0, 0.198f, -0.006f, 0.19f, 0.205f, 0.205f),
                    R(0, 0.197f, -0.006f, 0.168f, 0.182f, 0.182f), R(0, 0.214f, -0.006f, 0.09f, 0.11f, 0.11f),
                }, sides, _ => Paint.Hat);
                loft.Skin(new[] { R(0, 0.25f, -0.006f, 0.104f, 0.124f, 0.124f), R(0, 0.228f, -0.006f, 0.108f, 0.128f, 0.128f) }, sides, _ => Paint.Band);
            }
            return loft.Finish("Hat", false);
        });
    }
}
