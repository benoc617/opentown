using UnityEngine;

namespace OpenTown
{
    /// The district north of the grid: a ring road, diagonal avenues meeting at a plaza, and buildings
    /// that are anything but boxes.
    public static class OldTown
    {
        public static readonly Vector3 Plaza = new(0, 0, 300);
        public const float Ring = 80;
        /// The plaza is a roundabout: traffic circles an island this wide, on a carriageway out to Circle.
        public const float Island = 6, Roundabout = 16, Circle = 24;
        /// Where each avenue meets the roundabout, in the order traffic goes round.
        static readonly float[] arms = { 300, 240, 120, 60 };
        /// The ring's junctions with lights: the four avenues and the three streets up from the grid.
        public static readonly int[] Lit = { 2, 4, 5, 6, 7, 8, 10 };
        const int RingStops = 12;

        static readonly Color asphalt = new(0.25f, 0.26f, 0.28f), paving = new(0.7f, 0.7f, 0.68f), glass = new(0.35f, 0.5f, 0.66f),
            slate = new(0.4f, 0.42f, 0.5f), stone = new(0.7f, 0.69f, 0.65f);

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
            // Each avenue ends at its own junction on the roundabout, and those are joined one way round.
            var circle = new int[arms.Length];
            for (var arm = 0; arm < arms.Length; arm++) circle[arm] = roads.Add(Around(arms[arm], Roundabout));
            for (var arm = 0; arm < arms.Length; arm++) roads.OneWay(circle[arm], circle[(arm + 1) % arms.Length]);
            var ring = new int[RingStops];
            // Where an avenue or a street from the grid meets the ring there are lights; the ring is the main street.
            for (var stop = 0; stop < RingStops; stop++)
                ring[stop] = roads.Add(Around(stop * 360f / RingStops, Ring), System.Array.IndexOf(Lit, stop) >= 0, Quaternion.Euler(0, stop * 360f / RingStops + 90, 0) * Vector3.forward);
            for (var stop = 0; stop < RingStops; stop++) roads.Link(ring[stop], ring[(stop + 1) % RingStops]);
            for (var arm = 0; arm < arms.Length; arm++) roads.Link(circle[arm], ring[Mathf.RoundToInt(arms[arm] * RingStops / 360)]);

            // The grid's three middle avenues run on north into the bottom of the ring. The outer two go
            // straight first, over the grid's own road ends, and only then angle in.
            var size = Town.RoadLines.Length;
            int Top(int column) => column * size + size - 1;
            roads.Link(Top(2), ring[6]);
            foreach (var (column, stop) in new[] { (3, 5), (1, 7) })
            {
                var bend = roads.Add(roads.Nodes[Top(column)] + Vector3.forward * 50);
                roads.Link(Top(column), bend);
                roads.Link(bend, ring[stop]);
            }
        }

