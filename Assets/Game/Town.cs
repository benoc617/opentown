using UnityEngine;

namespace OpenTown
{
    public static class Town
    {
        public const float HalfSize = 130, RoadWidth = 10, RoadReach = 95;
        public static readonly float[] RoadLines = { -60, 0, 60 };
        public static readonly Vector3 ParkCenter = new(-30, 0, -30);

        static readonly Color grass = new(0.36f, 0.62f, 0.33f), park = new(0.45f, 0.72f, 0.38f),
            asphalt = new(0.25f, 0.26f, 0.28f), trunk = new(0.45f, 0.3f, 0.18f), leaves = new(0.2f, 0.5f, 0.25f);

        static readonly Color[] paints =
        {
            new(0.93f, 0.76f, 0.6f), new(0.7f, 0.82f, 0.93f), new(0.95f, 0.87f, 0.6f),
            new(0.8f, 0.7f, 0.88f), new(0.72f, 0.88f, 0.76f), new(0.93f, 0.66f, 0.62f),
        };

        public static void Create(Transform root)
        {
            var town = Build.Group(root, "Town");
            Build.Part(town, PrimitiveType.Plane, Vector3.zero, new Vector3(HalfSize / 5, 1, HalfSize / 5), grass, solid: true);
            Build.Part(town, PrimitiveType.Cube, ParkCenter + Vector3.up * 0.01f, new Vector3(50, 0.02f, 50), park);

            foreach (var line in RoadLines)
            {
                Build.Part(town, PrimitiveType.Cube, new Vector3(line, 0.02f, 0), new Vector3(RoadWidth, 0.04f, RoadReach * 2), asphalt);
                Build.Part(town, PrimitiveType.Cube, new Vector3(0, 0.02f, line), new Vector3(RoadReach * 2, 0.04f, RoadWidth), asphalt);
            }

            var index = 0;
            foreach (var block in new[] { new Vector3(30, 0, -30), new Vector3(-30, 0, 30), new Vector3(30, 0, 30) })
            foreach (var x in new[] { -12f, 12f })
            foreach (var z in new[] { -12f, 12f })
            {
                var height = 8 + index * 7 % 17;
                Build.Part(town, PrimitiveType.Cube, block + new Vector3(x, height / 2f, z), new Vector3(18, height, 18),
                    paints[index++ % paints.Length], solid: true);
            }

            foreach (var offset in new[] { new Vector3(-22, 0, 0), new Vector3(22, 0, 0), new Vector3(0, 0, -22) })
                Tree(town, ParkCenter + offset);
            for (var along = -110f; along <= 110; along += 22)
            {
                Tree(town, new Vector3(along, 0, -110));
                Tree(town, new Vector3(along, 0, 110));
                Tree(town, new Vector3(-110, 0, along));
                Tree(town, new Vector3(110, 0, along));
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
        }

        static void Tree(Transform town, Vector3 position)
        {
            Build.Part(town, PrimitiveType.Cylinder, position + Vector3.up * 1.5f, new Vector3(0.6f, 1.5f, 0.6f), trunk, solid: true);
            Build.Part(town, PrimitiveType.Sphere, position + Vector3.up * 4.2f, Vector3.one * 4, leaves);
        }
    }
}
