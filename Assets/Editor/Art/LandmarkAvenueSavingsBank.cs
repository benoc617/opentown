using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Savings Bank Building: pale limestone, four giant Ionic columns between end pavilions, a bracketed
    /// cornice under a tall parapet. Brownstone is its granite base, Gilt the brass doors.
    public static partial class LandmarkArt
    {
        const float SavingsPlinth = 2.6f, SavingsCap = 14, SavingsCornice = 15.4f, SavingsTop = 17.4f;

        static void AvenueSavingsBank(Maker m, Vector2[] outline)
        {
            var front = Group2Edge(outline, 0);
            var north = Group2Edge(outline, 1);
            for (var i = 2; i < outline.Length; i++)
            {
                var wall = Group2Edge(outline, i);
                m.Face(wall, Stone, 0, wall.Length, 0, SavingsTop - 0.6f);
            }
            foreach (var wall in new[] { front, north })
            {
                m.Face(wall, Stone, 0, wall.Length, 0, SavingsCornice);
                // The granite courses stop either side of the front door.
                var runs = wall.Start == front.Start ? new[] { (0f, wall.Length / 2 - 1.3f), (wall.Length / 2 + 1.3f, wall.Length) } : new[] { (0f, wall.Length) };
                foreach (var (from, to) in runs)
                {
                    var run = new Wall(wall.P(from, 0), wall.P(to, 0), wall.Out);
                    Group2Band(m, run, Brownstone, 0, 0.5f, 0.4f);
                    Group2Band(m, run, Brownstone, SavingsPlinth - 0.25f, SavingsPlinth + 0.1f, 0.34f);
                }
                Group2Band(m, wall, Stone, SavingsCap, SavingsCap + 0.4f, 0.4f);
                Group2Band(m, wall, Stone, SavingsCap + 0.4f, SavingsCap + 0.55f, 0.52f);
                Group2Band(m, wall, Stone, SavingsCornice, SavingsCornice + 0.25f, 0.55f);
                Group2Band(m, wall, Stone, SavingsCornice + 0.25f, SavingsCornice + 0.55f, 0.95f);
                // The parapet stands on the cornice.
                m.Face(wall, Stone, 0, wall.Length, SavingsCornice + 0.55f, SavingsTop, 0.04f);
                Group2Band(m, wall, Stone, SavingsTop - 0.2f, SavingsTop, 0.28f);
                if (!m.Far)
                    for (var along = 0.25f; along < wall.Length; along += 0.5f) m.Block(wall, Stone, along, SavingsCornice - 0.14f, 0.24f, 0.24f, 0.36f);
            }

            var middle = front.Length / 2;
            var end = middle - 4.8f;
            // The end pavilions: on the front, then at both ends of the side street face.
            foreach (var (wall, from, to) in new[] { (front, 0f, end), (front, front.Length - end, front.Length), (north, 0f, 3.2f), (north, north.Length - 3.2f, north.Length) })
                SavingsPavilion(m, wall, from, to);

            foreach (var at in new[] { -2.7f, 0, 2.7f })
            {
                var along = middle + at;
                if (at != 0) SavingsWindow(m, front, along, 3.1f, 1.6f, 3.4f);
                SavingsWindow(m, front, along, 8.1f, 1.35f, 1.8f);
                SavingsWindow(m, front, along, 11.1f, 1.35f, 1.8f);
            }
            foreach (var at in new[] { -4.05f, -1.35f, 1.35f, 4.05f }) SavingsColumn(m, front, middle + at);
            SavingsDoor(m, front, middle);

            // Flat pilasters between five bays of windows on the side street.
            var bay = (north.Length - 6.4f) / 5;
            for (var i = 0; i <= 5; i++)
            {
                var along = 3.2f + bay * i;
                m.Block(north, Stone, along, (SavingsPlinth + SavingsCap) / 2, 0.55f, SavingsCap - SavingsPlinth, 0.22f);
                if (!m.Far) m.Block(north, Stone, along, SavingsCap - 0.3f, 0.75f, 0.45f, 0.34f);
                if (i == 5) continue;
                SavingsWindow(m, north, along + bay / 2, 3.1f, 1.1f, 3.4f);
                SavingsWindow(m, north, along + bay / 2, 8.1f, 1.05f, 1.8f);
                SavingsWindow(m, north, along + bay / 2, 11.1f, 1.05f, 1.8f);
                if (!m.Far) m.Face(north, Glass, along + bay / 2 - 0.45f, along + bay / 2 + 0.45f, 0.75f, 1.5f, 0.03f);
            }

            foreach (var along in new[] { end / 2, front.Length - end / 2 }) m.Block(front, Stone, along, SavingsTop + 0.35f, end, 0.7f, 0.3f, -0.1f);
            foreach (var along in new[] { 1.6f, north.Length - 1.6f }) m.Block(north, Stone, along, SavingsTop + 0.35f, 3.2f, 0.7f, 0.3f, -0.1f);
            Group2Roof(m, Paint, SavingsTop - 0.7f, outline);
        }

        static void SavingsWindow(Maker m, Wall wall, float along, float sill, float width, float height)
        {
            Group2Window(m, wall, along, sill, width, height, Stone, Sash, mullion: true);
            if (m.Far) return;
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Stone, along + side * (width / 2 + 0.12f), sill + height / 2, 0.16f, height, 0.1f);
        }

        /// Rusticated stone: courses standing proud with a joint between, broken for a column of windows.
        static void SavingsPavilion(Maker m, Wall wall, float from, float to)
        {
            var along = (from + to) / 2;
            if (!m.Far)
                for (var up = SavingsPlinth + 0.15f; up < SavingsCap - 0.5f; up += 0.75f)
                {
                    var open = up + 0.6f > 3 && up < 6.6f || up + 0.6f > 8 && up < 10.1f || up + 0.6f > 11 && up < 13.1f;
                    if (!open) m.Block(wall, Stone, along, up + 0.31f, to - from, 0.62f, 0.09f);
                    else
                        foreach (var (a, b) in new[] { (from, along - 0.75f), (along + 0.75f, to) }) m.Block(wall, Stone, (a + b) / 2, up + 0.31f, b - a, 0.62f, 0.09f);
                }
            SavingsWindow(m, wall, along, 3.1f, 1.05f, 3.4f);
            SavingsWindow(m, wall, along, 8.1f, 1.05f, 1.8f);
            SavingsWindow(m, wall, along, 11.1f, 1.05f, 1.8f);
            // A carved shield between the lower windows.
            if (!m.Far) m.Shape.Box(wall.P(along, 7.3f, 0.12f), V(0.55f, 0.6f, 0.2f), 0.12f, Stone, 1, wall.Turn);
        }

        static void SavingsColumn(Maker m, Wall wall, float along)
        {
            m.Block(wall, Brownstone, along, SavingsPlinth / 2, 1.25f, SavingsPlinth, 0.75f);
            m.Block(wall, Brownstone, along, 0.3f, 1.4f, 0.6f, 0.9f);
            var foot = wall.P(along, SavingsPlinth, 0.28f);
            const float high = SavingsCap - SavingsPlinth;
            m.Shape.Lathe(foot, Vector3.up, new[] { (0f, 0.55f), (0.3f, 0.55f), (0.5f, 0.46f), (high * 0.4f, 0.46f), (high - 0.6f, 0.38f), (high - 0.45f, 0.43f) }, m.Far ? 5 : 14, Stone);
            m.Block(wall, Stone, along, SavingsCap - 0.12f, 1.15f, 0.24f, 0.72f);
            if (m.Far) return;
            // The Ionic capital's pair of scrolls.
            foreach (var side in new[] { -0.43f, 0.43f })
            {
                m.Shape.Tube(0.22f, Stone, 10, wall.P(along + side, SavingsCap - 0.42f, 0.3f), wall.P(along + side, SavingsCap - 0.42f, 0.74f));
                m.Shape.Tube(0.08f, Brownstone, 6, wall.P(along + side, SavingsCap - 0.42f, 0.7f), wall.P(along + side, SavingsCap - 0.42f, 0.77f));
            }
        }

        static void SavingsDoor(Maker m, Wall wall, float along)
        {
            const float half = 1.05f, head = 6.4f;
            m.Face(wall, Glass, along - half, along + half, 0.1f, head, 0.04f);
            // The stone balcony over the door.
            m.Block(wall, Stone, along, head + 0.35f, 2.5f, 0.3f, 0.65f);
            m.Block(wall, Stone, along, head + 0.95f, 2.3f, 0.9f, 0.3f);
            m.Block(wall, Stone, along, head + 1.47f, 2.45f, 0.16f, 0.4f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Stone, along + side * (half + 0.13f), head / 2, 0.24f, head, 0.22f);
            m.Block(wall, Gilt, along, 3.35f, half * 2, 0.75f, 0.1f);
            if (m.Far) return;
            for (var i = 0; i <= 4; i++) m.Block(wall, Gilt, along - half + half / 2 * i, head / 2, i % 2 == 0 ? 0.09f : 0.045f, head, 0.08f);
            foreach (var up in new[] { 0.16f, 2.9f, 4.7f, 5.5f, head - 0.05f }) m.Block(wall, Gilt, along, up, half * 2, 0.08f, 0.08f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Metal, along + side * 1.35f, 5, 0.08f, 0.08f, 0.4f, 0.3f);
                m.Block(wall, Metal, along + side * 1.35f, 4.7f, 0.22f, 0.5f, 0.2f, 0.65f);
                m.Block(wall, Lens, along + side * 1.35f, 4.68f, 0.14f, 0.3f, 0.06f, 0.83f);
            }
        }
    }
}
