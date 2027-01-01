using UnityEngine;

namespace OpenTown
{
    /// The surface of every street that is not one of the grid's own.
    public static class Streets
    {
        static readonly Color asphalt = Palette.Asphalt, paving = Palette.Paving;

        /// Lays the surface of every road from firstEdge on. Roads must already be in the network.
        public static void Lay(Transform town, TownLayout layout, int firstEdge)
        {
            var roads = layout.Roads;
            // A stretch of level road from one point to another, with its centre line stopping short of each end by a gap.
            void Lay(Vector3 a, Vector3 b, float near, float far, int edge)
            {
                var (half, walk, wide) = roads.Width(edge);
                var turn = Quaternion.LookRotation(b - a);
                var aside = turn * Vector3.right * walk;
                var length = Vector3.Distance(a, b);
                void Strip(Vector3 offset, float height, float width, Color color) =>
                    Build.Surface(Build.Part(town, PrimitiveType.Cube, (a + b) / 2 + offset + Vector3.up * height, new Vector3(width, 0.04f, length), color),
                        color == asphalt ? Walls.Surface.Asphalt : Walls.Surface.Paving, color).transform.localRotation = turn;
                Strip(Vector3.zero, Town.RoadHeight, half * 2, asphalt);
                if (length > near + far + 2)
                    foreach (var side in new[] { -0.17f, 0.17f })
                        Build.Part(town, PrimitiveType.Cube, a + turn * new Vector3(side, Town.MarkingHeight, (near + length - far) / 2),
                            new Vector3(0.14f, 0.04f, length - near - far), Town.CenterLine).transform.localRotation = turn;
                Strip(aside, Town.PavingHeight, wide, paving);
                Strip(-aside, Town.PavingHeight, wide, paving);
                var clear = (b - a).normalized * (Town.CenterLineGap - 1);
                if (length > clear.magnitude * 2) Props.Dress(town, a + clear, b - clear, half, edge, roads);
            }
            for (var edge = firstEdge; edge < roads.Edges.Count; edge++)
            {
                Vector3 a = roads.Nodes[roads.Edges[edge].a], b = roads.Nodes[roads.Edges[edge].b];
                // A one-way street has no centre line.
                Lay(a, b, roads.OneWayEdges.Contains(edge) ? float.MaxValue : Town.CenterLineGap, Town.CenterLineGap, edge);
            }
            // Asphalt lies over paving, so a sidewalk never shows on top of a street it meets. At each junction
            // a disc of paving rounds off the sidewalk corners and a disc of asphalt fills the middle.
            for (var node = Town.RoadLines.Length * Town.RoadLines.Length; node < roads.Nodes.Count; node++)
            {
                var (half, walk, wide) = roads.Widest(node);
                var kerb = walk + wide / 2;
                Build.Surface(Build.Part(town, PrimitiveType.Cylinder, roads.Nodes[node] + Vector3.up * Town.PavingHeight, new Vector3(kerb * 2, 0.02f, kerb * 2), paving), Walls.Surface.Paving, paving);
                Build.Surface(Build.Part(town, PrimitiveType.Cylinder, roads.Nodes[node] + Vector3.up * Town.RoadHeight, new Vector3(half * 2, 0.02f, half * 2), asphalt), Walls.Surface.Asphalt, asphalt);
            }
        }
    }
}
