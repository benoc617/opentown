using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Somewhere a player on foot can press Interact.
    public class Spot
    {
        public Vector3 Position;
        /// What Interact would do here; null when the spot has nothing for this player, empty to show no prompt.
        public System.Func<Player, string> Label;
        public System.Action<Player> Use;
        /// For a spot that offers a list: each row as shown, with what Interact would do for it.
        public System.Func<Player, (string row, string offer)[]> Options;
        public System.Action<Player, int> Choose;
        /// For a spot that takes things handed to it. Returns true if it took the item.
        public System.Func<Player, Item, bool> Receive;
    }

    /// A flat piece of paving: where it is, the turn that brings a point into its own frame, and half its size
    /// (or its radius in X when round).
    public struct Slab
    {
        public Vector3 At;
        public Quaternion Turn;
        public Vector2 Half;
        public bool Round;
    }

    /// Things a player can buy for their home from its computer. Saved as numbers and sent as bits of one
    /// byte: add at the end, eight at most.
    public enum Upgrade { Refrigerator, Couch, TV, GarageSpot }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HomeUpgrades
    {
        public static readonly Upgrade[] All = (Upgrade[])System.Enum.GetValues(typeof(Upgrade));
    }

    public static class Upgrades
    {
        public static string Name(Upgrade upgrade) => upgrade == Upgrade.GarageSpot ? "Second garage spot" : upgrade.ToString();

        public static int Price(Upgrade upgrade) => upgrade switch
        {
            Upgrade.Refrigerator => 20,
            Upgrade.Couch => 15,
            Upgrade.TV => 25,
            _ => 40,
        };
    }

    /// A ladder up a wall: where its foot is, which way it faces, and the zone in which a character can climb it.
    public class Ladder
    {
        public Vector3 Foot, Outward;
        public float Height;
        public Bounds Zone;

        public float Top => Foot.y + Height;
        /// Where a climber hangs: just clear of the wall.
        public Vector3 Rail => Foot + Outward * 0.55f;

        /// The zone reaches over the roof edge at the top, but below that only the outside of the wall counts.
        public bool Reaches(Vector3 position) =>
            Zone.Contains(position + Vector3.up * 0.5f) && (position.y > Top - 0.3f || Vector3.Dot(position - Foot, Outward) > 0);
    }

    public class TownLayout
    {
        /// Ground-floor centres of the buildings that can be walked into.
        public readonly List<Vector3> Shops = new();
        public readonly List<Vector3> CashSpots = new();
        public readonly List<Home> Homes = new();
        public readonly List<Ladder> Ladders = new();
        public readonly List<Spot> Spots = new();
        public readonly List<Seat> Seats = new();
        public readonly List<(Vector3 center, Vector2 size, Color color)> Footprints = new();
        /// Vehicles for sale: where each stands, which way it faces, and where a buyer stands.
        public readonly List<(VehicleKind kind, Vector3 position, float turn, Vector3 spot)> Displays = new();
        public readonly List<Dock> Docks = new();
        /// Each home's own mooring at the marina, and moorings round the river and lake with a rowboat for anyone.
        public readonly List<Vector3> Slips = new(), Moorings = new();
        public Dock Marina;
        /// Doors a delivery can be made to, the rounds on offer, and where the free taxi waits.
        public readonly List<Vector3> Addresses = new();
        public readonly List<DeliveryJob> Deliveries = new();
        public Vector3 TaxiRank, ToyCounter;
        /// Old Town's open halls: the middle of each, a point just outside its doorway, and the way in from there.
        public readonly List<(Vector3 center, Vector3 outside, Vector3 inward)> Halls = new();
        public readonly List<Tower> Towers = new();
        public readonly List<Door> Doors = new();
        public readonly List<Elevator> Elevators = new();
        /// Places the map cursor can jump to.
        public readonly List<Vector3> Landmarks = new();
        /// Names that hang over places in the world and show to anyone close by.
        public readonly List<(Vector3 at, string text)> Names = new();
        /// Where notice boards stand besides the one in the park.
        public readonly List<Vector3> Boards = new();
        /// Every indoor lamp, so they can be lit only where someone is near enough to see them.
        public readonly List<Light> Lamps = new();
        /// The flat paved surfaces at ground level: roads, sidewalks, lots, floors.
        public readonly List<Slab> Paved = new();
        /// Paved areas of any shape, such as parking lots, as outlines in world X and Z.
        public readonly List<Vector2[]> Lots = new();

        /// Every parking lot with bays a vehicle can stand in.
        public readonly List<ParkingLot> Parking = new();

        /// True on a paved surface or anything raised off the ground, false on grass and sand.
        public bool IsPaved(Vector3 point)
        {
            if (point.y > 0.4f || West.OnApproach(point)) return true;
            var flat = new Vector2(point.x, point.z);
            foreach (var lot in Lots)
            {
                // Inside if a line drawn from the point crosses the outline an odd number of times.
                var within = false;
                for (int i = 0, j = lot.Length - 1; i < lot.Length; j = i++)
                    if (lot[i].y > flat.y != lot[j].y > flat.y && flat.x < lot[i].x + (lot[j].x - lot[i].x) * (flat.y - lot[i].y) / (lot[j].y - lot[i].y)) within = !within;
                if (within) return true;
            }
            foreach (var slab in Paved)
            {
                var local = slab.Turn * (point - slab.At);
                if (slab.Round ? local.x * local.x + local.z * local.z <= slab.Half.x * slab.Half.x : Mathf.Abs(local.x) <= slab.Half.x && Mathf.Abs(local.z) <= slab.Half.y) return true;
            }
            return false;
        }
        public District District;
        public Subway Subway;
        public Heist Heist;
        public readonly List<Bounds> SafeZones = new();
        public FishMarket FishMarket;
        public ServiceJob Diner, Grocery, Cafe, IceCream;
        /// The counter jobs in the order they are sent to a joined device.
        /// Where a customer buys a cone at the ice cream shop.
        public Vector3 IceCreamTill;
        public ServiceJob[] Counters => new[] { Diner, Grocery, Cafe, IceCream };
        public Sea Sea;
        public Vector3 ClothesCounter;
        public AutoShop AutoShop;
        public RoadGraph Roads;
        public Signals Signals;
        /// Places worth a symbol on the map.
        public readonly List<(Vector3 at, MapIcon kind, Color color)> Icons = new();
        /// Parent for doors and elevator cars, kept out of the town so merging its meshes leaves them free to move.
        public Transform Moving;
        public Vector3 Store;

        public void Add(Seat seat)
        {
            Seats.Add(seat);
            Spots.Add(new Spot { Position = seat.Position, Label = _ => seat.Free ? "Sit" : null, Use = player => player.Sit(seat) });
        }

        public Ladder LadderAt(Vector3 position)
        {
            foreach (var ladder in Ladders)
                if (ladder.Reaches(position)) return ladder;
            return null;
        }

        public Elevator ElevatorAt(Vector3 position)
        {
            foreach (var elevator in Elevators)
                if (elevator.Holds(position)) return elevator;
            return null;
        }

        /// The closest spot in reach that has something to offer this player.
        public Spot SpotNear(Player player, float reach)
        {
            Spot nearest = null;
            foreach (var spot in Spots)
            {
                var distance = Vector3.Distance(spot.Position, player.transform.position);
                if (distance < reach && spot.Label(player) != null) (nearest, reach) = (spot, distance);
            }
            return nearest;
        }
    }

    /// A player's two-storey house with a garage. Nothing takes damage on its lot.
    public class Home
    {
        public const float StoreyHeight = 3, RoofHeight = 6.2f;
        const float LotHalf = 11.5f, HouseOffset = 2.75f, Thick = 0.25f, GarageHeight = 3.4f;

        /// Footprint of the house and garage together, for the map.
        public static readonly Vector2 Size = new(15.5f, 8);

        public int Index { get; private set; }
        public float Yaw => root.eulerAngles.y;
        public Vector3 Center => At(HouseOffset, 0, 0);
        public Vector3 Spawn => At(-0.4f, 0, 8);
        /// The first parking spot, to one side so a second fits beside it later.
        public Vector3 Garage => At(6.45f, 0, 0);
        public Vector3 Desk => At(0.6f, StoreyHeight, 2.3f);
        public Vector3[] GarageSpots => Owns(Upgrade.GarageSpot) ? new[] { Garage, At(9, 0, 0) } : new[] { Garage };
        public Vector3 Driveway => At(7.75f, 0, 8.5f);
        public Vector3 BikeStand => At(-3.2f, 0, 7.2f);
        public Vector3 Roof => At(0, RoofHeight, 0);
        public Vector3 Fridge => At(-2.8f, 0, -2.4f);
        public Vector3 Bed => At(-1.5f, StoreyHeight, -0.9f);
        public Vector3 Wardrobe => At(0.1f, StoreyHeight, -2.6f);
        public Vector3 Mirror => At(2.5f, StoreyHeight, 2.5f);
        public Vector3 StairFoot => At(-4.2f, 0, 2.6f);
        public Door FrontDoor { get; private set; }
        public Door GarageDoor { get; private set; }

        Transform root;
        readonly Dictionary<Upgrade, GameObject> fittings = new();
        /// The chair at the computer.
        public Seat Chair { get; private set; }

        public bool Owns(Upgrade upgrade) => fittings[upgrade].activeSelf;

        public void Install(Upgrade upgrade, bool fitted = true) => fittings[upgrade].SetActive(fitted);

        public Vector3 At(float x, float y, float z) => root.TransformPoint(x, y, z);

        public bool Contains(Vector3 point)
        {
            var local = root.InverseTransformPoint(point);
            return Mathf.Abs(local.x - HouseOffset) < LotHalf && Mathf.Abs(local.z) < LotHalf && local.y < 12;
        }

        public bool InGarage(Vector3 point)
        {
            var local = root.InverseTransformPoint(point);
            return local.x > 5.3f && local.x < 10.2f && Mathf.Abs(local.z) < 3.7f && local.y < GarageHeight;
        }

        public static Home Create(Transform town, TownLayout layout, int index, Vector3 lot, float yaw)
        {
            var home = new Home { Index = index, root = Build.Group(town, $"Home {index + 1}") };
            var rotation = Quaternion.Euler(0, yaw, 0);
            home.root.SetLocalPositionAndRotation(lot + rotation * Vector3.left * HouseOffset, rotation);
            // The household's colour, as house paint would mix it.
            home.Construct(town, layout, Color.Lerp(Player.Colors[index], new Color(0.16f, 0.18f, 0.2f), 0.45f));
            layout.Homes.Add(home);
            layout.Footprints.Add((home.Center, Size, Player.Colors[index]));
            layout.Icons.Add((home.Center, MapIcon.Home, Player.Colors[index]));
            layout.Spots.Add(new Spot { Position = home.Fridge, Label = _ => home.Owns(Upgrade.Refrigerator) ? "Eat" : null, Use = player => player.Heal() });
            layout.Spots.Add(new Spot { Position = home.Bed, Label = _ => "Sleep", Use = player => player.Heal() });
            var computer = new Spot { Position = home.Desk, Label = player => player.Home == home ? "Computer" : null, Options = home.Catalog, Choose = home.Order };
            layout.Spots.Add(computer);
            home.Chair.Desk = computer;
            layout.Spots.Add(new Spot { Position = home.Wardrobe, Label = player => player.Home == home ? "Wardrobe" : null, Use = player => player.Open(Panels.Wardrobe(player)) });
            layout.Spots.Add(new Spot
            {
                Position = home.Mirror,
                Label = player => player.Home == home ? "Mirror" : null,
                Use = player => player.Open(Panels.Appearance(player, "Mirror", "Done", () => player.Open(null))),
            });
            return home;
        }

        /// The computer's shopping list for this home.
        (string row, string offer)[] Catalog(Player player)
        {
            var catalog = new List<(string, string)>();
            foreach (var upgrade in HomeUpgrades.All)
            {
                var (name, price) = (Upgrades.Name(upgrade), Upgrades.Price(upgrade));
                var offer = Owns(upgrade) ? $"{name}: owned" : player.Cash < price ? "Not enough cash" : $"Buy {name} ${price}";
                catalog.Add(($"{name}   {(Owns(upgrade) ? "owned" : "$" + price)}", offer));
            }
            return catalog.ToArray();
        }

        void Order(Player player, int choice)
        {
            var upgrade = (Upgrade)choice;
            if (!Owns(upgrade) && player.Spend(Upgrades.Price(upgrade))) Install(upgrade);
        }

        /// Builds something the home doesn't have yet. It stays hidden until bought, outside the merged town meshes.
        void Fitting(TownLayout layout, Upgrade upgrade, System.Action<Transform> furnish)
        {
            var group = Build.Group(layout.Moving, Upgrades.Name(upgrade));
            group.SetPositionAndRotation(root.position, root.rotation);
            furnish(group);
            group.gameObject.SetActive(false);
            fittings[upgrade] = group.gameObject;
        }

        void Box(float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = true) =>
            Build.Part(root, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);

        void Lamp(float x, float y, float z) => Build.Lamp(root, new Vector3(x, y, z), 9, 4);

        void Wall(float x0, float z0, float x1, float z1, float bottom, float top, Color color, params Build.Gap[] gaps) =>
            Build.Wall(root, new Vector3(x0, 0, z0), new Vector3(x1, 0, z1), bottom, top, Thick, color, color == Clapboard ? Walls.Style.Siding : null, gaps);

        /// The colour of a home's outer walls, which are boarded; inside walls are plain.
        static readonly Color Clapboard = new(0.93f, 0.9f, 0.82f);

        /// A door given in the house's own coordinates.
        Door Hang(TownLayout layout, Vector3 center, Vector3 size, Vector3 slide, Color color, bool locked, float reach = 3)
        {
            var span = root.TransformVector(size);
            return Door.Create(layout, root.TransformPoint(center), new Vector3(Mathf.Abs(span.x), Mathf.Abs(span.y), Mathf.Abs(span.z)),
                root.TransformDirection(slide), color, locked ? Index : null, reach);
        }

        void Construct(Transform town, TownLayout layout, Color trim)
        {
            Color walls = Clapboard, inner = new(0.86f, 0.84f, 0.8f), wood = new(0.55f, 0.4f, 0.25f),
                concrete = new(0.62f, 0.62f, 0.6f);
            var full = StoreyHeight * 2;
            var edge = 4 - Thick / 2;
            var side = 5 - Thick / 2;
            var up = StoreyHeight;

            // Shell, one storey at a time so each can have its own windows and doors.
            Wall(-5, edge, 5, edge, 0, up, walls, Build.Gap.Door(4, 5.2f, 0, 2.2f), Build.Gap.Window(6.6f, 8.6f, 0.9f, 2.1f));
            Wall(-5, edge, 5, edge, up, full, walls, Build.Gap.Window(1, 3, up + 0.9f, up + 2.1f), Build.Gap.Window(6.6f, 8.6f, up + 0.9f, up + 2.1f));
            Wall(-5, -edge, 5, -edge, 0, up, walls, Build.Gap.Window(3.5f, 6.5f, 1.2f, 2.2f));
            Wall(-5, -edge, 5, -edge, up, full, walls, Build.Gap.Window(2, 5, up + 0.9f, up + 2.1f), Build.Gap.Window(7.5f, 8.5f, up + 1.4f, up + 2.1f));
            Wall(-side, -4, -side, 4, 0, full, walls);
            Wall(side, -4, side, 4, 0, up, walls, Build.Gap.Door(4.5f, 5.6f, 0, 2.2f));
            Wall(side, -4, side, 4, up, full, walls, Build.Gap.Window(5, 7, up + 0.9f, up + 2.1f));

            // Floors and inner walls stop at the inside face of the shell, or they show through outside.
            Box(0.625f, 2.9f, 0, 8.25f, 0.2f, 7.5f, wood);
            Box(-4.125f, 2.9f, -3.225f, 1.25f, 0.2f, 1.05f, wood);
            Box(-4.125f, 2.9f, 2.825f, 1.25f, 0.2f, 1.85f, wood);
            // No overhang: an eave would block the top of the ladder.
            Box(0, RoofHeight - 0.1f, 0, 10, 0.2f, 8, inner);
            Build.Lay(root, new Vector3(0, RoofHeight, 0), new Vector2(10, 8), Walls.Surface.Gravel, concrete);
            Build.Surface(Build.Part(root, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(9.5f, 0.04f, 7.5f), wood), Walls.Surface.Planks, wood);

            // Stairs: steps to look at, one smooth ramp to walk on, and a wall that doubles as the upstairs rail.
            for (var step = 0; step < 12; step++)
                Box(-4.25f, 0.125f * (step + 1), 1.5f - 0.35f * (step + 0.5f), 1.2f, 0.25f * (step + 1), 0.35f, wood, solid: false);
            var ramp = Build.Group(root, "Stairs").gameObject.AddComponent<BoxCollider>();
            ramp.transform.SetLocalPositionAndRotation(new Vector3(-4.25f, 1.42f, -0.6f), Quaternion.Euler(35.5f, 0, 0));
            ramp.size = new Vector3(1.3f, 0.2f, 5.2f);
            Box(-3.5f, 2, -0.6f, 0.15f, 4, 4.2f, inner);
            Box(-4.125f, 3.5f, 1.9f, 1.25f, 1, 0.1f, inner);

            // Downstairs: living room in front, kitchen and half bathroom behind.
            Box(-2.25f, 1.4f, -0.5f, 2.5f, 2.8f, 0.2f, inner);
            Box(1.5f, 1.4f, -0.5f, 3, 2.8f, 0.2f, inner);
            Box(4.35f, 1.4f, -0.5f, 0.9f, 2.8f, 0.2f, inner);
            Box(2.2f, 1.4f, -2.125f, 0.2f, 2.8f, 3.25f, inner);
            // A new home is nearly bare: kitchen cabinets and bathrooms, nothing else downstairs.
            Furniture.Kitchen(root, new Vector3(0, 0, -3.43f), 0);
            Furniture.Toilet(root, new Vector3(4.2f, 0, -3.35f), 0);
            Furniture.Basin(root, new Vector3(2.85f, 0, -3.45f), 0);

            Furniture.Rug(root, new Vector3(1.5f, 0.05f, 1.7f), 3.2f, 2, Color.Lerp(trim, Color.gray, 0.4f));
            Furniture.Picture(root, new Vector3(-2.25f, 1.6f, -0.38f), 0, index: 1);
            Furniture.Rug(root, new Vector3(-1.4f, up, -0.6f), 2.2f, 1.6f, new Color(0.45f, 0.24f, 0.2f));
            Furniture.Picture(root, new Vector3(1.38f, up + 1.7f, -1.2f), -90, index: 2);

            // Upstairs: bedroom and bathroom.
            Box(1.5f, 4.4f, -1.875f, 0.2f, 2.8f, 3.75f, inner);
            Box(1.5f, 4.4f, 2.375f, 0.2f, 2.8f, 2.75f, inner);
            // A mattress on the floor to sleep on, and a desk with the computer that orders everything else.
            Furniture.Mattress(root, new Vector3(-1.5f, up, -2.6f), 0);
            Furniture.Desk(root, new Vector3(0.6f, up, 3.35f), 0);
            Chair = Furniture.OfficeChair(root, layout, new Vector3(0.6f, up, 2.75f), 0, new Vector3(-0.9f, 0, -0.2f));

            Fitting(layout, Upgrade.Refrigerator, group => Furniture.Refrigerator(group, new Vector3(-2.8f, 0, -3.36f), 0));
            Fitting(layout, Upgrade.Couch, group => Furniture.Couch(group, layout, new Vector3(1.5f, 0, 2.95f), 180, () => Owns(Upgrade.Couch)));
            Fitting(layout, Upgrade.TV, group => Furniture.Television(group, new Vector3(1.5f, 0, -0.18f), 0));
            Fitting(layout, Upgrade.GarageSpot, group =>
            {
                Build.Part(group, PrimitiveType.Cube, new Vector3(7.75f, 0.05f, 0), new Vector3(0.12f, 0.02f, 7), new Color(0.95f, 0.8f, 0.2f));
                Build.Part(group, PrimitiveType.Cube, new Vector3(7.75f, 2.3f, -3.55f), new Vector3(4.5f, 0.1f, 0.5f), wood);
            });
            // A wardrobe in the bedroom and a mirror in the bathroom, on either side of the wall between them.
            Furniture.Wardrobe(root, new Vector3(0.99f, up, -2.6f), -90);
            Furniture.Mirror(root, new Vector3(1.62f, 4.55f, 2.5f), 90);
            Furniture.Bathtub(root, new Vector3(3.4f, up, -3.15f), 0);
            Furniture.Toilet(root, new Vector3(4.35f, up, 1), -90);
            Furniture.Basin(root, new Vector3(2.4f, up, 3.4f), 180);
            Lamp(0.5f, 2.4f, 1.5f);
            Lamp(-0.5f, 5.3f, 0.5f);

            // Shutters and sills at the front windows, shrubs beneath, a step, a porch lamp and a mailbox.
            foreach (var (x, y) in new[] { (2.6f, 1.5f), (2.6f, up + 1.5f), (-3, up + 1.5f) })
            {
                foreach (var offset in new[] { -1.2f, 1.2f }) Box(x + offset, y, 4.03f, 0.36f, 1.3f, 0.05f, trim, solid: false);
                Box(x, y - 0.66f, 4.07f, 2.3f, 0.08f, 0.16f, inner, solid: false);
            }
            foreach (var x in new[] { 1.9f, 3.3f })
                Props.Place(root, "Shrub", new Vector3(x, 0, 4.6f), x * 90, new Color(0.25f, 0.4f, 0.17f), 1.1f);
            Box(-0.4f, 0.08f, 4.5f, 1.8f, 0.16f, 0.9f, concrete, solid: false);
            Box(0.75f, 2, 4.06f, 0.16f, 0.26f, 0.12f, new Color(1, 0.95f, 0.7f), solid: false);
            Box(0.9f, 0.5f, 10.6f, 0.08f, 1, 0.08f, wood, solid: false);
            Box(0.9f, 1.08f, 10.6f, 0.26f, 0.22f, 0.46f, trim, solid: false);

            // Outside: a door frame in the player's colour, a path, and a helipad on the roof.
            Box(-0.4f, 2.3f, 4.1f, 1.6f, 0.15f, 0.2f, trim, solid: false);
            Build.Surface(Build.Part(root, PrimitiveType.Cube, new Vector3(-0.4f, 0.03f, 7.5f), new Vector3(1.4f, 0.04f, 7), concrete), Walls.Surface.Paving, concrete);
            Build.Part(root, PrimitiveType.Cylinder, new Vector3(0, RoofHeight + 0.01f, 0), new Vector3(5, 0.01f, 5), trim);
            Town.Ladder(town, layout, At(-5, 0, -2.5f), root.TransformDirection(Vector3.left), RoofHeight);

            // Garage on the side, tall enough for the truck, with a window and a door through to the house.
            Wall(5, -edge, 10.5f, -edge, 0, GarageHeight, walls);
            Wall(10.5f - Thick / 2, -4, 10.5f - Thick / 2, 4, 0, GarageHeight, walls, Build.Gap.Window(3, 5, 1.2f, 2.2f));
            Wall(5, edge, 10.5f, edge, 0, GarageHeight, walls, Build.Gap.Door(0.75f, 4.75f, 0, 3.1f));
            Box(7.75f, GarageHeight + 0.1f, 0, 5.5f, 0.2f, 8, concrete);
            Box(7.75f, 0.03f, 0, 5, 0.04f, 7.5f, concrete, solid: false);
            Build.Surface(Build.Part(root, PrimitiveType.Cube, new Vector3(7.75f, 0.03f, 7.6f), new Vector3(4, 0.04f, 7.5f), concrete), Walls.Surface.Paving, concrete);

            // Doors: the front and garage doors open only for this home's player.
            FrontDoor = Hang(layout, new Vector3(-0.4f, 1.1f, edge), new Vector3(1.2f, 2.2f, 0.1f), Vector3.right, trim, locked: true);
            GarageDoor = Hang(layout, new Vector3(7.75f, 1.55f, edge), new Vector3(4, 3.1f, 0.1f), Vector3.up, trim, locked: true, reach: 7);
            Hang(layout, new Vector3(side, 1.1f, 1.05f), new Vector3(0.1f, 2.2f, 1.1f), Vector3.forward, wood, locked: false);
            Hang(layout, new Vector3(3.45f, 1.1f, -0.5f), new Vector3(0.9f, 2.2f, 0.1f), Vector3.right, wood, locked: false);
            Hang(layout, new Vector3(1.5f, StoreyHeight + 1.1f, 0.5f), new Vector3(0.1f, 2.2f, 1), Vector3.forward, wood, locked: false);

            // Bicycle stand by the front path.
            foreach (var x in new[] { -3.9f, -2.5f })
                Box(x, 0.45f, 6.4f, 0.08f, 0.9f, 0.08f, concrete);
            Box(-3.2f, 0.9f, 6.4f, 1.5f, 0.08f, 0.08f, concrete, solid: false);
        }
    }
}
