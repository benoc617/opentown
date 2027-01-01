using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenTown
{
    public enum Detail { Low, Medium, High }

    /// How the town is lit and drawn: sun, sky, haze, post-processing, and the one quality switch.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Picture : MonoBehaviour
    {
        /// What each level turns on. Low is for phones and split screen on a tablet.
        public struct Level
        {
            public int Shadows, Cascades, Smoothing;
            public float ShadowDistance, Scale;
            public bool Soft, Bloom, Occlusion, Clouds;
        }

        public static readonly Level[] Levels =
        {
            new() { Shadows = 1024, Cascades = 2, ShadowDistance = 55, Smoothing = 1, Scale = 0.8f },
            new() { Shadows = 2048, Cascades = 2, ShadowDistance = 60, Smoothing = 2, Scale = 0.85f, Soft = true, Clouds = true },
            new() { Shadows = 4096, Cascades = 4, ShadowDistance = 160, Smoothing = 4, Scale = 1, Soft = true, Bloom = true, Occlusion = true, Clouds = true },
        };

        static Detail? asked, chosen;

        /// Set by "-quality low|medium|high"; wins over the saved choice for this run.
        public static void Read(string[] options)
        {
            var at = System.Array.IndexOf(options, "-quality");
            if (at >= 0 && at + 1 < options.Length && System.Enum.TryParse(options[at + 1], true, out Detail level)) asked = level;
            // For measuring on a device, where arguments don't reach the game: a level, and single settings of
            // it put to other values, one run at a time. Nothing here is kept between runs.
            string Said(string name) => System.Environment.GetEnvironmentVariable(name);
            if (System.Enum.TryParse(Said("OPENTOWN_QUALITY"), true, out Detail told)) asked = told;
            float Number(string name) => float.TryParse(Said(name), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : -1;
            tried = (Number("OPENTOWN_SCALE"), Number("OPENTOWN_SMOOTHING"), Number("OPENTOWN_SHADOWS"), Number("OPENTOWN_SOFT"), Number("OPENTOWN_CLOUDS"));
        }

        static (float scale, float smoothing, float shadows, float soft, float clouds) tried = (-1, -1, -1, -1, -1);

        static Detail Default => !Application.isMobilePlatform ? Detail.High
            : SystemInfo.deviceModel.StartsWith("iPad") || SystemInfo.deviceModel.StartsWith("AppleTV") ? Detail.Medium : Detail.Low;

        /// The level the player picked, or the one this kind of device starts at; kept between runs.
        public static Detail Chosen
        {
            get => chosen ??= asked ?? (Detail)Mathf.Clamp(PlayerPrefs.GetInt("quality", (int)Default), 0, 2);
            set
            {
                chosen = (Detail)Mathf.Clamp((int)value, 0, 2);
                PlayerPrefs.SetInt("quality", (int)chosen);
            }
        }

        /// The level in force: two or more screens halve what each can afford.
        public static Detail For(int screens) => screens < 2 ? Chosen : (Detail)Mathf.Min((int)Chosen, Application.isMobilePlatform ? 0 : 1);

        public Detail Now { get; private set; }

        /// The renderer in each pipeline asset that does without ambient occlusion.
        const int PlainRenderer = 1;

        Game game;
        Light sun;
        UniversalRenderPipelineAsset pipeline;
        /// The project's own asset, remembered once: a town that replaces this one is built before this one goes.
        static RenderPipelineAsset own;
        Material sky;
        VolumeProfile post;
        Cubemap surroundings;
        readonly List<Material> ripples = new();
        (Detail, int, int)? applied;

        static readonly Color zenith = new(0.2f, 0.42f, 0.8f), horizon = new(0.70f, 0.80f, 0.90f), ground = new(0.34f, 0.32f, 0.28f);
        // Early afternoon: the sun stands in the real south, which `Town.NorthBearing` turns on this map.
        static readonly Vector3 sunFacing = new(44, 170 + Town.NorthBearing - 180, 0);

        public static Picture Create(Game game, Light sun)
        {
            var picture = new GameObject("Picture").AddComponent<Picture>();
            picture.transform.SetParent(game.transform, false);
            (picture.game, picture.sun) = (game, sun);
            // This town's water becomes this picture's to move and, at the end, to destroy. Left in the shared
            // list, it was destroyed by the picture of the town before, a frame after a join built this one.
            picture.ripples.AddRange(Build.Ripples);
            Build.Ripples.Clear();
            picture.Light();
            picture.Refresh();
            return picture;
        }

        void Light()
        {
            sun.transform.rotation = Quaternion.Euler(sunFacing);
            sun.useColorTemperature = false;
            sun.color = new Color(1, 0.93f, 0.81f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            sky = new Material(Resources.Load<Material>("Art/Sky"));
            sky.SetColor("_Zenith", zenith);
            sky.SetColor("_Horizon", horizon);
            // Below the horizon the sky is what shows past the draw distance, and out there it is all water.
            sky.SetColor("_Ground", new Color(0.4f, 0.52f, 0.66f));
            sky.SetVector("_Sun", -sun.transform.forward);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;

            // Set outright rather than baked: a player build has nothing to bake them from.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.47f, 0.55f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.47f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.23f, 0.19f);
            surroundings = Surroundings(-sun.transform.forward);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = surroundings;
            RenderSettings.reflectionIntensity = 0.9f;

            // Haze only thickens past the far end of a street, so nothing drops out of sight.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.66f, 0.75f, 0.86f);
            (RenderSettings.fogStartDistance, RenderSettings.fogEndDistance) = (130, 1100);

            var volume = gameObject.AddComponent<Volume>();
            (volume.isGlobal, volume.priority) = (true, 10);
            post = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            post.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var grade = post.Add<ColorAdjustments>();
            grade.postExposure.Override(-0.02f);
            grade.contrast.Override(14);
            grade.saturation.Override(8);
            var bloom = post.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.6f);
            bloom.highQualityFiltering.Override(true);
            post.Add<Vignette>().intensity.Override(0);
        }

        /// What glossy things reflect: the sky's gradient over a ground colour, with a bright patch for the sun.
        static Cubemap Surroundings(Vector3 toSun)
        {
            const int size = 64;
            var cube = new Cubemap(size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];
            foreach (var face in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                    var ray = face switch
                    {
                        CubemapFace.PositiveX => new Vector3(1, -v, -u), CubemapFace.NegativeX => new Vector3(-1, -v, u),
                        CubemapFace.PositiveY => new Vector3(u, 1, v), CubemapFace.NegativeY => new Vector3(u, -1, -v),
                        CubemapFace.PositiveZ => new Vector3(u, -v, 1), _ => new Vector3(-u, -v, -1),
                    };
                    ray.Normalize();
                    var colour = ray.y > 0 ? Color.Lerp(horizon, zenith, Mathf.Sqrt(ray.y)) : Color.Lerp(horizon * 0.8f, ground, Mathf.Clamp01(-ray.y * 4));
                    colour += new Color(1, 0.9f, 0.7f) * Mathf.Pow(Mathf.Max(0, Vector3.Dot(ray, toSun)), 60);
                    // A skyline's worth of darker blocks low down, so a shiny car has edges to show.
                    var round = Mathf.Atan2(ray.x, ray.z);
                    if (ray.y > -0.02f && ray.y < 0.16f && Mathf.Sin(round * 11) + Mathf.Sin(round * 29) > 0.4f) colour *= 0.62f;
                    pixels[y * size + x] = colour;
                }
                cube.SetPixels(pixels, face);
            }
            cube.Apply(true);
            return cube;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Haze;

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Haze;
            RenderSettings.fog = false;
        }

        /// The map looks straight down from high up: no haze for it.
        static void Haze(ScriptableRenderContext context, Camera camera) => RenderSettings.fog = !camera.orthographic;

        void OnDestroy()
        {
            if (pipeline != null)
            {
                if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = own;
                Destroy(pipeline);
            }
            foreach (var water in ripples) Destroy(water);
            Destroy(sky);
            Destroy(post);
            Destroy(surroundings);
        }

        void Update()
        {
            Refresh();
            var drift = new Vector2(Time.time * 0.011f % 1, Time.time * 0.017f % 1);
            foreach (var water in ripples) water.mainTextureOffset = drift;
        }

        void Refresh()
        {
            var screens = 0;
            var cameras = 0;
            foreach (var player in game.Players)
            {
                if (player == null || player.View == null) continue;
                cameras++;
                if (player.Remote == null) screens++;
            }
            var level = For(screens);
            if (applied == (level, screens, cameras) && (pipeline == null || QualitySettings.renderPipeline == pipeline)) return;
            applied = (level, screens, cameras);
            Apply(level);
        }

        void Apply(Detail level)
        {
            Now = level;
            var set = Levels[(int)level];
            if (own == null) own = QualitySettings.renderPipeline;
            // A copy, so that nothing here is ever written back to the asset in the project.
            if (pipeline == null && own is UniversalRenderPipelineAsset asset) pipeline = Instantiate(asset);
            if (pipeline != null)
            {
                QualitySettings.renderPipeline = pipeline;
                pipeline.mainLightShadowmapResolution = set.Shadows;
                pipeline.shadowCascadeCount = set.Cascades;
                pipeline.shadowDistance = set.ShadowDistance;
                pipeline.msaaSampleCount = set.Smoothing;
                pipeline.renderScale = set.Scale;
                (pipeline.shadowDepthBias, pipeline.shadowNormalBias) = (0.6f, 0.5f);
                if (tried.scale > 0) pipeline.renderScale = tried.scale;
                if (tried.smoothing > 0) pipeline.msaaSampleCount = (int)tried.smoothing;
                if (tried.shadows >= 0) (pipeline.shadowDistance, pipeline.mainLightShadowmapResolution) = (tried.shadows == 0 ? 0 : set.ShadowDistance, Mathf.Max(256, (int)tried.shadows));
            }
            sun.shadows = (tried.soft >= 0 ? tried.soft > 0 : set.Soft) ? LightShadows.Soft : LightShadows.Hard;
            sky.SetFloat("_Clouds", (tried.clouds >= 0 ? tried.clouds > 0 : set.Clouds) ? 1 : 0);
            post.TryGet(out Bloom bloom);
            bloom.active = set.Bloom;
            foreach (var player in game.Players)
            {
                if (player == null || player.View == null) continue;
                var data = player.View.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.dithering = true;
                data.SetRenderer(set.Occlusion ? 0 : PlainRenderer);
            }
        }

        /// The overhead map is a picture to read, with none of the camera work.
        public static void Plain(Camera camera)
        {
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.SetRenderer(PlainRenderer);
        }
    }
}