        /// Lays the surface of every road from firstEdge on (Old Town's, the west bank's and any district's), then
        /// puts up Old Town's buildings. Roads must already be in the network.
        public static void Create(Transform town, TownLayout layout, int firstEdge)
        {
            var roads = layout.Roads;
            // A stretch of level road from one point to another, with its centre line stopping short of each end by a gap.
            void Lay(Vector3 a, Vector3 b, float near, float far)
            {
                var turn = Quaternion.LookRotation(b - a);
                var aside = turn * Vector3.right * RoadGraph.WalkOffset;
                var length = Vector3.Distance(a, b);
                void Strip(Vector3 offset, float height, float width, Color color) =>
                    Build.Part(town, PrimitiveType.Cube, (a + b) / 2 + offset + Vector3.up * height, new Vector3(width, 0.04f, length), color).transform.localRotation = turn;
                Strip(Vector3.zero, Town.RoadHeight, RoadGraph.HalfWidth * 2, asphalt);
                if (length > near + far + 2)
                    foreach (var side in new[] { -0.17f, 0.17f })
                        Build.Part(town, PrimitiveType.Cube, a + turn * new Vector3(side, Town.MarkingHeight, (near + length - far) / 2),
                            new Vector3(0.14f, 0.04f, length - near - far), Town.CenterLine).transform.localRotation = turn;
                Strip(aside, Town.PavingHeight, 2.5f, paving);
                Strip(-aside, Town.PavingHeight, 2.5f, paving);
            }
            for (var edge = firstEdge; edge < roads.Edges.Count; edge++)
            {
                Vector3 a = roads.Nodes[roads.Edges[edge].a], b = roads.Nodes[roads.Edges[edge].b];
                if (!West.Crosses(a, b))
                {
                    // A one-way street has no centre line.
                    Lay(a, b, roads.OneWayEdges.Contains(edge) ? float.MaxValue : Town.CenterLineGap, Town.CenterLineGap);
                    continue;
                }
                // Over the river the road is the bridge's own; the level part stops where each approach rises out of the ground.
                var (eastEnd, westEnd) = a.x > b.x ? (a, b) : (b, a);
                Lay(eastEnd, new Vector3(West.RiverEast - West.Setback + West.Approach - West.RampFoot, 0, eastEnd.z), Town.CenterLineGap, 0);
                Lay(new Vector3(West.RiverWest + West.Setback - West.Approach + West.RampFoot, 0, westEnd.z), westEnd, 0, Town.CenterLineGap);
            }
            // Asphalt lies over paving, so a sidewalk never shows on top of a street it meets. At each junction
            // a disc of paving rounds off the sidewalk corners and a disc of asphalt fills the middle.
            var kerb = RoadGraph.Kerb;
            for (var node = Town.RoadLines.Length * Town.RoadLines.Length; node < roads.Nodes.Count; node++)
            {
                Build.Part(town, PrimitiveType.Cylinder, roads.Nodes[node] + Vector3.up * Town.PavingHeight, new Vector3(kerb * 2, 0.02f, kerb * 2), paving);
                Build.Part(town, PrimitiveType.Cylinder, roads.Nodes[node] + Vector3.up * Town.RoadHeight, new Vector3(RoadGraph.HalfWidth * 2, 0.02f, RoadGraph.HalfWidth * 2), asphalt);
            }
            Roundabouts(town, layout);
            // The roundabout has no sidewalks of its own, so a path on the paving joins each avenue's to the next.
            for (var arm = 0; arm < arms.Length; arm++)
            {
                float here = arms[arm], next = arms[(arm + 1) % arms.Length], gap = Mathf.DeltaAngle(here, next);
                // Each avenue's sidewalks end either side of it, about seventeen degrees round from its middle.
                var from = roads.NearestWalk(Around(here + Mathf.Sign(gap) * 17, Circle));
                var to = roads.NearestWalk(Around(next - Mathf.Sign(gap) * 17, Circle));
                roads.Footpath(from, Around(here + gap / 2, Circle + 0.5f), to);
            }

            // Four buildings round the plaza can be entered; the one to the west is a café with a counter job.
            foreach (var (degrees, radius) in new[] { (0f, 47f), (90, 50), (180, 47), (270, 50) })
            {
                var at = Around(degrees, radius);
                layout.Footprints.Add((at, Vector2.one * Tower.Half * 2, slate));
                Tower.Create(town, layout, at, degrees == 270 ? 3 : 4, paints[(int)degrees / 90], degrees == 270 ? Tower.Business.Cafe : Tower.Business.Shop);
            }
            var inside = new[] { (30f, 52f), (330, 52), (150, 52), (210, 52) };
            var count = 0;
            foreach (var (degrees, radius) in inside) Building(town, layout, Around(degrees, radius), degrees, count++);
            foreach (var degrees in new[] { 15f, 45, 75, 105, 135, 225, 255, 285, 315, 345 }) Building(town, layout, Around(degrees, 112), degrees, count++);

            foreach (var degrees in new[] { 0f, 90, 180, 270 }) layout.CashSpots.Add(Around(degrees, 64));
            layout.Landmarks.Add(Plaza);
        }

        /// The plaza: a wide circle of asphalt round a planted island with a monument, ringed by paving and benches.
        static void Roundabouts(Transform town, TownLayout layout)
        {
            void Disc(float height, float radius, Color color, float thick = 0.02f) =>
                Build.Part(town, PrimitiveType.Cylinder, Plaza + Vector3.up * height, new Vector3(radius * 2, thick, radius * 2), color);
            Disc(Town.PavingHeight, Circle + 5, paving);
            Disc(Town.RoadHeight, Circle, asphalt);
            // A dashed white ring marks the lane round the island.
            for (var dash = 0; dash < 24; dash++)
                Build.Part(town, PrimitiveType.Cube, Around(dash * 15, Island + 1.2f) + Vector3.up * Town.MarkingHeight, new Vector3(0.9f, 0.04f, 0.16f), Color.white)
                    .transform.localRotation = Quaternion.Euler(0, dash * 15, 0);

            var kerb = Build.Part(town, PrimitiveType.Cylinder, Plaza + Vector3.up * 0.25f, new Vector3(Island * 2, 0.25f, Island * 2), stone);
            kerb.AddComponent<MeshCollider>().convex = true;
            Disc(0.51f, Island - 0.5f, new Color(0.4f, 0.66f, 0.36f));
            // The monument: a stepped plinth, a column and a gilded ball.
            Build.Prism(town, Plaza + Vector3.up * 0.5f, Build.Polygon(8, 2.2f, 0), 0.8f, stone, solid: true);
            Build.Prism(town, Plaza + Vector3.up * 1.3f, Build.Polygon(8, 1.5f, 0), 0.6f, stone, solid: false);
            Build.Part(town, PrimitiveType.Cylinder, Plaza + Vector3.up * 5.4f, new Vector3(1, 3.5f, 1), stone);
            Build.Part(town, PrimitiveType.Cylinder, Plaza + Vector3.up * 9, new Vector3(1.5f, 0.12f, 1.5f), slate);
            Build.Part(town, PrimitiveType.Sphere, Plaza + Vector3.up * 9.9f, Vector3.one * 1.5f, new Color(0.95f, 0.78f, 0.25f));
            for (var bed = 0; bed < 8; bed++)
                Build.Part(town, PrimitiveType.Sphere, Around(bed * 45 + 22, Island - 2) + Vector3.up * 0.7f, new Vector3(1.4f, 0.7f, 1.4f), Color.HSVToRGB(bed * 0.13f % 1, 0.6f, 0.9f));

            // Benches on the paving between the avenues, facing the monument.
            foreach (var degrees in new[] { 0f, 90, 180, 270 }) Furniture.Bench(town, layout, Around(degrees, Circle + 3), degrees + 180);
        }

