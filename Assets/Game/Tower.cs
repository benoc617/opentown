using UnityEngine;

namespace OpenTown
{
    /// A building you can go inside: a shop at street level, floors above joined by stairs and an
    /// elevator, glass windows all round, and a door out onto the roof.
    public class Tower
    {
        public enum Business { Shop, FishMarket, Diner, Grocery, Clothes, Cafe, Post, Toys }

        public const float Storey = 4, Half = 9;
        const float Wall = 0.4f, Inner = Half - Wall, Line = Half - Wall / 2;
        // The stairwell has two lanes side by side; flights alternate between them, zig-zagging up.
        const float LaneA = -7.9f, LaneB = -6.5f, LaneHalf = 0.7f, CoreEdge = -5.8f, FlightLow = -7.2f, FlightHigh = -1.5f;
        const float ShaftLeft = -3, ShaftRight = -0.6f, ShaftFront = -6.2f;

        public Vector3 Center { get; private set; }
        public int Floors { get; private set; }
        public float RoofHeight => Floors * Storey;
        public Elevator Lift { get; private set; }
        /// Where the first flight of stairs starts, and where the last one comes out under the roof hut.
        public Vector3 StairFoot => Center + new Vector3(LaneA, 0, -8);
        public Vector3 RoofLanding => Center + new Vector3(Lane(Floors - 1), RoofHeight, TopEnd(Floors - 1) + (Rises(Floors - 1) ? 0.7f : -0.7f));

        public Transform Root => root;

        Transform root;
        Color paint;
        static readonly Color inner = new(0.86f, 0.84f, 0.8f), floor = new(0.8f, 0.72f, 0.58f), wood = new(0.5f, 0.35f, 0.22f),
            awning = new(0.9f, 0.25f, 0.3f), concrete = Palette.Concrete;

        /// Even flights climb toward +Z in lane A; odd ones come back toward -Z in lane B.
        static bool Rises(int flight) => flight % 2 == 0;
        static float Lane(int flight) => Rises(flight) ? LaneA : LaneB;
        static float TopEnd(int flight) => Rises(flight) ? FlightHigh : FlightLow;

        /// The toy shop: one of each thing on the counter, each with its own place to buy it, and a zapper for a sign.
        void FitToys(TownLayout layout)
        {
            Figure.Create(root, Looks.RandomLook(21), Looks.RandomOutfit(21)).Root.localPosition = new Vector3(3, 0, -7.4f);
            var stock = new[] { (Item.FoamBat, 30, false), (Item.Zapper, 150, false), (Item.Balloon, 5, true) };
            for (var i = 0; i < stock.Length; i++)
            {
                var (toy, price, many) = stock[i];
                var x = 1.2f + i * 1.8f;
                var shown = Items.Model(root, toy);
                shown.localPosition = new Vector3(x, 1.15f, -6);
                shown.localScale = Vector3.one * 1.5f;
                layout.Spots.Add(new Spot
                {
                    Position = Center + new Vector3(x, 0, -4.8f),
                    // One bat and one zapper is plenty; balloons are bought as many times as there is room for.
                    Label = player => !many && player.Pack.Has(toy) ? $"You have a {Items.Name(toy).ToLowerInvariant()}"
                        : player.Cash < price ? "Not enough cash" : $"Buy {Items.Name(toy).ToLowerInvariant()} ${price}",
                    Use = player =>
                    {
                        if ((!many && player.Pack.Has(toy)) || !player.Pack.HasRoom || !player.Spend(price)) return;
                        player.Pack.Receive(toy);
                    },
                });
            }
            var sign = Items.Model(root, Item.Zapper);
            sign.localPosition = new Vector3(Half + 0.9f, 4.8f, -1.5f);
            sign.localScale = Vector3.one * 7;
            layout.ToyCounter = Center + new Vector3(1.2f, 0, -4.8f);
        }

