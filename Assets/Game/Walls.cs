using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Wall materials with their bricks, boards and windows drawn in: one tile is a bay wide and a storey
    /// high, and a mesh's UVs count in bays and storeys. Each is made on first use and shared.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Walls
    {
        public enum Style { Brick, Siding, Stone }
        /// What is drawn on the wall: an upper-floor window, a ground-floor shopfront, or nothing but the wall.
        public enum Face { Windows, Shop, Plain }
        public enum Surface { Grass, Asphalt, Paving }

        public const float Bay = 3, Storey = 3.6f;
        const int Size = 128;
        /// Where a roof points its UVs: a corner of the tile that is always plain.
        public static readonly Vector2 Plain = Vector2.one * (0.5f / Size);
        public static readonly Color Roofing = new(0.27f, 0.27f, 0.29f);

        static readonly Dictionary<(Color, Style, Face), Texture2D> tiles = new();
        static readonly Dictionary<(Color, Style, Face, Vector2), Material> made = new();
        static readonly Dictionary<(Color, Surface, Vector2), Material> grounds = new();
        static readonly Dictionary<(Color, Surface), Texture2D> patches = new();
        const float Patch = 4;
        static Material paint;

        /// A wall of this colour and make. Tiling is for meshes whose UVs run 0 to 1 across a whole face, such
        /// as a cube's.
        public static Material Of(Color wall, Style style, Face face = Face.Windows, Vector2? tiling = null)
        {
            var key = (wall, style, face, tiling ?? Vector2.one);
            if (made.TryGetValue(key, out var material) && material != null) return material;
            if (!tiles.TryGetValue((wall, style, face), out var tile) || tile == null) tiles[(wall, style, face)] = tile = Tile(wall, style, face);
            if (paint == null) paint = Resources.Load<Material>("Paint");
            return made[key] = new Material(paint) { color = Color.white, mainTexture = tile, mainTextureScale = key.Item4 };
        }

        /// Grass, asphalt or paving for a flat piece so many metres across, lightly mottled so a large area of
        /// it isn't one flat colour.
        public static Material Ground(Color colour, Surface surface, Vector2 metres)
        {
            var tiling = new Vector2(Mathf.Max(0.25f, Mathf.Round(metres.x / Patch * 4) / 4), Mathf.Max(0.25f, Mathf.Round(metres.y / Patch * 4) / 4));
            if (grounds.TryGetValue((colour, surface, tiling), out var material) && material != null) return material;
            if (!patches.TryGetValue((colour, surface), out var patch) || patch == null)
            {
                const int size = 64;
                static float Rough(int a, int b) => Mathf.Abs(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f) % 1;
                var pixels = new Color[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var shade = surface switch
                    {
                        Surface.Grass => 0.9f + 0.12f * Rough(x / 4, y / 4) + 0.08f * Rough(x, y),
                        Surface.Asphalt => 0.93f + 0.14f * Rough(x, y),
                        // Slabs a metre and a quarter square, with a joint between.
                        _ => x % 20 == 0 || y % 20 == 0 ? 0.8f : 0.96f + 0.08f * Rough(x / 20, y / 20),
                    };
                    pixels[y * size + x] = new Color(colour.r * shade, colour.g * shade, colour.b * shade, 1);
                }
                patches[(colour, surface)] = patch = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
                patch.SetPixels(pixels);
                patch.Apply(true);
            }
            if (paint == null) paint = Resources.Load<Material>("Paint");
            return grounds[(colour, surface, tiling)] = new Material(paint) { color = Color.white, mainTexture = patch, mainTextureScale = tiling };
        }

        public static Color Trim(Color wall) => Color.Lerp(wall, Color.white, 0.7f);

        static Texture2D Tile(Color wall, Style style, Face face)
        {
            Color mortar = Color.Lerp(wall, new Color(0.78f, 0.76f, 0.72f), 0.55f), trim = Trim(wall), metal = new(0.2f, 0.2f, 0.22f);
            static float Rough(int a, int b) => Mathf.Abs(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f) % 1;
            static Color Glass(int x, int y)
            {
                // Darker toward the bottom left, as a pane reflecting the sky.
                var sky = Mathf.Clamp01((x + y * 1.3f) / (Size * 2.3f));
                return Color.Lerp(new Color(0.13f, 0.18f, 0.25f), new Color(0.45f, 0.58f, 0.7f), sky * sky);
            }

            var pixels = new Color[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                Color colour;
                if (style == Style.Siding) colour = y % 6 == 0 ? wall * 0.72f : wall * (0.94f + 0.08f * Rough(y / 6, 3));
                else
                {
                    // Courses of brick or block, each row set half a unit along from the one below.
                    var (tall, wide) = style == Style.Brick ? (4, 10) : (12, 20);
                    var along = x + y / tall % 2 * (wide / 2);
                    colour = y % tall == 0 || along % wide == 0 ? mortar : wall * (0.86f + 0.2f * Rough(along / wide, y / tall));
                }
                if (x == 0 || y == 0) colour = style == Style.Siding ? wall * 0.85f : mortar;

                if (face == Face.Shop)
                {
                    if (y < 10) colour = wall * 0.6f;
                    else if (y >= 100 && y < 120) colour = wall * 0.45f;
                    else if (y < 96 && x >= 6 && x < 122) colour = x < 9 || x >= 119 || y < 13 || y >= 93 || (x >= 62 && x < 66) ? metal : Glass(x, y);
                }
                else if (face == Face.Windows)
                {
                    const int left = 40, right = 88, sill = 34, head = 100;
                    if (y >= sill - 4 && y < sill && x >= left - 4 && x < right + 4) colour = trim * 0.85f;
                    else if (y >= head && y < head + 5 && x >= left - 2 && x < right + 2) colour = style == Style.Brick ? wall * 0.7f : trim;
                    else if (x >= left && x < right && y >= sill && y < head)
                        colour = x < left + 3 || x >= right - 3 || y < sill + 3 || y >= head - 3 || (y >= 66 && y < 69) ? trim : Glass(x, y);
                }
                colour.a = 1;
                pixels[y * Size + x] = colour;
            }
            var tile = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            tile.SetPixels(pixels);
            tile.Apply(true);
            return tile;
        }
    }
}
