using UnityEngine;

namespace OpenTown
{
    /// Somewhere to sit. Position is the floor under the sitter, who faces Facing and gets up at StandAt.
    public class Seat
    {
        public const float Height = 0.45f;

        public Vector3 Position, Facing, StandAt;
        /// Benches are open to townspeople; chairs indoors are left to the players.
        public bool Public;
        /// False while the seat can't be used, such as a couch nobody has bought yet.
        public System.Func<bool> Usable;
        /// A spot whose list can be worked from this seat, such as the computer from its chair.
        public Spot Desk;
        public Character Sitter;

        public bool Free => Sitter == null && (Usable?.Invoke() ?? true);
    }

    /// Furniture built from parts. Every piece stands on its own origin with its front toward +Z.
    public static class Furniture
    {
        static readonly Color wood = new(0.55f, 0.4f, 0.25f), darkWood = new(0.36f, 0.25f, 0.16f), white = new(0.95f, 0.95f, 0.95f),
            steel = new(0.62f, 0.64f, 0.67f), chrome = new(0.82f, 0.84f, 0.86f), dark = new(0.12f, 0.12f, 0.14f), iron = new(0.2f, 0.22f, 0.24f),
            fabric = new(0.35f, 0.45f, 0.6f), cushion = new(0.42f, 0.53f, 0.68f), stone = new(0.83f, 0.82f, 0.78f), screen = new(0.5f, 0.8f, 1),
            water = new(0.7f, 0.86f, 0.95f), leaf = new(0.25f, 0.55f, 0.28f), clay = new(0.7f, 0.42f, 0.3f);

        static Transform Piece(Transform parent, string name, Vector3 at, float yaw)
        {
            var piece = Build.Group(parent, name);
            piece.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            return piece;
        }

        static GameObject Box(Transform piece, float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = false)
        {
            var part = Build.Part(piece, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);
            // Upholstery is soft all over; joinery has its edges eased.
            var soft = color == fabric || color == cushion || (color == white && sy > 0.1f && sy < 0.3f);
            return Build.Soften(part, soft ? 0.09f : 0.018f);
        }

        static GameObject Rod(Transform piece, float x, float y, float z, float width, float height, Color color, bool solid = false) =>
            Build.Part(piece, PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(width, height / 2, width), color, solid);

        static GameObject Ball(Transform piece, float x, float y, float z, float sx, float sy, float sz, Color color) =>
            Build.Part(piece, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(sx, sy, sz), color);

        static Seat Sitting(TownLayout layout, Transform piece, float x, float z, Vector3 exit, bool open = false)
        {
            var seat = new Seat
            {
                Position = piece.TransformPoint(x, 0, z), Facing = piece.forward, StandAt = piece.TransformPoint(exit), Public = open,
            };
            layout.Add(seat);
            return seat;
        }

        /// A rug with a border, flat enough to walk over.
        public static void Rug(Transform parent, Vector3 at, float width, float depth, Color color)
        {
            var rug = Piece(parent, "Rug", at, 0);
            Build.Surface(Build.Part(rug, PrimitiveType.Cube, new Vector3(0, 0.008f, 0), new Vector3(width, 0.008f, depth), color), Walls.Surface.Grass, color);
            Build.Surface(Build.Part(rug, PrimitiveType.Cube, new Vector3(0, 0.012f, 0), new Vector3(width - 0.3f, 0.008f, depth - 0.3f), color), Walls.Surface.Grass, Color.Lerp(color, white, 0.35f));
        }

        /// A framed picture of hills under a sky, facing out from its wall.
        public static void Picture(Transform parent, Vector3 at, float yaw, int index)
        {
            var picture = Piece(parent, "Picture", at, yaw);
            var sky = Color.HSVToRGB((0.55f + index * 0.13f) % 1, 0.3f, 0.85f);
            Box(picture, 0, 0, 0, 0.92f, 0.66f, 0.04f, darkWood);
            Box(picture, 0, 0, 0.022f, 0.82f, 0.56f, 0.008f, white);
            Box(picture, 0, 0.05f, 0.028f, 0.72f, 0.36f, 0.004f, sky);
            Box(picture, 0, -0.16f, 0.03f, 0.72f, 0.14f, 0.004f, leaf);
            Ball(picture, -0.16f, -0.1f, 0.03f, 0.34f, 0.16f, 0.004f, new Color(0.3f, 0.42f, 0.25f));
            Ball(picture, 0.2f, 0.12f, 0.03f, 0.09f, 0.09f, 0.004f, new Color(0.95f, 0.85f, 0.5f));
        }

