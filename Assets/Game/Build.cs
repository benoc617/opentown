using System.Collections.Generic;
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
        // A primitive's built-in default material doesn't render in URP player builds.
        static Material paint;

        public static GameObject Part(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale,
            Color color, bool solid = false)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.layer = parent.gameObject.layer;
            if (paint == null) paint = Resources.Load<Material>("Paint");
            if (!materials.TryGetValue(color, out var material))
                materials[color] = material = new Material(paint) { color = color };
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        public static Transform Group(Transform parent, string name, int layer = 0)
        {
            var group = new GameObject(name) { layer = layer };
            group.transform.SetParent(parent, false);
            return group.transform;
        }
    }
}