        /// A six- or eight-sided building whose ground floor is one open hall: a doorway on the side facing the
        /// plaza, glass round the rest, and things on plinths to look at. The floors above are solid.
        static void Hall(Transform town, TownLayout layout, Vector3 at, float degrees, int sides, float radius, float height, Color paint, int index)
        {
            const float Storey = 3.8f, Thick = 0.4f, DoorHalf = 1.4f;
            Color floor = new(0.78f, 0.72f, 0.6f), inner = new(0.9f, 0.88f, 0.84f);
            var corners = Build.Polygon(sides, radius, degrees);
            Vector3 Corner(int i) => at + new Vector3(corners[i % sides].x, 0, corners[i % sides].y);
            Vector3 Middle(int i) => (Corner(i) + Corner(i + 1)) / 2;
            var door = 0;
            for (var i = 1; i < sides; i++)
                if (Vector3.Distance(Middle(i), Plaza) < Vector3.Distance(Middle(door), Plaza)) door = i;

            for (var i = 0; i < sides; i++)
            {
                Vector3 from = Corner(i), along = (Corner(i + 1) - from).normalized, inward = (at - Middle(i)).normalized;
                var length = Vector3.Distance(from, Corner(i + 1));
                // A length of this wall between two heights, set in so its outer face is the building's edge.
                void Piece(float start, float end, float low, float high, Color color) =>
                    Build.Part(town, PrimitiveType.Cube, from + along * ((start + end) / 2) + inward * (Thick / 2) + Vector3.up * ((low + high) / 2),
                        new Vector3(Thick, high - low, end - start), color, solid: true).transform.localRotation = Quaternion.LookRotation(along);
                if (i == door)
                {
                    Piece(0, length / 2 - DoorHalf, 0, Storey, paint);
                    Piece(length / 2 + DoorHalf, length, 0, Storey, paint);
                    Piece(length / 2 - DoorHalf, length / 2 + DoorHalf, 2.8f, Storey, paint);
                    continue;
                }
                Piece(0, length, 0, 1, paint);
                Piece(0, length, 2.9f, Storey, paint);
                Piece(0, 0.5f, 1, 2.9f, paint);
                Piece(length - 0.5f, length, 1, 2.9f, paint);
                Piece(0.5f, length - 0.5f, 1, 2.9f, Build.Glass);
            }
            Build.Prism(town, at, Build.Polygon(sides, radius - 0.3f, degrees), 0.05f, floor, solid: false);
            // The ceiling is a thin prism turned over, so the face that shows is the one looking down.
            Build.Prism(town, at + Vector3.up * Storey, Build.Polygon(sides, radius - 0.3f, -degrees), 0.1f, inner, solid: false).transform.localRotation = Quaternion.Euler(180, 0, 0);
            Build.Prism(town, at + Vector3.up * Storey, corners, height - Storey, paint, solid: true);
            Build.Prism(town, at + Vector3.up * height, Build.Polygon(sides, radius + 0.4f, degrees), 0.4f, slate, solid: false);
            for (var y = Storey + 2.5f; y < height - 1; y += 3.5f)
                Build.Prism(town, at + Vector3.up * y, Build.Polygon(sides, radius + 0.06f, degrees), 1.3f, glass, solid: false);
            var lamp = Build.Group(town, "Lamp").gameObject.AddComponent<Light>();
            lamp.transform.localPosition = at + Vector3.up * 3;
            (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 16, 5);

            // Exhibits: one big thing in the middle and smaller ones round it, each on a plinth, with benches to sit and look.
            var things = new[] { Item.Fish, Item.Burger, Item.Coffee, Item.Apple, Item.FishingPole, Item.Cake, Item.Bread, Item.Milk };
            void Exhibit(Vector3 offset, float size, int which)
            {
                Build.Prism(town, at + offset, Build.Polygon(8, size * 0.5f, 22), size * 0.7f, stone, solid: true);
                var thing = Items.Model(town, things[(index + which) % things.Length]);
                thing.localPosition = at + offset + Vector3.up * (size * 0.7f + size * 0.25f);
                thing.localScale = Vector3.one * (size * 1.6f);
            }
            Exhibit(Vector3.zero, 2.2f, 0);
            var back = (at - Middle(door)).normalized;
            for (var spot = -1; spot <= 1; spot++)
                Exhibit(Quaternion.Euler(0, spot * 70, 0) * back * (radius * 0.55f), 1.2f, spot + 2);
            foreach (var side in new[] { -1f, 1f })
            {
                var seat = at + Quaternion.Euler(0, side * 125, 0) * back * (radius * 0.5f);
                Furniture.Bench(town, layout, seat, Quaternion.LookRotation(at - seat).eulerAngles.y);
            }
            layout.CashSpots.Add(at - back * (radius * 0.45f));
            layout.Halls.Add((at, Middle(door) - back * 3, back));
            layout.Icons.Add((at, MapIcon.Shop, MapView.IconColor(MapIcon.Shop)));
        }

