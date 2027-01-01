using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// The river along the grid's west side, its bridges, and the district on the far bank.
    public static class West
    {
        /// The river runs the length of the world between these lines; its banks slope down over BankWidth.
        public const float RiverEast = -200, RiverWest = -240, BankWidth = 8, RiverDepth = 2.2f;
        public static readonly float[] Columns = { -300, -360 }, Bridges = { -120, 0, 120 };
        /// Western Avenue's and River Street's bridges, south of the grid. The district's map joins roads across them.
        public static readonly float[] SouthBridges = { -322, -372 };
        static IEnumerable<float> Crossings => Bridges.Concat(SouthBridges);

        /// South of the grid the river steps aside to the west, to leave ground for the blocks between the
        /// avenue and Franklin Street, and on down to Cross Street. Between the two lines it is as wide as both
        /// reaches together.
        public const float JogNorth = -215, JogSouth = -250, Jog = 62;

        /// The river's west and east banks at a point along it.
        public static (float west, float east) Reach(float z) =>
            z >= JogNorth ? (RiverWest, RiverEast) : z <= JogSouth ? (RiverWest - Jog, RiverEast - Jog) : (RiverWest - Jog, RiverEast);

        static readonly Color mud = Palette.Mud, water = Palette.River, stone = new(0.72f, 0.71f, 0.68f),
            steel = new(0.32f, 0.36f, 0.42f), red = new(0.75f, 0.25f, 0.2f);


        /// True on a bridge or the ramp up to one, where the road is not a flat slab on the ground.
        public static bool OnApproach(Vector3 point) =>
            point.x > Reach(point.z).west + Setback - Approach && point.x < Reach(point.z).east - Setback + Approach && Crossings.Any(z => Mathf.Abs(point.z - z) <= RoadGraph.Kerb);

        /// Adds the district's junctions after everything already in the network, and joins them to the
        /// grid's west column over the bridges.
        public static void Roads(RoadGraph roads)
        {
            var rows = Town.RoadLines.Length;
            var first = roads.Nodes.Count;
            foreach (var x in Columns)
            foreach (var z in Town.RoadLines)
                roads.Add(new Vector3(x, 0, z));
            int Node(int column, int row) => first + column * rows + row;
            for (var row = 0; row < rows; row++)
            {
                roads.Link(Node(0, row), Node(1, row));
                if (row + 1 < rows)
                    for (var column = 0; column < Columns.Length; column++) roads.Link(Node(column, row), Node(column, row + 1));
                if (System.Array.IndexOf(Bridges, Town.RoadLines[row]) >= 0) roads.Link(row, Node(0, row));
            }
        }

        /// Digs the river, bridges it, and builds the far bank. Block puts up one city block at a centre.
        public static void Create(Transform town, TownLayout layout, System.Action<Vector3> block)
        {
            // One stretch of river between two banks: a bed, a bank either side sloping down to it shallowly
            // enough to walk out on, and the water.
            void Stretch(float west, float east, float south, float north)
            {
                float length = north - south, middle = (north + south) / 2, flat = east - west - BankWidth * 2, across = (east + west) / 2;
                Build.Part(town, PrimitiveType.Cube, new Vector3(across, -RiverDepth - 0.5f, middle), new Vector3(flat, 1, length), mud, solid: true);
                var slope = Mathf.Atan2(RiverDepth, BankWidth) * Mathf.Rad2Deg;
                foreach (var side in new[] { -1f, 1f })
                {
                    var bank = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(Mathf.Sqrt(BankWidth * BankWidth + RiverDepth * RiverDepth), 1, length), mud, solid: true).transform;
                    bank.localRotation = Quaternion.Euler(0, 0, side * slope);
                    // Set a little below the grass, so its top edge is never at road level where a bridge deck ends.
                    bank.localPosition = new Vector3(across + side * (flat + BankWidth) / 2, -RiverDepth / 2 - 0.06f, middle) - bank.up * 0.5f;
                }
                Build.Water(Build.Part(town, PrimitiveType.Plane, new Vector3(across, Town.WaterLevel, middle), new Vector3((east - west) / 10, 1, length / 10), water));
            }
            Stretch(RiverWest, RiverEast, JogNorth, Town.North);
            Stretch(RiverWest - Jog, RiverEast, JogSouth, JogNorth);
            Stretch(RiverWest - Jog, RiverEast - Jog, Town.South, JogSouth);
            // Where the river steps aside, the two ends that face no bank are walled to the bed.
            foreach (var (from, to, z) in new[] { (RiverWest - Jog, RiverWest, JogNorth + 0.5f), (RiverEast - Jog, RiverEast, JogSouth - 0.5f) })
                Build.Part(town, PrimitiveType.Cube, new Vector3((from + to) / 2, -RiverDepth / 2 - 0.56f, z), new Vector3(to - from, RiverDepth + 1, 1), mud, solid: true);

            foreach (var z in Crossings) Bridge(town, z);
            foreach (var z in new[] { -90f, -30, 30, 90 }) block(new Vector3((Columns[0] + Columns[1]) / 2, 0, z));

            // A promenade along the far bank: benches looking back across the water at the town.
            foreach (var z in new[] { -90f, -60, -30, 30, 60, 90 })
            {
                Furniture.Bench(town, layout, new Vector3(RiverWest - 6, 0, z + 4), 90);
                Build.Part(town, PrimitiveType.Cube, new Vector3(RiverWest - 9, 0.02f, z), new Vector3(3, 0.04f, 30), stone);
            }
            layout.Landmarks.Add(new Vector3(RiverWest - 20, 0, 0));
        }

        /// How high the bridge decks stand, how far back from each bank they start, and how long the approaches are.
        public const float DeckHeight = 2.4f, Setback = 4, Approach = 36, Buried = 0.5f;
        /// Where the level road ends either side of a bridge and its approach takes over.
        public static float RampFoot => Approach * Buried / (DeckHeight + Buried) + 1;

        /// True for a stretch of road that crosses the river, which is carried by a bridge and not laid on the ground.
        public static bool Crosses(Vector3 a, Vector3 b) => Mathf.Min(a.x, b.x) < Reach((a.z + b.z) / 2).west && Mathf.Max(a.x, b.x) > Reach((a.z + b.z) / 2).east;

        /// Where the level road stops either side of the bridge at that point along the river: east, then west.
        public static (float east, float west) Feet(float z) => (Reach(z).east - Setback + Approach - RampFoot, Reach(z).west + Setback - Approach + RampFoot);

        /// A closed solid with the given outline in X and Y, running from one Z to another. The outline must be convex.
        static GameObject Extrude(Transform town, Vector2[] outline, float near, float far, Color color)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            var middle = Vector2.zero;
            foreach (var corner in outline) middle += corner / outline.Length;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0) (b, c) = (c, b);
                foreach (var corner in new[] { a, b, c })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(corner);
                }
            }
            for (var i = 0; i < outline.Length; i++)
            {
                Vector2 here = outline[i], next = outline[(i + 1) % outline.Length];
                Vector3 outward = (here + next) / 2 - middle;
                Face(new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, near), new Vector3(next.x, next.y, far), outward);
                Face(new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, far), new Vector3(here.x, here.y, far), outward);
                if (i == 0 || i == outline.Length - 1) continue;
                Face(new Vector3(outline[0].x, outline[0].y, near), new Vector3(here.x, here.y, near), new Vector3(next.x, next.y, near), Vector3.back);
                Face(new Vector3(outline[0].x, outline[0].y, far), new Vector3(here.x, here.y, far), new Vector3(next.x, next.y, far), Vector3.forward);
            }
            var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var solid = Build.Group(town, "Span").gameObject;
            solid.AddComponent<MeshFilter>().sharedMesh = mesh;
            solid.AddComponent<MeshRenderer>().sharedMaterial = Build.Paint(color);
            solid.AddComponent<MeshCollider>().convex = true;
            return solid;
        }

        /// A raised deck with a long approach either side, high enough for boats to pass beneath. Each approach
        /// starts below the ground and rises through it, so there is no edge at road level for a vehicle to catch.
        static void Bridge(Transform town, float z)
        {
            const float Half = 9.5f;
            Color asphalt = Palette.Asphalt, paving = Palette.Paving;
            float east = Reach(z).east - Setback, west = Reach(z).west + Setback, top = DeckHeight;
            // Where an approach meets the deck, each one's end slopes down inside the other. Square ends would
            // put an edge at road level at the very place vehicles cross from one to the other.
            const float Tuck = 4, Under = 0.5f;
            Extrude(town, new[] { new Vector2(east + Approach, -Buried), new Vector2(east, top), new Vector2(east - Tuck, top - Under), new Vector2(east, -Buried) }, z - Half, z + Half, stone);
            Extrude(town, new[] { new Vector2(west - Approach, -Buried), new Vector2(west, top), new Vector2(west + Tuck, top - Under), new Vector2(west, -Buried) }, z - Half, z + Half, stone);
            Extrude(town, new[] { new Vector2(east + Tuck, top - Under), new Vector2(east, top), new Vector2(west, top), new Vector2(west - Tuck, top - Under) }, z - Half, z + Half, stone);
            // One pier mid-stream, end on to the current, leaves a channel either side.
            Build.Part(town, PrimitiveType.Cube, new Vector3((east + west) / 2, (top - 0.5f - RiverDepth - 0.5f) / 2, z), new Vector3(2.4f, top - 0.5f + RiverDepth + 0.5f, Half * 2 - 2), stone, solid: true);

            // Road, sidewalks, centre line and parapets on each of the three surfaces, following its slope.
            foreach (var (fromX, fromY, toX, toY) in new[] { (east + Approach, -Buried, east, top), (east, top, west, top), (west, top, west - Approach, -Buried) })
            {
                var middle = new Vector3((fromX + toX) / 2, (fromY + toY) / 2, z);
                var length = Mathf.Sqrt((toX - fromX) * (toX - fromX) + (toY - fromY) * (toY - fromY));
                // Measured west to east, so that "up" off the surface is always the sky side.
                var tilt = Quaternion.Euler(0, 0, Mathf.Atan2((toY - fromY) * Mathf.Sign(toX - fromX), Mathf.Abs(toX - fromX)) * Mathf.Rad2Deg);
                void Lay(float aside, float lift, float width, float thick, Color color, bool solid = false) =>
                    Build.Part(town, PrimitiveType.Cube, middle + Vector3.forward * aside + tilt * Vector3.up * lift, new Vector3(length, thick, width), color, solid).transform.localRotation = tilt;
                Lay(0, Town.RoadHeight, RoadGraph.HalfWidth * 2, 0.04f, asphalt);
                foreach (var side in new[] { -1f, 1f })
                {
                    Lay(side * RoadGraph.WalkOffset, Town.PavingHeight, 2.5f, 0.04f, paving);
                    Lay(side * 0.17f, Town.MarkingHeight, 0.14f, 0.04f, Town.CenterLine);
                    Lay(side * (Half - 0.2f), 0.5f, 0.4f, 1, stone, solid: true);
                    Lay(side * (Half - 0.2f), 1.05f, 0.55f, 0.1f, steel);
                }
            }

            // A tower at each corner of the deck, tied across the top, with cables fanning down to the parapets.
            foreach (var end in new[] { east - 1, west + 1 })
            {
                Build.Part(town, PrimitiveType.Cube, new Vector3(end, top + 9.2f, z), new Vector3(0.9f, 0.9f, Half * 2), red);
                foreach (var side in new[] { -1f, 1f })
                {
                    var edge = z + side * (Half - 0.2f);
                    Build.Part(town, PrimitiveType.Cube, new Vector3(end, top / 2 + 4.8f, edge), new Vector3(1.1f, top + 9.6f, 1.1f), red, solid: true);
                    for (var cable = 1; cable <= 4; cable++)
                    {
                        var reach = (end < (east + west) / 2 ? 1 : -1) * cable * 3.4f;
                        var hang = Build.Part(town, PrimitiveType.Cube, new Vector3(end + reach / 2, top + 5.2f, edge), new Vector3(0.12f, Mathf.Sqrt(reach * reach + 64), 0.12f), steel).transform;
                        hang.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(reach, 8) * Mathf.Rad2Deg);
                    }
                }
            }
        }
    }
}