        /// The clothes store: a clerk, dressed mannequins in the window, and a T-shirt for a sign.
        void FitClothes(TownLayout layout)
        {
            Figure.Create(root, Looks.RandomLook(9), Looks.RandomOutfit(9)).Root.localPosition = new Vector3(3, 0, -7.4f);
            for (var i = 0; i < 3; i++)
            {
                Furniture.ClothesRack(root, new Vector3(-3.4f + i * 2.9f, 0, 7.4f - i % 2 * 2.6f), i % 2 * 90);
                var stand = new Vector3(6.6f, 0.2f, 3.2f + i * 1.9f);
                Box(stand.x, 0.1f, stand.z, 1, 0.2f, 1, wood);
                var mannequin = Figure.Create(root, new Appearance { Skin = 0, Hair = 5 }, Looks.RandomOutfit(40 + i * 3)).Root;
                mannequin.SetLocalPositionAndRotation(stand, Quaternion.Euler(0, 90, 0));
            }
            var pink = MapView.IconColor(MapIcon.Clothes);
            Box(Half + 0.9f, 5.6f, 0, 0.2f, 2.4f, 2, pink, solid: false);
            Box(Half + 0.9f, 6.4f, 0, 0.2f, 0.8f, 3.6f, pink, solid: false);
            layout.ClothesCounter = Center + new Vector3(3, 0, -4.8f);
            layout.Spots.Add(new Spot { Position = layout.ClothesCounter, Label = _ => "Browse clothes", Use = player => player.Open(Panels.Store(player)) });
        }

        public static Tower Create(Transform town, TownLayout layout, Vector3 center, int floors, Color paint, Business business = Business.Shop)
        {
            var tower = new Tower { Center = center, Floors = floors, paint = paint, root = Build.Group(town, "Tower") };
            tower.root.localPosition = center;
            for (var level = 0; level < floors; level++) tower.Level(level, layout);
            tower.Roof(layout);

            // Street level: a shop floor, counter, awning and sliding entrance on the +X face.
            Build.Surface(Build.Part(tower.root, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(Inner * 2, 0.04f, Inner * 2), floor), Walls.Surface.Planks, floor);
            layout.Addresses.Add(center + Vector3.right * (Half + 2.5f));
            if (business == Business.Post) DeliveryJob.Fit(layout, center + new Vector3(3, 0, -4.8f), Item.Parcel, "parcel");
            if (business == Business.Diner) DeliveryJob.Fit(layout, center + new Vector3(6.5f, 0, 3), Item.Pizza, "pizza");
            if (business is Business.Shop or Business.FishMarket or Business.Clothes or Business.Post or Business.Toys) Furniture.Counter(tower.root, new Vector3(3, 0, -6), 5, 0.9f);
            if (business == Business.Shop)
                foreach (var x in new[] { -2.4f, 2.4f }) Furniture.Shelves(tower.root, new Vector3(x, 0, 8.2f), 180, 4);
            if (business == Business.FishMarket) layout.FishMarket = FishMarket.Fit(tower, layout);
            if (business == Business.Diner) layout.Diner = ServiceJob.Fit(tower, layout, Item.Burger, Item.Fries, Item.Drink);
            if (business == Business.Grocery) layout.Grocery = ServiceJob.Fit(tower, layout, Item.Apple, Item.Bread, Item.Milk);
            if (business == Business.Cafe) layout.Cafe = ServiceJob.Fit(tower, layout, Item.Coffee, Item.Cake, Item.Sandwich);
            if (business == Business.Clothes) tower.FitClothes(layout);
            if (business == Business.Toys) tower.FitToys(layout);
            if (business == Business.Post)
            {
                // Parcels stacked behind the counter and a big one over the door for a sign.
                for (var stack = 0; stack < 6; stack++)
                    Items.Model(tower.root, Item.Parcel).SetLocalPositionAndRotation(new Vector3(0.8f + stack % 3 * 1.3f, 0.2f + stack / 3 * 0.55f, -7.9f), Quaternion.Euler(0, stack * 23, 0));
                var sign = Items.Model(tower.root, Item.Parcel);
                sign.localPosition = new Vector3(Half + 0.9f, 4.6f, 0);
                sign.localScale = Vector3.one * 5;
            }
            if (business != Business.Shop)
            {
                // Workplaces are damage-free and show up as places to go on the map.
                layout.SafeZones.Add(new Bounds(center + Vector3.up * (tower.RoofHeight / 2), new Vector3(Half * 2, tower.RoofHeight, Half * 2)));
                layout.Landmarks.Add(center + Vector3.right * (Half + 3));
            }
            tower.Box(Half + 0.8f, 3.3f, 0, 1.6f, 0.15f, Town.DoorWidth + 1, awning, solid: false);
            Door.Create(layout, center + new Vector3(Line, 1.5f, 0), new Vector3(0.1f, 3, Town.DoorWidth), Vector3.forward, awning, reach: 6);

            // Elevator shaft against the back wall.
            Build.Wall(tower.root, new Vector3(ShaftLeft, 0, -Inner), new Vector3(ShaftLeft, 0, ShaftFront), 0, tower.RoofHeight, 0.15f, inner);
            Build.Wall(tower.root, new Vector3(ShaftRight, 0, -Inner), new Vector3(ShaftRight, 0, ShaftFront), 0, tower.RoofHeight, 0.15f, inner);
            tower.Lift = Elevator.Create(layout, center + new Vector3((ShaftLeft + ShaftRight) / 2, 0, (ShaftFront - Inner) / 2), floors);

            var icon = business switch
            {
                Business.FishMarket => MapIcon.FishMarket,
                Business.Diner => MapIcon.Diner,
                Business.Grocery => MapIcon.Grocery,
                Business.Clothes => MapIcon.Clothes,
                Business.Cafe => MapIcon.Cafe,
                Business.Post => MapIcon.Post,
                Business.Toys => MapIcon.Toys,
                _ => MapIcon.Shop,
            };
            layout.Icons.Add((center, icon, MapView.IconColor(icon)));
            layout.Towers.Add(tower);
            layout.Shops.Add(center);
            layout.CashSpots.Add(center + new Vector3(-2, 0, 4));
            return tower;
        }

