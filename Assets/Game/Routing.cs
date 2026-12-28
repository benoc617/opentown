using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    public static class Routing
    {
        /// The shortest way along the roads, joining and leaving them at the nearest point.
        public static List<Vector3> Route(RoadGraph roads, Vector3 from, Vector3 to)
        {
            int start = roads.Nodes.Count, end = start + 1;
            var points = new List<Vector3>(roads.Nodes);
            var links = new List<List<int>>();
            foreach (var junction in roads.Links) links.Add(new List<int>(junction));
            links.Add(new List<int>());
            links.Add(new List<int>());

            var (joinA, a1, a2) = roads.NearestRoad(from);
            var (joinB, b1, b2) = roads.NearestRoad(to);
            points.Add(joinA);
            points.Add(joinB);
            // A one-way street is left at its far end and joined from its near end.
            bool OneWay(int near, int far) => !roads.Links[far].Contains(near);
            links[start].Add(a2);
            if (!OneWay(a1, a2)) links[start].Add(a1);
            links[b1].Add(end);
            if (!OneWay(b1, b2)) links[b2].Add(end);
            if (a1 == b1 && a2 == b2 && (!OneWay(a1, a2) || Vector3.Distance(points[a1], joinA) <= Vector3.Distance(points[a1], joinB))) links[start].Add(end);

            var cost = new float[points.Count];
            var via = new int[points.Count];
            var done = new bool[points.Count];
            System.Array.Fill(cost, float.MaxValue);
            cost[start] = 0;
            for (var current = start; current != end;)
            {
                done[current] = true;
                foreach (var node in links[current])
                {
                    var reach = cost[current] + Vector3.Distance(points[current], points[node]);
                    if (reach < cost[node]) (cost[node], via[node]) = (reach, current);
                }
                var next = end;
                for (var i = 0; i < points.Count; i++)
                    if (!done[i] && cost[i] < cost[next]) next = i;
                current = next;
            }

            var route = new List<Vector3> { to };
            for (var node = end; node != start; node = via[node]) route.Add(points[node]);
            route.Add(points[start]);
            route.Add(from);
            route.Reverse();
            return route;
        }
    }
}
