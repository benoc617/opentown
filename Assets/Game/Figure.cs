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

    /// A jointed toy figure: shaped body parts on a simple skeleton, dressed with covers over those parts
    /// and extra pieces for skirts and hats.
    public class Figure
    {
        public Transform Root { get; private set; }
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }

        Transform torso, head;
        readonly Transform[] shoulders = new Transform[2], elbows = new Transform[2], hips = new Transform[2], knees = new Transform[2];
        readonly List<Renderer> skin = new(), hair = new(), irises = new(), feet = new(), faces = new();
        /// Covers that turn on for a garment: a slightly larger copy of the body part underneath.
        readonly Dictionary<string, List<GameObject>> covers = new();
        readonly List<GameObject>[] cuts = System.Linq.Enumerable.Range(0, Looks.Cuts.Length).Select(_ => new List<GameObject>()).ToArray();
        float stride;

        /// Footfalls so far: it goes up by one each time a foot comes down.
        public int Steps => Mathf.FloorToInt(stride);

        static readonly (float y, float r)[] torsoShape =
        {
            (-0.02f, 0.1f), (0.02f, 0.172f), (0.1f, 0.178f), (0.19f, 0.162f), (0.27f, 0.17f), (0.36f, 0.2f), (0.43f, 0.215f), (0.48f, 0.208f), (0.515f, 0.175f), (0.54f, 0.11f), (0.56f, 0.06f), (0.565f, 0.02f),
        };
        static readonly (float y, float r)[] headShape = { (0, 0.05f), (0.04f, 0.13f), (0.13f, 0.18f), (0.24f, 0.195f), (0.34f, 0.15f), (0.39f, 0.07f), (0.4f, 0.01f) };
        static readonly (float y, float r)[] hairShape = { (0.275f, 0.193f), (0.31f, 0.187f), (0.36f, 0.157f), (0.405f, 0.08f), (0.42f, 0.01f) };
        static readonly (float y, float r)[] domeShape = { (0.27f, 0.215f), (0.35f, 0.19f), (0.42f, 0.11f), (0.45f, 0.01f) };

        /// A limb segment hanging down from its joint, thicker at the top.
        // Its ends are rounded and reach past the joints, so a bent limb shows no gap.
        static (float y, float r)[] Limb(float length, float top, float bottom) => new[]
        {
            (top * 0.62f, 0.004f), (top * 0.5f, top * 0.55f), (top * 0.22f, top * 0.92f), (-0.03f, top), (-length * 0.35f, top * 0.96f), (-length * 0.65f, (top + bottom) / 2),
            (-length + 0.02f, bottom * 1.02f), (-length - bottom * 0.35f, bottom * 0.82f), (-length - bottom * 0.62f, 0.004f),
        };

        public static Figure Create(Transform parent, Appearance look, List<Garment> worn)
        {
            var figure = new Figure { Root = Build.Group(parent, "Model", parent.gameObject.layer) };
            figure.Assemble();
            figure.Apply(look);
            figure.Dress(worn);
            return figure;
        }

        Transform Joint(Transform parent, string name, float x, float y, float z)
        {
            var joint = Build.Group(parent, name, Root.gameObject.layer);
            joint.localPosition = new Vector3(x, y, z);
            return joint;
        }

        /// A body part and, hidden until some garment wants it, a cover in the same shape.
        void Part(Transform joint, string name, (float y, float r)[] shape, float depth, List<Renderer> group, params string[] coverNames)
        {
            var mesh = Build.Lathe(name, shape, depth);
            if (group != null) group.Add(Build.Shape(joint, mesh, Color.white).GetComponent<Renderer>());
            foreach (var coverName in coverNames)
            {
                var cover = Build.Shape(joint, mesh, Color.white);
                cover.transform.localScale = new Vector3(1.12f, 1.015f, 1.12f);
                cover.SetActive(false);
                if (!covers.TryGetValue(coverName, out var list)) covers[coverName] = list = new List<GameObject>();
                list.Add(cover);
            }
        }

        void Extra(Transform joint, string coverName, GameObject piece)
        {
            piece.transform.SetParent(joint, false);
            piece.SetActive(false);
            if (!covers.TryGetValue(coverName, out var list)) covers[coverName] = list = new List<GameObject>();
            list.Add(piece);
        }

        const float HeadScale = 0.76f;

        /// One of the authored parts under a joint; with no materials given, the caller dresses it.
        static Renderer[] Placed(Transform joint, string name, bool unshaded = false, params Material[] materials)
        {
            var model = Props.Model(name);
            var plain = materials.Length > 0 ? materials : new[] { Build.Paint(Color.white), Build.Paint(Color.white) };
            var slot = 0;
            var placed = model.Place(joint, _ => plain[slot++ % plain.Length]).GetComponentsInChildren<Renderer>(true);
            if (unshaded)
                foreach (var part in placed) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return placed;
        }

        void Assemble()
        {
            var pelvis = Joint(Root, "Hips", 0, 0.93f, 0);
            torso = Joint(pelvis, "Torso", 0, 0, 0);
            Part(torso, "torso", torsoShape, 0.62f, skin, "torso");
            Part(pelvis, "seat", new[] { (-0.1f, 0.05f), (-0.06f, 0.17f), (0.06f, 0.185f), (0.1f, 0.17f) }, 0.66f, null, "seat");

            // A head is about a seventh of a person; everything on it shrinks with it.
            head = Joint(torso, "Head", 0, 0.585f, 0);
            head.localScale = Vector3.one * HeadScale;
            skin.AddRange(Placed(head, "Head"));
            // Brows take the hair's colour and lips the skin's, a little redder.
            faces.AddRange(Placed(head, "Face", unshaded: true));
            Placed(head, "Eyes", unshaded: true, Build.Paint(new Color(0.88f, 0.87f, 0.85f), Finish.Satin));
            irises.AddRange(Placed(head, "Irises", unshaded: true));
            // Every hairstyle's pieces are built once; Apply shows the ones the chosen style uses. The cap and the
            // back of the head are shared by all but the bald, spiky and curly ones.
            void Lock(GameObject piece, params int[] styles)
            {
                hair.Add(piece.GetComponent<Renderer>());
                foreach (var style in styles) cuts[style].Add(piece);
            }
            GameObject Tuft(float x, float y, float z, float sx, float sy, float sz) =>
                Build.Part(head, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(sx, sy, sz), Color.white);
            Lock(Build.Shape(head, Build.Lathe("hair", hairShape, 1), Color.white), 0, 2, 3, 4, 5, 6);
            Lock(Tuft(0, 0.27f, -0.1f, 0.39f, 0.27f, 0.24f), 0, 2, 3, 4, 6);
            Lock(Tuft(0, 0.05f, -0.15f, 0.4f, 0.6f, 0.2f), 2);
            foreach (var side in new[] { -1, 1 }) Lock(Tuft(side * 0.17f, 0.12f, -0.03f, 0.1f, 0.42f, 0.26f), 2, 6);
            Lock(Tuft(0, 0.1f, -0.26f, 0.11f, 0.4f, 0.11f), 3);
            Lock(Tuft(0, 0.29f, -0.22f, 0.13f, 0.13f, 0.13f), 3);
            Lock(Tuft(0, 0.41f, -0.1f, 0.19f, 0.17f, 0.19f), 4);
            for (var spike = 0; spike < 5; spike++) Lock(Tuft(0, 0.43f - Mathf.Abs(spike - 2) * 0.012f, -0.14f + spike * 0.07f, 0.07f, 0.2f, 0.09f), 5);
            Lock(Tuft(0, 0.13f, -0.13f, 0.4f, 0.34f, 0.2f), 6);
            Lock(Tuft(0, 0.33f, -0.06f, 0.52f, 0.42f, 0.44f), 7);

            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1;
                shoulders[i] = Joint(torso, "Shoulder", side * 0.228f, 0.45f, 0);
                Part(shoulders[i], "upperArm", Limb(0.27f, 0.068f, 0.056f), 1, skin, "upperArm");
                elbows[i] = Joint(shoulders[i], "Elbow", 0, -0.27f, 0);
                Part(elbows[i], "forearm", Limb(0.25f, 0.056f, 0.045f), 1, skin, "forearm");
                var hand = Joint(elbows[i], "Hand", 0, -0.29f, 0.02f);
                skin.AddRange(Placed(hand, "Hand"));
                if (i == 0) LeftHand = hand;
                else RightHand = hand;

                hips[i] = Joint(pelvis, "Hip", side * 0.095f, -0.02f, 0);
                Part(hips[i], "thigh", Limb(0.42f, 0.095f, 0.074f), 1, skin, "thigh");
                knees[i] = Joint(hips[i], "Knee", 0, -0.42f, 0);
                Part(knees[i], "shin", Limb(0.4f, 0.074f, 0.052f), 1, skin, "shin");
                Part(knees[i], "bootShaft", new[] { (-0.2f, 0.07f), (-0.3f, 0.066f), (-0.41f, 0.064f) }, 1, null, "bootShaft");
                var shoe = Joint(knees[i], "Foot", 0, -0.44f, 0.045f);
                feet.AddRange(Placed(shoe, "Shoe", unshaded: false, Build.Paint(Color.white), Build.Paint(new Color(0.12f, 0.11f, 0.1f), Finish.Rubber)));
            }

            // Skirts hang from the hips and don't follow the legs; hats sit on the head; a jacket shows a front panel.
            Extra(pelvis, "skirt", Build.Shape(null, Build.Lathe("skirt", new[] { (0.08f, 0.19f), (-0.1f, 0.24f), (-0.36f, 0.31f) }, 0.8f), Color.white));
            Extra(pelvis, "dress", Build.Shape(null, Build.Lathe("dressSkirt", new[] { (0.08f, 0.19f), (-0.2f, 0.26f), (-0.58f, 0.34f) }, 0.8f), Color.white));
            Extra(torso, "lapel", Build.Part(torso, PrimitiveType.Cube, new Vector3(0, 0.26f, 0.128f), new Vector3(0.022f, 0.42f, 0.02f), Color.white));
            Extra(head, "dome", Build.Shape(null, Build.Lathe("dome", domeShape, 1), Color.white));
            Extra(head, "tallDome", Build.Shape(null, Build.Lathe("tallDome", new[] { (0.265f, 0.213f), (0.35f, 0.21f), (0.44f, 0.15f), (0.5f, 0.02f) }, 1), Color.white));
            Extra(head, "peak", Build.Part(head, PrimitiveType.Cube, new Vector3(0, 0.285f, 0.22f), new Vector3(0.26f, 0.025f, 0.2f), Color.white));
            Extra(head, "brim", Build.Part(head, PrimitiveType.Cylinder, new Vector3(0, 0.29f, 0), new Vector3(0.68f, 0.012f, 0.68f), Color.white));
        }

        /// Sets body proportions and the colours of skin, hair and eyes.
        public void Apply(Appearance look)
        {
            var build = Looks.Builds[look.Build];
            Root.localScale = new Vector3(build, Looks.Heights[look.Height], build);
            foreach (var part in skin) part.sharedMaterial = Build.Paint(Looks.Skins[look.Skin]);
            foreach (var part in hair) part.sharedMaterial = Build.Paint(Looks.Hairs[look.Hair]);
            var tone = Looks.Skins[look.Skin];
            var lips = Build.Paint(Color.Lerp(tone, new Color(0.55f, 0.2f, 0.2f), 0.4f), Finish.Satin);
            // Each in its mesh's submesh order: lips then brows, pupil then iris.
            foreach (var part in faces) part.sharedMaterials = new[] { lips, Build.Paint(Looks.Hairs[look.Hair] * 0.8f + Color.black * 0.2f, Finish.Matte) };
            foreach (var part in irises) part.sharedMaterials = new[] { Build.Paint(Color.black, Finish.Window), Build.Paint(Looks.Eyes[look.Eyes], Finish.Window) };
            foreach (var part in hair) part.gameObject.SetActive(false);
            foreach (var piece in cuts[look.Cut]) piece.SetActive(true);
        }

        void Show(Color color, params string[] names)
        {
            foreach (var name in names)
            foreach (var cover in covers[name])
            {
                cover.SetActive(true);
                cover.GetComponent<Renderer>().sharedMaterial = Build.Paint(color);
            }
        }

        /// Puts on exactly these garments. Bare feet take the skin's colour.
        public void Dress(List<Garment> worn)
        {
            foreach (var list in covers.Values)
            foreach (var cover in list)
                cover.SetActive(false);
            foreach (var foot in feet) foot.sharedMaterial = skin[0].sharedMaterial;

            foreach (var garment in worn)
            {
                var color = Looks.Cloth[garment.Color];
                switch (garment.Style)
                {
                    case Style.Cap: Show(color, "dome", "peak"); break;
                    case Style.Beanie: Show(color, "tallDome"); break;
                    case Style.SunHat: Show(color, "dome", "brim"); break;
                    case Style.TShirt: Show(color, "torso", "upperArm"); break;
                    case Style.LongSleeve: Show(color, "torso", "upperArm", "forearm"); break;
                    case Style.Jacket:
                        Show(color, "torso", "upperArm", "forearm");
                        Show(Color.Lerp(color, Color.black, 0.45f), "lapel");
                        break;
                    case Style.Dress: Show(color, "torso", "dress"); break;
                    case Style.Pants: Show(color, "seat", "thigh", "shin"); break;
                    case Style.Shorts: Show(color, "seat", "thigh"); break;
                    case Style.Skirt: Show(color, "seat", "skirt"); break;
                    case Style.Boots:
                        Show(color, "bootShaft");
                        goto default;
                    default:
                        foreach (var foot in feet) foot.sharedMaterial = Build.Paint(color);
                        break;
                }
            }
        }

        /// Moves the limbs for this frame. Speed, in metres a second, sets how fast and how far a walk swings.
        public void Animate(Pose pose, float speed, (int hand, float through)? strike = null)
        {
            stride += Mathf.Max(speed, pose == Pose.Climb ? 3 : 0) * 1.6f * Time.deltaTime;
            var swing = pose == Pose.Walk ? Mathf.Sin(stride * Mathf.PI) * Mathf.Clamp01(speed / 4) : pose == Pose.Climb ? Mathf.Sin(stride * Mathf.PI) : 0;
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? 1 : -1;
                // Thigh, knee, shoulder and elbow bend about X; the last number spreads the arm out sideways.
                var (thigh, knee, shoulder, elbow, spread) = pose switch
                {
                    Pose.Walk => (-36 * swing * side, 30 * Mathf.Max(0, -swing * side) + 4, 32 * swing * side, -18f, 4f),
                    Pose.Sit => (-88f, 88f, -30f, -30f, 4f),
                    Pose.Ride => (-62f, 74f, -58f, -12f, 6f),
                    Pose.Climb => (-45 - 30 * swing * side, 70 + 25 * swing * side, -140 + 30 * swing * side, -40f, 8f),
                    Pose.Tumble => (-25f * side, 35f, -70f, -30f, 70f),
                    Pose.Down => (-6f, 6f, 0f, -8f, 38f),
                    _ => (0f, 2f, 0f, -8f, 4f),
                };
                hips[i].localRotation = Quaternion.Euler(thigh, 0, 0);
                knees[i].localRotation = Quaternion.Euler(knee, 0, 0);
                shoulders[i].localRotation = Quaternion.Euler(shoulder, 0, (i == 0 ? -1 : 1) * spread);
                // A swing or a throw: that arm comes from over the shoulder down to the front.
                if (strike is { } blow && blow.hand == i) shoulders[i].localRotation = Quaternion.Euler(Mathf.Lerp(-170, 10, blow.through), 0, 0);
                elbows[i].localRotation = Quaternion.Euler(elbow, 0, 0);
            }
        }
    }
}
