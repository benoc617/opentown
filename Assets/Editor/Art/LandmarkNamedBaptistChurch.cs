using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Massachusetts Avenue Baptist: red brick, a front gable with a great round-headed window over a slated
    /// porch and red doors, a square crenellated tower at its right and tall arched windows down the side.
    public static partial class LandmarkArt
    {
        static void NamedBaptistChurch(Maker m, Vector2[] outline)
        {
            const float Eave = 11, Apex = 15.5f, Left = -7.1f, Right = 2.3f, Front = -3.4f, Mid = -3.9f;
            var local = NamedGroup3Frame(m, outline, -0.964f, -0.268f);
            var walls = Maker.Round(local);
            foreach (var each in walls)
            {
                var wall = NamedGroup3Ordered(each);
                var middle = wall.P(wall.Length / 2, 0);
                // The front and the tower's foot are drawn by themselves.
                if (middle.z < -3.2f) continue;
                m.Face(wall, Brick, 0, wall.Length, 0, Eave);
                if (!m.Far) m.Block(wall, Stone, wall.Length / 2, 5.1f, wall.Length + 0.1f, 0.24f, 0.14f);
                m.Block(wall, Trim, wall.Length / 2, Eave - 0.1f, wall.Length + 0.3f, 0.3f, 0.45f);
                // Only the left side shows in the pictures.
                if (wall.Length < 6 || wall.Out.x > -0.8f) continue;
                if (!m.Far) for (var along = 0.3f; along < wall.Length; along += 0.7f) m.Block(wall, Trim, along, Eave - 0.4f, 0.14f, 0.3f, 0.22f);
                var bays = 5;
                for (var i = 0; i < bays; i++)
                {
                    var along = wall.Length * (i + 0.5f) / bays;
                    NamedGroup3Arched(m, wall, along, 5.9f, 9.2f, 0.52f, 0.9f, Brick, Sash, 0.22f);
                    if (i > 0) NamedGroup3Arched(m, wall, along, 1.5f, 3.6f, 0.5f, 0.3f, Brick, Sash, 0.18f);
                    else NamedGroup3Fill(m, wall, Red, along, 0.1f, 3, 0.55f, 0.55f, 0.05f);
                }
            }
            Group3Roof(m, local, Eave - 0.15f);

            var front = ChurchWall(Vector3.back, Front);
            m.Face(front, Brick, Left, -0.6f, 0, Eave);
            ChurchGable(m, front, Brick, Left, Right, Eave, Apex);
            var rear = ChurchWall(Vector3.forward, 7.65f);
            ChurchGable(m, rear, Brick, Left + 0.8f, Right, Eave, Apex);
            ChurchRoof(m, true, Left - 0.3f, Right + 0.4f, Front - 0.1f, 7.8f, Eave - 0.15f, Apex + 0.06f);
            ChurchRail(m, Stone, front.P(Left - 0.2f, Eave - 0.1f, 0), front.P((Left + Right) / 2, Apex + 0.14f, 0), 0.34f, 0.3f);
            m.Block(front, Stone, -3.85f, 5.1f, 6.5f, 0.24f, 0.14f);
            // The chimney at the front left corner.
            NamedGroup3Box(m, Brick, Left, Left + 0.8f, Eave - 1, 14.2f, Front + 0.5f, Front + 1.5f);

            // The great window, and the little ones beside it.
            NamedGroup3Fill(m, front, Glass, Mid + 0.4f, 8.7f, 10.9f, 1.35f, 2.1f, 0.05f);
            NamedGroup3Ring(m, front, Stone, Mid + 0.4f, 10.9f, 1.35f, 2.1f, 0.2f, 0.14f);
            if (!m.Far)
            {
                foreach (var x in new[] { -0.45f, 0.45f }) m.Face(front, Sash, Mid + 0.4f + x - 0.04f, Mid + 0.4f + x + 0.04f, 8.7f, 12.85f, 0.065f);
                foreach (var up in new[] { 9.8f, 10.9f }) m.Face(front, Sash, Mid - 0.95f, Mid + 1.75f, up - 0.04f, up + 0.04f, 0.065f);
                m.Block(front, Stone, Mid + 0.4f, 8.6f, 3, 0.2f, 0.22f);
            }
            foreach (var sill in new[] { 2f, 6.2f, 8.8f }) NamedGroup3Arched(m, front, -6.4f, sill, sill + 1.4f, 0.3f, 0.35f, Stone, Sash);

            // The porch, its three lights under a slate hood and the red doors in their stone arch.
            const float Porch = -4.4f;
            var porch = ChurchWall(Vector3.back, Porch);
            m.Face(porch, Brick, -5.6f, -1.2f, 0, 7.6f);
            foreach (var (x, side) in new[] { (-5.6f, -1f), (-1.2f, 1f) }) m.Face(ChurchWall(Vector3.right * side, x), Brick, Porch, Front, 0, 7.6f);
            m.Panel(Slate, V(0, 1, -0.7f), V(-5.9f, 7.5f, Porch - 0.35f), V(-0.9f, 7.5f, Porch - 0.35f), V(-1.1f, 8.4f, Front), V(-5.7f, 8.4f, Front));
            foreach (var x in new[] { -0.9f, 0f, 0.9f }) NamedGroup3Arched(m, porch, -3.4f + x, 5.4f, 6.6f, 0.28f, 0.45f, Stone, Sash);
            ChurchGable(m, ChurchWall(Vector3.back, Porch - 0.12f), Brick, -4.9f, -1.9f, 3.9f, 5);
            foreach (var x in new[] { -4.9f, -1.9f }) ChurchRail(m, Stone, porch.P(x, 3.9f, 0.14f), porch.P(-3.4f, 5.05f, 0.14f), 0.18f, 0.18f);
            NamedGroup3Fill(m, porch, Red, -3.4f, 0.4f, 3, 0.9f, 0.9f, 0.14f);
            NamedGroup3Ring(m, porch, Stone, -3.4f, 3, 0.9f, 0.9f, 0.2f, 0.2f);
            if (!m.Far) m.Block(porch, Dark, -3.4f, 2.1f, 0.05f, 3.4f, 0.04f, 0.14f);
            NamedGroup3Steps(m, porch, Stone, -3.4f, 2.4f, 0.4f, 0.6f);
            m.Block(porch, Dark, -5.15f, 2.6f, 0.65f, 1.1f, 0.08f);

            NamedBaptistTower(m);
        }

        static void NamedBaptistTower(Maker m)
        {
            const float Top = 19.4f;
            var faces = m.Tower(0.55f, -5.2f, 1.38f, Brick, 0, Top);
            foreach (var each in faces)
            {
                var wall = NamedGroup3Ordered(each);
                var centre = wall.Length / 2;
                if (!m.Far) foreach (var along in new[] { 0.16f, wall.Length - 0.16f }) m.Block(wall, Brick, along, Top / 2, 0.34f, Top, 0.1f);
                if (!m.Far) foreach (var up in new[] { 5.1f, 11, 14.6f }) m.Block(wall, Stone, centre, up, wall.Length + 0.2f, 0.22f, 0.2f);
                if (!m.Far) m.Block(wall, Brick, centre, Top - 0.25f, wall.Length + 0.3f, 0.5f, 0.3f);
                m.Block(wall, Stone, centre, Top + 0.05f, wall.Length + 0.4f, 0.14f, 0.4f);
                foreach (var along in new[] { 0.25f, centre, wall.Length - 0.25f }) m.Block(wall, Brick, along, Top + 0.45f, 0.5f, 0.7f, 0.3f, -0.22f);
                foreach (var x in new[] { -0.55f, 0.55f })
                {
                    NamedGroup3Arched(m, wall, centre + x, 15.3f, 17.4f, 0.28f, 0.45f, Stone, Stone);
                    NamedGroup3Sash(m, wall, centre + x, 12, 0.35f, 1.4f, Dark, Stone);
                }
                // The face behind is against the nave below its roof.
                if (wall.Out.z > 0.5f) continue;
                NamedGroup3Arched(m, wall, centre, 6.4f, 8.4f, 0.3f, 0.5f, Stone, Sash);
                NamedGroup3Sash(m, wall, centre, 1.6f, 0.6f, 1.8f, Sash, Stone);
            }
            m.Panel(Bark, Vector3.up, V(-0.83f, Top, -6.58f), V(1.93f, Top, -6.58f), V(1.93f, Top, -3.82f), V(-0.83f, Top, -3.82f));
        }
    }
}
