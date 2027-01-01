using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The railway through the district: ballast, sleepers and rails along the map's lines, and a level crossing
    /// with gates and lamps wherever a street goes over. Nothing runs on it, and none of the track is solid.
    public static class Rails
    {
        const float Gauge = 1.44f, Bed = 3.4f;
        static readonly Color ballast = new(0.46f, 0.44f, 0.42f), tie = new(0.3f, 0.23f, 0.17f), rail = new(0.42f, 0.4f, 0.4f),
            board = new(0.2f, 0.2f, 0.21f), red = new(0.8f, 0.1f, 0.08f);

        public static void Lay(Transform town, TownLayout layout, DistrictMap map)
        {
            if (map.rails == null) return;
            foreach (var track in map.rails)
                for (var i = 0; i + 3 < track.line.Length; i += 2)
                {
                    Vector3 a = new(track.line[i], 0, track.line[i + 1]), b = new(track.line[i + 2], 0, track.line[i + 3]);
                    var turn = Quaternion.LookRotation(b - a);
                    var length = Vector3.Distance(a, b);
                    // Ballast and sleepers lie under the asphalt, so a street that crosses shows only the rails.
                    void Strip(float aside, float top, float width, float thick, Color color, Walls.Surface? surface = null)
                    {
                        var part = Build.Part(town, PrimitiveType.Cube, (a + b) / 2 + turn * Vector3.right * aside + Vector3.up * (top - thick / 2), new Vector3(width, thick, length + 0.02f), color);
                        part.transform.localRotation = turn;
                        if (surface is { } kind) Build.Surface(part, kind, color);
                    }
                    Strip(0, Town.PavingHeight, Bed, 0.02f, ballast, Walls.Surface.Gravel);
                    foreach (var side in new[] { -1f, 1f }) Strip(side * Gauge / 2, 0.16f, 0.09f, 0.16f, rail);
                    for (var along = 0.5f; along < length; along += 1.1f)
                        Build.Part(town, PrimitiveType.Cube, a + turn * Vector3.forward * along + Vector3.up * 0.03f, new Vector3(2.5f, 0.03f, 0.24f), tie).transform.localRotation = turn;
                }
            foreach (var crossing in map.crossings) Crossing(town, layout.Roads, map, new Vector3(crossing.x, 0, crossing.z));
        }

        /// Boards between the rails across the street nearest this point, and a gate on the right of each approach.
        static void Crossing(Transform town, RoadGraph roads, DistrictMap map, Vector3 at)
        {
            static float Off(Vector3 p, Vector3 a, Vector3 b) => Vector3.Distance(p, a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude));
            var edge = Enumerable.Range(0, roads.Edges.Count).OrderBy(e => Off(at, roads.Nodes[roads.Edges[e].a], roads.Nodes[roads.Edges[e].b])).First();
            Vector3 from = roads.Nodes[roads.Edges[edge].a], to = roads.Nodes[roads.Edges[edge].b];
            if (Off(at, from, to) > 12) return;
            var street = (to - from).normalized;
            at = from + street * Vector3.Dot(at - from, street);
            var (half, _, _) = roads.Width(edge);
            // Which way the track runs here, from the nearest stretch of it.
            var track = Vector3.Cross(Vector3.up, street);
            var nearest = float.MaxValue;
            foreach (var line in map.rails)
                for (var i = 0; i + 3 < line.line.Length; i += 2)
                {
                    Vector3 a = new(line.line[i], 0, line.line[i + 1]), b = new(line.line[i + 2], 0, line.line[i + 3]);
                    if (Off(at, a, b) >= nearest) continue;
                    (nearest, track) = (Off(at, a, b), (b - a).normalized);
                }
            var lie = Quaternion.LookRotation(track);
            var wide = half * 2 / Mathf.Max(0.4f, Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up, track), street)));
            foreach (var aside in new[] { -1.3f, 0, 1.3f })
                Build.Part(town, PrimitiveType.Cube, at + lie * Vector3.right * aside + Vector3.up * Town.MarkingHeight, new Vector3(aside == 0 ? Gauge - 0.2f : 1, 0.04f, wide), board).transform.localRotation = lie;

            foreach (var way in new[] { -1f, 1f })
            {
                // Traffic coming this way meets the gate on its own side of the street, short of the track.
                var toward = -street * way;
                var face = Quaternion.LookRotation(-toward);
                var post = at - toward * 6.5f + Vector3.Cross(Vector3.up, toward) * (half + 1.3f);
                if (roads.OnRoad(post, 0.3f)) continue;
                Build.Part(town, PrimitiveType.Cube, at - toward * 5 + Vector3.Cross(Vector3.up, toward) * (half / 2) + Vector3.up * Town.MarkingHeight, new Vector3(half - 0.4f, 0.04f, 0.4f), Color.white).transform.localRotation = face;
                Build.Part(town, PrimitiveType.Cylinder, post + Vector3.up * 2, new Vector3(0.16f, 2, 0.16f), Palette.Steel, solid: true);
                foreach (var lean in new[] { -45f, 45f })
                    Build.Part(town, PrimitiveType.Cube, post + Vector3.up * 3.7f + face * Vector3.forward * 0.1f, new Vector3(1.5f, 0.2f, 0.04f), Color.white).transform.localRotation = face * Quaternion.Euler(0, 0, lean);
                Build.Part(town, PrimitiveType.Cube, post + Vector3.up * 2.7f + face * Vector3.forward * 0.1f, new Vector3(1.1f, 0.12f, 0.06f), board).transform.localRotation = face;
                foreach (var lamp in new[] { -0.5f, 0.5f })
                    Build.Part(town, PrimitiveType.Sphere, post + Vector3.up * 2.7f + face * new Vector3(lamp, 0, 0.16f), Vector3.one * 0.3f, red);
                // The gate's arm stands raised beside the post.
                var (pivot, raised) = (post + face * Vector3.left * 0.35f + Vector3.up * 3.3f, face * Quaternion.Euler(0, 0, 8));
                Build.Part(town, PrimitiveType.Cube, pivot, new Vector3(0.1f, 4.4f, 0.08f), Color.white).transform.localRotation = raised;
                foreach (var band in new[] { -1.3f, 0, 1.3f })
                    Build.Part(town, PrimitiveType.Cube, pivot + raised * Vector3.up * band, new Vector3(0.11f, 0.5f, 0.09f), red).transform.localRotation = raised;
            }
        }
    }
}
