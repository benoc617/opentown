using UnityEngine;

namespace OpenTown
{
    /// The district north of the grid: a ring road, diagonal avenues meeting at a plaza, and buildings
    /// that are anything but boxes.
    public static class OldTown
    {
        public static readonly Vector3 Plaza = new(0, 0, 300);
        public const float Ring = 80;
        const int RingStops = 12;

        static readonly Color asphalt = new(0.25f, 0.26f, 0.28f), paving = new(0.7f, 0.7f, 0.68f), glass = new(0.35f, 0.5f, 0.66f),
            slate = new(0.4f, 0.42f, 0.5f);

        static readonly Color[] paints =
        {
            new(0.9f, 0.7f, 0.55f), new(0.75f, 0.6f, 0.5f), new(0.85f, 0.82f, 0.7f),
            new(0.7f, 0.75f, 0.6f), new(0.8f, 0.65f, 0.7f), new(0.65f, 0.7f, 0.8f),
        };

        static Vector3 Around(float degrees, float radius) =>
            Plaza + Quaternion.Euler(0, degrees, 0) * Vector3.forward * radius;

        /// Adds the district's streets to the network and joins them to the top of the grid.
        public static void Roads(RoadGraph roads)
        {
            var plaza = roads.Add(Plaza);
            var ring = new int[RingStops];
            for (var stop = 0; stop < RingStops; stop++) ring[stop] = roads.Add(Around(stop * 360f / RingStops, Ring));
            for (var stop = 0; stop < RingStops; stop++) roads.Link(ring[stop], ring[(stop + 1) % RingStops]);
            foreach (var spoke in new[] { 2, 4, 8, 10 }) roads.Link(plaza, ring[spoke]);

            // The grid's three middle avenues run on north into the bottom of the ring.
            var size = Town.RoadLines.Length;
            int Top(int column) => column * size + size - 1;
            roads.Link(Top(2), ring[6]);
            roads.Link(Top(3), ring[5]);
            roads.Link(Top(1), ring[7]);
        }

        /// Lays the district's road surfaces and puts up its buildings. Roads must already be in the network.
        public static void Create(Transform town, TownLayout layout, int firstEdge)
        {
            var roads = layout.Roads;
            for (var edge = firstEdge; edge < roads.Edges.Count; edge++)
            {
                Vector3 a = roads.Nodes[roads.Edges[edge].a], b = roads.Nodes[roads.Edges[edge].b];
                var turn = Quaternion.LookRotation(b - a);
                var aside = turn * Vector3.right * RoadGraph.WalkOffset;
                var length = Vector3.Distance(a, b);
                void Strip(Vector3 offset, float height, float width, Color color) =>
                    Build.Part(town, PrimitiveType.Cube, (a + b) / 2 + offset + Vector3.up * height, new Vector3(width, 0.04f, length + 2), color).transform.localRotation = turn;
                Strip(Vector3.zero, 0.02f, RoadGraph.HalfWidth * 2, asphalt);
                Strip(aside, 0.03f, 2.5f, paving);
                Strip(-aside, 0.03f, 2.5f, paving);
            }
            // A round patch at each junction hides the corners where angled stretches meet.
            for (var node = Town.RoadLines.Length * Town.RoadLines.Length; node < roads.Nodes.Count; node++)
                Build.Part(town, PrimitiveType.Cylinder, roads.Nodes[node] + Vector3.up * 0.025f, new Vector3(11, 0.02f, 11), asphalt);

            var inside = new[] { (0f, 45f), (30, 52), (330, 52), (90, 50), (180, 45), (150, 52), (210, 52), (270, 50) };
            var count = 0;
            foreach (var (degrees, radius) in inside) Building(town, Around(degrees, radius), degrees, count++);
            foreach (var degrees in new[] { 15f, 45, 75, 105, 135, 225, 255, 285, 315, 345 }) Building(town, Around(degrees, 112), degrees, count++);

            foreach (var degrees in new[] { 0f, 90, 180, 270 }) layout.CashSpots.Add(Around(degrees, 64));
            layout.Landmarks.Add(Plaza);
        }

        /// One of five shapes in turn, turned to face the plaza.
        static void Building(Transform town, Vector3 at, float degrees, int index)
        {
            var height = 10 + index * 5 % 19;
            var paint = paints[index % paints.Length];
            var turn = Quaternion.Euler(0, degrees, 0);
            switch (index % 5)
            {
                case 1:
                    // A round tower with a dome.
                    var tower = Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * (height / 2f), new Vector3(18, height / 2f, 18), paint);
                    tower.AddComponent<MeshCollider>().convex = true;
                    Build.Part(town, PrimitiveType.Sphere, at + Vector3.up * height, new Vector3(17, 9, 17), slate);
                    for (var y = 2.5f; y < height - 1; y += 3.5f)
                        Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * y, new Vector3(18.2f, 0.65f, 18.2f), glass);
                    break;
                case 3:
                    // An L of two wings.
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, height / 2f, 0) , new Vector3(8, height, 20), paint, solid: true).transform.localRotation = turn;
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(4, height * 0.35f, -6), new Vector3(8, height * 0.7f, 8), paint, solid: true).transform.localRotation = turn;
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, height + 0.2f, 0), new Vector3(8.6f, 0.4f, 20.6f), slate).transform.localRotation = turn;
                    break;
                default:
                    // A prism: hexagon, triangle or octagon.
                    var (sides, radius) = index % 5 == 0 ? (6, 11f) : index % 5 == 2 ? (3, 14f) : (8, 10f);
                    Build.Prism(town, at, Build.Polygon(sides, radius, degrees), height, paint, solid: true);
                    Build.Prism(town, at + Vector3.up * height, Build.Polygon(sides, radius + 0.4f, degrees), 0.4f, slate, solid: false);
                    for (var y = 2.5f; y < height - 1; y += 3.5f)
                        Build.Prism(town, at + Vector3.up * y, Build.Polygon(sides, radius + 0.06f, degrees), 1.3f, glass, solid: false);
                    break;
            }
        }
    }
}