        static void Building(Transform town, TownLayout layout, Vector3 at, float degrees, int index)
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
                    Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * 0.45f, new Vector3(18.5f, 0.45f, 18.5f), stone);
                    Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * (height - 0.2f), new Vector3(18.6f, 0.25f, 18.6f), slate);
                    Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * (height + 5.4f), new Vector3(0.12f, 1.2f, 0.12f), stone);
                    for (var y = 2.5f; y < height - 1; y += 3.5f)
                        Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * y, new Vector3(18.2f, 0.65f, 18.2f), glass);
                    break;
                case 3:
                    // An L of two wings.
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, height / 2f, 0) , new Vector3(8, height, 20), paint, solid: true).transform.localRotation = turn;
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(4, height * 0.35f, -6), new Vector3(8, height * 0.7f, 8), paint, solid: true).transform.localRotation = turn;
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, height + 0.2f, 0), new Vector3(8.6f, 0.4f, 20.6f), slate).transform.localRotation = turn;
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(4, height * 0.7f + 0.2f, -6), new Vector3(8.6f, 0.4f, 8.6f), slate).transform.localRotation = turn;
                    for (var y = 2.5f; y < height - 1; y += 3.5f)
                    {
                        Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, y, 0), new Vector3(8.12f, 1.3f, 18.5f), glass).transform.localRotation = turn;
                        Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, y, 0), new Vector3(6.5f, 1.3f, 20.12f), glass).transform.localRotation = turn;
                        if (y < height * 0.7f - 1) Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(4, y, -6), new Vector3(8.12f, 1.3f, 6.5f), glass).transform.localRotation = turn;
                    }
                    Build.Part(town, PrimitiveType.Cube, at + turn * new Vector3(-4, 0.4f, 0), new Vector3(8.2f, 0.8f, 20.2f), stone).transform.localRotation = turn;
                    break;
                default:
                    // A prism: hexagon, triangle or octagon.
                    var (sides, radius) = index % 5 == 0 ? (6, 11f) : index % 5 == 2 ? (3, 14f) : (8, 10f);
                    if (sides != 3)
                    {
                        Hall(town, layout, at, degrees, sides, radius, height, paint, index);
                        break;
                    }
                    Build.Prism(town, at, Build.Polygon(sides, radius, degrees), height, paint, solid: true);
                    Build.Prism(town, at + Vector3.up * height, Build.Polygon(sides, radius + 0.4f, degrees), 0.4f, slate, solid: false);
                    // A stone base, and a set-back top storey with its own cap on the taller ones.
                    Build.Prism(town, at, Build.Polygon(sides, radius + 0.25f, degrees), 0.9f, stone, solid: false);
                    if (height > 16)
                    {
                        Build.Prism(town, at + Vector3.up * (height + 0.4f), Build.Polygon(sides, radius * 0.6f, degrees), 3, paint, solid: true);
                        Build.Prism(town, at + Vector3.up * (height + 1.4f), Build.Polygon(sides, radius * 0.6f + 0.06f, degrees), 1.2f, glass, solid: false);
                        Build.Prism(town, at + Vector3.up * (height + 3.4f), Build.Polygon(sides, radius * 0.6f + 0.3f, degrees), 0.3f, slate, solid: false);
                    }
                    for (var y = 2.5f; y < height - 1; y += 3.5f)
                        Build.Prism(town, at + Vector3.up * y, Build.Polygon(sides, radius + 0.06f, degrees), 1.3f, glass, solid: false);
                    break;
            }
        }
    }
}