        /// A slatted park bench for two.
        public static void Bench(Transform parent, TownLayout layout, Vector3 at, float yaw)
        {
            var bench = Piece(parent, "Bench", at, yaw);
            foreach (var z in new[] { -0.17f, 0, 0.17f }) Box(bench, 0, 0.43f, z, 1.8f, 0.05f, 0.14f, wood, solid: true);
            foreach (var y in new[] { 0.64f, 0.82f })
                Box(bench, 0, y, -0.3f, 1.8f, 0.13f, 0.04f, wood).transform.localRotation = Quaternion.Euler(-10, 0, 0);
            foreach (var x in new[] { -0.8f, 0.8f })
            {
                Box(bench, x, 0.2f, 0.2f, 0.06f, 0.4f, 0.06f, iron);
                Box(bench, x, 0.45f, -0.29f, 0.06f, 0.9f, 0.06f, iron).transform.localRotation = Quaternion.Euler(-10, 0, 0);
                Box(bench, x, 0.39f, -0.03f, 0.06f, 0.04f, 0.5f, iron);
                Box(bench, x, 0.64f, -0.02f, 0.07f, 0.04f, 0.52f, iron);
                Box(bench, x, 0.52f, 0.22f, 0.05f, 0.22f, 0.05f, iron);
            }
            foreach (var x in new[] { -0.42f, 0.42f }) Sitting(layout, bench, x, -0.04f, new Vector3(x, 0, 0.8f), open: true);
        }

        /// A plain chair with four legs.
        public static Seat Chair(Transform parent, TownLayout layout, Vector3 at, float yaw, Vector3 exit)
        {
            var chair = Piece(parent, "Chair", at, yaw);
            Box(chair, 0, 0.42f, 0, 0.44f, 0.05f, 0.44f, wood);
            Box(chair, 0, 0.78f, -0.21f, 0.44f, 0.34f, 0.04f, wood);
            foreach (var x in new[] { -0.19f, 0.19f })
            {
                Box(chair, x, 0.2f, 0.19f, 0.04f, 0.4f, 0.04f, darkWood);
                Box(chair, x, 0.48f, -0.21f, 0.04f, 0.96f, 0.04f, darkWood);
            }
            return Sitting(layout, chair, 0, 0, exit);
        }

        /// A swivel chair on a five-star base.
        public static Seat OfficeChair(Transform parent, TownLayout layout, Vector3 at, float yaw, Vector3 exit)
        {
            var chair = Piece(parent, "Office chair", at, yaw);
            Box(chair, 0, 0.41f, 0, 0.48f, 0.09f, 0.46f, fabric);
            Box(chair, 0, 0.8f, -0.23f, 0.44f, 0.5f, 0.07f, fabric);
            Box(chair, 0, 0.5f, -0.24f, 0.06f, 0.2f, 0.04f, dark);
            Rod(chair, 0, 0.22f, 0, 0.07f, 0.32f, chrome);
            for (var spoke = 0; spoke < 5; spoke++)
            {
                var turn = Quaternion.Euler(0, spoke * 72, 0);
                Box(chair, 0, 0.07f, 0, 0.05f, 0.04f, 0.3f, dark).transform.SetLocalPositionAndRotation(turn * new Vector3(0, 0.07f, 0.15f), turn);
                var wheel = turn * new Vector3(0, 0.035f, 0.3f);
                Ball(chair, wheel.x, wheel.y, wheel.z, 0.07f, 0.07f, 0.07f, dark);
            }
            foreach (var x in new[] { -0.27f, 0.27f })
            {
                Box(chair, x, 0.53f, 0.02f, 0.04f, 0.16f, 0.04f, dark);
                Box(chair, x, 0.62f, 0.02f, 0.06f, 0.03f, 0.28f, dark);
            }
            return Sitting(layout, chair, 0, 0, exit);
        }

