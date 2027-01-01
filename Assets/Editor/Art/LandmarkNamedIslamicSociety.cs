using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Islamic Society of Boston: a low gabled hall faced in white and blue geometric tilework. Accent is
    /// the deep blue of the pattern, Metal the blue-grey stone, and its lettered bands are left blank.
    public static partial class LandmarkArt
    {
        static void NamedIslamicSociety(Maker m, Vector2[] outline)
        {
            const float Eave = 5.8f, Apex = 7.8f, Annex = 5.75f, Left = -4.2f, Right = 4;
            var local = NamedGroup3Frame(m, outline, 0.352f, -0.936f);
            foreach (var each in Maker.Round(local))
            {
                var wall = NamedGroup3Ordered(each);
                if (wall.Out.z < -0.9f) continue;
                NamedGroup3Boards(m, wall, 0, wall.Length, 0, Eave);
                m.Block(wall, White, wall.Length / 2, Eave, wall.Length + 0.1f, 0.2f, 0.24f);
                // Only the side by the drive shows in any picture.
                if (wall.Out.x < -0.8f && wall.Length > 3) NamedGroup3Rows(m, wall, 2.6f, 0.65f, 1.4f, Dark, White, 1.2f, 3.6f);
            }
            Group3Roof(m, local, Eave - 0.12f);

            var face = ChurchWall(Vector3.back, -8.9f);
            m.Face(face, White, -8, Left, 0, Annex);
            m.Face(face, White, Left, Right, 0, Eave);
            ChurchGable(m, face, White, Left, Right, Eave, Apex);
            ChurchRoof(m, true, Left - 0.25f, Right + 0.25f, -9.15f, 2, Eave, Apex + 0.08f);
            NamedGroup3Gable(m, ChurchWall(Vector3.forward, 2), Left, Right, Eave, Apex);
            foreach (var x in new[] { Left - 0.2f, Right + 0.2f }) ChurchRail(m, Metal, face.P(x, Eave, 0.08f), face.P((Left + Right) / 2, Apex + 0.14f, 0.08f), 0.28f, 0.2f);
            m.Block(face, White, -6.1f, Annex, 3.9f, 0.22f, 0.3f);

            // The tiled panels, each inside a blue border.
            NamedGroup3Tiles(m, face, -3.6f, 3.6f, 1.7f, 4.6f);
            NamedGroup3Tiles(m, face, -7.7f, -5.9f, 0.35f, 4.35f);
            NamedGroup3Tiles(m, face, -3.7f, -2.3f, 4.95f, 6.15f);
            NamedGroup3Tiles(m, face, 2.1f, 3.5f, 4.95f, 6.15f);
            NamedGroup3Tiles(m, face, -1.3f, 1.1f, 6.65f, 7.05f);

            // The band of windows under the gable, and the small ones by the ground.
            m.Face(face, Glass, -2, 1.8f, 5, 6.3f, 0.06f);
            if (!m.Far) for (var x = -2f; x <= 1.81f; x += 0.76f) m.Block(face, Sash, x, 5.65f, 0.08f, 1.3f, 0.08f, 0.04f);
            foreach (var x in new[] { -2.4f, -0.5f, 1.4f, 3f }) NamedGroup3Sash(m, face, x, 0.35f, 1, 0.9f, Sash, Metal, 0);
            m.Block(face, Accent, -0.1f, 3.45f, 4.6f, 0.55f, 0.08f, 0.06f);

            // Blue-grey stone piers, and the door in the annex under its blank board.
            foreach (var (x, high) in new[] { (Left, Eave), (Right - 0.2f, Eave), (-7.9f, Annex) }) m.Block(face, Metal, x, high / 2, 0.45f, high, 0.26f);
            m.Face(face, Glass, -5.65f, -4.65f, 0.1f, 2.7f, 0.05f);
            m.Block(face, White, -5.15f, 2.8f, 1.2f, 0.16f, 0.12f);
            m.Block(face, Sash, -5.15f, 1.4f, 0.08f, 2.7f, 0.08f, 0.04f);
            m.Block(face, White, -5.15f, 3.65f, 1.4f, 1.2f, 0.1f);
            if (!m.Far) m.Block(face, Accent, -5.15f, 3.65f, 0.5f, 0.5f, 0.02f, 0.1f);
        }

        /// Rows of eight-pointed stars (two squares, one turned) in a border.
        static void NamedGroup3Tiles(Maker m, Wall wall, float from, float to, float low, float high)
        {
            m.Face(wall, Metal, from, to, low, high, 0.02f);
            m.Face(wall, White, from + 0.12f, to - 0.12f, low + 0.12f, high - 0.12f, 0.03f);
            if (m.Far) return;
            int across = Mathf.Max(1, Mathf.FloorToInt((to - from - 0.24f) / 0.46f)), up = Mathf.Max(1, Mathf.FloorToInt((high - low - 0.24f) / 0.52f));
            float wide = (to - from - 0.24f) / across, tall = (high - low - 0.24f) / up;
            for (var i = 0; i < across; i++)
                for (var j = 0; j < up; j++)
                {
                    float x = from + 0.12f + wide * (i + 0.5f), y = low + 0.12f + tall * (j + 0.5f), a = wide * 0.34f, b = tall * 0.34f;
                    var slot = (i + j) % 2 == 0 ? Accent : Metal;
                    m.Face(wall, slot, x - a, x + a, y - b, y + b, 0.042f);
                    m.Panel(slot, wall.Out, wall.P(x - a * 1.4f, y, 0.045f), wall.P(x, y + b * 1.4f, 0.045f), wall.P(x + a * 1.4f, y, 0.045f), wall.P(x, y - b * 1.4f, 0.045f));
                    m.Panel(White, wall.Out, wall.P(x - a * 0.6f, y, 0.05f), wall.P(x, y + b * 0.6f, 0.05f), wall.P(x + a * 0.6f, y, 0.05f), wall.P(x, y - b * 0.6f, 0.05f));
                }
        }
    }
}
