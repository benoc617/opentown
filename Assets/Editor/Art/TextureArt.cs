using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OpenTown.Art
{
    /// Paints the surface textures: every one is drawn here from measurements in metres, several samples to a
    /// pixel, and saved as a PNG under Resources/Art with a normal map taken from its relief.
    public static class TextureArt
    {
        const int Samples = 3;

        /// What one point of a surface is: which colour of the palette, how light, how far it stands out (in
        /// metres) and how smooth.
        struct Point
        {
            public int Ink;
            public float Shade, Height, Smooth;

            public Point(int ink, float shade, float height, float smooth) => (Ink, Shade, Height, Smooth) = (ink, shade, height, smooth);
        }

        public static void All()
        {
            foreach (Walls.Style style in Enum.GetValues(typeof(Walls.Style)))
            foreach (Walls.Face face in Enum.GetValues(typeof(Walls.Face)))
                Bake($"Walls/{style}-{face}", 512, 512, Walls.Bay, Walls.Storey, (x, y) => Wall(style, face, x, y), masked: true);
            Bake("Ground/Asphalt", 512, 512, 4, 4, Asphalt);
            Bake("Ground/Paving", 512, 512, 4, 4, Paving);
            Bake("Ground/Grass", 512, 512, 8, 8, Grass);
            Bake("Roofs/Shingle", 256, 256, 2, 2, Shingles);
            Bake("Roofs/Gravel", 256, 256, 2, 2, Gravel);
            Bake("Water/Ripples", 256, 256, 8, 8, Ripples, strength: 1);
            Bake("Props/Planks", 256, 256, 2, 2, Planks);
            Bake("Props/Bark", 256, 256, 1, 2, Bark);
            Cutout("Props/Leaves", 512, Broadleaf);
            Cutout("Props/Needles", 512, Needles);
            Cutout("Props/Frond", 512, Frond);
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) / (float)uint.MaxValue;
            }
        }

        /// Smooth noise that repeats every `cells` cells across the tile; u and v run 0 to 1.
        static float Noise(float u, float v, int cells, int seed = 0)
        {
            float x = u * cells, y = v * cells;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float At(int i, int j) => Hash(((i % cells) + cells) % cells + seed * 9973, ((j % cells) + cells) % cells);
            return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
        }

        static void Bake(string name, int width, int height, float metresAcross, float metresUp, Func<float, float, Point> sample, bool masked = false, float strength = 1.4f)
        {
            var colours = new Color32[width * height];
            var relief = new float[width * height];
            for (var py = 0; py < height; py++)
            for (var px = 0; px < width; px++)
            {
                float shade = 0, rise = 0, smooth = 0;
                var ink = 0;
                for (var j = 0; j < Samples; j++)
                for (var i = 0; i < Samples; i++)
                {
                    var point = sample((px + (i + 0.5f) / Samples) / width * metresAcross, (py + (j + 0.5f) / Samples) / height * metresUp);
                    shade += point.Shade;
                    rise += point.Height;
                    smooth += point.Smooth;
                    if (i == Samples / 2 && j == Samples / 2) ink = point.Ink;
                }
                const int n = Samples * Samples;
                relief[py * width + px] = rise / n;
                var light = (byte)Mathf.Clamp(Mathf.RoundToInt(shade / n / Walls.Brightest * 255), 0, 255);
                var gloss = (byte)Mathf.Clamp(Mathf.RoundToInt(smooth / n * 255), 0, 255);
                // A wall's picture is coloured at run time from its ink; anything else is grey, tinted by its material.
                var grey = (byte)Mathf.Clamp(Mathf.RoundToInt(shade / n * 255), 0, 255);
                colours[py * width + px] = masked ? new Color32(light, (byte)ink, 0, gloss) : new Color32(grey, grey, grey, gloss);
            }

            var normals = new Color32[width * height];
            float across = metresAcross / width, up = metresUp / height;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                float At(int i, int j) => relief[((j + height) % height) * width + (i + width) % width];
                var dx = (At(x + 1, y) - At(x - 1, y)) / (2 * across) * strength;
                var dy = (At(x, y + 1) - At(x, y - 1)) / (2 * up) * strength;
                var normal = new Vector3(-dx, -dy, 1).normalized;
                normals[y * width + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1);
            }

            Write($"{ArtAssets.Folder}/{name}.png", width, height, colours);
            Write($"{ArtAssets.Folder}/{name}-normal.png", width, height, normals);
        }

        /// A picture with holes in it: `paint` gives each point's colour, clear where there is nothing.
        static void Cutout(string name, int size, Func<float, float, Color> paint)
        {
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                Color sum = default;
                var covered = 0;
                for (var j = 0; j < Samples; j++)
                for (var i = 0; i < Samples; i++)
                {
                    var point = paint((x + (i + 0.5f) / Samples) / size, (y + (j + 0.5f) / Samples) / size);
                    if (point.a < 0.5f) continue;
                    sum += point;
                    covered++;
                }
                var colour = covered > 0 ? sum / covered : new Color(0.8f, 0.8f, 0.8f, 0);
                colour.a = covered / (float)(Samples * Samples);
                pixels[y * size + x] = colour;
            }
            Write($"{ArtAssets.Folder}/{name}.png", size, size, pixels);
        }

        /// A leaf from a stem out to a tip: how far inside it a point is, or below zero outside.
        static float Leaf(Vector2 point, Vector2 stem, Vector2 tip, float half)
        {
            var axis = tip - stem;
            var along = Vector2.Dot(point - stem, axis) / axis.sqrMagnitude;
            if (along < 0 || along > 1) return -1;
            var off = Vector2.Distance(point, stem + axis * along);
            return half * Mathf.Sin(Mathf.PI * Mathf.Pow(along, 0.8f)) - off;
        }

        static Color Broadleaf(float x, float y)
        {
            var point = new Vector2(x, y);
            var best = new Color(0, 0, 0, 0);
            // Leaves crowding round the middle, the later ones lying over the earlier.
            for (var i = 0; i < 150; i++)
            {
                float turn = Hash(i, 1) * Mathf.PI * 2, out_ = Mathf.Sqrt(Hash(i, 2)) * 0.37f;
                var stem = new Vector2(0.5f, 0.5f) + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * out_;
                var lie = turn + (Hash(i, 3) - 0.5f) * 2.4f;
                var tip = stem + new Vector2(Mathf.Cos(lie), Mathf.Sin(lie)) * (0.09f + Hash(i, 4) * 0.05f);
                var inside = Leaf(point, stem, tip, 0.028f);
                if (inside < 0) continue;
                var light = 0.6f + Hash(i, 5) * 0.4f + (inside < 0.004f ? -0.06f : 0);
                var vein = Leaf(point, stem, tip, 0.003f) >= 0 ? 0.14f : 0;
                best = new Color(light + vein, light + vein, (light + vein) * 0.9f, 1);
            }
            return best;
        }

        static Color Needles(float x, float y)
        {
            var point = new Vector2(x, y);
            var best = new Color(0, 0, 0, 0);
            // A bough: a spine with sprigs either side, each bristling.
            if (Mathf.Abs(x - 0.5f) < 0.012f && y < 0.95f) best = new Color(0.5f, 0.42f, 0.35f, 1);
            for (var i = 0; i < 640; i++)
            {
                var up = Hash(i, 11) * 0.95f;
                var reach = (1 - up) * 0.4f + 0.05f;
                var side = i % 2 == 0 ? 1 : -1;
                var far = Hash(i, 12) * reach;
                var stem = new Vector2(0.5f + side * far, up + far * 0.35f);
                var tip = stem + new Vector2(side * (0.02f + Hash(i, 13) * 0.05f), (Hash(i, 14) - 0.35f) * 0.09f);
                if (Leaf(point, stem, tip, 0.008f) < 0) continue;
                var light = 0.55f + Hash(i, 15) * 0.45f;
                best = new Color(light, light, light, 1);
            }
            return best;
        }

        static Color Frond(float x, float y)
        {
            var point = new Vector2(x, y);
            if (Mathf.Abs(x - 0.5f) < 0.014f * (1.2f - y)) return new Color(0.95f, 0.9f, 0.6f, 1);
            // Narrow leaflets swept toward the tip, shorter at both ends.
            for (var i = 0; i < 64; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                var up = 0.04f + i / 2 / 33f;
                var reach = 0.48f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(up * 0.86f + 0.07f));
                var stem = new Vector2(0.5f, up);
                var tip = stem + new Vector2(side * reach, reach * (0.45f + Hash(i, 21) * 0.2f));
                if (Leaf(point, stem, tip, 0.017f) < 0) continue;
                var light = 0.66f + Hash(i, 22) * 0.34f;
                return new Color(light, light, light * 0.85f, 1);
            }
            return new Color(0, 0, 0, 0);
        }

        static Point Bark(float x, float y)
        {
            float u = x, v = y / 2;
            var ridge = Noise(u + Noise(u, v, 8, 61) * 0.08f, v * 0.25f, 24, 60);
            var grain = Noise(u, v, 96, 62) - 0.5f;
            var furrow = ridge < 0.34f;
            return new Point(0, Mathf.Clamp01((furrow ? 0.5f : 0.72f + ridge * 0.32f) + grain * 0.3f), ridge * 0.02f + grain * 0.004f, 0.08f);
        }

        static void Write(string path, int width, int height, Color32[] pixels)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        static Point Wall(Walls.Style style, Walls.Face face, float x, float y)
        {
            if (face == Walls.Face.Shop) return Shop(style, x, y);
            if (face == Walls.Face.Plain || style == Walls.Style.Glass) return style == Walls.Style.Glass ? Curtain(x, y) : Skin(style, x, y);

            // An older window is tall with small panes; a newer one is wide with one upright bar.
            var (width, tall, foot) = face == Walls.Face.Old ? (0.95f, 1.9f, 0.85f) : face == Walls.Face.Modern ? (1.6f, 1.5f, 1f) : (1.1f, 1.7f, 0.9f);
            float left = (Walls.Bay - width) / 2, right = left + width, head = foot + tall, middle = foot + tall / 2, centre = Walls.Bay / 2;

            // The sill: a stone ledge standing proud, casting a line of shade under itself.
            if (x >= left - 0.09f && x < right + 0.09f)
            {
                if (y >= foot - 0.08f && y < foot) return new Point(Walls.Trim_, 0.95f + 0.1f * Noise(x / Walls.Bay, y / Walls.Storey, 60), 0.07f, 0.25f);
                if (y >= foot - 0.14f && y < foot - 0.08f) { var under = Skin(style, x, y); under.Shade *= 0.62f; return under; }
            }
            // The head: a lintel, or a course of bricks on end.
            if (x >= left - 0.08f && x < right + 0.08f && y >= head && y < head + 0.16f)
            {
                if (style != Walls.Style.Brick) return new Point(Walls.Trim_, y < head + 0.03f ? 0.8f : 1, 0.05f, 0.25f);
                var upright = Mathf.Repeat(x - left, 0.075f);
                return upright < 0.01f ? new Point(Walls.Mortar, 1, -0.008f, 0.05f) : new Point(Walls.Body, 0.66f + 0.2f * Hash(Mathf.FloorToInt((x - left) / 0.075f), 91), 0.012f, 0.1f);
            }
            var shutters = face == Walls.Face.Old && style is Walls.Style.Siding or Walls.Style.Shingle;
            if (shutters && y >= foot && y < head && ((x >= left - 0.44f && x < left - 0.05f) || (x >= right + 0.05f && x < right + 0.44f)))
            {
                var slat = Mathf.Repeat(y, 0.07f) / 0.07f;
                return new Point(Walls.Shutter, 0.7f + 0.45f * slat, 0.03f + slat * 0.012f, 0.3f);
            }
            if (x < left || x >= right || y < foot || y >= head) return Skin(style, x, y);

            // Inside the opening: a frame set back a little, then glass set back further.
            float inset = Mathf.Min(Mathf.Min(x - left, right - x), Mathf.Min(y - foot, head - y));
            var bars = face == Walls.Face.Modern ? Mathf.Abs(x - centre) < 0.03f
                : Mathf.Abs(y - middle) < 0.035f || (face == Walls.Face.Old && (Mathf.Abs(x - centre) < 0.018f || Mathf.Abs(y - (foot + middle) / 2) < 0.018f || Mathf.Abs(y - (middle + head) / 2) < 0.018f));
            // The head and one side of the reveal shade what is inside them.
            var shade = Mathf.Lerp(0.55f, 1, Mathf.Clamp01((head - y) / 0.2f)) * Mathf.Lerp(0.75f, 1, Mathf.Clamp01((x - left) / 0.12f));
            if (inset < 0.07f) return new Point(Walls.Trim_, shade * (inset < 0.015f ? 0.6f : 1), -0.03f, 0.35f);
            if (bars) return new Point(Walls.Trim_, shade, -0.04f, 0.35f);
            if (face == Walls.Face.Windows && y > middle + (head - middle) * 0.45f)
                return new Point(Walls.Blind, shade * (Mathf.Repeat(y, 0.06f) < 0.012f ? 0.82f : 1), -0.075f, 0.6f);
            return Pane(x, y, shade, -0.08f);
        }

        /// Glass with the dim of a room behind it: darker low down, with a slanting lighter band.
        static Point Pane(float x, float y, float shade, float depth)
        {
            var sky = Mathf.Repeat(y, Walls.Storey) / Walls.Storey;
            var band = Mathf.Repeat(x * 0.8f + y * 0.55f, 2.3f) < 0.55f ? 0.2f : 0;
            return new Point(Walls.Glazing, shade * (0.45f + sky * sky * 0.55f + band * sky), depth, 0.92f);
        }

        /// The wall itself, away from any opening.
        static Point Skin(Walls.Style style, float x, float y)
        {
            float u = x / Walls.Bay, v = y / Walls.Storey;
            var grain = Noise(u, v, 192, 3) - 0.5f;
            var cloud = Noise(u, v, 7, 5) - 0.5f;
            switch (style)
            {
                case Walls.Style.Brick:
                {
                    // Running bond: 48 courses to a storey, 13 bricks to a bay, a few burnt darker.
                    const float course = Walls.Storey / 48, brick = Walls.Bay / 13, joint = 0.011f;
                    var row = Mathf.FloorToInt(y / course);
                    var along = x + (row & 1) * brick / 2;
                    var column = Mathf.FloorToInt(along / brick) % 13;
                    float inX = Mathf.Repeat(along, brick), inY = Mathf.Repeat(y, course);
                    if (inX < joint || inY < joint) return new Point(Walls.Mortar, 0.93f + grain * 0.25f, -0.008f + grain * 0.003f, 0.05f);
                    var pick = Hash(column, row % 48);
                    var edge = Mathf.Min(Mathf.Min(inX - joint, brick - inX), Mathf.Min(inY - joint, course - inY));
                    return new Point(Walls.Body, (0.84f + 0.3f * pick) * (Hash(column + 31, row % 48) > 0.9f ? 0.7f : 1) + grain * 0.2f + cloud * 0.14f,
                        Mathf.Min(edge, 0.006f) + grain * 0.004f + pick * 0.002f, 0.1f);
                }
                case Walls.Style.Siding:
                {
                    // Clapboards: each laps over the one below, so its foot stands proud and shades it.
                    const float board = Walls.Storey / 30;
                    var row = Mathf.FloorToInt(y / board);
                    var within = Mathf.Repeat(y, board) / board;
                    var streak = Noise(u, v, 24, row % 7) - 0.5f;
                    var seam = Mathf.Repeat(x + Hash(row % 30, 4) * Walls.Bay, Walls.Bay) < 0.006f;
                    return new Point(Walls.Body, (within > 0.9f ? 0.66f : 0.96f + 0.06f * within) * (seam ? 0.7f : 1) + streak * 0.05f, (1 - within) * 0.018f, 0.3f);
                }
                case Walls.Style.Shingle:
                {
                    const float course = Walls.Storey / 24, mean = Walls.Bay / 18;
                    var row = Mathf.FloorToInt(y / course) % 24;
                    var along = x + Hash(row, 1) * mean + (Noise(u, 0, 36, row) - 0.5f) * 0.05f;
                    var column = Mathf.FloorToInt(Mathf.Repeat(along, Walls.Bay) / mean);
                    var within = Mathf.Repeat(y, course) / course;
                    var gap = Mathf.Repeat(along, mean) < 0.012f;
                    return new Point(Walls.Body, gap ? 0.55f : (0.8f + 0.3f * Hash(column, row)) * (within < 0.14f ? 0.62f : 1) + grain * 0.18f,
                        gap ? -0.006f : (1 - within) * 0.02f, 0.12f);
                }
                case Walls.Style.Stucco:
                    return new Point(Walls.Body, 0.97f + grain * 0.12f + cloud * 0.1f, (Noise(u, v, 96, 8) + grain) * 0.006f, 0.12f);
                case Walls.Style.Glass:
                    return Curtain(x, y);
                default:
                {
                    // Dressed blockwork: 12 courses to a storey, 5 blocks to a bay.
                    const float course = Walls.Storey / 12, block = Walls.Bay / 5, joint = 0.014f;
                    var row = Mathf.FloorToInt(y / course);
                    var along = x + (row & 1) * block / 2;
                    var column = Mathf.FloorToInt(along / block) % 5;
                    float inX = Mathf.Repeat(along, block), inY = Mathf.Repeat(y, course);
                    if (inX < joint || inY < joint) return new Point(Walls.Mortar, 0.86f + grain * 0.2f, -0.01f, 0.05f);
                    var edge = Mathf.Min(Mathf.Min(inX - joint, block - inX), Mathf.Min(inY - joint, course - inY));
                    return new Point(Walls.Body, 0.92f + 0.13f * Hash(column, row % 12) + grain * 0.14f + cloud * 0.12f, Mathf.Min(edge, 0.012f) * 0.8f + grain * 0.004f, 0.18f);
                }
            }
        }

        /// A curtain wall: glass in a metal grid, with a solid band at each floor.
        static Point Curtain(float x, float y)
        {
            float wide = Mathf.Repeat(x, 1.5f), tall = Mathf.Repeat(y, 1.8f);
            if (wide < 0.05f || tall < 0.05f) return new Point(Walls.Metal, wide < 0.015f || tall < 0.015f ? 0.7f : 1.1f, 0.03f, 0.6f);
            if (Mathf.Repeat(y, Walls.Storey) > Walls.Storey - 0.5f) return new Point(Walls.Body, 0.8f, 0, 0.55f);
            var pane = Pane(x, y, 1, 0);
            pane.Height = (Noise(x / Walls.Bay, y / Walls.Storey, 4, 12) - 0.5f) * 0.008f;
            return pane;
        }

        /// A ground floor: a plinth, a wide window with goods dim behind it and a door, and a sign over them.
        static Point Shop(Walls.Style style, float x, float y)
        {
            float u = x / Walls.Bay, v = y / Walls.Storey;
            if (y < 0.35f) return new Point(Walls.Plinth, 0.9f + (Noise(u, v, 48, 2) - 0.5f) * 0.3f + (y > 0.32f ? 0.2f : 0), 0.03f, 0.3f);
            // The fascia and its lettering, under a small cornice.
            if (y >= 2.74f && y < 3.34f && x >= 0.06f && x < Walls.Bay - 0.06f)
            {
                if (y >= 3.26f || y < 2.8f) return new Point(Walls.Trim_, y < 2.77f ? 0.65f : 1, 0.07f, 0.3f);
                var letter = Mathf.FloorToInt((x - 0.55f) / 0.19f);
                var inside = x >= 0.55f && x < 2.45f && y > 2.92f && y < 3.16f && Mathf.Repeat(x - 0.55f, 0.19f) < 0.14f && Hash(letter, 17) > 0.12f;
                // Each letter is a different arrangement of strokes, so it reads as a word and names no one.
                var stroke = inside && Stroke(letter, Mathf.Repeat(x - 0.55f, 0.19f) / 0.14f, (y - 2.92f) / 0.24f);
                return stroke ? new Point(Walls.Lettering, 1, 0.055f, 0.5f) : new Point(Walls.Fascia, 1, 0.045f, 0.45f);
            }
            if (y >= 2.6f || x < 0.15f || x >= Walls.Bay - 0.15f) return Skin(style == Walls.Style.Glass ? Walls.Style.Stone : style, x, y);

            float wide = Walls.Bay - 0.3f, along = x - 0.15f;
            var frame = along < 0.07f || along >= wide - 0.07f || y < 0.43f || y >= 2.52f || Mathf.Abs(along - wide * 0.66f) < 0.04f || Mathf.Abs(y - 2.15f) < 0.035f;
            if (frame) return new Point(Walls.Metal, 1, 0, 0.55f);
            var door = along > wide * 0.66f;
            if (door && Mathf.Abs(along - wide * 0.7f) < 0.025f && y > 1.0f && y < 1.35f) return new Point(Walls.Trim_, 1, 0.02f, 0.8f);
            var shade = Mathf.Lerp(0.55f, 1, Mathf.Clamp01((2.52f - y) / 0.3f));
            // Shelves and goods, only just to be made out.
            if (!door && y < 1.5f)
            {
                var shelf = Mathf.Repeat(y - 0.45f, 0.36f);
                var item = Mathf.FloorToInt(along / 0.21f) * 7 + Mathf.FloorToInt((y - 0.45f) / 0.36f);
                if (shelf < 0.04f) return new Point(Walls.Room, 1.2f, -0.06f, 0.9f);
                if (shelf < 0.06f + Hash(item, 3) * 0.22f && Mathf.Repeat(along, 0.21f) > 0.03f) return new Point(Walls.Room, 0.5f + Hash(item, 5), -0.06f, 0.9f);
            }
            return y > 2.19f ? Pane(x, y, shade * 0.9f, -0.04f) : new Point(Walls.Glazing, shade * (0.5f + (Mathf.Repeat(x + y * 0.6f, 1.9f) < 0.4f ? 0.2f : 0)), -0.06f, 0.92f);
        }

        static bool Stroke(int letter, float x, float y)
        {
            var bits = (int)(Hash(letter, 29) * 63) | 1;
            return ((bits & 1) != 0 && x < 0.24f) || ((bits & 2) != 0 && x > 0.76f) || ((bits & 4) != 0 && y > 0.82f)
                || ((bits & 8) != 0 && y < 0.18f) || ((bits & 16) != 0 && Mathf.Abs(y - 0.5f) < 0.09f) || ((bits & 32) != 0 && Mathf.Abs(x - 0.5f) < 0.12f);
        }

        static Point Asphalt(float x, float y)
        {
            float u = x / 4, v = y / 4;
            float stone = Noise(u, v, 256, 1), fine = Noise(u, v, 128, 2), patch = Noise(u, v, 6, 3), broad = Noise(u, v, 3, 4);
            var shade = 0.86f + (stone - 0.5f) * 0.42f + (fine - 0.5f) * 0.16f + (broad - 0.5f) * 0.05f;
            if (stone > 0.83f) shade += 0.16f;
            // A few wandering cracks, and patches worn smoother.
            var crack = Mathf.Abs(Noise(u, v, 5, 9) + 0.25f * Noise(u, v, 23, 10) - 0.62f) < 0.006f && Noise(u, v, 4, 11) > 0.58f;
            if (crack) return new Point(0, shade * 0.55f, -0.006f, 0.1f);
            return new Point(0, Mathf.Clamp01(shade), stone * 0.005f + fine * 0.002f, 0.17f + patch * 0.08f);
        }

        static Point Paving(float x, float y)
        {
            // Slabs a metre square, with a joint between.
            float u = x / 4, v = y / 4;
            float inX = Mathf.Repeat(x, 1), inY = Mathf.Repeat(y, 1);
            var grain = Noise(u, v, 192, 6) - 0.5f;
            if (inX < 0.016f || inY < 0.016f) return new Point(0, 0.62f + grain * 0.2f, -0.012f, 0.05f);
            var slab = Hash(Mathf.FloorToInt(x), Mathf.FloorToInt(y));
            var stain = Noise(u, v, 9, 7) - 0.5f;
            var edge = Mathf.Min(Mathf.Min(inX - 0.016f, 1 - inX), Mathf.Min(inY - 0.016f, 1 - inY));
            return new Point(0, 0.9f + slab * 0.08f + grain * 0.16f + stain * 0.12f, Mathf.Min(edge, 0.012f) * 0.6f + grain * 0.002f, 0.14f);
        }

        static Point Grass(float x, float y)
        {
            float u = x / 8, v = y / 8;
            float blade = Noise(u, v, 256, 20), tuft = Noise(u, v, 72, 21), patch = Noise(u, v, 11, 22), broad = Noise(u, v, 4, 23);
            var shade = 0.82f + (blade - 0.5f) * 0.42f + (tuft - 0.5f) * 0.26f + (patch - 0.5f) * 0.2f + (broad - 0.5f) * 0.14f;
            return new Point(0, Mathf.Clamp01(shade), blade * 0.012f + tuft * 0.02f, 0.03f);
        }

        static Point Shingles(float x, float y)
        {
            const float course = 0.2f, wide = 0.25f;
            var row = Mathf.FloorToInt(y / course);
            var along = x + (row & 1) * wide / 2 + Hash(row, 2) * 0.03f;
            var within = Mathf.Repeat(y, course) / course;
            var grain = Noise(x / 2, y / 2, 128, 30) - 0.5f;
            var gap = Mathf.Repeat(along, wide) < 0.008f;
            var tone = Hash(Mathf.FloorToInt(Mathf.Repeat(along, 2) / wide), row % 10);
            return new Point(0, Mathf.Clamp01(gap ? 0.55f : (0.78f + 0.2f * tone + grain * 0.25f) * (within < 0.1f ? 0.65f : 1)), gap ? 0 : (1 - within) * 0.018f, 0.2f);
        }

        static Point Gravel(float x, float y)
        {
            float stone = Noise(x / 2, y / 2, 90, 40), fine = Noise(x / 2, y / 2, 200, 41);
            return new Point(0, Mathf.Clamp01(0.82f + (stone - 0.5f) * 0.55f + (fine - 0.5f) * 0.25f), stone * 0.012f, 0.12f);
        }

        static Point Ripples(float x, float y)
        {
            float u = x / 8, v = y / 8;
            var height = Noise(u, v, 6, 50) * 0.17f + Noise(u + v, v, 13, 51) * 0.09f + Noise(u, u - v, 29, 52) * 0.035f;
            return new Point(0, 1, height, 0.95f);
        }

        static Point Planks(float x, float y)
        {
            const float board = 0.2f;
            var row = Mathf.FloorToInt(x / board);
            var grain = Noise(x / 2 * 8, y / 2, 8, row) - 0.5f;
            var fine = Noise(x / 2, y / 2, 160, 70) - 0.5f;
            var gap = Mathf.Repeat(x, board) < 0.008f || Mathf.Repeat(y + Hash(row, 3) * 2, 1.3f) < 0.006f;
            return new Point(0, gap ? 0.45f : Mathf.Clamp01(0.86f + 0.14f * Hash(row, 8) + grain * 0.24f + fine * 0.1f - 0.06f), gap ? -0.01f : grain * 0.004f, 0.3f);
        }
    }

    /// Import settings for the painted textures, so regenerating them never needs a click.
    class ArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtAssets.Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            if (assetPath.EndsWith("-normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.anisoLevel = 4;
            }
            else if (assetPath.EndsWith("Leaves.png") || assetPath.EndsWith("Needles.png") || assetPath.EndsWith("Frond.png"))
            {
                // Thinned-out mip maps would make far trees bald.
                (importer.alphaIsTransparency, importer.mipMapsPreserveCoverage, importer.alphaTestReferenceValue) = (true, true, 0.45f);
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
            }
            else if (assetPath.Contains("/Walls/"))
            {
                // Read pixel by pixel at run time and never drawn: kept exact, without mip maps.
                importer.textureType = TextureImporterType.Default;
                (importer.isReadable, importer.mipmapEnabled, importer.sRGBTexture) = (true, false, false);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            // Grey pictures are multipliers for a material's colour, so their values are taken as they are.
            else (importer.anisoLevel, importer.sRGBTexture) = (8, false);
        }
    }
}
