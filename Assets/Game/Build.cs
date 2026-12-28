using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    /// Builds everything from primitives so the project needs no art assets yet.
    [AutoStaticsCleanup]
    public static partial class Build
    {
        // Players and vehicles sit on this layer so follow cameras don't collide with them.
        public const int ActorLayer = 2;

        static readonly Dictionary<Color, Material> materials = new();
        static readonly Dictionary<string, Mesh> lathes = new();
        public static readonly Color Glass = new(0.6f, 0.8f, 0.95f, 0.3f);

        static Material paint, glass;
        static MaterialPropertyBlock block;
        static Mesh arrow;
        static readonly int baseColor = Shader.PropertyToID("_BaseColor");

        public static GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale,
            Color color, bool solid = false)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.layer = parent.gameObject.layer;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = Paint(color);
            if (color.a < 1) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        /// A flat arrowhead one unit long, pointing along +Z and facing up.
        public static Mesh ArrowMesh
        {
            get
            {
                if (arrow != null) return arrow;
                arrow = new Mesh
                {
                    vertices = new[] { new Vector3(0, 0, 0.5f), new Vector3(0.4f, 0, -0.5f), new Vector3(0, 0, -0.25f), new Vector3(-0.4f, 0, -0.5f) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                };
                arrow.RecalculateNormals();
                return arrow;
            }
        }

        /// One shared material per colour. They come from the Paint and Glass assets because a primitive's own
        /// default material doesn't render in URP player builds; alpha below one picks the see-through one.
        public static Material Paint(Color color)
        {
            if (paint == null) (paint, glass) = (Resources.Load<Material>("Paint"), Resources.Load<Material>("Glass"));
            if (!materials.TryGetValue(color, out var material))
                materials[color] = material = new Material(color.a < 1 ? glass : paint) { color = color };
            return material;
        }

        /// An opening in a wall: a stretch along it, between two heights, optionally filled with glass.
        public struct Gap
        {
            public float From, To, Sill, Head;
            public bool Glazed;

            public static Gap Door(float from, float to, float sill, float head) => new() { From = from, To = to, Sill = sill, Head = head };
            public static Gap Window(float from, float to, float sill, float head) => new() { From = from, To = to, Sill = sill, Head = head, Glazed = true };
        }

        /// A straight wall along X or Z from one ground point to another, built round its openings.
        public static void Wall(Transform parent, Vector3 from, Vector3 to, float bottom, float top, float thickness, Color color, params Gap[] gaps)
        {
            var length = Vector3.Distance(from, to);
            var along = (to - from) / length;
            var run = new Vector3(Mathf.Abs(along.x), 0, Mathf.Abs(along.z));
            var across = new Vector3(run.z, 0, run.x);
            void Piece(float start, float end, float low, float high, float depth, Color paint)
            {
                if (end - start < 0.01f || high - low < 0.01f) return;
                Part(parent, PrimitiveType.Cube, from + along * ((start + end) / 2) + Vector3.up * ((low + high) / 2),
                    run * (end - start) + across * depth + Vector3.up * (high - low), paint, solid: true);
            }

            var reached = 0f;
            foreach (var gap in gaps.OrderBy(g => g.From))
            {
                Piece(reached, gap.From, bottom, top, thickness, color);
                Piece(gap.From, gap.To, bottom, gap.Sill, thickness, color);
                Piece(gap.From, gap.To, gap.Head, top, thickness, color);
                if (gap.Glazed) Piece(gap.From, gap.To, gap.Sill, gap.Head, 0.06f, Glass);
                reached = gap.To;
            }
            Piece(reached, length, bottom, top, thickness, color);
        }

        /// The corners of a regular polygon round the origin, turned by the given angle.
        public static Vector2[] Polygon(int sides, float radius, float degrees)
        {
            var corners = new Vector2[sides];
            for (var i = 0; i < sides; i++)
            {
                var angle = (degrees + i * 360f / sides) * Mathf.Deg2Rad;
                corners[i] = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
            }
            return corners;
        }

        /// An upright column with any convex footprint, given as X and Z offsets from its base point.
        public static GameObject Prism(Transform parent, Vector3 at, Vector2[] footprint, float height, Color color, bool solid)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                // Wind each triangle so it faces outward, whichever way round the footprint was given.
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                foreach (var corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                }
            }

            for (var i = 0; i < footprint.Length; i++)
            {
                Vector2 here = footprint[i], next = footprint[(i + 1) % footprint.Length];
                Vector3 low = new(here.x, 0, here.y), lowNext = new(next.x, 0, next.y), rise = Vector3.up * height;
                var outward = (low + lowNext) / 2;
                Face(low, lowNext, lowNext + rise, outward);
                Face(low, lowNext + rise, low + rise, outward);
                Face(rise, low + rise, lowNext + rise, Vector3.up);
            }

            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var prism = Group(parent, "Prism", parent.gameObject.layer).gameObject;
            prism.transform.localPosition = at;
            prism.AddComponent<MeshFilter>().sharedMesh = mesh;
            prism.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            if (solid) prism.AddComponent<MeshCollider>().convex = true;
            return prism;
        }

        /// An upright block on any outline that doesn't cross itself, hollow corners and all, given as X and Z
        /// offsets from its base point. Without a roof it is only the walls.
        public static GameObject Block(Transform parent, Vector3 at, Vector2[] outline, float height, Color color, bool solid, bool roof = true)
        {
            var ring = new List<Vector2>(outline);
            var twice = 0f;
            for (var i = 0; i < ring.Count; i++) twice += ring[i].x * ring[(i + 1) % ring.Count].y - ring[(i + 1) % ring.Count].x * ring[i].y;
            if (twice < 0) ring.Reverse();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                foreach (var corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                }
            }
            Vector3 Up(Vector2 corner) => new(corner.x, height, corner.y);

            for (var i = 0; i < ring.Count; i++)
            {
                Vector2 here = ring[i], next = ring[(i + 1) % ring.Count];
                Vector3 low = new(here.x, 0, here.y), lowNext = new(next.x, 0, next.y), outward = new(next.y - here.y, 0, here.x - next.x);
                Face(low, lowNext, Up(next), outward);
                Face(low, Up(next), Up(here), outward);
            }
            // The roof, an ear at a time: a corner whose triangle turns the right way and holds no other corner is cut off.
            static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            var left = new List<Vector2>(ring);
            while (roof && left.Count >= 3)
            {
                var ear = -1;
                for (var i = 0; i < left.Count && ear < 0; i++)
                {
                    Vector2 a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Turn(a, b, c) <= 0) continue;
                    var clear = true;
                    foreach (var other in left)
                        if (other != a && other != b && other != c && Turn(a, b, other) >= 0 && Turn(b, c, other) >= 0 && Turn(c, a, other) >= 0) clear = false;
                    if (clear) ear = i;
                }
                // An outline too crooked to cut cleanly is closed with whatever corner comes first.
                if (ear < 0) ear = 0;
                Face(Up(left[(ear + left.Count - 1) % left.Count]), Up(left[ear]), Up(left[(ear + 1) % left.Count]), Vector3.up);
                left.RemoveAt(ear);
            }

            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var block = Group(parent, "Block", parent.gameObject.layer).gameObject;
            block.transform.localPosition = at;
            block.AddComponent<MeshFilter>().sharedMesh = mesh;
            block.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            if (solid) block.AddComponent<MeshCollider>();
            return block;
        }

        /// A smooth shape turned on a lathe: rings at the given heights and radii, squashed front to back by depth.
        /// Meshes are shared by name, so every figure reuses the same few.
        public static Mesh Lathe(string name, (float y, float r)[] profile, float depth)
        {
            if (lathes.TryGetValue(name, out var made) && made != null) return made;
            const int Around = 14;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var (y, r) in profile)
                for (var step = 0; step <= Around; step++)
                {
                    var angle = step * Mathf.PI * 2 / Around;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r * depth));
                }
            for (var ring = 0; ring < profile.Length - 1; ring++)
            for (var step = 0; step < Around; step++)
            {
                int a = ring * (Around + 1) + step, b = a + 1, c = a + Around + 1, d = c + 1;
                // A profile can run up or down; wind the faces outward either way.
                var rising = profile[ring + 1].y > profile[ring].y;
                triangles.AddRange(rising ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
            }
            var mesh = new Mesh { name = name, vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return lathes[name] = mesh;
        }

        /// An object showing a mesh, with no collider.
        public static GameObject Shape(Transform parent, Mesh mesh, Color color)
        {
            var shape = new GameObject(mesh.name);
            if (parent != null)
            {
                shape.transform.SetParent(parent, false);
                shape.layer = parent.gameObject.layer;
            }
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            shape.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return shape;
        }

        /// Every renderer under a model with its own colour, ready for Tint.
        public static List<(Renderer part, Color paint)> Paintwork(Transform model)
        {
            var paintwork = new List<(Renderer, Color)>();
            foreach (var part in model.GetComponentsInChildren<Renderer>(true)) paintwork.Add((part, part.sharedMaterial.color));
            return paintwork;
        }

        /// Shifts a model's colours toward another; an amount of 0 restores them.
        public static void Tint(List<(Renderer part, Color paint)> paintwork, Color toward, float amount)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var (part, original) in paintwork)
            {
                block.SetColor(baseColor, Color.Lerp(original, toward, amount));
                part.SetPropertyBlock(block);
            }
        }

        public static Transform Group(Transform parent, string name, int layer = 0)
        {
            var group = new GameObject(name) { layer = layer };
            group.transform.SetParent(parent, false);
            return group.transform;
        }
    }
}
