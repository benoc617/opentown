using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// The Central Square post office: a granite public block of eleven bays facing the avenue, with a lower
    /// workroom wing behind it.
    public static partial class LandmarkArt
    {
        const float PostSill = 1.8f, PostTop = 10.9f, PostParapet = 15, PostRear = 8.4f;

        static void PostOffice(Maker m, Vector2[] outline)
        {
            var sides = Maker.Round(outline);
            var front = sides[2];
            // The public block is the front two fifths of the depth; v0 and v1 are the rear corners.
            Vector3 P2(int i) => V(outline[i].x, 0, outline[i].y);
            var back0 = Vector3.Lerp(P2(2), P2(1), 0.4f);
            var back1 = Vector3.Lerp(P2(3), P2(0), 0.4f);
            var right = new Wall(back0, P2(2), sides[1].Out);
            var left = new Wall(P2(3), back1, sides[3].Out);

            var pitch = (front.Length - 1.8f) / 11;
            PostStoneFront(m, front, 11, 0.9f, pitch, true);
            foreach (var wall in new[] { right, left }) PostStoneFront(m, wall, 3, 0.5f, (wall.Length - 1) / 3, false);

            // The back of the public block shows only above the workroom, with the entablature turned just round each corner.
            var rear = new Wall(back1, back0, -front.Out);
            m.Face(rear, Stone, 0, rear.Length, PostRear, PostParapet);
            foreach (var (from, to) in new[] { (0f, 1.2f), (rear.Length - 1.2f, rear.Length) })
                PostEntablature(m, new Wall(rear.P(from, 0), rear.P(to, 0), rear.Out));

            PostWorkroom(m, new Wall(P2(0), P2(1), sides[0].Out), true);
            PostWorkroom(m, new Wall(P2(1), back0, sides[1].Out), false);
            PostWorkroom(m, new Wall(back1, P2(0), sides[3].Out), false);

            m.Panel(Paint, Vector3.up, P2(2) + Vector3.up * 14.4f, P2(3) + Vector3.up * 14.4f, back1 + Vector3.up * 14.4f, back0 + Vector3.up * 14.4f);
            m.Panel(Paint, Vector3.up, back0 + Vector3.up * PostRear, back1 + Vector3.up * PostRear, P2(0) + Vector3.up * PostRear, P2(1) + Vector3.up * PostRear);
            PostRoof(m, front, P2(0), P2(1), back0, back1);

            var middle = front.Length / 2;
            PostCrest(m, front, middle, pitch);
            PostSteps(m, front, middle, pitch);
            PostFlag(m, front, middle + pitch * 1.5f + 2.6f);
            PostRamp(m, front, 1.2f, middle - pitch * 1.5f - 1.9f);
        }

        /// A run of the public block: tall black window slots between broad piers, then the entablature.
        static void PostStoneFront(Maker m, Wall wall, int bays, float margin, float pitch, bool doors)
        {
            var middle = wall.Length / 2;
            m.Face(wall, Stone, 0, wall.Length, 0, PostParapet);
            bool Central(int bay) => doors && bay >= 4 && bay <= 6;

            // The granite base and its black marble band, broken where the steps come up to the doors.
            var gap = doors ? pitch * 1.5f : 0;
            var runs = doors ? new[] { (0f, middle - gap), (middle + gap, wall.Length) } : new[] { (0f, wall.Length) };
            foreach (var (from, to) in runs)
            {
                m.Block(wall, Stone, (from + to) / 2, PostSill / 2, to - from, PostSill, 0.42f);
                m.Block(wall, Dark, (from + to) / 2, PostSill + 0.14f, to - from, 0.28f, 0.34f);
            }

            var slot = Mathf.Min(1.5f, pitch * 0.48f);
            for (var bay = 0; bay < bays; bay++)
            {
                var along = margin + pitch * (bay + 0.5f);
                if (!Central(bay)) PostSlot(m, wall, along, slot, 2.35f, 10.55f, 5.9f, 7.9f);
                else
                {
                    PostSlot(m, wall, along, slot * 1.05f, 6.5f, 10.4f, 6.5f, 8.0f);
                    PostDoor(m, wall, along, slot * 1.05f);
                }
            }

            // Piers fill what the slots leave; the middle three bays are framed by fluted pilasters instead.
            for (var edge = 0; edge <= bays; edge++)
            {
                if (doors && edge >= 4 && edge <= 7)
                {
                    PostPilaster(m, wall, margin + pitch * edge);
                    continue;
                }
                var from = edge == 0 ? 0 : margin + pitch * (edge - 0.5f) + slot / 2 + 0.05f;
                var to = edge == bays ? wall.Length : margin + pitch * (edge + 0.5f) - slot / 2 - 0.05f;
                if (doors && edge == 3) to = margin + pitch * 4 - 0.5f;
                if (doors && edge == 8) from = margin + pitch * 7 + 0.5f;
                m.Block(wall, Stone, (from + to) / 2, (PostSill + 0.28f + PostTop) / 2, to - from, PostTop - PostSill - 0.28f, 0.34f);
            }

            PostEntablature(m, wall);
            for (var bay = 0; bay < bays; bay++)
            {
                if (doors && bay == 5) continue;
                var eagle = doors && (bay == 4 || bay == 6);
                PostMedallion(m, wall, margin + pitch * (bay + 0.5f), 13.05f, Mathf.Min(0.68f, pitch * 0.23f), eagle);
            }
            if (!doors) return;
            // The incised band and the three gilt tablets, left blank.
            m.Block(wall, Stone, middle, 13.05f, pitch * 2 - 1.8f, 0.95f, 0.06f, 0.4f);
            foreach (var at in new[] { -1, 0, 1 }) m.Block(wall, Stone, middle + at * pitch, 11.5f, 1.5f, 0.5f, 0.06f, 0.5f);
        }

        static void PostEntablature(Maker m, Wall wall)
        {
            m.Band(wall, Stone, 11.5f, 1.2f, 0.52f);
            m.Band(wall, Stone, 12.18f, 0.2f, 0.72f);
            m.Band(wall, Stone, 13.1f, 1.7f, 0.42f);
            m.Band(wall, Stone, 14.28f, 0.22f, 0.66f);
            m.Band(wall, Stone, 14.72f, 0.66f, 0.34f);
            if (m.Far) return;
            for (var along = 0.15f; along < wall.Length; along += 0.34f) m.Block(wall, Stone, along, 14.04f, 0.18f, 0.24f, 0.16f, 0.4f);
        }

        /// One black metal casement from base to entablature, its black marble spandrel at mid-height.
        static void PostSlot(Maker m, Wall wall, float along, float width, float sill, float head, float low, float high)
        {
            var half = width / 2;
            m.Face(wall, Glass, along - half, along + half, sill, head, 0.04f);
            m.Block(wall, Dark, along, (low + high) / 2, width, high - low, 0.08f, 0.04f);
            if (m.Far) return;
            m.Block(wall, Stone, along, sill - 0.08f, width + 0.2f, 0.16f, 0.3f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Metal, along + side * (half - 0.04f), (sill + head) / 2, 0.09f, head - sill, 0.12f, 0.03f);
            m.Block(wall, Metal, along, head - 0.04f, width, 0.09f, 0.12f, 0.03f);
            foreach (var (from, to) in new[] { (sill, low), (high, head) })
            {
                if (to - from < 0.3f) continue;
                for (var i = 1; i < 4; i++) m.Block(wall, Metal, along - half + width * i / 4, (from + to) / 2, 0.045f, to - from, 0.05f, 0.04f);
                var rows = Mathf.RoundToInt((to - from) / 0.65f);
                for (var i = 0; i <= rows; i++) m.Block(wall, Metal, along, Mathf.Lerp(from, to, (float)i / rows), width, 0.05f, 0.05f, 0.045f);
            }
            // The spandrel's frame and its little white metal ornament.
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Metal, along + side * (half - 0.16f), (low + high) / 2, 0.05f, high - low - 0.24f, 0.05f, 0.11f);
                m.Block(wall, Metal, along, (low + high) / 2 + side * ((high - low) / 2 - 0.14f), width - 0.27f, 0.05f, 0.05f, 0.11f);
            }
            m.Block(wall, White, along, (low + high) / 2, 0.34f, 0.34f, 0.05f, 0.11f);
            m.Block(wall, Metal, along, (low + high) / 2, 0.18f, 0.2f, 0.04f, 0.15f);
        }

        static void PostDoor(Maker m, Wall wall, float along, float width)
        {
            var half = width / 2;
            m.Face(wall, ArtSlot.Door, along - half, along + half, PostSill, 4.3f, 0.06f);
            m.Face(wall, Dark, along - half, along + half, 4.3f, 5.5f, 0.06f);
            foreach (var side in new[] { -1f, 1f }) m.Block(wall, Stone, along + side * (half + 0.2f), (PostSill + 5.5f) / 2, 0.4f, 5.5f - PostSill, 0.46f);
            m.Block(wall, Stone, along, 5.9f, width + 1, 0.8f, 0.5f);
            m.Block(wall, Stone, along, 6.38f, width + 1.1f, 0.16f, 0.58f);
            if (m.Far) return;
            m.Block(wall, Metal, along, 3.05f, 0.05f, 2.5f, 0.04f, 0.07f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Face(wall, Glass, along + side * half / 2 - half * 0.3f, along + side * half / 2 + half * 0.3f, 2.9f, 4.1f, 0.08f);
                m.Block(wall, Metal, along + side * 0.12f, 2.85f, 0.04f, 0.3f, 0.06f, 0.08f);
                for (var i = 0; i < 3; i++) m.Block(wall, Metal, along + side * half * (0.25f + i * 0.25f), 4.9f, 0.04f, 1.2f, 0.04f, 0.07f);
            }
        }

        static void PostPilaster(Maker m, Wall wall, float along)
        {
            m.Block(wall, Stone, along, (PostSill + PostTop) / 2, 0.92f, PostTop - PostSill, 0.4f);
            m.Block(wall, Stone, along, PostSill + 0.25f, 1.06f, 0.5f, 0.5f);
            m.Block(wall, Stone, along, PostTop - 0.08f, 1.04f, 0.16f, 0.52f);
            if (m.Far) return;
            for (var i = 0; i < 4; i++) m.Block(wall, Stone, along - 0.3f + i * 0.2f, (PostSill + 0.5f + 9.8f) / 2, 0.09f, 9.3f - PostSill, 0.06f, 0.37f);
            // A Greek key: a raised frame with a hooked bar at each end.
            foreach (var up in new[] { 9.9f, 10.6f }) m.Block(wall, Stone, along, up, 0.8f, 0.09f, 0.07f, 0.37f);
            foreach (var side in new[] { -1f, 1f })
            {
                m.Block(wall, Stone, along + side * 0.36f, 10.25f, 0.08f, 0.7f, 0.07f, 0.37f);
                m.Block(wall, Stone, along + side * 0.17f, 10.25f, 0.08f, 0.38f, 0.07f, 0.37f);
                m.Block(wall, Stone, along + side * 0.26f, 10.4f, 0.22f, 0.08f, 0.07f, 0.37f);
            }
        }

        static void PostMedallion(Maker m, Wall wall, float along, float up, float radius, bool eagle)
        {
            var around = m.Far ? 8 : 24;
            var centre = wall.P(along, up, 0.4f);
            m.Shape.Lathe(centre, wall.Out, new[] { (0f, radius), (0.16f, radius), (0.16f, radius * 0.82f), (0.07f, radius * 0.78f), (0.07f, 0f) }, around, Stone);
            if (m.Far) return;
            void Relief(float x, float y, float width, float height, float turn) =>
                m.Shape.Box(wall.P(along + x * radius, up + y * radius, 0.5f), V(width * radius, height * radius, 0.07f), 0, Stone, 0, Quaternion.AngleAxis(turn, wall.Out) * wall.Turn);
            if (eagle)
            {
                Relief(0, -0.05f, 0.26f, 0.8f, 0);
                Relief(0, 0.46f, 0.2f, 0.22f, 45);
                foreach (var side in new[] { -1f, 1f })
                    for (var i = 0; i < 3; i++) Relief(side * (0.24f + i * 0.17f), 0.1f + i * 0.1f, 0.14f, 0.72f - i * 0.12f, side * 12);
                Relief(0, -0.52f, 0.62f, 0.14f, 0);
            }
            else
            {
                for (var i = 0; i < 6; i++) Relief(Mathf.Sin(i * Mathf.PI / 3) * 0.36f, Mathf.Cos(i * Mathf.PI / 3) * 0.36f, 0.2f, 0.42f, i * 60);
                Relief(0, 0, 0.26f, 0.26f, 45);
            }
        }

        /// The shield between two seated, draped figures; one holds a boat, the other a book.
        static void PostCrest(Maker m, Wall wall, float middle, float pitch)
        {
            const float back = -0.5f;
            m.Block(wall, Stone, middle, 15.3f, pitch * 3 + 0.6f, 0.6f, 0.75f, back);
            m.Block(wall, Stone, middle, 15.85f, 4.8f, 0.6f, 0.85f, back);
            m.Block(wall, Stone, middle, 16.85f, 2.2f, 1.5f, 0.6f, back, 0.06f);
            m.Block(wall, Stone, middle, 17.65f, 2.4f, 0.16f, 0.72f, back);
            if (!m.Far)
            {
                m.Panel(Stone, wall.Out, wall.P(middle - 0.55f, 17.4f, 0.18f), wall.P(middle + 0.55f, 17.4f, 0.18f), wall.P(middle + 0.52f, 16.6f, 0.18f), wall.P(middle, 16.15f, 0.18f), wall.P(middle - 0.52f, 16.6f, 0.18f));
                for (var i = -3; i <= 3; i++) m.Block(wall, Stone, middle + i * 0.14f, 16.75f, 0.06f, 0.7f, 0.05f, 0.17f);
                m.Block(wall, Stone, middle, 17.22f, 1.04f, 0.08f, 0.06f, 0.17f);
                foreach (var side in new[] { -1f, 1f })
                    foreach (var up in new[] { 16.4f, 16.9f, 17.35f })
                        m.Shape.Lathe(wall.P(middle + side * 0.84f, up, 0.1f), wall.Out, new[] { (0f, 0.2f), (0.1f, 0.18f), (0.1f, 0f) }, 10, Stone);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var at = middle + side * 1.75f;
                var steps = m.Far ? 0 : 1;
                void Part(float along, float up, float proud, float width, float height, float depth, float round = 0.1f) =>
                    m.Shape.Box(wall.P(at + along * side, up, proud), V(width, height, depth), steps == 0 ? 0 : round, Stone, steps, wall.Turn);
                // Lap and legs forward, body upright, head.
                Part(0, 16.4f, 0.15f, 0.7f, 0.42f, 0.75f);
                Part(0.06f, 16.15f, 0.42f, 0.55f, 0.55f, 0.28f);
                Part(-0.08f, 16.95f, -0.04f, 0.56f, 0.9f, 0.42f, 0.18f);
                Part(-0.08f, 17.62f, 0, 0.32f, 0.4f, 0.32f, 0.15f);
                Part(0.24f, 16.95f, 0.2f, 0.16f, 0.5f, 0.2f, 0.06f);
                if (m.Far) continue;
                if (side > 0)
                {
                    // The boat.
                    Part(0.28f, 16.8f, 0.46f, 0.55f, 0.14f, 0.18f, 0.06f);
                    Part(0.28f, 17.05f, 0.46f, 0.04f, 0.4f, 0.04f, 0);
                    Part(0.38f, 17.08f, 0.46f, 0.2f, 0.26f, 0.03f, 0);
                }
                else Part(0.2f, 16.85f, 0.46f, 0.36f, 0.46f, 0.1f, 0.02f);
            }
        }

        /// Nine granite steps to a landing before the three doors, with iron rails and a lantern pedestal each side.
        static void PostSteps(Maker m, Wall wall, float middle, float pitch)
        {
            const float landing = 0.8f, tread = 0.27f, rise = PostSill / 9;
            var width = pitch * 3 + 0.2f;
            for (var i = 0; i < 9; i++)
            {
                var out_ = landing + (9 - i - 1) * tread + tread;
                m.Block(wall, Stone, middle, rise * (i + 0.5f), width - i * 0.002f, rise, out_);
            }
            var foot = landing + 9 * tread;
            foreach (var at in new[] { -0.34f, -0.12f, 0.12f, 0.34f })
            {
                var along = middle + width * at;
                m.Shape.Tube(0.04f, Metal, m.Far ? 4 : 6, wall.P(along, 0, foot), wall.P(along, 0.95f, foot), wall.P(along, PostSill + 0.95f, landing), wall.P(along, PostSill, landing));
            }
            foreach (var side in new[] { -1f, 1f }) PostLanterns(m, wall, middle + side * (width / 2 + 0.75f), 2.1f);
        }

        static void PostLanterns(Maker m, Wall wall, float along, float proud)
        {
            var around = m.Far ? 6 : 20;
            m.Block(wall, Stone, along, 1.1f, 1.5f, 2.2f, 1.5f, proud - 0.75f);
            m.Block(wall, Stone, along, 2.32f, 1.7f, 0.24f, 1.7f, proud - 0.85f);
            m.Block(wall, Stone, along, 2.6f, 1.3f, 0.32f, 1.3f, proud - 0.65f);
            var foot = wall.P(along, 2.76f, proud);
            m.Shape.Lathe(foot, Vector3.up, new[] { (0f, 0.68f), (0.18f, 0.5f), (1.65f, 0.5f), (1.65f, 0f) }, around, Stone);
            var top = foot + Vector3.up * 1.65f;
            m.Shape.Lathe(top, Vector3.up, new[] { (0f, 0.54f), (0.14f, 0.54f), (0.14f, 0.12f), (1.05f, 0.1f), (1.05f, 0f) }, around, Metal);
            var lanterns = m.Far ? 4 : 6;
            for (var i = 0; i <= lanterns; i++)
            {
                // Six round the rim and one above them in the middle.
                var turn = Quaternion.AngleAxis(i * 360f / lanterns + 30, Vector3.up);
                var at = i < lanterns ? top + turn * V(0.58f, 0.15f, 0) : top + Vector3.up * 0.75f;
                m.Shape.Lathe(at, Vector3.up, new[] { (0f, 0f), (0f, 0.17f), (0.12f, 0.2f), (0.12f, 0.16f) }, 6, Metal);
                m.Shape.Lathe(at, Vector3.up, new[] { (0.12f, 0.16f), (0.55f, 0.17f) }, 6, Lens);
                m.Shape.Lathe(at, Vector3.up, new[] { (0.55f, 0.22f), (0.64f, 0.22f), (0.75f, 0f) }, 6, Metal);
                if (i < lanterns) m.Shape.Tube(0.035f, Metal, 4, top + Vector3.up * 0.2f, at);
            }
            if (m.Far) return;
            m.Shape.Lathe(wall.P(along, 1.15f, proud + 0.75f), wall.Out, new[] { (0f, 0.46f), (0.07f, 0.46f), (0.07f, 0.34f), (0.03f, 0.32f), (0.03f, 0.12f), (0.08f, 0.1f), (0.08f, 0f) }, 24, Stone);
            for (var i = 0; i < 14; i++)
            {
                var turn = Quaternion.AngleAxis(i * 360f / 14, Vector3.up);
                var out_ = turn * Vector3.forward;
                var star = foot + Vector3.up * 1.38f + out_ * 0.52f;
                foreach (var twist in new[] { 0f, 45 })
                    m.Shape.Box(star, V(0.11f, 0.11f, 0.03f), 0, Metal, 0, turn * Quaternion.AngleAxis(twist, Vector3.forward));
                m.Shape.Box(foot + Vector3.up * 0.75f + Quaternion.AngleAxis(13, Vector3.up) * out_ * 0.5f, V(0.08f, 0.9f, 0.04f), 0, Stone, 0, turn * Quaternion.AngleAxis(13, Vector3.up));
            }
        }

        static void PostFlag(Maker m, Wall wall, float along)
        {
            const float proud = 2.6f;
            m.Shape.Tube(0.08f, White, m.Far ? 4 : 8, wall.P(along, 0, proud), wall.P(along, 19, proud));
            // The flag hangs from the pole toward the middle of the front.
            for (var stripe = 0; stripe < 7; stripe++) m.Block(wall, stripe % 2 == 0 ? Red : Sash, along - 1.05f, 18.8f - stripe * 0.18f, 1.9f, 0.18f, 0.03f, proud);
            m.Block(wall, Accent, along - 0.52f, 18.62f, 0.86f, 0.54f, 0.05f, proud - 0.01f);
            m.Shape.Box(wall.P(along, 19.1f, proud), V(0.22f, 0.22f, 0.22f), 0.1f, Gilt, m.Far ? 0 : 1);
        }

        /// The ramp along the right of the front, up from the sidewalk to the foot of the steps.
        static void PostRamp(Maker m, Wall wall, float from, float to)
        {
            const float inner = 0.4f, outer = 1.8f;
            m.Panel(Stone, Vector3.up, wall.P(from, 0.05f, inner), wall.P(to, PostSill, inner), wall.P(to, PostSill, outer), wall.P(from, 0.05f, outer));
            m.Panel(Stone, wall.Out, wall.P(from, 0, outer), wall.P(to, 0, outer), wall.P(to, PostSill + 0.12f, outer), wall.P(from, 0.17f, outer));
            var step = m.Far ? (to - from) / 2 : 0.9f;
            for (var along = from; along <= to + 0.01f; along += step)
            {
                var up = Mathf.Lerp(0.15f, PostSill + 0.1f, (along - from) / (to - from));
                m.Shape.Box(wall.P(along, up + 0.5f, outer - 0.1f), V(0.09f, 1, 0.09f), 0, Metal, 0, wall.Turn);
            }
            foreach (var over in new[] { 0.55f, 1 })
                m.Shape.Tube(0.04f, Metal, m.Far ? 4 : 6, wall.P(from, 0.15f + over, outer - 0.1f), wall.P(to, PostSill + 0.1f + over, outer - 0.1f));
        }

        /// The one-storey workroom wing: grilled basement windows, a belt course, a row of windows and a plain
        /// cornice. The back has the truck dock instead.
        static void PostWorkroom(Maker m, Wall wall, bool dock)
        {
            m.Face(wall, Stone, 0, wall.Length, 0, PostRear + 0.5f);
            m.Band(wall, Stone, 2.5f, 0.28f, 0.3f);
            m.Band(wall, Stone, PostRear - 0.4f, 0.3f, 0.4f);
            m.Band(wall, Stone, PostRear + 0.4f, 0.24f, 0.2f);
            var bays = dock ? Mathf.RoundToInt(wall.Length / 4) : 8;
            var pitch = wall.Length / bays;
            for (var i = 0; i < bays; i++)
            {
                var along = pitch * (i + 0.5f);
                m.Window(wall, along, 3.4f, pitch * 0.58f, 3.4f, Stone);
                if (dock) continue;
                m.Face(wall, Dark, along - pitch * 0.29f, along + pitch * 0.29f, 0.5f, 1.6f, 0.03f);
                if (m.Far) continue;
                for (var bar = -2; bar <= 2; bar++) m.Block(wall, Metal, along + bar * pitch * 0.12f, 1.05f, 0.05f, 1.1f, 0.05f, 0.05f);
            }
            if (!dock) return;
            m.Block(wall, Stone, wall.Length / 2, 0.55f, wall.Length - 2, 1.1f, 1.6f);
            m.Block(wall, Metal, wall.Length / 2, 3.15f, wall.Length - 1.4f, 0.22f, 2.2f);
            for (var i = 0; i < bays; i++)
            {
                var along = pitch * (i + 0.5f);
                m.Face(wall, Dark, along - 1.3f, along + 1.3f, 1.1f, 3, 0.04f);
                if (!m.Far) m.Shape.Tube(0.06f, Metal, 6, wall.P(pitch * i + 1.1f, 1.1f, 1.4f), wall.P(pitch * i + 1.1f, 3.1f, 1.9f));
            }
        }

        /// The long raised monitor over the workroom, and the plant on both roofs.
        static void PostRoof(Maker m, Wall front, Vector3 v0, Vector3 v1, Vector3 back0, Vector3 back1)
        {
            // Across runs from the right side of the front to the left; deep from the public block to the rear.
            Vector3 On(float across, float deep, float up) => Vector3.Lerp(Vector3.Lerp(back0, back1, across), Vector3.Lerp(v1, v0, across), deep) + Vector3.up * up;
            void Box(float across, float deep, float up, Vector3 size, ArtSlot slot) =>
                m.Shape.Box(On(across, deep, up), size, 0, slot, 0, front.Turn);

            foreach (var (near, far) in new[] { (0.22f, 0.42f), (0.5f, 0.7f) })
            {
                const float low = PostRear + 0.9f, ridge = PostRear + 1.8f;
                var mid = (near + far) / 2;
                m.Panel(Slate, Vector3.up + front.Out * 0.4f, On(0.14f, near, low), On(0.86f, near, low), On(0.86f, mid, ridge), On(0.14f, mid, ridge));
                m.Panel(Slate, Vector3.up - front.Out * 0.4f, On(0.14f, far, low), On(0.86f, far, low), On(0.86f, mid, ridge), On(0.14f, mid, ridge));
                foreach (var (deep, out_) in new[] { (near, front.Out), (far, -front.Out) })
                    m.Panel(Glass, out_, On(0.14f, deep, PostRear), On(0.86f, deep, PostRear), On(0.86f, deep, low), On(0.14f, deep, low));
                foreach (var (across, out_) in new[] { (0.14f, -front.Along), (0.86f, front.Along) })
                    m.Panel(Slate, out_, On(across, near, PostRear), On(across, near, low), On(across, mid, ridge), On(across, far, low), On(across, far, PostRear));
            }
            Box(0.55f, 0.84f, PostRear + 0.9f, V(5, 1.8f, 3), Paint);
            foreach (var (across, deep) in new[] { (0.1f, 0.15f), (0.08f, 0.35f), (0.9f, 0.2f), (0.18f, 0.08f), (0.92f, 0.7f) })
                Box(across, deep, PostRear + 0.55f, V(1.6f, 1.1f, 1.4f), Paint);
            foreach (var across in new[] { 0.2f, 0.7f })
                m.Shape.Box(front.P(front.Length * across, 14.9f, -4), V(2.4f, 1, 1.6f), 0, Paint, 0, front.Turn);
        }
    }
}
