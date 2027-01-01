using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    public static class Town
    {
        public const float HalfSize = 190, RoadWidth = 10, RoadReach = 155;
        /// The town runs from South to North along Z: Central Square, the grid, then Old Town.
        public const float North = 430, South = -1010, Length = North - South, MapSpan = 1500;
        /// Which way real north lies, in degrees clockwise from +Z. The world is laid out so that the avenue
        /// from Central Square runs straight down the grid's west side, which turns the compass by this much.
        public const float NorthBearing = 52;
        /// The world's west edge, beyond the river, and its east edge, out at sea.
        public const float WestEdge = -420, East = 570, Width = East - WestEdge;
        public static readonly Vector3 Center = new((East + WestEdge) / 2, 0, (North + South) / 2);
        /// South of the marina the land runs on east as a headland: The Port, and north of it the blocks that
        /// join the grid to Hampshire Street. The sea lies north
        /// and east of it, shelving over the same distance as off the main shore.
        public const float HeadEast = 520, HeadNorth = -30, Beach = HalfSize - Shore;

        /// How far a point at sea is from the nearest land; zero or less on land.
        public static float Offshore(Vector3 point)
        {
            if (point.z <= HeadNorth) return point.x - HeadEast;
            var north = point.x <= HeadEast ? point.z - HeadNorth : new Vector2(point.x - HeadEast, point.z - HeadNorth).magnitude;
            return Mathf.Min(point.x - Shore, north);
        }
        /// The sea lies east of the shore; its bed slopes down to SeaDepth at the edge of the world.
        public const float Shore = 160, WaterLevel = -0.5f, SeaDepth = 4.5f;
        /// The buildings fitted out as workplaces: the one nearest the sea and the one north of the homes.
        public static readonly Vector3 FishMarketSite = new(102, 0, 42), DinerSite = new(-78, 0, 42), GrocerySite = new(42, 0, -18), ClothesSite = new(42, 0, 42), AutoSite = new(42, 0, -42), PostSite = new(102, 0, -78), ToySite = new(-78, 0, -78);

        public const float ShopHalf = Tower.Half, DoorWidth = 3;
        /// Heights of the thin slabs on the ground: paving lowest, asphalt over it, painted markings on top.
        static bool Batched => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-batched") >= 0 || System.Environment.GetEnvironmentVariable("OPENTOWN_BATCHED") == "1";

        public const float PavingHeight = 0.02f, RoadHeight = 0.03f, MarkingHeight = 0.04f;
        /// How far short of a junction's middle the centre line stops, leaving the crossing clear.
        public const float CenterLineGap = 9;
        public static readonly Color CenterLine = new(0.95f, 0.78f, 0.15f);
        public static readonly float[] RoadLines = { -120, -60, 0, 60, 120 };
        public static readonly Vector3 ParkCenter = new(-30, 0, -30), HomesCenter = new(-90, 0, -30), StoreCenter = new(-30, 0, -90);

        const float FloorSpacing = 3.5f;

        static readonly Color grass = Palette.Grass, park = Palette.Lawn,
            asphalt = Palette.Asphalt, paving = Palette.Paving,
            glass = Palette.Windows, steel = Palette.Steel,
            block = new(0.55f, 0.55f, 0.6f), sand = Palette.Sand, sea = new(0.2f, 0.48f, 0.78f, 0.6f);

        static readonly Color[] paints =
        {
            new(0.74f, 0.6f, 0.47f), new(0.55f, 0.6f, 0.65f), new(0.78f, 0.71f, 0.55f),
            new(0.6f, 0.36f, 0.29f), new(0.62f, 0.66f, 0.57f), new(0.66f, 0.45f, 0.37f),
        };

        /// Centre of the road intersection at this grid node.
        public static Vector3 Crossing(Vector2Int node) => new(RoadLines[node.x], 0, RoadLines[node.y]);


        public static TownLayout Create(Transform root)
        {
            var town = Build.Group(root, "Town");
            var layout = new TownLayout { Moving = Build.Group(root, "Moving") };
            var beach = HalfSize - Shore;
            // Grass in rectangles (X from, to; Z from, to): east of the river whole, west of it laid round the lake.
            var lake = Water.Lake;
            foreach (var (west, east, south, north) in new[]
                     {
                         (West.RiverEast, Shore, West.JogSouth, North), (West.RiverEast - West.Jog, Shore, South, West.JogSouth), (Shore, HeadEast, South, HeadNorth),
                         (WestEdge, West.RiverWest, West.JogNorth, lake.yMin), (WestEdge, West.RiverWest - West.Jog, South, West.JogNorth), (WestEdge, West.RiverWest, lake.yMax, North),
                         (WestEdge, lake.xMin, lake.yMin, lake.yMax), (lake.xMax, West.RiverWest, lake.yMin, lake.yMax),
                     })
                Build.Surface(Build.Part(town, PrimitiveType.Plane, new Vector3((west + east) / 2, 0, (south + north) / 2), new Vector3((east - west) / 10, 1, (north - south) / 10), grass, solid: true), Walls.Surface.Grass, grass);
            // Each shore is a one-metre slab tilted so its top runs from the water's edge down to the sea bed,
            // which is a flat floor under all of it.
            var slope = Mathf.Atan2(SeaDepth, beach) * Mathf.Rad2Deg;
            void Shelf(Vector3 edge, Vector3 outward, float length)
            {
                var bed = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(Mathf.Sqrt(beach * beach + SeaDepth * SeaDepth), 1, length), sand, solid: true).transform;
                bed.localRotation = Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up)) * Quaternion.Euler(0, 0, -slope);
                bed.localPosition = edge + outward * (beach / 2) + Vector3.down * (SeaDepth / 2) - bed.up * 0.5f;
            }
            Shelf(new Vector3(Shore, 0, (HeadNorth + North) / 2), Vector3.right, North - HeadNorth);
            Shelf(new Vector3((Shore + HeadEast) / 2, 0, HeadNorth), Vector3.forward, HeadEast - Shore);
            Shelf(new Vector3(HeadEast, 0, (South + HeadNorth) / 2), Vector3.right, HeadNorth - South);
            Build.Part(town, PrimitiveType.Cube, new Vector3((Shore + East) / 2, -SeaDepth - 0.5f, Center.z), new Vector3(East - Shore, 1, Length), sand, solid: true);
            Build.Water(Build.Part(town, PrimitiveType.Plane, new Vector3((Shore + East) / 2, WaterLevel, Center.z), new Vector3((East - Shore) / 10, 1, Length / 10), sea));
            Build.Surface(Build.Part(town, PrimitiveType.Cube, ParkCenter + Vector3.up * 0.01f, new Vector3(50, 0.02f, 50), park), Walls.Surface.Grass, park);

            foreach (var line in RoadLines)
            {
                Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3(line, RoadHeight, 0), new Vector3(RoadWidth, 0.04f, RoadReach * 2), asphalt), Walls.Surface.Asphalt, asphalt);
                Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3(0, RoadHeight, line), new Vector3(RoadReach * 2, 0.04f, RoadWidth), asphalt), Walls.Surface.Asphalt, asphalt);
                // A sidewalk each side, lying under the asphalt so the streets it meets cut cleanly across it.
                foreach (var side in new[] { -RoadGraph.WalkOffset, RoadGraph.WalkOffset })
                {
                    Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3(line + side, PavingHeight, 0), new Vector3(2.5f, 0.04f, RoadReach * 2), paving), Walls.Surface.Paving, paving);
                    Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3(0, PavingHeight, line + side), new Vector3(RoadReach * 2, 0.04f, 2.5f), paving), Walls.Surface.Paving, paving);
                }
            }

            // A double yellow line down the middle of every street, broken where the crossings and junctions are.
            var stops = new List<float> { -RoadReach + CenterLineGap };
            stops.AddRange(RoadLines);
            stops.Add(RoadReach - CenterLineGap);
            foreach (var line in RoadLines)
            for (var stretch = 0; stretch < stops.Count - 1; stretch++)
            {
                float from = stops[stretch] + CenterLineGap, to = stops[stretch + 1] - CenterLineGap;
                foreach (var side in new[] { -0.17f, 0.17f })
                {
                    Build.Part(town, PrimitiveType.Cube, new Vector3(line + side, MarkingHeight, (from + to) / 2), new Vector3(0.14f, 0.04f, to - from), CenterLine);
                    Build.Part(town, PrimitiveType.Cube, new Vector3((from + to) / 2, MarkingHeight, line + side), new Vector3(to - from, 0.04f, 0.14f), CenterLine);
                }
            }

            var stretchSeed = 0;
            foreach (var line in RoadLines)
            for (var stretch = 0; stretch < stops.Count - 1; stretch++)
            {
                float from = stops[stretch] + CenterLineGap - 1, to = stops[stretch + 1] - CenterLineGap + 1;
                Props.Dress(town, new Vector3(line, 0, from), new Vector3(line, 0, to), RoadWidth / 2, stretchSeed++);
                Props.Dress(town, new Vector3(from, 0, line), new Vector3(to, 0, line), RoadWidth / 2, stretchSeed++);
            }

            // Zebra crossings on all four arms of each grid intersection, in line with the sidewalks.
            foreach (var x in RoadLines)
            foreach (var z in RoadLines)
            foreach (var side in new[] { -RoadGraph.WalkOffset, RoadGraph.WalkOffset })
                for (var bar = -4f; bar <= 4; bar += 1.6f)
                {
                    Build.Part(town, PrimitiveType.Cube, new Vector3(x + bar, MarkingHeight, z + side), new Vector3(0.8f, 0.04f, 2.5f), Color.white);
                    Build.Part(town, PrimitiveType.Cube, new Vector3(x + side, MarkingHeight, z + bar), new Vector3(2.5f, 0.04f, 0.8f), Color.white);
                }

            // The street network: the grid's signalled intersections first, in column-then-row order, then Old Town.
            var roads = layout.Roads = new RoadGraph();
            var size = RoadLines.Length;
            for (var x = 0; x < size; x++)
            for (var z = 0; z < size; z++)
                roads.Add(Crossing(new Vector2Int(x, z)), signal: true);
            for (var x = 0; x < size; x++)
            for (var z = 0; z < size; z++)
            {
                if (x + 1 < size) roads.Link(x * size + z, (x + 1) * size + z);
                if (z + 1 < size) roads.Link(x * size + z, x * size + z + 1);
            }
            var gridEdges = roads.Edges.Count;
            OldTown.Roads(roads);
            West.Roads(roads);
            layout.District = District.Load();
            layout.District.Roads(roads);
            roads.Finish();
            OldTown.Create(town, layout, gridEdges);
            layout.District.Create(town, layout);
            layout.Subway = Subway.Create(town, layout);
            layout.Heist = Heist.Create(town, layout);
            layout.Signals = Signals.Create(town, layout);

            var index = 0;
            void Block(Vector3 center)
            {
                layout.CashSpots.Add(center);
                foreach (var x in new[] { -12f, 12f })
                foreach (var z in new[] { -12f, 12f })
                {
                    var height = 8 + index * 7 % 17;
                    var paint = paints[index++ % paints.Length];
                    var at = center + new Vector3(x, 0, z);
                    layout.Footprints.Add((at, Vector2.one * ShopHalf * 2, block));
                    // One building per block can be entered; the rest are solid with painted-on windows.
                    if (x > 0 && z > 0)
                    {
                        var business = at == FishMarketSite ? Tower.Business.FishMarket : at == DinerSite ? Tower.Business.Diner
                            : at == GrocerySite ? Tower.Business.Grocery : at == ClothesSite ? Tower.Business.Clothes : at == PostSite ? Tower.Business.Post
                            : at == ToySite ? Tower.Business.Toys : Tower.Business.Shop;
                        Tower.Create(town, layout, at, Mathf.Clamp(Mathf.RoundToInt(height / Tower.Storey), 2, 6), paint, business);
                        continue;
                    }
                    if (at == AutoSite)
                    {
                        AutoShop.Create(town, layout, at);
                        continue;
                    }
                    // Brick, render or blockwork with its windows drawn in, whole storeys up the cube, and roofing on top.
                    var (style, windows) = (index % 6) switch
                    {
                        0 or 4 => (Walls.Style.Brick, Walls.Face.Old), 1 => (Walls.Style.Stone, Walls.Face.Modern),
                        3 => (Walls.Style.Brick, Walls.Face.Windows), 5 => (Walls.Style.Stucco, Walls.Face.Windows), _ => (Walls.Style.Stone, Walls.Face.Windows),
                    };
                    var walls = Walls.Of(paint, style, windows, new Vector2(6, Mathf.Max(2, Mathf.RoundToInt(height / Walls.Storey))));
                    Build.Part(town, PrimitiveType.Cube, at + Vector3.up * (height / 2f), new Vector3(18, height, 18), paint, solid: true).GetComponent<Renderer>().sharedMaterial = walls;
                    Build.Surface(Build.Part(town, PrimitiveType.Cube, at + Vector3.up * (height + 0.011f), new Vector3(17.96f, 0.02f, 17.96f), Walls.Roofing), Walls.Surface.Gravel, Walls.Roofing);
                    Facade(town, at, height, paint, Mathf.Sign(z), index);
                    // One building per block has a ladder to its roof, on the side facing the street.
                    if (x < 0 && z < 0) Ladder(town, layout, at + Vector3.left * ShopHalf, Vector3.left, height);
                }
            }

            for (var i = 0; i < RoadLines.Length - 1; i++)
            for (var j = 0; j < RoadLines.Length - 1; j++)
            {
                var center = new Vector3(RoadLines[i] + 30, 0, RoadLines[j] + 30);
                if (center != ParkCenter && center != HomesCenter && center != StoreCenter) Block(center);
            }
            West.Create(town, layout, Block);
            // Four more blocks on the ground east of the grid's corner, along the streets that run out to Hampshire Street.
            foreach (var east in new[] { 200f, 272, 328, 407 }) Block(new Vector3(east, 0, -90));

            // Four homes share one block, each facing the nearer street.
            for (var home = 0; home < Game.MaxPlayers; home++)
            {
                var south = home >= 2;
                var lot = new Vector3(-88 + (home % 2 == 0 ? -11.5f : 11.5f), 0, -28 + (south ? -11.5f : 11.5f));
                Home.Create(town, layout, home, lot, south ? 180 : 0);
            }
            Dealership(town, layout);
            Water.Create(town, layout);
            Parking.Lay(town, layout);
            // The taxi rank: a marked bay on the street side of the lot, where a cab anyone may drive waits.
            layout.TaxiRank = StoreCenter + new Vector3(18, 0, 19);
            Build.Part(town, PrimitiveType.Cube, layout.TaxiRank + Vector3.up * 0.05f, new Vector3(2.8f, 0.02f, 5.4f), new Color(0.95f, 0.8f, 0.2f));
            Build.Part(town, PrimitiveType.Cube, layout.TaxiRank + new Vector3(2.2f, 1.5f, 2.2f), new Vector3(0.1f, 3, 0.1f), steel, solid: true);
            Build.Part(town, PrimitiveType.Cube, layout.TaxiRank + new Vector3(2.2f, 3.2f, 2.2f), new Vector3(0.1f, 0.5f, 1.4f), new Color(0.95f, 0.8f, 0.2f));
            layout.Icons.Add((layout.TaxiRank, MapIcon.Taxi, MapView.IconColor(MapIcon.Taxi)));
            // Homes, the halls and the waterside take deliveries too, as well as every tower's street door.
            foreach (var home in layout.Homes) layout.Addresses.Add(home.Spawn);
            foreach (var hall in layout.Halls) layout.Addresses.Add(hall.outside);
            layout.Addresses.Add(layout.Marina.Shore + Vector3.left * 3);
            layout.Addresses.Add(layout.Store);
            // Boats are sold from the water at the marina; the buyer stands on the pier beside them.
            var boats = new[] { VehicleKind.Rowboat, VehicleKind.Speedboat, VehicleKind.JetSki };
            for (var i = 0; i < boats.Length; i++)
            {
                var half = VehicleSpecs.Of(boats[i]).Size.z / 2;
                layout.Displays.Add((boats[i], layout.Marina.Mooring(12 + i * 6, -1, half), 0, layout.Marina.Shore + Vector3.right * (12 + i * 6)));
            }
            layout.Sea = Sea.Create(layout);
            layout.Landmarks.InsertRange(0, new[] { layout.Store, ParkCenter });

            foreach (var offset in new[] { new Vector3(-17, 0, 0), new Vector3(17, 0, 0), new Vector3(0, 0, -17) })
                Tree(town, ParkCenter + offset);
            // Benches in the park face its middle; those along the shore face the sea.
            for (var side = 0; side < 4; side++)
                Furniture.Bench(town, layout, ParkCenter + Quaternion.Euler(0, side * 90, 0) * Vector3.forward * 9, side * 90 + 180);
            foreach (var z in new[] { -90f, -30, 30, 90 })
            {
                Furniture.Bench(town, layout, new Vector3(Shore - 3, 0, z), 90);
                Palm(town, new Vector3(Shore - 3.5f, 0, z - 5), z * 3);
                Palm(town, new Vector3(Shore - 2.5f, 0, z + 6), z * 5 + 140);
            }
            Fountain(town, ParkCenter);
            for (var along = -170f; along <= North - 20; along += 34)
            {
                if (along < Shore - 10)
                {
                    Tree(town, new Vector3(along, 0, South + 20));
                    Tree(town, new Vector3(along, 0, North - 20));
                }
                Tree(town, new Vector3(WestEdge + 20, 0, along));
                // A tree line along the river's east side, broken where a bridge road runs through it.
                if (along > West.JogNorth && West.Bridges.All(z => Mathf.Abs(along - z) > 12)) Tree(town, new Vector3(-170, 0, along));
            }

            // Invisible walls round the edge of the world.
            foreach (var (at, size3) in new[]
                     {
                         (new Vector3(Center.x, 50, South), new Vector3(Width, 100, 1)), (new Vector3(Center.x, 50, North), new Vector3(Width, 100, 1)),
                         (new Vector3(WestEdge, 50, Center.z), new Vector3(1, 100, Length)), (new Vector3(East, 50, Center.z), new Vector3(1, 100, Length)),
                     })
            {
                var wall = Build.Group(town, "Edge").gameObject.AddComponent<BoxCollider>();
                wall.transform.localPosition = at;
                wall.size = size3;
            }

            layout.Lamps.AddRange(root.GetComponentsInChildren<Light>().Where(light => light.type == LightType.Point));
            // Whatever lies flat on the ground and isn't grass or sand is paving, for wheels to tell the difference.
            foreach (var slab in town.GetComponentsInChildren<MeshFilter>())
            {
                // A figure standing indoors has parts with nothing on them.
                if (slab.sharedMesh == null) continue;
                Transform part = slab.transform;
                Vector3 extent = part.lossyScale;
                var round = slab.sharedMesh.name == "Cylinder";
                if ((!round && slab.sharedMesh.name != "Cube") || part.position.y > 0.1f || extent.y > 0.06f || Mathf.Min(extent.x, extent.z) < 2 || part.up.y < 0.99f) continue;
                var color = slab.GetComponent<Renderer>().sharedMaterial.color;
                if (color.a < 1 || color == sand || (color.g > color.r && color.g > color.b)) continue;
                layout.Paved.Add(new Slab { At = part.position, Turn = Quaternion.Inverse(part.rotation), Half = new Vector2(extent.x, extent.z) / 2, Round = round });
            }
            // After the paving is known: a bay has to be on it.
            Parking.Sift(town, layout);
            // A world server draws nothing, and its town is left as it was built.
            // "-batched" (OPENTOWN_BATCHED=1 on a device) keeps the old way, to measure one against the other.
            if (Batched) StaticBatchingUtility.Combine(town.gameObject);
            else if (!Props.Unseen) Build.Merge(town);
            Props.Gather(town);
            return layout;
        }


        /// Rails and rungs up a wall, plus the zone in which a character climbs instead of falling.
        public static void Ladder(Transform town, TownLayout layout, Vector3 foot, Vector3 outward, float height)
        {
            var across = Vector3.Cross(Vector3.up, outward);
            var spread = new Vector3(Mathf.Abs(across.x), 0, Mathf.Abs(across.z));
            var rung = spread * 0.6f + Vector3.one * 0.06f;
            foreach (var side in new[] { -0.3f, 0.3f })
                Build.Part(town, PrimitiveType.Cube, foot + outward * 0.15f + across * side + Vector3.up * (height / 2), new Vector3(0.08f, height, 0.08f), steel);
            for (var y = 0.4f; y < height; y += 0.4f)
                Build.Part(town, PrimitiveType.Cube, foot + outward * 0.15f + Vector3.up * y, rung, steel);

            // Reaches a little over the roof edge, so a climber can step off the top or start down from it.
            var reach = new Vector3(Mathf.Abs(outward.x), 0, Mathf.Abs(outward.z)) * 2 + spread * 1.4f + Vector3.up * (height + 0.9f);
            var zone = new Bounds(foot + outward * 0.2f + Vector3.up * ((height + 0.9f) / 2), reach);
            layout.Ladders.Add(new Ladder { Foot = foot, Outward = outward, Height = height, Zone = zone });
        }

        /// The vehicle store: an office, a canopy over the vehicles for sale, and bays where purchases appear.
        static void Dealership(Transform town, TownLayout layout)
        {
            Color brand = new(0.27f, 0.17f, 0.38f), concrete = Palette.Concrete;
            var lot = StoreCenter;
            layout.Store = lot + new Vector3(0, 0, 10);
            layout.Icons.Add((lot, MapIcon.VehicleStore, MapView.IconColor(MapIcon.VehicleStore)));
            layout.Footprints.Add((lot + new Vector3(0, 0, -3), new Vector2(40, 22), brand));
            Build.Surface(Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 0.03f, 4), new Vector3(44, 0.04f, 36), concrete), Walls.Surface.Paving, concrete);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 4, -11), new Vector3(40, 8, 6), brand, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 2.2f, -7.95f), new Vector3(34, 2.4f, 0.1f), glass);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 6.2f, -1), new Vector3(40, 0.3f, 14), brand, solid: true);
            foreach (var x in new[] { -19f, 19f })
                Build.Part(town, PrimitiveType.Cube, lot + new Vector3(x, 3, 5.5f), new Vector3(0.5f, 6, 0.5f), steel, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(21, 6, 20), new Vector3(1, 12, 1), steel, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(21, 11, 20), new Vector3(1.4f, 3, 6), brand);

            var kinds = new[] { VehicleKind.Bicycle, VehicleKind.Motorcycle, VehicleKind.SportBike, VehicleKind.Car, VehicleKind.SportsCar, VehicleKind.Truck, VehicleKind.Helicopter };
            var bays = new[] { -17.5f, -14.5f, -11.5f, -7.5f, -3, 2, 11 };
            for (var i = 0; i < kinds.Length; i++) Show(kinds[i], lot + new Vector3(bays[i], 0, -1), 0);
            // A second row out front; the bus stands side on, being longer than the row is deep.
            Show(VehicleKind.Scooter, lot + new Vector3(-16, 0, 9), 0);
            Show(VehicleKind.Pickup, lot + new Vector3(-10, 0, 9), 0);
            Show(VehicleKind.Van, lot + new Vector3(-4, 0, 9), 0);
            Show(VehicleKind.Bus, lot + new Vector3(8, 0, 9), 90);
            Show(VehicleKind.Kart, lot + new Vector3(-16, 0, 17), 0);
            Show(VehicleKind.Quad, lot + new Vector3(-12, 0, 17), 0);
            Show(VehicleKind.Taxi, lot + new Vector3(-7, 0, 17), 0);
            Show(VehicleKind.Suv, lot + new Vector3(-2, 0, 17), 0);
            Show(VehicleKind.Limo, lot + new Vector3(8, 0, 17), 90);
            void Show(VehicleKind kind, Vector3 at, float turn) => layout.Displays.Add((kind, at, turn, at + Vector3.forward * 3.5f));
        }

        /// One of three kinds of tree, chosen and sized by where it stands so the town isn't all one shape.
        static void Tree(Transform town, Vector3 position)
        {
            var pick = Mathf.Abs(Mathf.RoundToInt(position.x * 7 + position.z * 13));
            var scale = 0.85f + pick % 4 * 0.1f;
            Trunk(town, position + Vector3.up * scale, new Vector3(0.5f, 1, 0.5f) * scale);
            var leaf = (pick % 5) switch { 0 => new Color(0.3f, 0.43f, 0.16f), 1 => new Color(0.36f, 0.45f, 0.17f), 2 => new Color(0.24f, 0.4f, 0.2f), 3 => new Color(0.42f, 0.47f, 0.18f), _ => new Color(0.27f, 0.38f, 0.14f) };
            var kind = pick % 3 == 1 ? "Conifer" : pick % 3 == 2 ? "TallTree" : "Broadleaf";
            Props.Place(town, kind, position, pick * 37 % 360, kind == "Conifer" ? new Color(0.16f, 0.3f, 0.17f) : leaf, scale);
        }

        /// What stops people and vehicles at the foot of a tree; the model is drawn over it.
        static void Trunk(Transform town, Vector3 centre, Vector3 size, float lean = 0)
        {
            var trunk = Build.Part(town, PrimitiveType.Cylinder, centre, size, Color.black, solid: true);
            trunk.transform.localRotation = Quaternion.Euler(0, 0, lean);
            trunk.GetComponent<Renderer>().enabled = false;
        }

        /// A leaning palm for the shore.
        static void Palm(Transform town, Vector3 position, float turn)
        {
            var yaw = Quaternion.Euler(0, turn, 0);
            var top = position;
            for (var joint = 0; joint < 2; joint++)
            {
                var next = top + yaw * Quaternion.Euler(0, 0, -joint * 3.5f) * Vector3.up * 1.05f;
                var solid = Build.Part(town, PrimitiveType.Cylinder, (top + next) / 2, new Vector3(0.42f - joint * 0.03f, 0.56f, 0.42f - joint * 0.03f), Color.black, solid: true);
                solid.transform.localRotation = yaw * Quaternion.Euler(0, 0, -joint * 3.5f);
                solid.GetComponent<Renderer>().enabled = false;
                top = next;
            }
            Props.Place(town, "Palm", position, turn, new Color(0.3f, 0.45f, 0.15f));
        }

        /// A round fountain for the middle of the park.
        static void Fountain(Transform town, Vector3 position)
        {
            Color stone = new(0.78f, 0.77f, 0.73f), water = new(0.45f, 0.7f, 0.9f);
            var rim = Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 0.3f, new Vector3(5, 0.3f, 5), stone);
            rim.AddComponent<MeshCollider>().convex = true;
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 0.56f, new Vector3(4.4f, 0.05f, 4.4f), water, finish: Finish.Window);
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 0.9f, new Vector3(0.5f, 0.9f, 0.5f), stone);
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 1.8f, new Vector3(2, 0.08f, 2), stone);
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 1.9f, new Vector3(1.7f, 0.03f, 1.7f), water);
            Build.Part(town, PrimitiveType.Sphere, position + Vector3.up * 2.2f, new Vector3(0.5f, 0.7f, 0.5f), water);
        }

        /// What makes a plain block of a building look like one: a ground floor with a door and awning,
        /// piers between the windows, a cornice, and plant on the roof.
        static void Facade(Transform town, Vector3 at, float height, Color paint, float street, int index)
        {
            Color pier = Color.Lerp(paint, Color.white, 0.25f), shade = Color.Lerp(paint, Color.black, 0.3f), metal = new(0.7f, 0.72f, 0.74f);
            var reach = ShopHalf + 0.06f;
            GameObject Box(float x, float y, float z, float sx, float sy, float sz, Color color, bool solid = false) =>
                Build.Part(town, PrimitiveType.Cube, at + new Vector3(x, y, z), new Vector3(sx, sy, sz), color, solid);

            // Nothing here stands out far enough to get in the way of a ladder up the wall.
            Box(0, 0.35f, 0, reach * 2, 0.7f, reach * 2, shade);
            Box(0, height - 0.3f, 0, reach * 2 + 0.06f, 0.6f, reach * 2 + 0.06f, shade);
            for (var column = 0; column < 7; column++)
            {
                var along = -ShopHalf + 0.5f + column * (ShopHalf * 2 - 1) / 6;
                foreach (var side in new[] { -1f, 1f })
                {
                    Box(side * reach, height / 2, along, 0.14f, height, column % 6 == 0 ? 1 : 0.45f, pier);
                    Box(along, height / 2, side * reach, column % 6 == 0 ? 1 : 0.45f, height, 0.14f, pier);
                }
            }
            // The entrance faces the street: glass doors under an awning, with a step.
            var front = street * (ShopHalf + 0.1f);
            var awning = Color.HSVToRGB(index * 0.23f % 1, 0.6f, 0.8f);
            Box(0, 1.2f, front, 2.6f, 2.4f, 0.12f, new Color(0.2f, 0.25f, 0.3f));
            Box(0, 1.2f, front + street * 0.07f, 0.06f, 2.3f, 0.04f, metal);
            Box(0, 2.75f, front + street * 0.7f, 4.2f, 0.12f, 1.5f, awning).transform.localRotation = Quaternion.Euler(street * 12, 0, 0);
            Box(0, 0.06f, front + street * 0.5f, 3.2f, 0.12f, 1, new Color(0.62f, 0.62f, 0.6f));

            // Roof plant, kept clear of the edges: air handlers, and a water tank on every other building.
            Box(3, height + 0.6f, -2, 3, 1.2f, 2, metal, solid: true);
            Box(3, height + 1.25f, -2, 2.4f, 0.1f, 1.4f, shade);
            Box(-2.5f, height + 0.4f, 3.5f, 1.6f, 0.8f, 1.6f, metal, solid: true);
            if (index % 2 == 0) return;
            Build.Part(town, PrimitiveType.Cylinder, at + new Vector3(-3.5f, height + 2.2f, -3.5f), new Vector3(2.6f, 1.2f, 2.6f), new Color(0.55f, 0.4f, 0.28f));
            foreach (var (x, z) in new[] { (-4.4f, -4.4f), (-2.6f, -4.4f), (-4.4f, -2.6f), (-2.6f, -2.6f) }) Box(x, height + 0.5f, z, 0.14f, 1, 0.14f, metal);
        }
    }
}
