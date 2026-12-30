using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenTown.Art
{
    /// Everything authored for the look is made here and saved as assets, so this is its source.
    /// Regenerate with the OpenTown/Regenerate art menu, or `unity command script eval "OpenTown.Art.ArtAssets.All();"`.
    public static class ArtAssets
    {
        public const string Folder = "Assets/Game/Resources/Art";

        [MenuItem("OpenTown/Regenerate art")]
        public static void All()
        {
            Directory.CreateDirectory(Folder);
            TextureArt.All();
            AssetDatabase.Refresh();
            Sky();
            Materials();
            VehicleArt.All();
            PropArt.All();
            LandmarkArt.All();
            Pipelines();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Art regenerated");
        }

        /// Writes over an asset in place where there is one, so its identity and references survive.
        public static T Save<T>(T made, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            EditorUtility.CopySerialized(made, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// Saves a model with its meshes inside it.
        public static void Model(string path, (Mesh mesh, ArtSlot[] slots) near, (Mesh mesh, ArtSlot[] slots) far)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(path);
            if (model == null) AssetDatabase.CreateAsset(model = ScriptableObject.CreateInstance<ModelAsset>(), path);
            Mesh Keep(Mesh made, Mesh held, string name)
            {
                made.name = name;
                if (held == null)
                {
                    AssetDatabase.AddObjectToAsset(made, model);
                    return made;
                }
                EditorUtility.CopySerialized(made, held);
                return held;
            }
            var file = Path.GetFileNameWithoutExtension(path);
            (model.near, model.nearSlots) = (Keep(near.mesh, model.near, file), near.slots);
            (model.far, model.farSlots) = (Keep(far.mesh, model.far, file + " far"), far.slots);
            EditorUtility.SetDirty(model);
        }

        static void Sky() => Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>($"{Folder}/Sky.shader")) { name = "Sky" }, $"{Folder}/Sky.mat");

        /// The base materials the game copies. Each has its keywords on here, so a player build keeps the variants.
        static void Materials()
        {
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Resources/Paint.mat");
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Resources/Glass.mat");
            Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

            // Smoothness comes from the picture's alpha, so window glass shines and the wall round it doesn't.
            var relief = new Material(paint) { name = "Relief" };
            relief.SetTexture("_BaseMap", Load("Ground/Paving"));
            relief.SetTexture("_BumpMap", Load("Ground/Paving-normal"));
            relief.SetFloat("_SmoothnessTextureChannel", 1);
            relief.SetFloat("_Smoothness", 1);
            relief.EnableKeyword("_NORMALMAP");
            relief.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            Save(relief, $"{Folder}/Relief.mat");

            var glow = new Material(paint) { name = "Glow", globalIlluminationFlags = MaterialGlobalIlluminationFlags.None };
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", Color.white);
            Save(glow, $"{Folder}/Glow.mat");

            var lacquer = new Material(Shader.Find("Universal Render Pipeline/Complex Lit")) { name = "Lacquer" };
            lacquer.SetFloat("_ClearCoat", 1);
            lacquer.SetFloat("_ClearCoatMask", 1);
            lacquer.SetFloat("_ClearCoatSmoothness", 0.95f);
            lacquer.EnableKeyword("_CLEARCOAT");
            Save(lacquer, $"{Folder}/Lacquer.mat");

            // Leaf cards: cut out by their alpha and seen from both sides.
            foreach (var picture in new[] { "Leaves", "Needles", "Frond" })
            {
                var leaf = new Material(paint) { name = picture, doubleSidedGI = true };
                leaf.SetTexture("_BaseMap", Load($"Props/{picture}"));
                leaf.SetFloat("_Smoothness", 0.15f);
                leaf.SetFloat("_AlphaClip", 1);
                leaf.SetFloat("_Cutoff", 0.45f);
                leaf.SetFloat("_Cull", 0);
                leaf.EnableKeyword("_ALPHATEST_ON");
                leaf.renderQueue = (int)RenderQueue.AlphaTest;
                Save(leaf, $"{Folder}/{picture}.mat");
            }

            var water = new Material(glass) { name = "Water" };
            water.SetTexture("_BumpMap", Load("Water/Ripples-normal"));
            water.SetFloat("_Smoothness", 0.93f);
            water.EnableKeyword("_NORMALMAP");
            Save(water, $"{Folder}/Water.mat");
        }

        static void Pipelines()
        {
            // The same renderer as the desktop's, without its ambient occlusion, for the lower levels.
            const string plain = "Assets/Settings/PC_Plain_Renderer.asset";
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(plain) == null) AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", plain);
            var bare = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(plain);
            foreach (var feature in bare.rendererFeatures.ToList())
            {
                AssetDatabase.RemoveObjectFromAsset(feature);
                Object.DestroyImmediate(feature, true);
            }
            var serialized = new SerializedObject(bare);
            serialized.FindProperty("m_RendererFeatures").ClearArray();
            serialized.FindProperty("m_RendererFeatureMap").ClearArray();
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(bare);

            // Ambient occlusion reaching far enough to seat buildings, cars and furniture on the ground.
            foreach (var feature in AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset").rendererFeatures)
            {
                var settings = new SerializedObject(feature);
                settings.FindProperty("m_Settings.Intensity").floatValue = 0.9f;
                settings.FindProperty("m_Settings.Radius").floatValue = 0.45f;
                settings.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.3f;
                settings.ApplyModifiedProperties();
                EditorUtility.SetDirty(feature);
            }

            Pipeline("Assets/Settings/PC_RPAsset.asset", bare);
            // Phones and tablets have no occlusion to do without: their one renderer serves both slots.
            Pipeline("Assets/Settings/Mobile_RPAsset.asset", AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset"));
        }

        /// The levels only ever turn these down, so the build keeps every shader variant they need.
        static void Pipeline(string path, ScriptableRendererData second)
        {
            var asset = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path));
            var renderers = asset.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = second;
            asset.FindProperty("m_ShadowCascadeCount").intValue = 2;
            asset.FindProperty("m_SoftShadowsSupported").boolValue = true;
            asset.FindProperty("m_MSAA").intValue = 4;
            asset.ApplyModifiedProperties();
        }
    }
}
