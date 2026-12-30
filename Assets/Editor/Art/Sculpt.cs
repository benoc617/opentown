using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown.Art
{
    /// A small modelling kit: lofted skins, rounded boxes, lathed rounds and swept tubes, gathered into one
    /// mesh with a submesh per material.
    public class Sculpt
    {
        readonly List<Vector3> corners = new(), normals = new();
        readonly List<Vector2> uvs = new();
        readonly SortedDictionary<ArtSlot, List<int>> faces = new();

        /// Where the parts made next are placed.
        public Matrix4x4 At = Matrix4x4.identity;

        int Add(Vector3 corner, Vector3 normal, Vector2 uv)
        {
            corners.Add(At.MultiplyPoint3x4(corner));
            normals.Add(At.inverse.transpose.MultiplyVector(normal).normalized);
            uvs.Add(uv);
            return corners.Count - 1;
        }

        void Triangle(ArtSlot slot, int a, int b, int c)
        {
            var facing = Vector3.Cross(corners[b] - corners[a], corners[c] - corners[a]);
            if (facing.sqrMagnitude < 1e-12f) return;
            if (!faces.TryGetValue(slot, out var list)) faces[slot] = list = new List<int>();
            if (Vector3.Dot(facing, normals[a] + normals[b] + normals[c]) < 0) (b, c) = (c, b);
            list.Add(a);
            list.Add(b);
            list.Add(c);
        }

        /// A skin over a grid of points, smooth across its whole extent. Rows run one way and columns the
        /// other; a repeated row or column makes a crease. `inside` says which way is in, for each point.
        public void Skin(Vector3[][] rows, Func<int, int, ArtSlot> slot, Func<Vector3, Vector3> inside, Func<int, int, Vector2> uv = null)
        {
            int high = rows.Length, wide = rows[0].Length;
            var index = new int[high, wide];
            for (var r = 0; r < high; r++)
            for (var c = 0; c < wide; c++)
            {
                Vector3 Point(int i, int j) => rows[Mathf.Clamp(i, 0, high - 1)][Mathf.Clamp(j, 0, wide - 1)];
                var here = rows[r][c];
                var down = Point(r + 1, c) - Point(r - 1, c);
                var along = Point(r, c + 1) - Point(r, c - 1);
                var normal = Vector3.Cross(down, along);
                if (normal.sqrMagnitude < 1e-12f) normal = here - inside(here);
                if (Vector3.Dot(normal, here - inside(here)) < 0) normal = -normal;
                index[r, c] = Add(here, normal.normalized, uv?.Invoke(r, c) ?? new Vector2(c, r));
            }
            for (var r = 0; r + 1 < high; r++)
            for (var c = 0; c + 1 < wide; c++)
            {
                var into = slot(r, c);
                Triangle(into, index[r, c], index[r + 1, c], index[r + 1, c + 1]);
                Triangle(into, index[r, c], index[r + 1, c + 1], index[r, c + 1]);
            }
        }

        /// A flat face over a ring of points, seen from `outward`.
        public void Cap(IReadOnlyList<Vector3> ring, Vector3 outward, ArtSlot slot)
        {
            var middle = ring.Aggregate(Vector3.zero, (sum, point) => sum + point) / ring.Count;
            var centre = Add(middle, outward, Vector2.zero);
            var round = ring.Select(point => Add(point, outward, new Vector2(point.x, point.z))).ToArray();
            for (var i = 0; i < round.Length; i++) Triangle(slot, centre, round[i], round[(i + 1) % round.Length]);
        }

        /// A box with its edges and corners rounded off.
        public void Box(Vector3 centre, Vector3 size, float radius, ArtSlot slot, int steps = 2, Quaternion? turn = null, Vector2? unit = null)
        {
            var before = At;
            At *= Matrix4x4.TRS(centre, turn ?? Quaternion.identity, Vector3.one);
            var half = size / 2;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.98f);
            var core = half - Vector3.one * radius;
            for (var axis = 0; axis < 3; axis++)
            foreach (var side in new[] { -1f, 1f })
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] Cuts(int a)
                {
                    var cuts = new List<float>();
                    for (var i = 0; i <= steps; i++) cuts.Add(-half[a] + radius * (1 - Mathf.Cos(i * Mathf.PI / 2 / Mathf.Max(1, steps))));
                    for (var i = steps; i >= 0; i--) cuts.Add(half[a] - radius * (1 - Mathf.Cos(i * Mathf.PI / 2 / Mathf.Max(1, steps))));
                    return cuts.ToArray();
                }
                float[] across = Cuts(u), up = Cuts(v);
                var grid = new int[across.Length, up.Length];
                for (var i = 0; i < across.Length; i++)
                for (var j = 0; j < up.Length; j++)
                {
                    var point = Vector3.zero;
                    (point[axis], point[u], point[v]) = (side * half[axis], across[i], up[j]);
                    var held = new Vector3(Mathf.Clamp(point.x, -core.x, core.x), Mathf.Clamp(point.y, -core.y, core.y), Mathf.Clamp(point.z, -core.z, core.z));
                    // A sharp box has nothing to round, and takes the face's own direction.
                    var normal = point - held;
                    if (radius > 0.0005f) normal.Normalize();
                    else
                    {
                        normal = Vector3.zero;
                        normal[axis] = side;
                    }
                    var at = held + normal * radius;
                    var uv = new Vector2(across[i], up[j]);
                    // Masonry is mapped by where it is, as walls are: two stones lying flush then look as one.
                    if (unit is { } metres) uv = Laid(At.MultiplyPoint3x4(at), At.MultiplyVector(normal), metres);
                    grid[i, j] = Add(at, normal, uv);
                }
                for (var i = 0; i + 1 < across.Length; i++)
                for (var j = 0; j + 1 < up.Length; j++)
                {
                    Triangle(slot, grid[i, j], grid[i + 1, j], grid[i + 1, j + 1]);
                    Triangle(slot, grid[i, j], grid[i + 1, j + 1], grid[i, j + 1]);
                }
            }
            At = before;
        }

        /// The same box twice, mirrored either side of the middle.
        public void Pair(Vector3 centre, Vector3 size, float radius, ArtSlot slot, int steps = 1, Quaternion? turn = null)
        {
            Box(centre, size, radius, slot, steps, turn);
            Box(new Vector3(-centre.x, centre.y, centre.z), size, radius, slot, steps, turn);
        }

        /// A shape turned round an axis: each step of the profile is a distance along the axis and out from it.
        public void Lathe(Vector3 centre, Vector3 axis, (float along, float out_)[] profile, int around, ArtSlot slot)
        {
            var turn = Quaternion.FromToRotation(Vector3.up, axis);
            var rows = new Vector3[profile.Length][];
            for (var i = 0; i < profile.Length; i++)
            {
                rows[i] = new Vector3[around + 1];
                for (var step = 0; step <= around; step++)
                {
                    var angle = step * Mathf.PI * 2 / around;
                    rows[i][step] = centre + turn * new Vector3(Mathf.Cos(angle) * profile[i].out_, profile[i].along, Mathf.Sin(angle) * profile[i].out_);
                }
            }
            // Each band is skinned by itself, so the profile's corners stay crisp.
            for (var i = 0; i + 1 < profile.Length; i++)
            {
                float along = profile[i + 1].along - profile[i].along, out_ = profile[i + 1].out_ - profile[i].out_;
                var length = new Vector2(along, out_).magnitude;
                if (length < 1e-5f) continue;
                // The face looks to the left of the way the profile is walked: out for a walk up the axis.
                float faceAlong = -out_ / length, faceOut = along / length;
                Skin(new[] { rows[i], rows[i + 1] }, (_, _) => slot, point =>
                {
                    var local = Quaternion.Inverse(turn) * (point - centre);
                    var radial = new Vector3(local.x, 0, local.z).normalized;
                    // At the axis itself there is no way out, and the face looks along it.
                    return point - turn * (radial * faceOut + Vector3.up * faceAlong) * 0.1f;
                }, (r, c) => new Vector2(c * Mathf.Max(1, Mathf.Round(Mathf.PI * 2 * profile[i].out_)) / around, profile[i + r].along / 2));
            }
        }

        /// A round bar through a run of points.
        public void Tube(float radius, ArtSlot slot, int around, params Vector3[] path)
        {
            for (var i = 0; i + 1 < path.Length; i++)
            {
                Vector3 from = path[i], to = path[i + 1];
                var axis = to - from;
                if (axis.sqrMagnitude < 1e-8f) continue;
                Lathe((from + to) / 2, axis.normalized, new[] { (-axis.magnitude / 2, 0f), (-axis.magnitude / 2, radius), (axis.magnitude / 2, radius), (axis.magnitude / 2, 0f) }, around, slot);
            }
        }

        /// A flat card carrying a whole picture, lit as though it faced `normal`.
        public void Card(Vector3 centre, Vector3 right, Vector3 up, Vector3 normal, ArtSlot slot)
        {
            var a = Add(centre - right - up, normal, new Vector2(0, 0));
            var b = Add(centre - right + up, normal, new Vector2(0, 1));
            var c = Add(centre + right + up, normal, new Vector2(1, 1));
            var d = Add(centre + right - up, normal, new Vector2(1, 0));
            if (!faces.TryGetValue(slot, out var list)) faces[slot] = list = new List<int>();
            list.AddRange(new[] { a, b, c, a, c, d });
        }

        /// A folded length of a frond: two rows of three points, taking the picture between two heights.
        public void Strip(Vector3[] low, Vector3[] high, float from, float to, ArtSlot slot)
        {
            var at = new int[6];
            for (var i = 0; i < 3; i++)
            {
                at[i] = Add(low[i], Vector3.up, new Vector2(i / 2f, from));
                at[i + 3] = Add(high[i], Vector3.up, new Vector2(i / 2f, to));
            }
            if (!faces.TryGetValue(slot, out var list)) faces[slot] = list = new List<int>();
            for (var i = 0; i < 2; i++) list.AddRange(new[] { at[i], at[i + 3], at[i + 4], at[i], at[i + 4], at[i + 1] });
        }

        /// Where a point of a face falls on its picture: level across it and up its slope.
        static Vector2 Laid(Vector3 point, Vector3 normal, Vector2 unit)
        {
            var right = Vector3.Cross(Vector3.up, normal);
            right = right.sqrMagnitude < 1e-6f ? Vector3.right : right.normalized;
            var up = Vector3.Cross(normal, right).normalized;
            return new Vector2(Vector3.Dot(point, right) / unit.x, Vector3.Dot(point, up) / unit.y);
        }

        /// A flat convex face of masonry or roofing: its UVs run level and up it in `unit`s, so courses carry
        /// on from one face to the next.
        public void Panel(Vector2 unit, ArtSlot slot, Vector3 normal, params Vector3[] ring)
        {
            var index = ring.Select(point => Add(point, normal.normalized, Laid(point, normal, unit))).ToArray();
            for (var i = 1; i + 1 < index.Length; i++) Triangle(slot, index[0], index[i], index[i + 1]);
        }

        /// Everything so far as a mesh, and the material each of its submeshes wants.
        public Mesh Finish(out ArtSlot[] slots, bool tangents = false)
        {
            slots = faces.Keys.ToArray();
            var mesh = new Mesh { indexFormat = corners.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = faces.Count;
            var at = 0;
            foreach (var list in faces.Values) mesh.SetTriangles(list, at++);
            if (tangents) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
