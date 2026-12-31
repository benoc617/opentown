using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// One parking space: its middle, and the heading of a vehicle that drives into it nose first.
    public struct Bay
    {
        /// What the painted lines enclose.
        public const float Width = 2.4f, Length = 4.7f;
        public Vector3 At;
        public float Heading;
    }

    public class ParkingLot
    {
        public Vector3 Center;
        public readonly List<Bay> Bays = new();
    }

    /// Parking lots: laying those of the grid and Old Town, and sorting out which bays anywhere can be used.
    public static class Parking
    {
        const float Pitch = 2.7f, Wide = 17;
        static readonly Color tarmac = new(0.3f, 0.3f, 0.32f);

        /// Lots on open ground beside a street: the middle, the heading of the aisle, how long the rows are, and
        /// how much further the tarmac runs back under the sidewalk, where the ring road bends away from it.
        static readonly (Vector3 at, float yaw, float length, float apron)[] lots =
        {
            // The grid: the strips outside its outer avenues, between one cross street and the next.
            (new Vector3(137, 0, -90), 0, 42, 0), (new Vector3(137, 0, 30), 0, 42, 0), (new Vector3(137, 0, 90), 0, 42, 0),
            (new Vector3(-137, 0, -30), 0, 42, 0), (new Vector3(-137, 0, 90), 0, 42, 0),
            // Old Town: outside the ring, between the buildings, the aisle running out from a junction.
            Outside(0), Outside(60), Outside(90), Outside(270), Outside(300),
        };

        static (Vector3, float, float, float) Outside(float degrees) => (OldTown.Plaza + Quaternion.Euler(0, degrees, 0) * Vector3.forward * (OldTown.Ring + 16.5f), degrees, 16, 3.5f);

        /// A slab of tarmac with a row of marked bays down each side of its aisle.
        public static void Lay(Transform town, TownLayout layout)
        {
            foreach (var (at, yaw, length, apron) in lots)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                void Flat(Vector3 offset, float height, Vector3 size, Color color, bool surfaced)
                {
                    var slab = Build.Part(town, PrimitiveType.Cube, at + turn * offset + Vector3.up * height, size, color);
                    slab.transform.localRotation = turn;
                    if (surfaced) Build.Surface(slab, Walls.Surface.Asphalt, color);
                }
                // Lower than the sidewalks, so a street's edge cuts cleanly across it.
                Flat(Vector3.back * (apron / 2), 0.014f, new Vector3(Wide, 0.02f, length + apron), tarmac, true);
                var lot = new ParkingLot { Center = at };
                var count = Mathf.FloorToInt((length - 0.6f) / Pitch);
                var first = -count * Pitch / 2;
                foreach (var side in new[] { -1, 1 })
                {
                    var middle = side * (Wide / 2 - 0.3f - Bay.Length / 2);
                    for (var line = 0; line <= count; line++)
                        Flat(new Vector3(middle, 0, first + line * Pitch), 0.027f, new Vector3(Bay.Length, 0.01f, 0.12f), Color.white, false);
                    for (var bay = 0; bay < count; bay++)
                        lot.Bays.Add(new Bay { At = at + turn * new Vector3(middle, 0, first + (bay + 0.5f) * Pitch), Heading = yaw + side * 90 });
                }
                layout.Parking.Add(lot);
            }
        }

        /// The bays between a district lot's painted lines, each a pair of end points with the aisle's end second.
        public static ParkingLot Between(Vector3 at, float[] lines)
        {
            var lot = new ParkingLot { Center = at };
            var ends = Enumerable.Range(0, lines.Length / 4)
                .Select(i => (outer: new Vector3(lines[i * 4], 0, lines[i * 4 + 1]), inner: new Vector3(lines[i * 4 + 2], 0, lines[i * 4 + 3]))).ToArray();
            bool Beside(Vector3 a, Vector3 b) => Mathf.Abs(Vector3.Distance(a, b) - 2.6f) < 0.3f;
            for (var i = 0; i < ends.Length; i++)
            for (var j = i + 1; j < ends.Length; j++)
            {
                var (one, other) = (ends[i], ends[j]);
                if (!Beside(one.outer, other.outer) || !Beside(one.inner, other.inner)) continue;
                var nose = one.outer - one.inner;
                lot.Bays.Add(new Bay { At = at + (one.outer + one.inner + other.outer + other.inner) / 4, Heading = Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg });
            }
            return lot;
        }

        /// Drops every bay a vehicle couldn't stand in: the map's lots run under sidewalks and up against walls.
        /// Call once everything solid in the town is up.
        public static void Sift(Transform town, TownLayout layout)
        {
            Physics.SyncTransforms();
            var kept = new List<Bay>();
            foreach (var lot in layout.Parking)
            {
                lot.Bays.RemoveAll(bay =>
                {
                    if (!Usable(town, layout, bay) || kept.Any(other => Overlap(bay, other))) return true;
                    kept.Add(bay);
                    return false;
                });
            }
            layout.Parking.RemoveAll(lot => lot.Bays.Count == 0);
        }

        /// Room enough for the longest vehicle left in a bay, which overhangs its lines a little.
        const float HalfWide = 1.3f, HalfLong = 2.55f, FootpathClear = 1, StationClear = 5;

        static bool Usable(Transform town, TownLayout layout, Bay bay)
        {
            var turn = Quaternion.Euler(0, bay.Heading, 0);
            var roads = layout.Roads;
            // The town being replaced may still be standing, so only this one's walls count.
            if (Physics.OverlapBox(bay.At + Vector3.up * 1.35f, new Vector3(HalfWide, 1.1f, HalfLong), turn, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore)
                .Any(hit => hit.transform.IsChildOf(town))) return false;
            if (layout.Subway.Stations.Any(station => Vector3.Distance(station.at, bay.At) < StationClear)) return false;
            if (layout.District.Map.parks.Any(park => Mathf.Abs(bay.At.x - park.x) < park.width / 2 + HalfWide && Mathf.Abs(bay.At.z - park.z) < park.depth / 2 + HalfWide)) return false;

            var near = roads.Walk.SelectMany(node => node.Links.Where(link => Vector3.Distance(node.At, bay.At) < 30).Select(link => (from: node.At, to: roads.Walk[link.To].At))).ToList();
            foreach (var across in new[] { -HalfWide, 0, HalfWide })
            foreach (var along in new[] { -HalfLong, 0, HalfLong })
            {
                var point = bay.At + turn * new Vector3(across, 0, along);
                if (!layout.IsPaved(point) || Water.Depth(point) > 0 || Town.Offshore(point) > 0 || layout.Homes.Any(home => home.Contains(point))) return false;
                for (var edge = 0; edge < roads.Edges.Count; edge++)
                {
                    var (_, walk, paving) = roads.Width(edge);
                    if (Distance(point, roads.Nodes[roads.Edges[edge].a], roads.Nodes[roads.Edges[edge].b]) < walk + paving / 2) return false;
                }
                if (near.Any(path => Distance(point, path.from, path.to) < FootpathClear)) return false;
            }
            return true;
        }

        static float Distance(Vector3 point, Vector3 from, Vector3 to)
        {
            var stretch = to - from;
            return Vector3.Distance(point, from + stretch * Mathf.Clamp01(Vector3.Dot(point - from, stretch) / Mathf.Max(0.001f, stretch.sqrMagnitude)));
        }

        /// Whether two bays' lines enclose any ground in common.
        public static bool Overlap(Bay a, Bay b)
        {
            if ((a.At - b.At).sqrMagnitude > Bay.Length * Bay.Length + Bay.Width * Bay.Width) return false;
            Quaternion first = Quaternion.Euler(0, a.Heading, 0), second = Quaternion.Euler(0, b.Heading, 0);
            // Two rectangles are apart if some side of either has all of both on separate stretches of its line.
            foreach (var axis in new[] { first * Vector3.right, first * Vector3.forward, second * Vector3.right, second * Vector3.forward })
            {
                float Reach(Quaternion turn) => Mathf.Abs(Vector3.Dot(turn * Vector3.right, axis)) * Bay.Width / 2 + Mathf.Abs(Vector3.Dot(turn * Vector3.forward, axis)) * Bay.Length / 2;
                if (Mathf.Abs(Vector3.Dot(a.At - b.At, axis)) > Reach(first) + Reach(second) - 0.05f) return false;
            }
            return true;
        }
    }
}
