using UnityEngine;

namespace OpenTown
{
    public static class Town
    {
        public const float HalfSize = 190, RoadWidth = 10, RoadReach = 155;
        /// The town runs from -HalfSize to North along Z, taking in Old Town beyond the grid.
        public const float North = 430, Length = North + HalfSize, MapSpan = 740;
        public static readonly Vector3 Center = new(0, 0, (North - HalfSize) / 2);
        /// The sea lies east of the shore; its bed slopes down to SeaDepth at the edge of the world.
        public const float Shore = 160, WaterLevel = -0.5f, SeaDepth = 4.5f;
        /// The buildings fitted out as workplaces: the one nearest the sea and the one north of the homes.
        public static readonly Vector3 FishMarketSite = new(102, 0, 42), DinerSite = new(-78, 0, 42), GrocerySite = new(42, 0, -18), ClothesSite = new(42, 0, 42);

        /// True over water deep enough to fish in.
        public static bool InSea(Vector3 point) => point.x > Shore + 3.5f && point.x < HalfSize && point.z > -HalfSize && point.z < North;
        public const float ShopHalf = 9, DoorWidth = 3;
        /// Heights of the thin slabs on the ground: paving lowest, asphalt over it, painted markings on top.
        public const float PavingHeight = 0.02f, RoadHeight = 0.03f, MarkingHeight = 0.04f;
        public static readonly float[] RoadLines = { -120, -60, 0, 60, 120 };
        public static readonly Vector3 ParkCenter = new(-30, 0, -30), HomesCenter = new(-90, 0, -30), StoreCenter = new(-30, 0, -90);

        const float FloorSpacing = 3.5f;

        static readonly Color grass = new(0.36f, 0.62f, 0.33f), park = new(0.45f, 0.72f, 0.38f),
            asphalt = new(0.25f, 0.26f, 0.28f), paving = new(0.7f, 0.7f, 0.68f), trunk = new(0.45f, 0.3f, 0.18f),
            leaves = new(0.2f, 0.5f, 0.25f), glass = new(0.35f, 0.5f, 0.66f), steel = new(0.3f, 0.3f, 0.33f),
            block = new(0.55f, 0.55f, 0.6f), sand = new(0.87f, 0.8f, 0.58f), sea = new(0.2f, 0.48f, 0.78f, 0.6f);

        static readonly Color[] paints =
        {
            new(0.93f, 0.76f, 0.6f), new(0.7f, 0.82f, 0.93f), new(0.95f, 0.87f, 0.6f),
            new(0.8f, 0.7f, 0.88f), new(0.72f, 0.88f, 0.76f), new(0.93f, 0.66f, 0.62f),
        };

        /// Centre of the road intersection at this grid node.
        public static Vector3 Crossing(Vector2Int node) => new(RoadLines[node.x], 0, RoadLines[node.y]);


        public static TownLayout Create(Transform root)
        {
            var town = Build.Group(root, "Town");
            var layout = new TownLayout { Moving = Build.Group(root, "Moving") };
            var beach = HalfSize - Shore;
            Build.Part(town, PrimitiveType.Plane, Center + Vector3.left * (beach / 2), new Vector3((HalfSize * 2 - beach) / 10, 1, Length / 10), grass, solid: true);
            // A one-metre slab tilted so its top runs from the shore down to the sea bed.
            var slope = Mathf.Atan2(SeaDepth, beach) * Mathf.Rad2Deg;
            var bed = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(Mathf.Sqrt(beach * beach + SeaDepth * SeaDepth), 1, Length), sand, solid: true).transform;
            bed.localRotation = Quaternion.Euler(0, 0, -slope);
            bed.localPosition = new Vector3(Shore + beach / 2, -SeaDepth / 2, Center.z) - bed.up * 0.5f;
            Build.Part(town, PrimitiveType.Plane, new Vector3(Shore + beach / 2, WaterLevel, Center.z), new Vector3(beach / 10, 1, Length / 10), sea);
            Build.Part(town, PrimitiveType.Cube, ParkCenter + Vector3.up * 0.01f, new Vector3(50, 0.02f, 50), park);

            foreach (var line in RoadLines)
            {
                Build.Part(town, PrimitiveType.Cube, new Vector3(line, RoadHeight, 0), new Vector3(RoadWidth, 0.04f, RoadReach * 2), asphalt);
                Build.Part(town, PrimitiveType.Cube, new Vector3(0, RoadHeight, line), new Vector3(RoadReach * 2, 0.04f, RoadWidth), asphalt);
                // A sidewalk each side, lying under the asphalt so the streets it meets cut cleanly across it.
                foreach (var side in new[] { -RoadGraph.WalkOffset, RoadGraph.WalkOffset })
                {
                    Build.Part(town, PrimitiveType.Cube, new Vector3(line + side, PavingHeight, 0), new Vector3(2.5f, 0.04f, RoadReach * 2), paving);
                    Build.Part(town, PrimitiveType.Cube, new Vector3(0, PavingHeight, line + side), new Vector3(RoadReach * 2, 0.04f, 2.5f), paving);
                }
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
            roads.Finish();
            OldTown.Create(town, layout, gridEdges);
            layout.Signals = Signals.Create(town, layout);

            var index = 0;
            for (var i = 0; i < RoadLines.Length - 1; i++)
            for (var j = 0; j < RoadLines.Length - 1; j++)
            {
                var center = new Vector3(RoadLines[i] + 30, 0, RoadLines[j] + 30);
                if (center == ParkCenter || center == HomesCenter || center == StoreCenter) continue;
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
                            : at == GrocerySite ? Tower.Business.Grocery : at == ClothesSite ? Tower.Business.Clothes : Tower.Business.Shop;
                        Tower.Create(town, layout, at, Mathf.Clamp(Mathf.RoundToInt(height / Tower.Storey), 2, 6), paint, business);
                        continue;
                    }
                    Build.Part(town, PrimitiveType.Cube, at + Vector3.up * (height / 2f), new Vector3(18, height, 18), paint, solid: true);
                    Windows(town, at, 2.2f, height);
                    // One building per block has a ladder to its roof, on the side facing the street.
                    if (x < 0 && z < 0) Ladder(town, layout, at + Vector3.left * ShopHalf, Vector3.left, height);
                }
            }

