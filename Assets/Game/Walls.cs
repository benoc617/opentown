using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Wall materials with their bricks, boards and windows drawn in: one tile is a bay wide and a storey
    /// high, and a mesh's UVs count in bays and storeys. Each is made on first use and shared.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Walls
    {
        public enum Style { Brick, Siding, Stone, Shingle, Stucco, Glass }
        /// What is drawn on the wall: a window (plain, old with small panes, or modern and wide), a ground-floor
        /// shopfront, or nothing but the wall.
        public enum Face { Windows, Shop, Plain, Old, Modern }
        public enum Surface { Grass, Asphalt, Paving }

        public const float Bay = 3, Storey = 3.6f;
        const int Size = 256;
        /// Where a roof points its UVs: a corner of the tile that is always plain.
        public static readonly Vector2 Plain = Vector2.one * (0.5f / Size);
        public static readonly Color Roofing = new(0.27f, 0.27f, 0.29f);

        static readonly Dictionary<(Color, Style, Face), Texture2D> tiles = new();
        static readonly Dictionary<(Color, Style, Face, Vector2), Material> made = new();
        static readonly Dictionary<(Color, Surface, Vector2), Material> grounds = new();
        static readonly Dictionary<(Color, Surface), Texture2D> patches = new();
        public const float Patch = 4;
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
            Color mortar = Color.Lerp(wall, new Color(0.8f, 0.78f, 0.74f), 0.6f), trim = Trim(wall), metal = new(0.18f, 0.19f, 0.21f),
                shutter = new(0.13f, 0.2f, 0.16f), blind = new(0.84f, 0.82f, 0.76f);
            static float Rough(int a, int b) => Mathf.Abs(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f) % 1;
            // Sizes are given in metres and turned into pixels, so the tile can be made at any resolution.
            static int U(float metres) => Mathf.RoundToInt(metres / Bay * Size);
            static int V(float metres) => Mathf.RoundToInt(metres / Storey * Size);
            static Color Pane(int x, int y)
            {
                // Darker toward the bottom left, as glass reflecting the sky.
                var sky = Mathf.Clamp01((x + y * 1.3f) / (Size * 2.3f));
                return Color.Lerp(new Color(0.11f, 0.15f, 0.21f), new Color(0.46f, 0.6f, 0.73f), sky * sky);
            }
            Color Wall(int x, int y)
            {
                switch (style)
                {
                    case Style.Brick:
                    {
                        // Running bond: each course set half a brick along, a few bricks burnt darker.
                        int tall = V(0.075f), wide = U(0.22f), row = y / tall, along = x + row % 2 * (wide / 2);
                        if (y % tall == 0 || along % wide == 0) return mortar;
                        return wall * ((0.82f + 0.26f * Rough(along / wide, row)) * (Rough(along / wide * 7, row * 3) > 0.93f ? 0.72f : 1));
                    }
                    case Style.Siding:
                    {
                        // Clapboards: a shadow under each board's lower edge, lightening up its face.
                        int board = V(0.11f), within = y % board;
                        return wall * (within == 0 ? 0.62f : 0.92f + 0.1f * within / board + 0.03f * Rough(y / board, x / 40));
                    }
                    case Style.Shingle:
                    {
                        int tall = V(0.14f), wide = U(0.16f), row = y / tall, along = x + (int)(Rough(row, 1) * wide);
                        return wall * (along % wide == 0 ? 0.68f : (0.82f + 0.22f * Rough(along / wide, row)) * (y % tall == 0 ? 0.6f : 1));
                    }
                    case Style.Stucco:
                        return wall * (0.95f + 0.07f * Rough(x / 2, y / 2) + 0.03f * Rough(x, y));
                    case Style.Glass:
                    {
                        // A curtain wall: panes in a metal grid, with a solid band at each floor.
                        int wide = U(1.5f), tall = V(1.8f);
                        return x % wide < 3 || y % tall < 3 ? metal : y % tall > tall - V(0.5f) ? wall * 0.8f : Pane(x, y);
                    }
                    default:
                    {
                        int tall = V(0.3f), wide = U(0.6f), row = y / tall, along = x + row % 2 * (wide / 2);
                        return y % tall <= 1 || along % wide <= 1 ? mortar : wall * (0.9f + 0.14f * Rough(along / wide, row));
                    }
                }
            }
            // An older window is tall with small panes; a newer one is wide with one upright bar.
            var (width, height, foot) = face == Face.Old ? (0.95f, 1.9f, 0.85f) : face == Face.Modern ? (1.6f, 1.5f, 1) : (1.1f, 1.7f, 0.9f);
            int left = U((Bay - width) / 2), right = left + U(width), sill = V(foot), head = sill + V(height), middle = (sill + head) / 2, centre = (left + right) / 2;
            var shuttered = face == Face.Old && style is Style.Siding or Style.Shingle;

            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var colour = x < 2 && y < 2 ? (style is Style.Siding or Style.Shingle or Style.Stucco ? wall * 0.85f : mortar) : Wall(x, y);
                if (face == Face.Shop)
                {
                    if (y < V(0.35f)) colour = wall * 0.55f;
                    else if (y >= V(2.75f) && y < V(3.3f))
                        // A sign band, with pale blocks where the lettering would be.
                        colour = y > V(2.9f) && y < V(3.15f) && x > U(0.5f) && x < U(2.5f) && Rough(x / 7, 5) > 0.42f ? trim * 0.92f : wall * 0.4f;
                    else if (y < V(2.6f) && x >= U(0.15f) && x < U(2.85f))
                    {
                        var bar = x < U(0.15f) + 4 || x >= U(2.85f) - 4 || y < V(0.35f) + 4 || y >= V(2.6f) - 4 || Mathf.Abs(x - Size / 2) < 2 || Mathf.Abs(y - V(2.15f)) < 2;
                        colour = bar ? metal : Color.Lerp(Pane(x, y), new Color(0.78f, 0.7f, 0.52f), y < V(2.15f) ? 0.22f : 0.05f);
                    }
                }
                else if (face != Face.Plain && style != Style.Glass)
                {
                    var beside = y >= sill && y < head && ((x >= left - U(0.4f) && x < left - U(0.05f)) || (x >= right + U(0.05f) && x < right + U(0.4f)));
                    if (shuttered && beside) colour = shutter * (y % V(0.07f) == 0 ? 0.6f : 1);
                    else if (y >= sill - V(0.14f) && y < sill - V(0.07f) && x >= left - U(0.08f) && x < right + U(0.08f)) colour *= 0.7f;
                    else if (y >= sill - V(0.07f) && y < sill && x >= left - U(0.08f) && x < right + U(0.08f)) colour = trim * 0.9f;
                    else if (y >= head && y < head + V(0.1f) && x >= left - U(0.06f) && x < right + U(0.06f)) colour = style == Style.Brick ? wall * 0.66f : trim;
                    else if (x >= left && x < right && y >= sill && y < head)
                    {
                        var edge = U(0.06f);
                        var bar = x < left + edge || x >= right - edge || y < sill + edge || y >= head - edge;
                        if (face == Face.Modern) bar |= Mathf.Abs(x - centre) < 2;
                        else bar |= Mathf.Abs(y - middle) < V(0.03f) || (face == Face.Old && (Mathf.Abs(x - centre) < 1 || Mathf.Abs(y - (sill + middle) / 2) < 1 || Mathf.Abs(y - (middle + head) / 2) < 1));
                        // A blind half down behind the top sash, and the head's shadow across the glass under it.
                        colour = bar ? trim : face == Face.Windows && y > middle + (head - middle) * 0.45f ? blind : Pane(x, y) * (head - y < V(0.14f) ? 0.7f : 1);
                    }
                }
                colour.a = 1;
                pixels[y * Size + x] = colour;
            }
            var tile = new Texture2D(Size, Size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            tile.SetPixels32(pixels);
            tile.Apply(true);
            return tile;
        }
    }
}
