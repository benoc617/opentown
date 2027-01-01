using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    /// How a painted surface takes the light. Alpha below one is always glass-smooth.
    public enum Finish { Paint, Matte, Satin, Gloss, Chrome, Window, Rubber, Glow, Coat }

    /// Builds everything from primitives so the project needs no art assets yet.
    [AutoStaticsCleanup]
    public static partial class Build
    {
        // Players and vehicles sit on this layer so follow cameras don't collide with them.
        public const int ActorLayer = 2;

        static readonly Dictionary<(Color, Finish), Material> materials = new();
        static readonly Dictionary<string, Mesh> lathes = new();
        public static readonly Color Glass = new(0.6f, 0.8f, 0.95f, 0.3f);

        static Material paint, glass, glow;
        static MaterialPropertyBlock block;
        static Mesh arrow;
        static readonly int baseColor = Shader.PropertyToID("_BaseColor");

        public static GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale,
            Color color, bool solid = false, Finish finish = Finish.Paint)
        {
            var part = GameObject.CreatePrimitive(shape);
            // Unity's own sphere has 768 triangles; eyes, hands and lamps need far fewer.
            if (shape == PrimitiveType.Sphere) part.GetComponent<MeshFilter>().sharedMesh = Globe;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.layer = parent.gameObject.layer;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = Paint(color, finish);
            if (color.a < 1) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        static Texture2D backing;

        /// A plain dark fill for boxes on the HUD. Unity's own box is see-through however it is tinted.
        public static Texture2D Backing
        {
            get
            {
                if (backing != null) return backing;
                backing = new Texture2D(1, 1);
                backing.SetPixel(0, 0, new Color(0.12f, 0.13f, 0.16f));
                backing.Apply();
                return backing;
            }
        }

        static PhysicsMaterial slick;

        /// A surface with no friction, shared by everything that slides.
        public static PhysicsMaterial Slick => slick ??= new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum };

        static Mesh globe;

        /// A sphere one unit across in 12 segments and 8 rings.
        static Mesh Globe
        {
            get
            {
                if (globe != null) return globe;
                const int segments = 12, rings = 8;
                var corners = new List<Vector3>();
                var triangles = new List<int>();
                for (var ring = 0; ring <= rings; ring++)
                for (var segment = 0; segment <= segments; segment++)
                {
                    float tilt = Mathf.PI * ring / rings, round = 2 * Mathf.PI * segment / segments;
                    corners.Add(new Vector3(Mathf.Sin(tilt) * Mathf.Cos(round), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Sin(round)) * 0.5f);
                }
                for (var ring = 0; ring < rings; ring++)
                for (var segment = 0; segment < segments; segment++)
                {
                    int a = ring * (segments + 1) + segment, b = a + segments + 1;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
                globe = new Mesh { name = "Globe", vertices = corners.ToArray(), triangles = triangles.ToArray(), normals = corners.ConvertAll(corner => corner.normalized).ToArray() };
                return globe;
            }
        }

        /// A bare point light. `Game` switches these off when no player is near.
        public static Light Lamp(Transform parent, Vector3 at, float range, float intensity)
        {
            // The fitting it shines from, against the ceiling.
            if (!Props.Unseen)
            {
                Soften(Part(parent, PrimitiveType.Cube, at + Vector3.up * 0.34f, new Vector3(0.62f, 0.07f, 0.62f), new Color(0.82f, 0.82f, 0.8f), finish: Finish.Satin), 0.03f);
                Part(parent, PrimitiveType.Cube, at + Vector3.up * 0.3f, new Vector3(0.5f, 0.02f, 0.5f), new Color(1, 0.95f, 0.82f), finish: Finish.Glow);
            }
            var lamp = Group(parent, "Lamp").gameObject.AddComponent<Light>();
            lamp.transform.localPosition = at;
            (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, range, intensity);
            return lamp;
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

        /// One shared material per colour and finish. They come from material assets because a primitive's own
        /// default material doesn't render in URP player builds; alpha below one picks the see-through one.
        public static Material Paint(Color color, Finish finish = Finish.Paint)
        {
            if (paint == null) (paint, glass, glow) = (Resources.Load<Material>("Paint"), Resources.Load<Material>("Glass"), Resources.Load<Material>("Art/Glow"));
            if (materials.TryGetValue((color, finish), out var material) && material != null) return material;
            var (smooth, metal) = color.a < 1 ? (0.95f, 0) : finish switch
            {
                Finish.Matte => (0.08f, 0),
                Finish.Satin => (0.45f, 0),
                Finish.Gloss => (0.82f, 0.25f),
                Finish.Chrome => (0.88f, 0.95f),
                Finish.Window => (0.94f, 0.55f),
                Finish.Rubber => (0.18f, 0),
                Finish.Glow => (0.5f, 0),
                Finish.Coat => (0.62f, 0.3f),
                _ => (0.25f, 0),
            };
            // Car paint has a lacquer of its own over the colour; phones make do with a plain gloss.
            var lacquered = finish == Finish.Coat && Picture.Chosen != Detail.Low;
            if (finish == Finish.Coat && !lacquered) (smooth, metal) = (0.82f, 0.25f);
            material = new Material(color.a < 1 ? glass : finish == Finish.Glow ? glow : lacquered ? Resources.Load<Material>("Art/Lacquer") : paint) { color = color };
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", metal);
            // Bright enough to spill over into bloom where bloom is on.
            if (finish == Finish.Glow) material.SetColor("_EmissionColor", color.linear * 2.2f);
            return materials[(color, finish)] = material;
        }

        /// Water of this colour, with ripples that `Picture` sets drifting.
        public static GameObject Water(GameObject part)
        {
            var renderer = part.GetComponent<Renderer>();
            var size = part.transform.localScale * 10;
            var tint = renderer.sharedMaterial.color;
            // Deeper and less see-through than the colour asked for, so the sky it mirrors doesn't bleach it.
            // The walls' own material with the ripples laid on it: opaque, glossy, and known to draw on an iPad.
            var water = new Material(Resources.Load<Material>("Art/Relief")) { color = new Color(tint.r * 0.45f, tint.g * 0.6f, tint.b * 0.68f), mainTextureScale = new Vector2(size.x, size.z) / 8 };
            water.SetTexture("_BaseMap", null);
            water.SetTexture("_BumpMap", Resources.Load<Material>("Art/Water").GetTexture("_BumpMap"));
            water.SetFloat("_Smoothness", 0.93f);
            renderer.sharedMaterial = water;
            Ripples.Add(water);
            return part;
        }

        /// Water made since the last town's picture took charge of its own; the next picture takes these.
        public static readonly List<Material> Ripples = new();

        /// An opening in a wall: a stretch along it, between two heights, optionally filled with glass.
        public struct Gap
        {
            public float From, To, Sill, Head;
            public bool Glazed;

            public static Gap Door(float from, float to, float sill, float head) => new() { From = from, To = to, Sill = sill, Head = head };
            public static Gap Window(float from, float to, float sill, float head) => new() { From = from, To = to, Sill = sill, Head = head, Glazed = true };
        }

        /// A straight wall along X or Z from one ground point to another, built round its openings.
        public static void Wall(Transform parent, Vector3 from, Vector3 to, float bottom, float top, float thickness, Color color, params Gap[] gaps) =>
            Wall(parent, from, to, bottom, top, thickness, color, null, gaps);

        /// The same wall in brick, boards or blockwork. Its pieces share one run of courses, counted from the
        /// wall's start and from the ground, so they line up across every gap and from floor to floor.
        public static void Wall(Transform parent, Vector3 from, Vector3 to, float bottom, float top, float thickness, Color color, Walls.Style? style, params Gap[] gaps)
        {
            var length = Vector3.Distance(from, to);
            var along = (to - from) / length;
            var run = new Vector3(Mathf.Abs(along.x), 0, Mathf.Abs(along.z));
            var across = new Vector3(run.z, 0, run.x);
            void Piece(float start, float end, float low, float high, float depth, Color paint)
            {
                if (end - start < 0.01f || high - low < 0.01f) return;
                var piece = Part(parent, PrimitiveType.Cube, from + along * ((start + end) / 2) + Vector3.up * ((low + high) / 2),
                    run * (end - start) + across * depth + Vector3.up * (high - low), paint, solid: true);
                if (style is not { } make || paint != color) return;
                piece.GetComponent<Renderer>().sharedMaterial = Walls.Of(color, make, Walls.Face.Plain);
                var mesh = Object.Instantiate(piece.GetComponent<MeshFilter>().sharedMesh);
                Vector3[] corners = mesh.vertices, normals = mesh.normals;
                var uvs = new Vector2[corners.Length];
                for (var i = 0; i < corners.Length; i++)
                {
                    // Only the two broad faces carry the courses; the ends and edges take the tile's plain corner.
                    var broad = run.x > 0 ? Mathf.Abs(normals[i].z) > 0.5f : Mathf.Abs(normals[i].x) > 0.5f;
                    var part = (run.x > 0 ? corners[i].x : corners[i].z) + 0.5f;
                    if (along.x + along.z < 0) part = 1 - part;
                    uvs[i] = broad ? new Vector2((start + part * (end - start)) / Walls.Bay, (low + (corners[i].y + 0.5f) * (high - low)) / Walls.Storey) : Walls.Plain;
                }
                mesh.uv = uvs;
                mesh.RecalculateTangents();
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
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

        /// A pitched roof over a rectangle given by its middle, half its length and width, and the bearing of its
        /// long side: a gable with its two end walls, a hip, or a mansard with a flat top. Nothing here is solid.
        public static void Roof(Transform parent, Vector3 at, Vector2 half, float degrees, string kind, Color roofing, Color wall)
        {
            var radians = degrees * Mathf.Deg2Rad;
            var turn = Quaternion.FromToRotation(Vector3.right, new Vector3(Mathf.Cos(radians), 0, Mathf.Sin(radians)));
            GameObject Shell(Color color, System.Action<System.Action<Vector3[], Vector3>> faces)
            {
                var corners = new List<Vector3>();
                var triangles = new List<int>();
                faces((face, outward) =>
                {
                    // Each face is a fan from its first corner, wound to look the way it is told to.
                    for (var i = 1; i + 1 < face.Length; i++)
                    {
                        Vector3 a = face[0], b = face[i], c = face[i + 1];
                        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                        // Both sides are drawn: a roof is seen from under its eaves as often as from above.
                        foreach (var corner in new[] { a, b, c, a, c, b })
                        {
                            triangles.Add(corners.Count);
                            corners.Add(corner);
                        }
                    }
                });
                var mesh = new Mesh { vertices = corners.ToArray(), triangles = triangles.ToArray() };
                // Courses run level, measured in metres along the roof and up its slope.
                mesh.uv = corners.ConvertAll(corner => new Vector2(corner.x + corner.z, corner.y * 1.6f + Mathf.Abs(corner.z) * 0.2f)).ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var shell = Group(parent, "Roof", parent.gameObject.layer).gameObject;
                shell.transform.SetLocalPositionAndRotation(at, turn);
                shell.AddComponent<MeshFilter>().sharedMesh = mesh;
                shell.AddComponent<MeshRenderer>().sharedMaterial = color == wall ? Paint(color) : Walls.Ground(color, color == Walls.Roofing ? Walls.Surface.Gravel : Walls.Surface.Shingle, Vector2.one);
                return shell;
            }

            // Eaves overhang the side walls a little, the ends hardly at all; the ridge runs the long way.
            float length = half.x + 0.12f, width = half.y + 0.3f, rise = Mathf.Clamp(half.y * 0.75f, 1.2f, 4.2f);
            Vector3 P(float x, float y, float z) => new(x, y, z);
            if (kind == "mansard")
            {
                const float lean = 1, tall = 2.4f;
                Shell(roofing, face =>
                {
                    foreach (var side in new[] { -1, 1 })
                    {
                        face(new[] { P(-length, 0, side * width), P(length, 0, side * width), P(length - lean, tall, side * (width - lean)), P(-length + lean, tall, side * (width - lean)) }, P(0, 0.4f, side));
                        face(new[] { P(side * length, 0, -width), P(side * length, 0, width), P(side * (length - lean), tall, width - lean), P(side * (length - lean), tall, -width + lean) }, P(side, 0.4f, 0));
                    }
                });
                Shell(Walls.Roofing, face => face(new[] { P(-length + lean, tall, -width + lean), P(length - lean, tall, -width + lean), P(length - lean, tall, width - lean), P(-length + lean, tall, width - lean) }, Vector3.up));
                return;
            }
            var ridge = kind == "hip" ? Mathf.Max(0, length - width) : length;
            Shell(roofing, face =>
            {
                foreach (var side in new[] { -1, 1 })
                {
                    face(new[] { P(-length, 0, side * width), P(length, 0, side * width), P(ridge, rise, 0), P(-ridge, rise, 0) }, P(0, 1, side));
                    if (kind == "hip") face(new[] { P(side * length, 0, -width), P(side * length, 0, width), P(side * ridge, rise, 0) }, P(side, 1, 0));
                }
            });
            if (kind != "hip")
                Shell(wall, face =>
                {
                    // The end walls fill the roof's whole cross-section, so no sky shows along the sloping edges.
                    foreach (var side in new[] { -1, 1 }) face(new[] { P(side * half.x, 0, -width), P(side * half.x, 0, width), P(side * half.x, rise, 0) }, P(side, 0, 0));
                });
        }

        /// Dresses a flat slab or plane as grass, asphalt or paving. The pattern is laid by where the piece lies
        /// in the world, not by its own size: two pieces that overlap at the same height, as sidewalks do where
        /// they meet, then show the same thing, and can't be seen to flicker between two patterns.
        public static GameObject Surface(GameObject part, Walls.Surface surface, Color color)
        {
            var filter = part.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            // The town tells cubes and cylinders on the ground apart by name when it works out what is paved.
            mesh.name = filter.sharedMesh.name;
            var corners = mesh.vertices;
            var laid = new Vector2[corners.Length];
            for (var i = 0; i < corners.Length; i++)
            {
                var at = part.transform.TransformPoint(corners[i]);
                laid[i] = new Vector2(at.x, at.z);
            }
            mesh.uv = laid;
            mesh.RecalculateTangents();
            filter.sharedMesh = mesh;
            part.GetComponent<Renderer>().sharedMaterial = Walls.Ground(color, surface, Vector2.one);
            return part;
        }

        /// A picture laid on top of a slab, leaving its sides and underside (a ceiling) plain.
        public static void Lay(Transform parent, Vector3 top, Vector2 size, Walls.Surface surface, Color color)
        {
            if (!Props.Unseen) Surface(Part(parent, PrimitiveType.Cube, top + Vector3.up * 0.004f, new Vector3(size.x, 0.008f, size.y), color), surface, color);
        }

        /// Dresses a cube or cylinder that is a whole building in a wall material, its windows counted off in
        /// real bays and storeys. Only what is seen changes: the collider stays as it was.
        public static void Clad(GameObject part, Material material)
        {
            var size = part.transform.localScale;
            var filter = part.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(filter.sharedMesh);
            var round = mesh.name.StartsWith("Cylinder");
            Vector3[] corners = mesh.vertices, normals = mesh.normals;
            var uvs = new Vector2[corners.Length];
            var height = size.y * (round ? 2 : 1);
            var bays = Mathf.Round(Mathf.PI * size.x / Walls.Bay);
            for (var i = 0; i < corners.Length; i++)
            {
                var (corner, normal) = (corners[i], normals[i]);
                if (Mathf.Abs(normal.y) > 0.5f) { uvs[i] = Walls.Plain; continue; }
                var up = (corner.y + (round ? 1 : 0.5f)) * size.y / Walls.Storey;
                if (round)
                {
                    // The seam's two sets of corners share a place but count the bays from either end.
                    var turn = Mathf.Repeat(Mathf.Atan2(corner.z, corner.x) / (2 * Mathf.PI), 1);
                    if (mesh.uv[i].x > 0.99f && turn < 0.01f) turn = 1;
                    uvs[i] = new Vector2(turn * bays, up);
                }
                else
                {
                    var across = Mathf.Abs(normal.x) > 0.5f ? (corner.z + 0.5f, size.z) : (corner.x + 0.5f, size.x);
                    uvs[i] = new Vector2(across.Item1 * Mathf.Max(1, Mathf.Round(across.Item2 / Walls.Bay)) + Walls.Plain.x, up);
                }
            }
            mesh.uv = uvs;
            mesh.RecalculateTangents();
            filter.sharedMesh = mesh;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        static readonly Dictionary<(Vector3Int, int), Mesh> rounded = new();

        /// Rounds off the edges of a cube part, to look at only: its collider stays a box. The radius is in
        /// metres however the part is scaled.
        public static GameObject Soften(GameObject part, float radius)
        {
            var size = part.transform.localScale;
            var least = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (Props.Unseen || least < 0.05f) return part;
            radius = Mathf.Min(radius, least * 0.45f);
            var key = (Vector3Int.RoundToInt(size * 100), Mathf.RoundToInt(radius * 1000));
            if (!rounded.TryGetValue(key, out var mesh) || mesh == null) rounded[key] = mesh = Rounded(size, radius, 1);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            return part;
        }

        /// A unit cube whose edges round to the given radius once scaled to the size.
        static Mesh Rounded(Vector3 size, float radius, int steps)
        {
            var corners = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var half = size / 2;
            var core = half - Vector3.one * radius;
            float[] Cuts(float reach)
            {
                var cuts = new float[steps * 2 + 2];
                for (var i = 0; i <= steps; i++)
                {
                    var in_ = radius * (1 - Mathf.Sin(i * Mathf.PI / 2 / steps));
                    (cuts[i], cuts[cuts.Length - 1 - i]) = (-reach + in_, reach - in_);
                }
                return cuts;
            }
            for (var axis = 0; axis < 3; axis++)
            foreach (var side in new[] { -1f, 1f })
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] across = Cuts(half[u]), up = Cuts(half[v]);
                var first = corners.Count;
                foreach (var a in across)
                foreach (var b in up)
                {
                    var point = Vector3.zero;
                    (point[axis], point[u], point[v]) = (side * half[axis], a, b);
                    var held = new Vector3(Mathf.Clamp(point.x, -core.x, core.x), Mathf.Clamp(point.y, -core.y, core.y), Mathf.Clamp(point.z, -core.z, core.z));
                    var normal = (point - held).normalized;
                    var at = held + normal * radius;
                    corners.Add(new Vector3(at.x / size.x, at.y / size.y, at.z / size.z));
                    // A normal is carried by the inverse of the scale it will be given.
                    normals.Add(Vector3.Scale(normal, size).normalized);
                    uvs.Add(new Vector2(a / half[u] / 2 + 0.5f, b / half[v] / 2 + 0.5f));
                }
                for (var i = 0; i + 1 < across.Length; i++)
                for (var j = 0; j + 1 < up.Length; j++)
                {
                    int p = first + i * up.Length + j, q = p + up.Length;
                    triangles.AddRange(side > 0 ? new[] { p, q, q + 1, p, q + 1, p + 1 } : new[] { p, q + 1, q, p, p + 1, q + 1 });
                }
            }
            var mesh = new Mesh { name = "Rounded" };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            return mesh;
        }

        /// How wide a neighbourhood's merged meshes are. Smaller, and less is drawn that is out of sight;
        /// larger, and there are fewer things to sort and draw.
        public const float Neighbourhood = 128;

        /// How wide a patch of shadow casters is, and the least height and width a part needs to cast one.
        public const float Shade = 48, Slight = 0.5f;

        /// Turns the town's separate parts into one mesh for each material in each neighbourhood, and takes
        /// the parts' own renderers away. Batching them instead left forty thousand renderers for the engine
        /// to sort every frame, which was most of what the processor did. What can be run into is untouched.
        /// Glass is left alone: see-through things have to be drawn one by one, far to near.
        public static int Merge(Transform town)
        {
            var groups = new Dictionary<(Material, int, int, UnityEngine.Rendering.ShadowCastingMode, bool, int), List<CombineInstance>>();
            var shades = new Dictionary<(int, int, int), List<CombineInstance>>();
            var spent = new List<MeshRenderer>();
            var toTown = town.worldToLocalMatrix;
            foreach (var seen in town.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = seen.GetComponent<MeshFilter>();
                var mesh = filter != null ? filter.sharedMesh : null;
                if (!seen.enabled || mesh == null || !mesh.isReadable || seen.GetComponentInParent<LODGroup>() != null) continue;
                var materials = seen.sharedMaterials;
                if (materials.Length != mesh.subMeshCount || materials.Any(material => material == null || material.renderQueue >= 3000)) continue;
                var matrix = toTown * seen.transform.localToWorldMatrix;
                // A mirrored part would come out inside out.
                if (matrix.determinant < 0) continue;
                var (middle, size) = (seen.bounds.center, seen.bounds.size);
                for (var sub = 0; sub < materials.Length; sub++)
                {
                    var key = (materials[sub], Mathf.FloorToInt(middle.x / Neighbourhood), Mathf.FloorToInt(middle.z / Neighbourhood), UnityEngine.Rendering.ShadowCastingMode.Off, seen.receiveShadows, seen.gameObject.layer);
                    if (!groups.TryGetValue(key, out var parts)) groups[key] = parts = new List<CombineInstance>();
                    parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = matrix });
                    // What lies flat, or is too slight for its shadow to be missed, casts none.
                    if (seen.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off || size.y < Slight || Mathf.Max(size.x, size.z) < Slight) continue;
                    var shade = (Mathf.FloorToInt(middle.x / Shade), Mathf.FloorToInt(middle.z / Shade), seen.gameObject.layer);
                    if (!shades.TryGetValue(shade, out var casters)) shades[shade] = casters = new List<CombineInstance>();
                    casters.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = matrix });
                }
                spent.Add(seen);
            }
            var merged = Group(town, "Merged", town.gameObject.layer);
            foreach (var (key, parts) in groups)
            {
                var mesh = new Mesh { name = "Merged", indexFormat = parts.Sum(part => (long)part.mesh.vertexCount) > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.CombineMeshes(parts.ToArray(), true, true);
                // Nothing reads it again, so the copy in ordinary memory can go.
                mesh.UploadMeshData(true);
                var piece = Group(merged, "Merged", key.Item6).gameObject;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                (renderer.sharedMaterial, renderer.shadowCastingMode, renderer.receiveShadows) = (key.Item1, key.Item4, key.Item5);
            }
            // Shadows come from one mesh for each smaller patch, whatever it is made of: the pass that draws them
            // doesn't look at materials, and a patch this size is left out whole once it is beyond their reach.
            foreach (var (key, parts) in shades)
            {
                var mesh = new Mesh { name = "Shade", indexFormat = parts.Sum(part => (long)part.mesh.vertexCount) > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.CombineMeshes(parts.ToArray(), true, true);
                (mesh.uv, mesh.uv2, mesh.tangents, mesh.colors) = (null, null, null, null);
                mesh.UploadMeshData(true);
                var piece = Group(merged, "Shade", key.Item3).gameObject;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                (renderer.sharedMaterial, renderer.shadowCastingMode, renderer.receiveShadows) = (Paint(Color.gray), UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, false);
            }
            foreach (var seen in spent)
            {
                Object.Destroy(seen.GetComponent<MeshFilter>());
                Object.Destroy(seen);
            }
            return groups.Count;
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

        /// An upright column with a convex footprint, given as X and Z offsets from its base point. Its collider
        /// is the cheap convex kind.
        public static GameObject Prism(Transform parent, Vector3 at, Vector2[] footprint, float height, Color color, bool solid) =>
            Block(parent, at, footprint, height, color, solid, convex: true);

        /// An upright block on any outline that doesn't cross itself, hollow corners and all, given as X and Z
        /// offsets from its base point. Without a roof it is only the walls.
        public static GameObject Block(Transform parent, Vector3 at, Vector2[] outline, float height, Color color, bool solid, bool roof = true, bool convex = false) =>
            Block(parent, at, outline, height, Paint(color), solid, roof, convex);

        /// The same with a material of its own. UVs count in bays along each wall and storeys up it, with a whole
        /// number of bays to a wall so no window is cut by a corner; the roof points at the tile's plain corner.
        public static GameObject Block(Transform parent, Vector3 at, Vector2[] outline, float height, Material material, bool solid, bool roof = true, bool convex = false)
        {
            var ring = new List<Vector2>(outline);
            var twice = 0f;
            for (var i = 0; i < ring.Count; i++) twice += ring[i].x * ring[(i + 1) % ring.Count].y - ring[(i + 1) % ring.Count].x * ring[i].y;
            if (twice < 0) ring.Reverse();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            System.Func<Vector3, Vector2> wrap = _ => Walls.Plain;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                foreach (var corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                    uvs.Add(wrap(corner));
                }
            }
            Vector3 Up(Vector2 corner) => new(corner.x, height, corner.y);

            for (var i = 0; i < ring.Count; i++)
            {
                Vector2 here = ring[i], next = ring[(i + 1) % ring.Count];
                Vector3 low = new(here.x, 0, here.y), lowNext = new(next.x, 0, next.y), outward = new(next.y - here.y, 0, here.x - next.x);
                float length = Vector3.Distance(low, lowNext), bays = Mathf.Round(length / Walls.Bay);
                var along = (lowNext - low) / Mathf.Max(length * length, 0.0001f);
                wrap = corner => new Vector2(Vector3.Dot(corner - low, along) * bays + Walls.Plain.x, corner.y / Walls.Storey);
                Face(low, lowNext, Up(next), outward);
                Face(low, Up(next), Up(here), outward);
            }
            // The roof, an ear at a time: a corner whose triangle turns the right way and holds no other corner is cut off.
            static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            // A wall's own top takes the plain corner of its tile; anything else is mapped in metres.
            var walled = material.HasProperty("_BaseMap") && material.mainTexture != null && material.mainTextureScale == Vector2.one;
            wrap = walled ? _ => Walls.Plain : corner => new Vector2(corner.x, corner.z);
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

            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray(), uv = uvs.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var block = Group(parent, "Block", parent.gameObject.layer).gameObject;
            block.transform.localPosition = at;
            block.AddComponent<MeshFilter>().sharedMesh = mesh;
            block.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) block.AddComponent<MeshCollider>().convex = convex;
            return block;
        }

        /// A smooth shape turned on a lathe: rings at the given heights and radii, squashed front to back by depth.
        /// Meshes are shared by name, so every figure reuses the same few.
        public static Mesh Lathe(string name, (float y, float r)[] profile, float depth)
        {
            if (lathes.TryGetValue(name, out var made) && made != null) return made;
            var Around = Picture.Chosen == Detail.Low ? 12 : 16;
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

        /// Every material of every renderer under a model with its own colour, ready for Tint.
        public static List<(Renderer part, int slot, Color paint)> Paintwork(Transform model)
        {
            var paintwork = new List<(Renderer, int, Color)>();
            foreach (var part in model.GetComponentsInChildren<Renderer>(true))
            {
                var worn = part.sharedMaterials;
                for (var slot = 0; slot < worn.Length; slot++) paintwork.Add((part, slot, worn[slot].color));
            }
            return paintwork;
        }

        /// Shifts a model's colours toward another; an amount of 0 restores them.
        public static void Tint(List<(Renderer part, int slot, Color paint)> paintwork, Color toward, float amount)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var (part, slot, original) in paintwork)
            {
                block.SetColor(baseColor, Color.Lerp(original, toward, amount));
                part.SetPropertyBlock(block, slot);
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