        /// A desk with a computer on it. Whoever uses it sits on the -Z side.
        public static void Desk(Transform parent, Vector3 at, float yaw)
        {
            var desk = Piece(parent, "Desk", at, yaw);
            Box(desk, 0, 0.75f, 0, 1.4f, 0.05f, 0.7f, wood, solid: true);
            foreach (var x in new[] { -0.66f, 0.66f }) Box(desk, x, 0.36f, 0, 0.05f, 0.73f, 0.64f, darkWood, solid: true);
            Box(desk, 0, 0.5f, 0.3f, 1.27f, 0.42f, 0.03f, darkWood, solid: true);
            Box(desk, 0.42f, 0.6f, -0.02f, 0.4f, 0.24f, 0.56f, darkWood);
            Box(desk, 0.42f, 0.6f, -0.305f, 0.12f, 0.025f, 0.02f, chrome);
            // Monitor on a foot, keyboard and mouse.
            Box(desk, 0, 0.785f, 0.2f, 0.26f, 0.02f, 0.16f, dark);
            Rod(desk, 0, 0.86f, 0.22f, 0.04f, 0.16f, dark);
            Box(desk, 0, 1.1f, 0.2f, 0.66f, 0.4f, 0.04f, dark);
            Box(desk, 0, 1.1f, 0.178f, 0.6f, 0.34f, 0.01f, screen);
            Box(desk, -0.05f, 0.79f, -0.14f, 0.42f, 0.02f, 0.14f, dark);
            Ball(desk, 0.3f, 0.795f, -0.14f, 0.06f, 0.035f, 0.1f, dark);
        }

        public static void Mattress(Transform parent, Vector3 at, float yaw)
        {
            var bed = Piece(parent, "Mattress", at, yaw);
            Box(bed, 0, 0.11f, 0, 1.8f, 0.22f, 2.2f, white, solid: true);
            Box(bed, 0, 0.17f, 0.3f, 1.84f, 0.16f, 1.56f, fabric);
            Box(bed, 0, 0.245f, -0.42f, 1.84f, 0.03f, 0.16f, cushion);
            Ball(bed, 0, 0.27f, -0.8f, 0.8f, 0.16f, 0.42f, white);
        }

        /// A run of kitchen cabinets with a sink and hob below and wall cupboards above.
        public static void Kitchen(Transform parent, Vector3 at, float yaw)
        {
            var kitchen = Piece(parent, "Kitchen", at, yaw);
            Box(kitchen, 0, 0.48f, 0, 3, 0.76f, 0.62f, wood, solid: true);
            Box(kitchen, 0, 0.05f, -0.03f, 3, 0.1f, 0.56f, dark);
            Box(kitchen, 0, 0.885f, 0.01f, 3.06f, 0.05f, 0.68f, stone);
            Box(kitchen, 0, 1.9f, -0.14f, 3, 0.7f, 0.36f, wood);
            for (var door = 0; door < 4; door++)
            {
                var x = -1.125f + door * 0.75f;
                // Each door is a raised panel with a handle on its opening edge.
                var handle = x + (door % 2 == 0 ? 0.28f : -0.28f);
                Box(kitchen, x, 0.48f, 0.315f, 0.7f, 0.7f, 0.02f, darkWood);
                Box(kitchen, handle, 0.7f, 0.335f, 0.025f, 0.14f, 0.025f, chrome);
                Box(kitchen, x, 1.9f, 0.045f, 0.7f, 0.64f, 0.02f, darkWood);
                Box(kitchen, handle, 1.68f, 0.065f, 0.025f, 0.14f, 0.025f, chrome);
            }
            Box(kitchen, 0.8f, 0.905f, 0.02f, 0.62f, 0.015f, 0.42f, steel);
            Box(kitchen, 0.8f, 0.9f, 0.02f, 0.5f, 0.03f, 0.3f, dark);
            Rod(kitchen, 0.8f, 1.02f, -0.24f, 0.035f, 0.24f, chrome);
            Box(kitchen, 0.8f, 1.13f, -0.16f, 0.03f, 0.03f, 0.18f, chrome);
            Box(kitchen, -0.8f, 0.915f, 0.02f, 0.6f, 0.012f, 0.5f, dark);
            foreach (var (x, z) in new[] { (-0.95f, -0.1f), (-0.65f, -0.1f), (-0.95f, 0.14f), (-0.65f, 0.14f) })
                Rod(kitchen, x, 0.925f, z, 0.17f, 0.01f, iron);
        }

