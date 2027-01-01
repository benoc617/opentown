using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// What each submesh of an authored model is made of.
    public enum ArtSlot { Paint, Trim, Glass, Dark, Chrome, Lens, Red, White, Accent, Metal, Leaf, Bark, Skin, Brick, Stone, Brownstone, Slate, Door, Sash, Gilt, Siding }

    /// A model made by `Editor/Art`: a detailed mesh, a plainer one for distance, and the slot of each submesh.
    public class ModelAsset : ScriptableObject
    {
        public Mesh near, far;
        public ArtSlot[] nearSlots, farSlots;

        /// How much of the screen's height the model must fill to be drawn in detail.
        const float DetailedAbove = 0.06f;

        /// Stands the model under a parent with no colliders, coloured as `dress` says.
        public GameObject Place(Transform parent, System.Func<ArtSlot, Material> dress)
        {
            var body = Build.Group(parent, name, parent.gameObject.layer);
            Renderer Show(Mesh mesh, ArtSlot[] slots)
            {
                var part = Build.Group(body, mesh.name, body.gameObject.layer).gameObject;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = slots.Select(dress).ToArray();
                return renderer;
            }
            var detailed = Show(near, nearSlots);
            if (far == null) return body.gameObject;
            var group = body.gameObject.AddComponent<LODGroup>();
            // The plain one is never culled: distance only makes a thing simpler.
            group.SetLODs(new[] { new LOD(DetailedAbove, new[] { detailed }), new LOD(0, new[] { Show(far, farSlots) }) });
            group.RecalculateBounds();
            return body.gameObject;
        }
    }
}
