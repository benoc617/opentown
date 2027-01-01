using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// Slot and Style are saved as numbers: add at the end.
    public enum Slot { Hat, Top, Bottom, Shoes }
    public enum Style { Cap, Beanie, SunHat, TShirt, LongSleeve, Jacket, Dress, Pants, Shorts, Skirt, Sneakers, Boots }
    public enum Pose { Stand, Walk, Sit, Ride, Climb, Tumble, Down }

    /// A set of clothes saved in the wardrobe to put on in one go.
    [Serializable]
    public class Outfit
    {
        public List<Garment> Garments = new();
    }

    /// One piece of clothing: a style in one of the cloth colours.
    [Serializable]
    public struct Garment
    {
        public Style Style;
        public int Color;

        public Garment(Style style, int color) => (Style, Color) = (style, color);

        public Slot Slot => Style <= Style.SunHat ? Slot.Hat : Style <= Style.Dress ? Slot.Top : Style <= Style.Skirt ? Slot.Bottom : Slot.Shoes;
        public string Name => $"{Looks.ClothNames[Color]} {Looks.StyleNames[(int)Style]}";
        public int Price => Looks.Prices[(int)Style];
    }

    /// How a character's body looks. Each number indexes one of the ranges in Looks.
    [Serializable]
    public class Appearance
    {
        public string Name = "Newcomer";
        public int Height = 2, Build = 2, Skin, Hair, Eyes;
        /// Which hairstyle, as an entry in Looks.Cuts.
        public int Cut;
    }

    /// The ranges an appearance and a garment choose from, and rules for getting dressed.
    public static class Looks
    {
        public static readonly float[] Heights = { 0.92f, 0.96f, 1, 1.04f, 1.08f }, Builds = { 0.88f, 0.94f, 1, 1.07f, 1.14f };
        public static readonly Color[] Skins =
        {
            new(0.98f, 0.85f, 0.73f), new(0.94f, 0.76f, 0.6f), new(0.84f, 0.63f, 0.45f),
            new(0.68f, 0.48f, 0.33f), new(0.5f, 0.34f, 0.23f), new(0.34f, 0.23f, 0.16f),
        };
        public static readonly Color[] Hairs =
        {
            new(0.1f, 0.08f, 0.07f), new(0.32f, 0.2f, 0.11f), new(0.62f, 0.42f, 0.2f),
            new(0.9f, 0.78f, 0.45f), new(0.7f, 0.25f, 0.12f), new(0.75f, 0.75f, 0.77f),
        };
        public static readonly Color[] Eyes = { new(0.3f, 0.2f, 0.12f), new(0.25f, 0.45f, 0.8f), new(0.3f, 0.6f, 0.35f), new(0.45f, 0.45f, 0.5f), new(0.55f, 0.4f, 0.15f) };
        public static readonly Color[] Cloth =
        {
            new(0.66f, 0.13f, 0.14f), new(0.17f, 0.32f, 0.6f), new(0.2f, 0.45f, 0.28f), new(0.87f, 0.68f, 0.18f),
            new(0.11f, 0.11f, 0.13f), new(0.9f, 0.89f, 0.86f), new(0.84f, 0.5f, 0.6f), new(0.45f, 0.29f, 0.62f),
        };
        public static readonly string[] Cuts = { "Short", "Bald", "Long", "Ponytail", "Bun", "Spiky", "Bob", "Curly" };
        public static readonly string[] ClothNames = { "Red", "Blue", "Green", "Yellow", "Black", "White", "Pink", "Purple" };
        public static readonly string[] StyleNames = { "cap", "beanie", "sun hat", "T-shirt", "long-sleeved shirt", "jacket", "dress", "pants", "shorts", "skirt", "sneakers", "boots" };
        public static readonly int[] Prices = { 20, 15, 25, 15, 25, 60, 50, 30, 20, 25, 35, 55 };

        /// Brings an appearance and clothes that came from a file or another device back inside the ranges.
        public static void Check(Appearance look, List<Garment> garments)
        {
            look.Name = (look.Name ?? "").Length > Player.NameLength ? look.Name[..Player.NameLength] : look.Name ?? "";
            (look.Height, look.Build) = (Mathf.Clamp(look.Height, 0, Heights.Length - 1), Mathf.Clamp(look.Build, 0, Builds.Length - 1));
            (look.Skin, look.Hair, look.Eyes) = (Mathf.Clamp(look.Skin, 0, Skins.Length - 1), Mathf.Clamp(look.Hair, 0, Hairs.Length - 1), Mathf.Clamp(look.Eyes, 0, Eyes.Length - 1));
            look.Cut = Mathf.Clamp(look.Cut, 0, Cuts.Length - 1);
            garments.RemoveAll(garment => !System.Enum.IsDefined(typeof(Style), garment.Style) || garment.Color < 0 || garment.Color >= Cloth.Length);
        }

        /// The plain clothes every new character owns: a T-shirt in their own colour, dark pants and white sneakers.
        public static List<Garment> Starter(int shirt) => new() { new(Style.TShirt, shirt), new(Style.Pants, 4), new(Style.Sneakers, 5) };

        public static Appearance RandomLook(int seed)
        {
            var dice = new System.Random(seed);
            var look = new Appearance { Height = dice.Next(5), Build = dice.Next(5), Skin = dice.Next(Skins.Length), Hair = dice.Next(Hairs.Length), Eyes = dice.Next(Eyes.Length) };
            look.Cut = dice.Next(Cuts.Length);
            return look;
        }

        /// Something on top and bottom (or a dress), usually shoes, sometimes a hat.
        public static List<Garment> RandomOutfit(int seed)
        {
            var dice = new System.Random(seed * 31 + 7);
            Garment Any(params Style[] styles) => new(styles[dice.Next(styles.Length)], dice.Next(Cloth.Length));
            var outfit = new List<Garment>();
            if (dice.Next(5) == 0) outfit.Add(Any(Style.Dress));
            else
            {
                outfit.Add(Any(Style.TShirt, Style.LongSleeve, Style.Jacket));
                outfit.Add(Any(Style.Pants, Style.Pants, Style.Shorts, Style.Skirt));
            }
            if (dice.Next(8) != 0) outfit.Add(Any(Style.Sneakers, Style.Boots));
            if (dice.Next(3) == 0) outfit.Add(Any(Style.Cap, Style.Beanie, Style.SunHat));
            return outfit;
        }

        /// Puts a garment on, taking off whatever it replaces. A dress covers top and bottom, so changing
        /// out of one pulls the missing half from what the character owns.
        public static void Wear(List<Garment> worn, Garment garment, List<Garment> owned)
        {
            var dress = garment.Style == Style.Dress;
            var wasDress = garment.Slot is Slot.Top or Slot.Bottom && worn.Exists(g => g.Style == Style.Dress);
            worn.RemoveAll(g => g.Slot == garment.Slot || (dress && g.Slot == Slot.Bottom) || (wasDress && g.Style == Style.Dress));
            worn.Add(garment);
            if (!wasDress || dress) return;
            var other = owned.FindIndex(g => g.Style != Style.Dress && g.Slot == (garment.Slot == Slot.Top ? Slot.Bottom : Slot.Top));
            if (other >= 0) worn.Add(owned[other]);
        }
    }

    /// A jointed figure: a skinned body over a simple skeleton, with a head, hair and a hat, each with a plainer
    /// version for distance. The meshes (`FigureMesh`) are shared by everyone who looks alike.
    public class Figure
    {
        public Transform Root { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }

        /// How much of the screen's height a figure must fill to be drawn in detail: about seventeen metres off.
        const float DetailedAbove = 0.09f;

        /// One part of the figure as drawn near and far.
        class Piece
        {
            public Renderer Near, Far;

            public void Wear(bool far, FigureMesh.Made? made, Func<FigureMesh.Paint, Material> paint)
            {
                var renderer = far ? Far : Near;
                renderer.enabled = made != null;
                // A renderer with an empty place for a material looks like one that has lost its own.
                if (made == null) renderer.sharedMaterials = Array.Empty<Material>();
                if (made is not { } part) return;
                if (renderer is SkinnedMeshRenderer skinned) skinned.sharedMesh = part.Mesh;
                else renderer.GetComponent<MeshFilter>().sharedMesh = part.Mesh;
                renderer.sharedMaterials = part.Paints.Select(paint).ToArray();
            }
        }

        readonly Transform[] joints = new Transform[FigureMesh.Joints.Length];
        readonly Piece body = new(), head = new(), hair = new(), hat = new();
        Renderer eyes;
        Appearance look;
        readonly List<Garment> worn = new();
        /// `phase` sets this figure's idling and blinking apart from its neighbours'.
        float stride, gait, phase;
        bool tinted;
        static MaterialPropertyBlock block;

        /// Footfalls so far: it goes up by one each time a foot comes down.
        public int Steps => Mathf.FloorToInt(stride + 0.5f);

        public static Figure Create(Transform parent, Appearance look, List<Garment> worn)
        {
            var figure = new Figure { Root = Build.Group(parent, "Model", parent.gameObject.layer), look = look };
            figure.phase = (float)new System.Random(figure.Root.GetHashCode()).NextDouble() * 20;
            figure.worn.AddRange(worn);
            figure.Assemble();
            figure.Refresh();
            figure.Animate(Pose.Stand, 0);
            return figure;
        }

        Transform Joint(FigureMesh.Bone bone) => joints[(int)bone];

        T Drawn<T>(Transform parent, string name) where T : Renderer
        {
            var part = Build.Group(parent, name, Root.gameObject.layer).gameObject;
            if (typeof(T) != typeof(SkinnedMeshRenderer)) part.AddComponent<MeshFilter>();
            return part.AddComponent<T>();
        }

        void Assemble()
        {
            // The body comes first: whoever asks for "the figure's renderer" gets the one round its middle.
            var (near, far) = (Drawn<SkinnedMeshRenderer>(Root, "Body"), Drawn<SkinnedMeshRenderer>(Root, "Body far"));
            for (var i = 0; i < joints.Length; i++)
            {
                var (parent, at) = FigureMesh.Joints[i];
                joints[i] = Build.Group(parent < 0 ? Root : joints[parent], ((FigureMesh.Bone)i).ToString(), Root.gameObject.layer);
                joints[i].localPosition = at;
            }
            (LeftHand, RightHand) = (Joint(FigureMesh.Bone.LeftHand), Joint(FigureMesh.Bone.RightHand));

            foreach (var skinned in new[] { near, far })
            {
                skinned.bones = joints;
                skinned.rootBone = Joint(FigureMesh.Bone.Hips);
                // Generous, so that no pose takes a limb outside them.
                skinned.localBounds = new Bounds(Vector3.down * 0.1f, new Vector3(2, 2.6f, 2));
            }
            (body.Near, body.Far) = (near, far);
            var on = Joint(FigureMesh.Bone.Head);
            foreach (var (piece, name) in new[] { (head, "Head"), (hair, "Hair"), (hat, "Hat") })
                (piece.Near, piece.Far) = (Drawn<MeshRenderer>(on, name), Drawn<MeshRenderer>(on, name + " far"));
            eyes = Drawn<MeshRenderer>(on, "Eyes");
            eyes.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var group = Root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(DetailedAbove, new[] { body.Near, head.Near, hair.Near, hat.Near, eyes }),
                new LOD(0, new[] { body.Far, head.Far, hair.Far, hat.Far }),
            });
            (group.localReferencePoint, group.size) = (Vector3.up * 0.9f, 1.9f);
        }

        /// Sets body proportions and the colours of skin, hair and eyes.
        public void Apply(Appearance appearance)
        {
            look = appearance;
            Refresh();
        }

        /// Puts on exactly these garments. Bare feet take the skin's colour.
        public void Dress(List<Garment> garments)
        {
            worn.Clear();
            worn.AddRange(garments);
            Refresh();
        }

        void Refresh()
        {
            var (build, height) = (Looks.Builds[look.Build], Looks.Heights[look.Height]);
            Root.localScale = new Vector3(build, height, build);
            // A heavier build widens a head far less than a body.
            var narrow = Mathf.Pow(build, -0.6f);
            // A touch larger than life, so that a face can still be read across a street.
            Joint(FigureMesh.Bone.Head).localScale = new Vector3(1.07f * narrow, 1.06f, 1.07f * narrow);

            Garment? On(Slot slot) => worn.Where(g => g.Slot == slot).Select(g => (Garment?)g).LastOrDefault();
            var (top, bottom, shoes, cap) = (On(Slot.Top), On(Slot.Bottom), On(Slot.Shoes), On(Slot.Hat));
            if (top?.Style == Style.Dress) bottom = null;
            // Small differences in how clothes are worn, drawn from the appearance so every device agrees.
            var trim = (look.Hair + look.Eyes + look.Height) & 3;
            var paint = Materials(top, bottom, shoes, cap);

            foreach (var far in new[] { false, true })
            {
                body.Wear(far, FigureMesh.Body(top?.Style, bottom?.Style, shoes?.Style, trim, far), paint);
                head.Wear(far, FigureMesh.Head(far), paint);
                hair.Wear(far, FigureMesh.Hair(look.Cut, cap != null, far), paint);
                hat.Wear(far, cap is { } on ? FigureMesh.Hat(on.Style, far) : null, paint);
            }
            var made = FigureMesh.Eyes();
            eyes.GetComponent<MeshFilter>().sharedMesh = made.Mesh;
            eyes.sharedMaterials = made.Paints.Select(paint).ToArray();
            // A redressed figure has new materials, which a tint laid on the old ones would hide.
            if (tinted) Tint(Color.clear, 0);
        }

        Func<FigureMesh.Paint, Material> Materials(Garment? top, Garment? bottom, Garment? shoes, Garment? cap)
        {
            Color Cloth(Garment? garment, Color otherwise) => garment is { } g ? Looks.Cloth[g.Color] : otherwise;
            var skin = Looks.Skins[look.Skin];
            var tresses = Looks.Hairs[look.Hair];
            var shirt = Cloth(top, skin);
            var boots = shoes?.Style == Style.Boots;
            var footwear = Cloth(shoes, skin);
            var crown = Cloth(cap, Color.black);
            return part => part switch
            {
                FigureMesh.Paint.Skin => Build.Paint(skin),
                FigureMesh.Paint.Top => Build.Paint(shirt, Finish.Matte),
                FigureMesh.Paint.Trim => Build.Paint(Color.Lerp(shirt, Color.black, top?.Style == Style.Jacket ? 0.4f : 0.18f), Finish.Matte),
                FigureMesh.Paint.Inner => Build.Paint(new Color(0.82f, 0.81f, 0.78f), Finish.Matte),
                FigureMesh.Paint.Bottom => Build.Paint(Cloth(bottom, new Color(0.22f, 0.23f, 0.27f)), Finish.Matte),
                FigureMesh.Paint.Belt => Build.Paint(new Color(0.15f, 0.1f, 0.06f), Finish.Satin),
                FigureMesh.Paint.Shoe => Build.Paint(footwear, Finish.Satin),
                // White soles under white sneakers would lose the line between them.
                FigureMesh.Paint.Sole => Build.Paint(boots ? new Color(0.09f, 0.08f, 0.07f) : shoes?.Color == 5 ? new Color(0.5f, 0.5f, 0.52f) : new Color(0.8f, 0.79f, 0.76f), Finish.Rubber),
                FigureMesh.Paint.Hair => Build.Paint(tresses),
                FigureMesh.Paint.Brow => Build.Paint(Color.Lerp(tresses, Color.black, 0.3f), Finish.Matte),
                FigureMesh.Paint.Lips => Build.Paint(Color.Lerp(skin, new Color(0.6f, 0.22f, 0.22f), 0.35f), Finish.Satin),
                FigureMesh.Paint.White => Build.Paint(new Color(0.86f, 0.85f, 0.83f), Finish.Satin),
                FigureMesh.Paint.Iris => Build.Paint(Looks.Eyes[look.Eyes], Finish.Satin),
                FigureMesh.Paint.Pupil => Build.Paint(new Color(0.03f, 0.02f, 0.02f), Finish.Satin),
                FigureMesh.Paint.Hat => Build.Paint(crown, Finish.Matte),
                _ => Build.Paint(Color.Lerp(crown, Color.black, 0.35f), Finish.Matte),
            };
        }

        /// Shifts the whole figure's colours toward another; an amount of 0 restores them.
        public void Tint(Color toward, float amount)
        {
            tinted = amount > 0;
            block ??= new MaterialPropertyBlock();
            foreach (var renderer in new[] { body.Near, body.Far, head.Near, head.Far, hair.Near, hair.Far, hat.Near, hat.Far, eyes })
            {
                var materials = renderer.sharedMaterials;
                for (var slot = 0; slot < materials.Length; slot++)
                {
                    if (materials[slot] == null) continue;
                    block.SetColor("_BaseColor", Color.Lerp(materials[slot].color, toward, amount));
                    renderer.SetPropertyBlock(amount > 0 ? block : null, slot);
                }
            }
        }

        /// Moves the limbs for this frame. Speed, in metres a second, sets how fast and how far a walk swings.
        public void Animate(Pose pose, float speed, (int hand, float through)? strike = null)
        {
            // A runner's stride is longer, so the legs don't turn over in step with the ground covered.
            stride += Mathf.Max(speed * Mathf.Lerp(1.6f, 0.85f, Mathf.InverseLerp(2, 6, speed)), pose == Pose.Climb ? 4.8f : 0) * Time.deltaTime;
            gait = Mathf.MoveTowards(gait, pose == Pose.Walk ? Mathf.Clamp01(speed / 2) : 0, 6 * Time.deltaTime);
            var run = Mathf.InverseLerp(3, 5.5f, speed) * gait;
            var cycle = stride * Mathf.PI;
            var clock = Time.time + phase;
            var standing = pose == Pose.Stand ? 1 - gait : 0;
            var breath = Mathf.Sin(clock * 1.7f) * standing;
            var sway = Mathf.Sin(clock * 0.43f) * standing;

            var upright = pose is Pose.Stand or Pose.Walk;
            var turn = upright ? Mathf.Sin(cycle) * gait : 0;
            var lean = upright ? 3 * gait + 8 * run + 0.9f * breath : 0;
            var hips = Joint(FigureMesh.Bone.Hips);
            hips.localPosition = FigureMesh.Joints[0].at + new Vector3(0.012f * sway, upright ? (Mathf.Abs(Mathf.Cos(cycle)) - 0.8f) * (0.03f * gait + 0.03f * run) : 0, 0);
            hips.localRotation = Quaternion.Euler(0, -5 * turn, 0);
            Joint(FigureMesh.Bone.Torso).localRotation = Quaternion.Euler(lean, 11 * turn, 1.2f * sway);
            // The head stays level and looks ahead while the body under it works.
            Joint(FigureMesh.Bone.Head).localRotation = Quaternion.Euler(-lean * 0.7f, -6 * turn + 7 * Mathf.Sin(clock * 0.29f) * Mathf.Sin(clock * 0.11f) * standing,
                pose == Pose.Down ? 18 : -1.2f * sway);

            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? 1 : -1;
                var (swing, forward) = (Mathf.Sin(cycle) * side, Mathf.Cos(cycle) * side);
                // Thigh, knee, shoulder and elbow bend about X; the last number spreads the arm out sideways.
                var (thigh, knee, shoulder, elbow, spread) = pose switch
                {
                    Pose.Sit => (-88f, 88f, -30f, -30f, 4f),
                    Pose.Ride => (-62f, 74f, -58f, -12f, 6f),
                    Pose.Climb => (-45 - 30 * swing, 70 + 25 * swing, -140 + 30 * swing, -40f, 8f),
                    Pose.Tumble => (-25f * side, 35f, -70f, -30f, 70f),
                    Pose.Down => (-6f, 6f, 0f, -8f, 38f),
                    _ => (
                        -(27 + 15 * run) * swing * gait - 5 * run - lean * 0.2f,
                        // The knee folds while its leg comes through, and stays nearly straight while it bears weight.
                        3 + Mathf.Max(0, forward) * (48 * gait + 45 * run) + 8 * gait,
                        (24 + 20 * run) * swing * gait,
                        -9 - Mathf.Max(0, -swing) * 16 * gait - 70 * run,
                        4.5f + 0.8f * breath),
                };
                Transform Own(FigureMesh.Bone left) => Joint(left + i * (FigureMesh.Bone.RightShoulder - FigureMesh.Bone.LeftShoulder));
                Own(FigureMesh.Bone.LeftHip).localRotation = Quaternion.Euler(thigh, 0, 0);
                Own(FigureMesh.Bone.LeftKnee).localRotation = Quaternion.Euler(knee, 0, 0);
                // Soles stay level with the ground, the toe lifting to land and pointing to push off.
                var ankle = pose is Pose.Down or Pose.Tumble ? 15 : Mathf.Clamp(-thigh - knee + (upright ? (swing > 0 ? -12 : -16) * swing * gait : 0), -35, 40);
                Own(FigureMesh.Bone.LeftFoot).localRotation = Quaternion.Euler(ankle, 0, 0);
                var out_ = (i == 0 ? -1 : 1) * spread;
                var arm = Own(FigureMesh.Bone.LeftShoulder);
                arm.localRotation = Quaternion.Euler(shoulder, 0, out_);
                // A swing or a throw: that arm comes from over the shoulder down to the front.
                if (strike is { } blow && blow.hand == i) arm.localRotation = Quaternion.Euler(Mathf.Lerp(-170, 10, blow.through), 0, 0);
                Own(FigureMesh.Bone.LeftElbow).localRotation = Quaternion.Euler(elbow, 0, 0);
            }

            // A blink now and then; someone knocked out keeps their eyes shut.
            eyes.enabled = pose != Pose.Down && clock % (3.2f + phase % 2) > 0.13f;
        }
    }
}