        public static void Toilet(Transform parent, Vector3 at, float yaw)
        {
            var toilet = Piece(parent, "Toilet", at, yaw);
            Box(toilet, 0, 0.16f, 0, 0.26f, 0.32f, 0.36f, white, solid: true);
            Ball(toilet, 0, 0.34f, 0.08f, 0.42f, 0.3f, 0.58f, white);
            Rod(toilet, 0, 0.44f, 0.1f, 0.4f, 0.03f, white).transform.localScale = new Vector3(0.4f, 0.015f, 0.52f);
            Rod(toilet, 0, 0.46f, 0.1f, 0.4f, 0.03f, stone).transform.localScale = new Vector3(0.27f, 0.012f, 0.38f);
            Box(toilet, 0, 0.6f, -0.24f, 0.44f, 0.38f, 0.18f, white, solid: true);
            Box(toilet, 0, 0.8f, -0.24f, 0.47f, 0.03f, 0.21f, white);
            Rod(toilet, 0.1f, 0.82f, -0.24f, 0.05f, 0.02f, chrome);
        }

        /// A wash basin on a pedestal.
        public static void Basin(Transform parent, Vector3 at, float yaw)
        {
            var basin = Piece(parent, "Basin", at, yaw);
            Rod(basin, 0, 0.36f, -0.02f, 0.18f, 0.72f, white, solid: true);
            Ball(basin, 0, 0.8f, 0.02f, 0.6f, 0.26f, 0.5f, white);
            Rod(basin, 0, 0.9f, 0.04f, 0.4f, 0.01f, water).transform.localScale = new Vector3(0.44f, 0.006f, 0.34f);
            Rod(basin, 0, 0.98f, -0.17f, 0.03f, 0.16f, chrome);
            Box(basin, 0, 1.05f, -0.11f, 0.03f, 0.03f, 0.14f, chrome);
        }

        public static void Bathtub(Transform parent, Vector3 at, float yaw)
        {
            var tub = Piece(parent, "Bathtub", at, yaw);
            Box(tub, 0, 0.3f, 0, 2.5f, 0.5f, 1, white, solid: true);
            Box(tub, 0, 0.56f, 0, 2.6f, 0.05f, 1.1f, white);
            Box(tub, 0, 0.575f, 0, 2.3f, 0.03f, 0.8f, water);
            foreach (var (x, z) in new[] { (-1.1f, -0.4f), (1.1f, -0.4f), (-1.1f, 0.4f), (1.1f, 0.4f) }) Ball(tub, x, 0.05f, z, 0.14f, 0.12f, 0.14f, chrome);
            Rod(tub, 1.22f, 0.7f, 0, 0.04f, 0.26f, chrome);
            Box(tub, 1.13f, 0.82f, 0, 0.2f, 0.035f, 0.035f, chrome);
            foreach (var z in new[] { -0.14f, 0.14f }) Ball(tub, 1.22f, 0.62f, z, 0.07f, 0.07f, 0.07f, chrome);
        }

        public static void Wardrobe(Transform parent, Vector3 at, float yaw)
        {
            var wardrobe = Piece(parent, "Wardrobe", at, yaw);
            Box(wardrobe, 0, 1.03f, 0, 1.7f, 1.94f, 0.78f, wood, solid: true);
            Box(wardrobe, 0, 2.03f, 0.01f, 1.78f, 0.06f, 0.84f, darkWood);
            Box(wardrobe, 0, 0.03f, 0, 1.6f, 0.06f, 0.7f, dark);
            foreach (var side in new[] { -1, 1 })
            {
                Box(wardrobe, side * 0.425f, 1.03f, 0.395f, 0.82f, 1.86f, 0.02f, darkWood);
                Box(wardrobe, side * 0.425f, 1.03f, 0.41f, 0.6f, 1.6f, 0.012f, wood);
                Rod(wardrobe, side * 0.07f, 1.03f, 0.425f, 0.03f, 0.2f, chrome);
            }
        }

        /// A framed mirror to hang on a wall, given by its centre.
        public static void Mirror(Transform parent, Vector3 at, float yaw)
        {
            var mirror = Piece(parent, "Mirror", at, yaw);
            Box(mirror, 0, 0, 0, 0.84f, 1.14f, 0.04f, darkWood);
            Box(mirror, 0, 0, 0.012f, 0.74f, 1.04f, 0.03f, new Color(0.78f, 0.9f, 0.96f));
            Box(mirror, 0, -0.62f, 0.07f, 0.6f, 0.03f, 0.14f, white);
        }

