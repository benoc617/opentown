using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// Places the authored planting and street furniture (`Editor/Art/PropArt`), and what of it is solid.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Props
    {
        /// Set for a world server's town, which nobody looks at.
        public static bool Unseen;

        static readonly Dictionary<(string, Color), Material> leaves = new();

        static Material Leaves(string picture, Color colour)
        {
            if (!leaves.TryGetValue((picture, colour), out var material) || material == null)
                leaves[(picture, colour)] = material = new Material(Resources.Load<Material>($"Art/{picture}")) { color = colour };
            return material;
        }

        public static ModelAsset Model(string name) => Resources.Load<ModelAsset>($"Art/Props/{name}");

        /// How wide a patch of gathered props is, and how much of the screen's height it must fill to be drawn
        /// in detail: about eighty metres off.
        public const float Patch = 64, DetailedAbove = 0.7f;

        /// Turns the props beside the town into one pair of meshes for each material in each patch: the detailed
        /// models merged for near, the plain ones for far. Every lamp post was two renderers of its own, and a
        /// town of streets has thousands of lamp posts.
        public static void Gather(Transform town)
        {
            var beside = town.parent != null ? town.parent.Find("Props") : null;
            if (beside == null || Unseen) return;
            var parts = new Dictionary<(int x, int z, bool far, Material material), List<CombineInstance>>();
            var spent = new List<GameObject>();
            foreach (Transform prop in beside)
            {
                var seen = prop.GetComponentsInChildren<MeshRenderer>();
                if (seen.Length == 0 || seen.Any(one => one.GetComponent<MeshFilter>().sharedMesh is not { isReadable: true })) continue;
                var (x, z) = (Mathf.FloorToInt(prop.position.x / Patch), Mathf.FloorToInt(prop.position.z / Patch));
                // The first renderer is the detailed model and the last the plain one; a prop with only one is both.
                foreach (var (far, one) in new[] { (false, seen[0]), (true, seen[^1]) })
                {
                    var mesh = one.GetComponent<MeshFilter>().sharedMesh;
                    var materials = one.sharedMaterials;
                    for (var sub = 0; sub < Mathf.Min(materials.Length, mesh.subMeshCount); sub++)
                    {
                        if (!parts.TryGetValue((x, z, far, materials[sub]), out var list)) parts[(x, z, far, materials[sub])] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = beside.worldToLocalMatrix * one.transform.localToWorldMatrix });
                    }
                }
                spent.Add(prop.gameObject);
            }
            foreach (var patch in parts.Keys.Select(key => (key.x, key.z)).Distinct().ToList())
            {
                var holder = Build.Group(beside, "Patch", beside.gameObject.layer);
                holder.localPosition = new Vector3((patch.x + 0.5f) * Patch, 0, (patch.z + 0.5f) * Patch);
                Renderer[] Level(bool far) => parts.Where(entry => (entry.Key.x, entry.Key.z, entry.Key.far) == (patch.x, patch.z, far)).Select(entry =>
                {
                    var mesh = new Mesh { name = far ? "Props far" : "Props", indexFormat = entry.Value.Sum(part => (long)part.mesh.vertexCount) > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    mesh.CombineMeshes(entry.Value.ToArray(), true, true);
                    mesh.UploadMeshData(true);
                    var piece = Build.Group(holder, mesh.name, beside.gameObject.layer).gameObject;
                    // The merged mesh is laid out in the props group's own space, whatever the patch's middle.
                    piece.transform.position = beside.position;
                    piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = piece.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = entry.Key.material;
                    return (Renderer)renderer;
                }).ToArray();
                var group = holder.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(DetailedAbove, Level(false)), new LOD(0, Level(true)) });
                (group.localReferencePoint, group.size) = (Vector3.up * 3, Patch);
            }
            foreach (var prop in spent) Object.Destroy(prop);
        }

        /// Where a model asked for under the town really goes: beside it. Everything under the town is merged
        /// into a few big meshes, which copies a lamp post's every vertex once for each of fourteen hundred
        /// lamp posts; kept apart, they all share the one mesh.
        static Transform Loose(Transform parent)
        {
            if (parent.name != "Town" || parent.parent == null) return parent;
            var beside = parent.parent.Find("Props");
            return beside != null ? beside : Build.Group(parent.parent, "Props", parent.gameObject.layer);
        }

        public static GameObject Place(Transform parent, string name, Vector3 at, float yaw, Color leaf = default, float scale = 1)
        {
            if (Unseen) return null;
            var placed = Model(name).Place(Loose(parent), slot => slot switch
            {
                ArtSlot.Leaf => Leaves(name == "Conifer" ? "Needles" : name == "Palm" ? "Frond" : "Leaves", leaf),
                ArtSlot.Bark => Walls.Ground(name == "Palm" ? new Color(0.56f, 0.47f, 0.34f) : new Color(0.44f, 0.36f, 0.28f), Walls.Surface.Bark, Vector2.one),
                ArtSlot.Dark => Build.Paint(new Color(0.1f, 0.12f, 0.12f), Finish.Satin),
                ArtSlot.Metal => Build.Paint(new Color(0.34f, 0.34f, 0.35f), Finish.Chrome),
                ArtSlot.Lens => Build.Paint(new Color(0.93f, 0.9f, 0.76f), Finish.Chrome),
                ArtSlot.Red => Build.Paint(new Color(0.62f, 0.1f, 0.06f), Finish.Gloss),
                _ => Build.Paint(new Color(0.13f, 0.24f, 0.18f), Finish.Satin),
            });
            placed.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            placed.transform.localScale = Vector3.one * scale;
            return placed;
        }

        /// Lamps, hydrants and bins along the kerbs of a stretch of street, between two points clear of its
        /// junctions. `kerb` is how far the edge of the asphalt lies from the middle. What can be bumped into is
        /// made even where nothing is drawn: a world server's town must be as solid as the one its players see.
        /// Nothing is stood where it would be on the asphalt of another street of `roads`.
        public static void Dress(Transform town, Vector3 from, Vector3 to, float kerb, int seed, RoadGraph roads)
        {
            var length = Vector3.Distance(from, to);
            if (length < 8) return;
            var turn = Quaternion.LookRotation(to - from);
            var yaw = turn.eulerAngles.y;
            foreach (var side in new[] { -1, 1 })
            {
                var aside = turn * Vector3.right * side;
                Vector3 At(float along, float out_) => from + turn * Vector3.forward * along + aside * out_;
                bool Free(Vector3 at) => !roads.OnRoad(at, 0.3f);

                Kerb(town, At(0, kerb + 0.09f), turn, length, side);
                // Arms reach over the road, staggered from one side to the other.
                for (var along = (side > 0 ? 6f : 18); along < length - 3; along += 24)
                {
                    if (!Free(At(along, kerb + 0.45f))) continue;
                    Place(town, "StreetLamp", At(along, kerb + 0.45f), yaw - 90 * side);
                    Post(town, "StreetLamp", At(along, kerb + 0.45f), 0.11f, 5.2f);
                }
                var pick = seed + (side > 0 ? 1 : 0);
                if (pick % 3 == 0 && Free(At(length * 0.7f, kerb + 0.5f)))
                {
                    Place(town, "Hydrant", At(length * 0.7f, kerb + 0.5f), yaw);
                    Post(town, "Hydrant", At(length * 0.7f, kerb + 0.5f), 0.2f, 0.75f);
                }
                if (pick % 4 == 1 && Free(At(length * 0.3f, kerb + 0.6f)))
                {
                    Place(town, "Bin", At(length * 0.3f, kerb + 0.6f), yaw);
                    Post(town, "Bin", At(length * 0.3f, kerb + 0.6f), 0.31f, 1);
                }
                if (Unseen) continue;
                var stone = Build.Part(town, PrimitiveType.Cube, At(length / 2, kerb + 0.09f) + Vector3.up * 0.05f, new Vector3(0.18f, 0.08f, length), Palette.Kerb);
                stone.transform.localRotation = turn;
                Build.Surface(stone, Walls.Surface.Gravel, Palette.Kerb);
                // A drain in the gutter.
                Build.Part(town, PrimitiveType.Cube, At(length * 0.45f, kerb - 0.25f) + Vector3.up * 0.052f, new Vector3(0.34f, 0.008f, 0.7f), new Color(0.07f, 0.07f, 0.08f)).transform.localRotation = turn;
            }
            if (seed % 2 == 0) Place(town, "Manhole", from + turn * new Vector3(kerb * 0.5f * (seed % 4 - 1), 0.05f, length * (0.25f + seed % 5 * 0.12f)), yaw);
        }

        /// Something upright to walk or drive into, standing on the ground at a point.
        static void Post(Transform town, string name, Vector3 at, float radius, float height)
        {
            var post = Build.Group(town, name + " post").gameObject.AddComponent<CapsuleCollider>();
            post.transform.localPosition = at;
            (post.radius, post.height, post.center) = (radius, height, Vector3.up * (height / 2));
        }

        /// A kerb to be felt under foot and wheel: a low ridge, rising out of the ground on every side. No face
        /// of it is steep, since a vehicle is wrecked by an edge standing at road level.
        static void Kerb(Transform town, Vector3 start, Quaternion turn, float length, int side)
        {
            const float taper = 1.2f, low = -0.03f, top = 0.07f, slope = 0.6f;
            Vector3 P(float outward, float y, float along) => new(outward * side, y, along);
            var mesh = new Mesh
            {
                name = "Kerb",
                vertices = new[]
                {
                    P(0, low, 0), P(-slope, low, taper), P(0, top, taper), P(slope, low, taper),
                    P(-slope, low, length - taper), P(0, top, length - taper), P(slope, low, length - taper), P(0, low, length),
                },
                triangles = new[] { 0, 1, 2, 0, 2, 3, 1, 4, 5, 1, 5, 2, 2, 5, 6, 2, 6, 3, 7, 5, 4, 7, 6, 5, 0, 3, 1, 1, 3, 6, 1, 6, 4, 4, 6, 7 },
            };
            var ridge = Build.Group(town, "Kerb").gameObject.AddComponent<MeshCollider>();
            ridge.transform.SetLocalPositionAndRotation(start, turn);
            (ridge.convex, ridge.sharedMesh) = (true, mesh);
        }
    }
}
