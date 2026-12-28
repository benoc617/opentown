using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// The street network: junctions joined by straight stretches of road, and the sidewalks either side of them.
    /// Cars, pedestrians and the map's routing all follow it, so streets can run at any angle.
    public class RoadGraph
    {
        public const float HalfWidth = 5, WalkOffset = 7, Lane = 2.5f;

        public readonly List<Vector3> Nodes = new();
        public readonly List<List<int>> Links = new();
        public readonly List<(int a, int b)> Edges = new();
        /// Junctions with traffic lights, and junctions where a driver has to slow for a turn.
        public readonly List<bool> Signal = new(), Busy = new();

        public class WalkNode
        {
            public Vector3 At;
            public readonly List<WalkLink> Links = new();
        }

        public struct WalkLink
        {
            public int To;
            /// A crossing governed by a walk sign, and whether the road it crosses runs north to south.
            public bool Signalled, CrossesNorthSouth;
        }

        public readonly List<WalkNode> Walk = new();

        /// At a signalled junction, the direction of the street whose traffic goes in the first half of the
        /// cycle. On the grid that is north-south; elsewhere it is whichever street runs through.
        public readonly List<Vector3> Axis = new();

        /// True if something heading that way at a junction is on its main street, false if on the one crossing it.
        public bool Main(int node, Vector3 direction) => Mathf.Abs(Vector3.Dot(direction.normalized, Axis[node])) > 0.7071f;

        public int Add(Vector3 at, bool signal = false, Vector3 axis = default)
        {
            Nodes.Add(at);
            Axis.Add(axis == default ? Vector3.forward : axis.normalized);
            Links.Add(new List<int>());
            Signal.Add(signal);
            return Nodes.Count - 1;
        }

        /// One-way streets, by their place in Edges, and the name of each street that has one.
        public readonly HashSet<int> OneWayEdges = new();
        public readonly Dictionary<int, string> Names = new();

        /// A street between two junctions, with a surface and sidewalks. One way, traffic may only go from a to b.
        public void Link(int a, int b, bool oneWay = false, string name = null)
        {
            Links[a].Add(b);
            if (oneWay) OneWayEdges.Add(Edges.Count);
            else Links[b].Add(a);
            if (name != null) Names[Edges.Count] = name;
            Edges.Add((a, b));
        }

        /// A lane traffic may only take from the first junction to the second. It has no sidewalks and no
        /// road surface of its own, so whoever adds one paves it.
        public void OneWay(int from, int to) => Links[from].Add(to);

        /// Works out the sidewalks and which junctions are sharp. Call once every road is in.
        public void Finish()
        {
            for (var node = 0; node < Nodes.Count; node++)
            {
                var straight = Links[node].Count == 2 &&
                    Vector3.Angle(Nodes[node] - Nodes[Links[node][0]], Nodes[Links[node][1]] - Nodes[node]) < 35;
                Busy.Add(!straight);
            }

            // Each road gets a sidewalk either side, stopping short of the junction at each end.
            var atJunction = new List<List<int>>();
            foreach (var _ in Nodes) atJunction.Add(new List<int>());
            foreach (var (a, b) in Edges)
            {
                var along = (Nodes[b] - Nodes[a]).normalized;
                var aside = Vector3.Cross(Vector3.up, along) * WalkOffset;
                foreach (var side in new[] { -1, 1 })
                {
                    Walk.Add(new WalkNode { At = Nodes[a] + along * WalkOffset + aside * side });
                    Walk.Add(new WalkNode { At = Nodes[b] - along * WalkOffset + aside * side });
                    Join(Walk.Count - 2, Walk.Count - 1, false, Vector3.forward);
                    atJunction[a].Add(Walk.Count - 2);
                    atJunction[b].Add(Walk.Count - 1);
                }
            }

            // Round a junction, neighbouring corners are a step or a crossing apart; opposite corners are not joined.
            for (var node = 0; node < Nodes.Count; node++)
                foreach (var first in atJunction[node])
                foreach (var second in atJunction[node])
                {
                    var gap = Vector3.Distance(Walk[first].At, Walk[second].At);
                    if (first < second && gap < WalkOffset * 2.3f) Join(first, second, Signal[node] && gap > 1, Axis[node]);
                }
        }

        /// A footpath that follows no road: a new sidewalk point joined to two that already exist.
        public void Footpath(int from, Vector3 by, int to)
        {
            Walk.Add(new WalkNode { At = by });
            Join(from, Walk.Count - 1, false, Vector3.forward);
            Join(Walk.Count - 1, to, false, Vector3.forward);
        }

        /// A footpath through the given points, joined at each end to the nearest sidewalk.
        public void Path(params Vector3[] points)
        {
            int last = NearestWalk(points[0]), end = NearestWalk(points[^1]);
            foreach (var point in points)
            {
                Walk.Add(new WalkNode { At = point });
                Join(last, Walk.Count - 1, false, Vector3.forward);
                last = Walk.Count - 1;
            }
            Join(last, end, false, Vector3.forward);
        }

        void Join(int a, int b, bool signalled, Vector3 axis)
        {
            var step = Walk[b].At - Walk[a].At;
            // A step across the main street runs square to it.
            var link = new WalkLink { Signalled = signalled, CrossesNorthSouth = Mathf.Abs(Vector3.Dot(step, Vector3.Cross(Vector3.up, axis))) > Mathf.Abs(Vector3.Dot(step, axis)) };
            link.To = b;
            Walk[a].Links.Add(link);
            link.To = a;
            Walk[b].Links.Add(link);
        }

        public int NearestWalk(Vector3 position)
        {
            var best = 0;
            for (var i = 1; i < Walk.Count; i++)
                if (Vector3.Distance(Walk[i].At, position) < Vector3.Distance(Walk[best].At, position)) best = i;
            return best;
        }

        /// The nearest point on any road, and the junctions at the ends of that stretch.
        public (Vector3 point, int a, int b) NearestRoad(Vector3 position)
        {
            var best = (point: Vector3.zero, a: 0, b: 0);
            var nearest = float.MaxValue;
            position.y = 0;
            foreach (var (a, b) in Edges)
            {
                var stretch = Nodes[b] - Nodes[a];
                var point = Nodes[a] + stretch * Mathf.Clamp01(Vector3.Dot(position - Nodes[a], stretch) / stretch.sqrMagnitude);
                if (Vector3.Distance(position, point) >= nearest) continue;
                (nearest, best) = (Vector3.Distance(position, point), (point, a, b));
            }
            return best;
        }
    }
}