        public static void Refrigerator(Transform parent, Vector3 at, float yaw)
        {
            var fridge = Piece(parent, "Refrigerator", at, yaw);
            Box(fridge, 0, 0.97f, 0, 0.9f, 1.86f, 0.74f, steel, solid: true);
            Box(fridge, 0, 0.04f, 0, 0.8f, 0.08f, 0.66f, dark);
            Box(fridge, 0, 0.72f, 0.38f, 0.86f, 1.26f, 0.03f, chrome);
            Box(fridge, 0, 1.63f, 0.38f, 0.86f, 0.5f, 0.03f, chrome);
            Box(fridge, -0.34f, 0.95f, 0.41f, 0.03f, 0.5f, 0.03f, dark);
            Box(fridge, -0.34f, 1.6f, 0.41f, 0.03f, 0.26f, 0.03f, dark);
        }

        /// A two-seat couch. Its seats only count once it has been bought.
        public static void Couch(Transform parent, TownLayout layout, Vector3 at, float yaw, System.Func<bool> owned)
        {
            var couch = Piece(parent, "Couch", at, yaw);
            Box(couch, 0, 0.17f, 0, 2.3f, 0.22f, 0.9f, fabric, solid: true);
            Box(couch, 0, 0.55f, -0.37f, 2.3f, 0.7f, 0.2f, fabric, solid: true);
            foreach (var side in new[] { -1, 1 })
            {
                Box(couch, side * 0.52f, 0.36f, 0.06f, 1, 0.18f, 0.74f, cushion);
                Box(couch, side * 0.52f, 0.68f, -0.24f, 0.98f, 0.46f, 0.16f, cushion).transform.localRotation = Quaternion.Euler(-8, 0, 0);
                Box(couch, side * 1.2f, 0.34f, 0, 0.22f, 0.56f, 0.92f, fabric);
                Ball(couch, side * 1.2f, 0.62f, 0, 0.26f, 0.12f, 0.94f, fabric);
                foreach (var z in new[] { -0.36f, 0.36f }) Box(couch, side * 1.05f, 0.03f, z, 0.08f, 0.06f, 0.08f, darkWood);
                Sitting(layout, couch, side * 0.52f, 0.02f, new Vector3(side * 0.52f, 0, 0.95f)).Usable = owned;
            }
        }

        public static void Television(Transform parent, Vector3 at, float yaw)
        {
            var tv = Piece(parent, "TV", at, yaw);
            Box(tv, 0, 0.3f, 0, 1.8f, 0.42f, 0.4f, wood, solid: true);
            foreach (var x in new[] { -0.8f, 0.8f }) Box(tv, x, 0.045f, 0, 0.08f, 0.09f, 0.3f, dark);
            foreach (var x in new[] { -0.45f, 0.45f }) Box(tv, x, 0.3f, 0.205f, 0.84f, 0.34f, 0.015f, darkWood);
            Box(tv, 0, 0.53f, 0, 0.5f, 0.03f, 0.22f, dark);
            Box(tv, 0, 0.6f, 0, 0.08f, 0.12f, 0.05f, dark);
            Box(tv, 0, 1.08f, 0, 1.5f, 0.86f, 0.05f, dark);
            Box(tv, 0, 1.08f, 0.027f, 1.42f, 0.78f, 0.01f, new Color(0.2f, 0.26f, 0.34f));
        }

        /// A shop counter with a till at one end. Customers stand on the +Z side.
        public static void Counter(Transform parent, Vector3 at, float width, float depth)
        {
            var counter = Piece(parent, "Counter", at, 0);
            Box(counter, 0, 0.52f, 0, width, 1.04f, depth, wood, solid: true);
            Box(counter, 0, 1.07f, 0, width + 0.12f, 0.06f, depth + 0.12f, darkWood);
            Box(counter, 0, 0.05f, depth / 2, width, 0.1f, 0.02f, dark);
            var panels = Mathf.RoundToInt(width);
            for (var panel = 0; panel < panels; panel++)
                Box(counter, (panel + 0.5f) * width / panels - width / 2, 0.56f, depth / 2 + 0.005f, width / panels - 0.12f, 0.78f, 0.015f, darkWood);
            var till = width / 2 - 0.5f;
            Box(counter, till, 1.19f, 0, 0.42f, 0.18f, 0.4f, dark);
            Box(counter, till, 1.36f, -0.08f, 0.34f, 0.24f, 0.04f, dark).transform.localRotation = Quaternion.Euler(20, 0, 0);
            Box(counter, till, 1.36f, -0.105f, 0.28f, 0.18f, 0.01f, screen).transform.localRotation = Quaternion.Euler(20, 0, 0);
        }