        void Box(float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = true) =>
            Build.Part(root, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);

        void Slab(float x0, float x1, float z0, float z1, float top, Color color)
        {
            Box((x0 + x1) / 2, top - 0.1f, (z0 + z1) / 2, x1 - x0, 0.2f, z1 - z0, inner);
            Build.Lay(root, new Vector3((x0 + x1) / 2, top, (z0 + z1) / 2), new Vector2(x1 - x0, z1 - z0), color == concrete ? Walls.Surface.Gravel : Walls.Surface.Planks, color);
        }

        /// The floor at a level, leaving holes for the flight that arrives there and for the elevator.
        void Deck(int level, bool roof)
        {
            var top = level * Storey;
            var edge = roof ? Half : Inner;
            var color = roof ? concrete : floor;
            Slab(CoreEdge, edge, ShaftFront, edge, top, color);
            Slab(roof ? CoreEdge : ShaftRight, edge, -edge, ShaftFront, top, color);
            if (!roof) Slab(CoreEdge, ShaftLeft, -edge, ShaftFront, top, color);
            Slab(-edge, CoreEdge, FlightHigh + 1.4f, edge, top, color);
            Slab(-edge, CoreEdge, -edge, FlightLow, top, color);
            Slab(-edge, CoreEdge, FlightHigh, FlightHigh + 1.4f, top, color);

            // Solid floor under the next flight; a rail across the open end of the hole the last one came up.
            var arriving = level - 1;
            var solidLane = Lane(arriving + 1);
            Slab(solidLane - LaneHalf, solidLane + LaneHalf, FlightLow, FlightHigh, top, color);
            Box(Lane(arriving), top + 0.5f, Rises(arriving) ? FlightLow : FlightHigh, LaneHalf * 2, 1, 0.1f, inner);
        }

