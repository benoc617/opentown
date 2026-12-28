using UnityEngine;

namespace OpenTown
{
    /// The river along the grid's west side, its bridges, and the district on the far bank.
    public static class West
    {
        /// The river runs the length of the world between these lines; its banks slope down over BankWidth.
        public const float RiverEast = -200, RiverWest = -240, BankWidth = 8, RiverDepth = 2.2f;
        public static readonly float[] Columns = { -300, -360 }, Bridges = { -120, 0, 120 };

        static readonly Color mud = new(0.5f, 0.45f, 0.34f), water = new(0.22f, 0.5f, 0.74f, 0.6f), stone = new(0.72f, 0.71f, 0.68f),
            steel = new(0.32f, 0.36f, 0.42f), red = new(0.75f, 0.25f, 0.2f);

        public static bool InRiver(Vector3 point) => point.x > RiverWest + BankWidth && point.x < RiverEast - BankWidth;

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
            var length = Town.Length;
            var middle = Town.Center.z;
            float flat = RiverEast - RiverWest - BankWidth * 2, across = (RiverEast + RiverWest) / 2;
            Build.Part(town, PrimitiveType.Cube, new Vector3(across, -RiverDepth - 0.5f, middle), new Vector3(flat, 1, length), mud, solid: true);
            // Each bank is a slab tilted so its top runs from the grass down to the bed, shallow enough to walk out on.
            var slope = Mathf.Atan2(RiverDepth, BankWidth) * Mathf.Rad2Deg;
            foreach (var side in new[] { -1f, 1f })
            {
                var bank = Build.Part(town, PrimitiveType.Cube, Vector3.zero, new Vector3(Mathf.Sqrt(BankWidth * BankWidth + RiverDepth * RiverDepth), 1, length), mud, solid: true).transform;
                bank.localRotation = Quaternion.Euler(0, 0, side * slope);
                // Set a little below the grass, so its top edge is never at road level where a bridge deck ends.
                bank.localPosition = new Vector3(across + side * (flat + BankWidth) / 2, -RiverDepth / 2 - 0.06f, middle) - bank.up * 0.5f;
            }
            Build.Part(town, PrimitiveType.Plane, new Vector3(across, Town.WaterLevel, middle), new Vector3((RiverEast - RiverWest) / 10, 1, length / 10), water);

            foreach (var z in Bridges) Bridge(town, z);
            foreach (var z in new[] { -90f, -30, 30, 90 }) block(new Vector3((Columns[0] + Columns[1]) / 2, 0, z));

            // A promenade along the far bank: benches looking back across the water at the town.
            foreach (var z in new[] { -90f, -60, -30, 30, 60, 90 })
            {
                Furniture.Bench(town, layout, new Vector3(RiverWest - 6, 0, z + 4), 90);
                Build.Part(town, PrimitiveType.Cube, new Vector3(RiverWest - 9, 0.02f, z), new Vector3(3, 0.04f, 30), stone);
            }
            layout.Landmarks.Add(new Vector3(RiverWest - 20, 0, 0));
        }

        /// A level deck from bank to bank with solid parapets, hung from a pair of towers at each end.
        static void Bridge(Transform town, float z)
        {
            const float Half = 9.5f, Reach = 2;
            float from = RiverWest - Reach, to = RiverEast + Reach, across = (from + to) / 2, span = to - from;
            // The deck's ends slope away under the ground. A square end would sit exactly at road level, and the
            // front of a fast vehicle catches on that as if it were a wall.
            // The prism is built upright and laid on its side, so its outline is given about its own middle
            // with "down" as the positive direction, and one end is left open and closed off with a plate.
            var profile = new[] { new Vector2(-span / 2 - 6, 0.6f), new Vector2(-span / 2, -0.6f), new Vector2(span / 2, -0.6f), new Vector2(span / 2 + 6, 0.6f) };
            Build.Prism(town, new Vector3(across, -0.6f, z - Half), profile, Half * 2, stone, solid: true).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Build.Part(town, PrimitiveType.Cube, new Vector3(across, -0.6f, z - Half), new Vector3(span, 1.2f, 0.05f), stone);
            foreach (var x in new[] { RiverWest + 12, across, RiverEast - 12 })
                Build.Part(town, PrimitiveType.Cube, new Vector3(x, -1.6f, z), new Vector3(2.4f, 2.4f, Half * 2 - 2), stone, solid: true);
            foreach (var side in new[] { -1f, 1f })
            {
                var edge = z + side * (Half - 0.2f);
                Build.Part(town, PrimitiveType.Cube, new Vector3(across, 0.5f, edge), new Vector3(span, 1, 0.4f), stone, solid: true);
                Build.Part(town, PrimitiveType.Cube, new Vector3(across, 1.05f, edge), new Vector3(span, 0.1f, 0.55f), steel);
                foreach (var end in new[] { from + 6, to - 6 })
                {
                    Build.Part(town, PrimitiveType.Cube, new Vector3(end, 5, edge), new Vector3(1.1f, 10, 1.1f), red, solid: true);
                    // Cables fan down from each tower top to the parapet.
                    for (var cable = 1; cable <= 4; cable++)
                    {
                        var reach = (end < across ? 1 : -1) * cable * 4.4f;
                        var hang = Build.Part(town, PrimitiveType.Cube, new Vector3(end + reach / 2, 5.5f, edge), new Vector3(0.12f, Mathf.Sqrt(reach * reach + 81), 0.12f), steel).transform;
                        hang.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(reach, 9) * Mathf.Rad2Deg);
                    }
                }
            }
            foreach (var end in new[] { from + 6, to - 6 })
                Build.Part(town, PrimitiveType.Cube, new Vector3(end, 9.6f, z), new Vector3(0.9f, 0.9f, Half * 2), red);
        }
    }
}