            // Four homes share one block, each facing the nearer street.
            for (var home = 0; home < Game.MaxPlayers; home++)
            {
                var south = home >= 2;
                var lot = new Vector3(-88 + (home % 2 == 0 ? -11.5f : 11.5f), 0, -28 + (south ? -11.5f : 11.5f));
                Home.Create(town, layout, home, lot, south ? 180 : 0);
            }
            Dealership(town, layout);
            layout.Sea = Sea.Create(layout);
            layout.Landmarks.InsertRange(0, new[] { layout.Store, ParkCenter });

            foreach (var offset in new[] { new Vector3(-17, 0, 0), new Vector3(17, 0, 0), new Vector3(0, 0, -17) })
                Tree(town, ParkCenter + offset);
            // Benches in the park face its middle; those along the shore face the sea.
            for (var side = 0; side < 4; side++)
                Furniture.Bench(town, layout, ParkCenter + Quaternion.Euler(0, side * 90, 0) * Vector3.forward * 9, side * 90 + 180);
            foreach (var z in new[] { -90f, -30, 30, 90 }) Furniture.Bench(town, layout, new Vector3(Shore - 3, 0, z), 90);
            for (var along = -170f; along <= North - 20; along += 34)
            {
                if (along < Shore - 10)
                {
                    Tree(town, new Vector3(along, 0, -170));
                    Tree(town, new Vector3(along, 0, North - 20));
                }
                Tree(town, new Vector3(-170, 0, along));
            }

            // Invisible walls round the edge of the world.
            foreach (var (at, size3) in new[]
                     {
                         (new Vector3(0, 50, -HalfSize), new Vector3(HalfSize * 2, 100, 1)), (new Vector3(0, 50, North), new Vector3(HalfSize * 2, 100, 1)),
                         (new Vector3(-HalfSize, 50, Center.z), new Vector3(1, 100, Length)), (new Vector3(HalfSize, 50, Center.z), new Vector3(1, 100, Length)),
                     })
            {
                var wall = Build.Group(town, "Edge").gameObject.AddComponent<BoxCollider>();
                wall.transform.localPosition = at;
                wall.size = size3;
            }

            if (Object.FindAnyObjectByType<Light>() == null)
            {
                var sun = Build.Group(root, "Sun").gameObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
            // Thousands of small parts share a few materials; merging them keeps the draw count down.
            StaticBatchingUtility.Combine(town.gameObject);
            return layout;
        }

        /// A band of glass round each floor of an 18 m building.
        static void Windows(Transform town, Vector3 center, float from, float height)
        {
            for (var y = from; y < height - 1; y += FloorSpacing)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    Build.Part(town, PrimitiveType.Cube, center + new Vector3(side * (ShopHalf + 0.02f), y, 0), new Vector3(0.1f, 1.4f, 15.5f), glass);
                    Build.Part(town, PrimitiveType.Cube, center + new Vector3(0, y, side * (ShopHalf + 0.02f)), new Vector3(15.5f, 1.4f, 0.1f), glass);
                }
            }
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
            Color brand = new(0.55f, 0.3f, 0.75f), concrete = new(0.62f, 0.62f, 0.6f);
            var lot = StoreCenter;
            layout.Store = lot + new Vector3(0, 0, 10);
            layout.Icons.Add((lot, MapIcon.VehicleStore, MapView.IconColor(MapIcon.VehicleStore)));
            layout.Footprints.Add((lot + new Vector3(0, 0, -3), new Vector2(40, 22), brand));
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 0.03f, 4), new Vector3(44, 0.04f, 36), concrete);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 4, -11), new Vector3(40, 8, 6), brand, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 2.2f, -7.95f), new Vector3(34, 2.4f, 0.1f), glass);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(0, 6.2f, -1), new Vector3(40, 0.3f, 14), brand, solid: true);
            foreach (var x in new[] { -19f, 19f })
                Build.Part(town, PrimitiveType.Cube, lot + new Vector3(x, 3, 5.5f), new Vector3(0.5f, 6, 0.5f), steel, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(21, 6, 20), new Vector3(1, 12, 1), steel, solid: true);
            Build.Part(town, PrimitiveType.Cube, lot + new Vector3(21, 11, 20), new Vector3(1.4f, 3, 6), brand);

            var kinds = new[] { VehicleKind.Bicycle, VehicleKind.Motorcycle, VehicleKind.Car, VehicleKind.Truck, VehicleKind.Helicopter };
            var bays = new[] { -16f, -12, -7, -1, 10 };
            for (var i = 0; i < kinds.Length; i++) layout.Displays.Add((kinds[i], lot + new Vector3(bays[i], 0, -1)));
        }

        static void Tree(Transform town, Vector3 position)
        {
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 1.5f, new Vector3(0.6f, 1.5f, 0.6f), trunk, solid: true);
            Build.Part(town, PrimitiveType.Sphere, position + Vector3.up * 4.2f, Vector3.one * 4, leaves);
        }
    }
}