        void Level(int level, TownLayout layout)
        {
            var bottom = level * Storey;
            var top = bottom + Storey;
            if (level > 0) Deck(level, roof: false);
            // Upper floors are offices: a pair of desks by the window and a plant in the corner.
            if (level > 0)
            {
                foreach (var x in new[] { 1.2f, 5 })
                {
                    Furniture.Desk(root, new Vector3(x, bottom, 7.2f), 0);
                    Furniture.OfficeChair(root, layout, new Vector3(x, bottom, 6.55f), 0, new Vector3(0, 0, -0.9f));
                }
                Furniture.Plant(root, new Vector3(7.8f, bottom, 7.8f));
                Furniture.Rug(root, new Vector3(3, bottom, 5.6f), 6.4f, 2.6f, Color.Lerp(paint, Color.black, 0.45f));
                Furniture.Picture(root, new Vector3(CoreEdge + 0.08f, bottom + 1.7f, -4), 90, level);
                Furniture.Shelves(root, new Vector3(4, bottom, -8.2f), 0, 3);
            }

            // A darker band marks each floor line outside, flush enough not to trouble anyone on a ladder.
            var band = Color.Lerp(paint, Color.black, 0.3f);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(0, top - 0.2f, side * Half, Half * 2, 0.4f, 0.1f, band, solid: false);
                Box(side * Half, top - 0.2f, 0, 0.1f, 0.4f, Half * 2, band, solid: false);
            }
            foreach (var corner in new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) })
                Box(corner.x * Half, bottom + Storey / 2, corner.z * Half, 0.9f, Storey, 0.9f, Color.Lerp(paint, Color.white, 0.25f), solid: false);

            // Outer walls with a band of glass; the street door is on the +X face at ground level.
            var window = Build.Gap.Window(1.5f, Half * 2 - 1.5f, bottom + 1, bottom + 2.8f);
            var corners = new[] { new Vector3(-Half, 0, -Line), new Vector3(Half, 0, -Line), new Vector3(-Line, 0, -Half), new Vector3(-Line, 0, Half) };
            Build.Wall(root, corners[0], corners[1], bottom, top, Wall, paint, Walls.Style.Stone, window);
            Build.Wall(root, -corners[1], -corners[0], bottom, top, Wall, paint, Walls.Style.Stone, window);
            Build.Wall(root, corners[2], corners[3], bottom, top, Wall, paint, Walls.Style.Stone, window);
            if (level > 0) Build.Wall(root, -corners[3], -corners[2], bottom, top, Wall, paint, Walls.Style.Stone, window);
            else
                Build.Wall(root, -corners[3], -corners[2], bottom, top, Wall, paint, Walls.Style.Stone,
                    Build.Gap.Window(1.5f, 6.5f, 1, 2.8f), Build.Gap.Door(Half - Town.DoorWidth / 2, Half + Town.DoorWidth / 2, 0, 3), Build.Gap.Window(11.5f, 16.5f, 1, 2.8f));

            // Stairwell: a wall to the room, a divider between the lanes, and this level's flight.
            Build.Wall(root, new Vector3(CoreEdge, 0, FlightLow), new Vector3(CoreEdge, 0, FlightHigh), bottom, top, 0.15f, inner);
            Build.Wall(root, new Vector3(LaneA + LaneHalf, 0, FlightLow), new Vector3(LaneA + LaneHalf, 0, FlightHigh), bottom, top, 0.1f, inner);
            var run = FlightHigh - FlightLow;
            var flight = Build.Part(root, PrimitiveType.Cube, new Vector3(Lane(level), bottom + Storey / 2 - 0.08f, (FlightLow + FlightHigh) / 2),
                new Vector3(LaneHalf * 2 - 0.1f, 0.2f, Mathf.Sqrt(run * run + Storey * Storey)), wood, solid: true);
            flight.transform.localRotation = Quaternion.Euler((Rises(level) ? -1 : 1) * Mathf.Atan2(Storey, run) * Mathf.Rad2Deg, 0, 0);

            // Elevator doorway.
            Build.Wall(root, new Vector3(ShaftLeft, 0, ShaftFront), new Vector3(ShaftRight, 0, ShaftFront), bottom, top, 0.15f, inner,
                Build.Gap.Door(0.4f, 2, bottom, bottom + 2.4f));

            Build.Lamp(root, new Vector3(2, top - 0.6f, 2), 14, 5);
        }

        /// The roof deck and a hut over the stairwell with a door onto the roof.
        void Roof(TownLayout layout)
        {
            Deck(Floors, roof: true);
            var bottom = RoofHeight;
            var top = bottom + 2.6f;
            var last = Floors - 1;
            var doorway = TopEnd(last) + (Rises(last) ? 0.7f : -0.7f);
            var along = doorway + Half;
            Build.Wall(root, new Vector3(CoreEdge, 0, -Half), new Vector3(CoreEdge, 0, FlightHigh + 1.4f), bottom, top, 0.2f, paint,
                Build.Gap.Door(along - 0.6f, along + 0.6f, bottom, bottom + 2.2f));
            Build.Wall(root, new Vector3(-Half, 0, FlightHigh + 1.4f), new Vector3(CoreEdge, 0, FlightHigh + 1.4f), bottom, top, 0.2f, paint);
            Build.Wall(root, new Vector3(-Half, 0, -Half + 0.1f), new Vector3(CoreEdge, 0, -Half + 0.1f), bottom, top, 0.2f, paint);
            Build.Wall(root, new Vector3(-Half + 0.1f, 0, -Half), new Vector3(-Half + 0.1f, 0, FlightHigh + 1.4f), bottom, top, 0.2f, paint);
            Slab(-Half, CoreEdge + 0.1f, -Half, FlightHigh + 1.5f, top + 0.2f, concrete);
            Door.Create(layout, Center + new Vector3(CoreEdge, bottom + 1.1f, doorway), new Vector3(0.1f, 2.2f, 1.2f), Vector3.forward, awning);
        }
    }
}
