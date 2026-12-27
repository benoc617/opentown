using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    public class TownLayout
    {
        /// Ground-floor centres of the buildings that can be walked into.
        public readonly List<Vector3> Shops = new();
        public readonly List<Vector3> CashSpots = new();
    }

    public static class Town
    {
        public const float HalfSize = 190, RoadWidth = 10, RoadReach = 155;
        public const float ShopHalf = 9, DoorWidth = 3;
        public static readonly float[] RoadLines = { -120, -60, 0, 60, 120 };
        public static readonly Vector3 ParkCenter = new(-30, 0, -30);

        const float SidewalkOffset = 7, Storey = 4, DoorHeight = 3, Wall = 0.4f;

        static readonly Color grass = new(0.36f, 0.62f, 0.33f), park = new(0.45f, 0.72f, 0.38f),
            asphalt = new(0.25f, 0.26f, 0.28f), paving = new(0.7f, 0.7f, 0.68f), trunk = new(0.45f, 0.3f, 0.18f),
            leaves = new(0.2f, 0.5f, 0.25f), floor = new(0.8f, 0.72f, 0.58f), wood = new(0.5f, 0.35f, 0.22f),
            awning = new(0.9f, 0.25f, 0.3f);

        static readonly Color[] paints =
        {
            new(0.93f, 0.76f, 0.6f), new(0.7f, 0.82f, 0.93f), new(0.95f, 0.87f, 0.6f),
            new(0.8f, 0.7f, 0.88f), new(0.72f, 0.88f, 0.76f), new(0.93f, 0.66f, 0.62f),
        };

        /// Centre of the road intersection at this grid node.
        public static Vector3 Crossing(Vector2Int node) => new(RoadLines[node.x], 0, RoadLines[node.y]);

        /// The sidewalk corner beside that intersection.
        public static Vector3 Corner(Vector2Int node) => Crossing(node) + new Vector3(SidewalkOffset, 0, SidewalkOffset);

        public static TownLayout Create(Transform root)
        {
            var layout = new TownLayout();
            var town = Build.Group(root, "Town");
            Build.Part(town, PrimitiveType.Plane, Vector3.zero, new Vector3(HalfSize / 5, 1, HalfSize / 5), grass, solid: true);
            Build.Part(town, PrimitiveType.Cube, ParkCenter + Vector3.up * 0.01f, new Vector3(50, 0.02f, 50), park);

            foreach (var line in RoadLines)
            {
                Build.Part(town, PrimitiveType.Cube, new Vector3(line, 0.02f, 0), new Vector3(RoadWidth, 0.04f, RoadReach * 2), asphalt);
                Build.Part(town, PrimitiveType.Cube, new Vector3(0, 0.02f, line), new Vector3(RoadReach * 2, 0.04f, RoadWidth), asphalt);
                Build.Part(town, PrimitiveType.Cube, new Vector3(line + SidewalkOffset, 0.03f, 0), new Vector3(2.5f, 0.04f, RoadReach * 2), paving);
                Build.Part(town, PrimitiveType.Cube, new Vector3(0, 0.03f, line + SidewalkOffset), new Vector3(RoadReach * 2, 0.04f, 2.5f), paving);
            }

            var index = 0;
            for (var i = 0; i < RoadLines.Length - 1; i++)
            for (var j = 0; j < RoadLines.Length - 1; j++)
            {
                var block = new Vector3(RoadLines[i] + 30, 0, RoadLines[j] + 30);
                if (block == ParkCenter) continue;
                layout.CashSpots.Add(block);
                foreach (var x in new[] { -12f, 12f })
                foreach (var z in new[] { -12f, 12f })
                {
                    var height = 8 + index * 7 % 17;
                    var paint = paints[index++ % paints.Length];
                    var center = block + new Vector3(x, 0, z);
                    if (x > 0 && z > 0) Shop(town, layout, center, height, paint);
                    else Build.Part(town, PrimitiveType.Cube, center + Vector3.up * (height / 2f), new Vector3(18, height, 18), paint, solid: true);
                }
            }

            foreach (var offset in new[] { new Vector3(-22, 0, 0), new Vector3(22, 0, 0), new Vector3(0, 0, -22) })
                Tree(town, ParkCenter + offset);
            for (var along = -170f; along <= 170; along += 34)
            {
                Tree(town, new Vector3(along, 0, -170));
                Tree(town, new Vector3(along, 0, 170));
                Tree(town, new Vector3(-170, 0, along));
                Tree(town, new Vector3(170, 0, along));
            }

            foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                var wall = Build.Group(town, "Edge").gameObject.AddComponent<BoxCollider>();
                wall.transform.localPosition = side * HalfSize + Vector3.up * 50;
                wall.size = new Vector3(side.x != 0 ? 1 : HalfSize * 2, 100, side.z != 0 ? 1 : HalfSize * 2);
            }

            if (Object.FindAnyObjectByType<Light>() == null)
            {
                var sun = Build.Group(root, "Sun").gameObject.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            }
            return layout;
        }

        /// A building with a hollow ground floor and a doorway on its +X face.
        static void Shop(Transform town, TownLayout layout, Vector3 center, float height, Color paint)
        {
            var shop = Build.Group(town, "Shop");
            shop.localPosition = center;
            var size = ShopHalf * 2;
            var inset = ShopHalf - Wall / 2;
            var pier = (size - DoorWidth) / 2;
            Build.Part(shop, PrimitiveType.Cube, Vector3.up * ((Storey + height) / 2), new Vector3(size, height - Storey, size), paint, solid: true);
            Build.Part(shop, PrimitiveType.Cube, new Vector3(-inset, Storey / 2, 0), new Vector3(Wall, Storey, size), paint, solid: true);
            foreach (var side in new[] { -1f, 1f })
            {
                Build.Part(shop, PrimitiveType.Cube, new Vector3(0, Storey / 2, side * inset), new Vector3(size, Storey, Wall), paint, solid: true);
                Build.Part(shop, PrimitiveType.Cube, new Vector3(inset, Storey / 2, side * (DoorWidth + pier) / 2), new Vector3(Wall, Storey, pier), paint, solid: true);
            }
            Build.Part(shop, PrimitiveType.Cube, new Vector3(inset, (Storey + DoorHeight) / 2, 0), new Vector3(Wall, Storey - DoorHeight, DoorWidth), paint, solid: true);
            Build.Part(shop, PrimitiveType.Cube, Vector3.up * 0.03f, new Vector3(size - Wall * 2, 0.04f, size - Wall * 2), floor);
            Build.Part(shop, PrimitiveType.Cube, new Vector3(ShopHalf + 0.8f, DoorHeight + 0.3f, 0), new Vector3(1.6f, 0.15f, DoorWidth + 1), awning);
            Build.Part(shop, PrimitiveType.Cube, new Vector3(-5, 0.55f, 0), new Vector3(1, 1.1f, 6), wood, solid: true);

            var lamp = Build.Group(shop, "Lamp").gameObject.AddComponent<Light>();
            lamp.transform.localPosition = Vector3.up * (Storey - 0.6f);
            lamp.type = LightType.Point;
            lamp.range = 16;
            lamp.intensity = 6;

            layout.Shops.Add(center);
            layout.CashSpots.Add(center + new Vector3(-2, 0, 4));
        }

        static void Tree(Transform town, Vector3 position)
        {
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 1.5f, new Vector3(0.6f, 1.5f, 0.6f), trunk, solid: true);
            Build.Part(town, PrimitiveType.Sphere, position + Vector3.up * 4.2f, Vector3.one * 4, leaves);
        }
    }
}
