using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Materials for walls and ground. One wall tile is a bay wide and a storey high, and a mesh's UVs count
    /// in bays and storeys. The pictures are painted by `Editor/Art/TextureArt`; a wall's says which ink each
    /// pixel takes and how light, and is coloured here for the building that asks.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Walls
    {
        public enum Style { Brick, Siding, Stone, Shingle, Stucco, Glass }
        /// What is drawn on the wall: a window (plain, old with small panes, or modern and wide), a ground-floor
        /// shopfront, or nothing but the wall.
        public enum Face { Windows, Shop, Plain, Old, Modern }
        public enum Surface { Grass, Asphalt, Paving, Gravel, Shingle, Planks, Bark }

        public const float Bay = 3, Storey = 3.6f;
        /// The inks a wall picture is painted in.
        public const int Body = 0, Mortar = 1, Trim_ = 2, Metal = 3, Glazing = 4, Blind = 5, Shutter = 6, Fascia = 7, Lettering = 8, Plinth = 9, Room = 10, Inks = 11;
        /// The lightest a picture's shade goes, as a multiple of its ink.
        public const float Brightest = 1.6f;
        /// Where a roof points its UVs: a corner of the tile that is always plain.
        public static readonly Vector2 Plain = Vector2.one * (2f / 512);
        public static readonly Color Roofing = new(0.27f, 0.27f, 0.29f);

        static readonly Dictionary<(Color, Style, Face), Texture2D> tiles = new();
        static readonly Dictionary<(Style, Face), Color32[]> pictures = new();
        static readonly Dictionary<(Color, Style, Face, Vector2), Material> made = new();
        static readonly Dictionary<(Color, Surface, Vector2), Material> grounds = new();

        /// A wall of this colour and make. Tiling is for meshes whose UVs run 0 to 1 across a whole face, such
        /// as a cube's.
        public static Material Of(Color wall, Style style, Face face = Face.Windows, Vector2? tiling = null)
        {
            var key = (wall, style, face, tiling ?? Vector2.one);
            if (made.TryGetValue(key, out var material) && material != null) return material;
            if (!tiles.TryGetValue((wall, style, face), out var tile) || tile == null) tiles[(wall, style, face)] = tile = Tile(wall, style, face);
            return made[key] = Relief(tile, Resources.Load<Texture2D>($"Art/Walls/{style}-{face}-normal"), Color.white, key.Item4);
        }

        static Material Relief(Texture2D picture, Texture2D normals, Color colour, Vector2 tiling)
        {
            var material = new Material(Resources.Load<Material>("Art/Relief")) { color = colour, mainTexture = picture, mainTextureScale = tiling };
            material.SetTexture("_BumpMap", normals);
            return material;
        }

        /// How many metres one repeat of a surface's picture covers, and the picture's name.
        static (float metres, string name) Cover(Surface surface) => surface switch
        {
            Surface.Grass => (8, "Ground/Grass"),
            Surface.Asphalt => (4, "Ground/Asphalt"),
            Surface.Paving => (4, "Ground/Paving"),
            Surface.Gravel => (2, "Roofs/Gravel"),
            Surface.Shingle => (2, "Roofs/Shingle"),
            Surface.Planks => (2, "Props/Planks"),
            _ => (1, "Props/Bark"),
        };

        /// Grass, asphalt, paving and the like for a piece so many metres across. A mesh whose UVs already count
        /// in metres passes one by one.
        public static Material Ground(Color colour, Surface surface, Vector2 metres)
        {
            var (patch, name) = Cover(surface);
            var tiling = new Vector2(Mathf.Max(0.25f, Mathf.Round(metres.x / patch * 4) / 4), Mathf.Max(0.25f, Mathf.Round(metres.y / patch * 4) / 4));
            if (metres == Vector2.one) tiling = Vector2.one / patch;
            if (grounds.TryGetValue((colour, surface, tiling), out var material) && material != null) return material;
            return grounds[(colour, surface, tiling)] = Relief(Resources.Load<Texture2D>($"Art/{name}"), Resources.Load<Texture2D>($"Art/{name}-normal"), colour, tiling);
        }

        /// Lets go of the source pictures once a town's walls are made: thirty megabytes held for the next town.
        public static void Rest() => pictures.Clear();

        public static Color Trim(Color wall) => Color.Lerp(wall, Color.white, 0.7f);

        static Color32[] Painted(Style style, Face face)
        {
            if (pictures.TryGetValue((style, face), out var picture)) return picture;
            var source = Resources.Load<Texture2D>($"Art/Walls/{style}-{face}");
            pictures[(style, face)] = picture = source.GetPixels32();
            Resources.UnloadAsset(source);
            return picture;
        }

        static Texture2D Tile(Color wall, Style style, Face face)
        {
            var inks = new Color[Inks];
            inks[Body] = wall;
            inks[Mortar] = Color.Lerp(wall, new Color(0.76f, 0.73f, 0.68f), 0.62f);
            inks[Trim_] = Trim(wall);
            inks[Metal] = new Color(0.2f, 0.21f, 0.23f);
            inks[Glazing] = new Color(0.36f, 0.46f, 0.56f);
            inks[Blind] = new Color(0.8f, 0.78f, 0.72f);
            inks[Shutter] = new Color(0.14f, 0.23f, 0.18f);
            inks[Fascia] = wall * 0.36f;
            inks[Lettering] = Color.Lerp(Trim(wall), new Color(0.95f, 0.86f, 0.55f), 0.5f);
            inks[Plinth] = Color.Lerp(wall * 0.5f, new Color(0.35f, 0.34f, 0.33f), 0.5f);
            inks[Room] = new Color(0.34f, 0.28f, 0.22f);
            var mixed = new Color32[Inks * 256];
            for (var ink = 0; ink < Inks; ink++)
            for (var shade = 0; shade < 256; shade++)
            {
                var light = shade / 255f * Brightest;
                mixed[ink * 256 + shade] = new Color(inks[ink].r * light, inks[ink].g * light, inks[ink].b * light, 1);
            }

            var source = Painted(style, face);
            // Phones and tablets make do with every other pixel each way: it saves a hundred megabytes and more.
            var (full, step) = (512, source.Length >= 512 * 512 && (Application.isMobilePlatform || Picture.Chosen == Detail.Low) ? 2 : 1);
            var size = full / step;
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var point = source[y * step * full + x * step];
                var colour = mixed[point.g * 256 + point.r];
                colour.a = point.a;
                pixels[y * size + x] = colour;
            }
            // Roofs and the ends of walls take this corner: the bare wall, without a shine.
            var bare = mixed[(style is Style.Siding or Style.Shingle or Style.Stucco ? Body : Mortar) * 256 + 150];
            bare.a = 20;
            for (var y = 0; y < 6; y++)
            for (var x = 0; x < 6; x++) pixels[y * size + x] = bare;
            var tile = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            tile.SetPixels32(pixels);
            tile.Apply(true);
            // A quarter of the memory, and there are a hundred of these.
            tile.Compress(true);
            tile.Apply(false, true);
            return tile;
        }
    }
}