        /// Shelving stocked with boxed goods.
        public static void Shelves(Transform parent, Vector3 at, float yaw, float width)
        {
            var unit = Piece(parent, "Shelves", at, yaw);
            Box(unit, 0, 0.85f, -0.2f, width, 1.7f, 0.04f, steel, solid: true);
            foreach (var x in new[] { -width / 2, width / 2 }) Box(unit, x, 0.85f, 0, 0.04f, 1.7f, 0.44f, steel);
            var count = Mathf.FloorToInt(width / 0.5f);
            for (var shelf = 0; shelf < 4; shelf++)
            {
                var y = 0.12f + shelf * 0.42f;
                Box(unit, 0, y, 0, width, 0.03f, 0.42f, chrome);
                for (var i = 0; i < count; i++)
                {
                    var tall = 0.2f + (i * 3 + shelf * 5) % 4 * 0.04f;
                    Box(unit, (i + 0.5f) * width / count - width / 2, y + 0.015f + tall / 2, 0.02f, width / count - 0.1f, tall, 0.3f, Looks.Cloth[(i * 5 + shelf * 3) % Looks.Cloth.Length]);
                }
            }
        }

        /// A rail of hanging clothes.
        public static void ClothesRack(Transform parent, Vector3 at, float yaw)
        {
            var rack = Piece(parent, "Rack", at, yaw);
            foreach (var x in new[] { -0.9f, 0.9f })
            {
                Rod(rack, x, 0.8f, 0, 0.04f, 1.6f, chrome, solid: true);
                Box(rack, x, 0.02f, 0, 0.06f, 0.04f, 0.6f, chrome);
            }
            Box(rack, 0, 1.58f, 0, 1.84f, 0.035f, 0.035f, chrome);
            for (var i = 0; i < 9; i++)
            {
                var x = -0.72f + i * 0.18f;
                var length = 0.5f + i * 7 % 3 * 0.15f;
                Box(rack, x, 1.5f - length / 2, 0, 0.07f, length, 0.42f, Looks.Cloth[i * 3 % Looks.Cloth.Length]);
            }
        }

        /// A round table with a chair either side.
        public static void Table(Transform parent, TownLayout layout, Vector3 at)
        {
            var table = Piece(parent, "Table", at, 0);
            Rod(table, 0, 0.74f, 0, 0.9f, 0.04f, white);
            Rod(table, 0, 0.37f, 0, 0.5f, 0.7f, Color.clear, solid: true).GetComponent<Renderer>().enabled = false;
            Rod(table, 0, 0.37f, 0, 0.08f, 0.7f, chrome);
            Rod(table, 0, 0.02f, 0, 0.5f, 0.04f, chrome);
            Chair(parent, layout, at + Vector3.left * 0.75f, 90, new Vector3(0, 0, -0.8f));
            Chair(parent, layout, at + Vector3.right * 0.75f, -90, new Vector3(0, 0, -0.8f));
        }

        /// A steel prep unit that goods are picked up from.
        public static void Station(Transform parent, Vector3 at)
        {
            var station = Piece(parent, "Station", at, 0);
            Box(station, 0, 0.5f, 0, 1.5f, 0.84f, 0.9f, steel, solid: true);
            Box(station, 0, 0.96f, 0, 1.64f, 0.08f, 1.04f, chrome);
            Box(station, 0, 0.04f, 0, 1.4f, 0.08f, 0.8f, dark);
            foreach (var x in new[] { -0.37f, 0.37f })
            {
                Box(station, x, 0.5f, 0.455f, 0.7f, 0.74f, 0.01f, chrome);
                Box(station, x, 0.76f, 0.47f, 0.3f, 0.025f, 0.025f, dark);
            }
        }

        public static void Plant(Transform parent, Vector3 at)
        {
            var plant = Piece(parent, "Plant", at, 0);
            Rod(plant, 0, 0.2f, 0, 0.42f, 0.4f, clay, solid: true);
            Rod(plant, 0, 0.41f, 0, 0.46f, 0.04f, clay);
            Rod(plant, 0, 0.6f, 0, 0.05f, 0.4f, darkWood);
            Ball(plant, 0, 0.95f, 0, 0.6f, 0.7f, 0.6f, leaf);
            Ball(plant, 0.14f, 1.25f, 0.06f, 0.4f, 0.45f, 0.4f, leaf);
        }
    }
}
