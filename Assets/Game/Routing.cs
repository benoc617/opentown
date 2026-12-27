using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    public static class Routing
    {
        /// The shortest way along the road grid, joining and leaving it at right angles.
        public static List<Vector3> Route(Vector3 from, Vector3 to)
        {
            var size = Town.RoadLines.Length;
            int start = size * size, end = start + 1;
            var points = new Vector3[end + 1];
            var links = new List<(int node, float cost)>[end + 1];
            for (var i = 0; i < links.Length; i++) links[i] = new List<(int, float)>();

            void Link(int a, int b)
            {
                var cost = Vector3.Distance(points[a], points[b]);
                links[a].Add((b, cost));
                links[b].Add((a, cost));
            }

            for (var x = 0; x < size; x++)
            for (var z = 0; z < size; z++)
                points[x * size + z] = Town.Crossing(new Vector2Int(x, z));
            for (var x = 0; x < size; x++)
            for (var z = 0; z < size; z++)
            {
                if (x + 1 < size) Link(x * size + z, (x + 1) * size + z);
                if (z + 1 < size) Link(x * size + z, x * size + z + 1);
            }

            var (joinA, a1, a2) = Join(from);
            var (joinB, b1, b2) = Join(to);
            (points[start], points[end]) = (joinA, joinB);
            Link(start, a1);
            Link(start, a2);
            Link(end, b1);
            Link(end, b2);
            if (a1 == b1 && a2 == b2) Link(start, end);

            var cost = new float[points.Length];
            var via = new int[points.Length];
            var done = new bool[points.Length];
            System.Array.Fill(cost, float.MaxValue);
            cost[start] = 0;
            for (var current = start; current != end;)
            {
                done[current] = true;
                foreach (var (node, step) in links[current])
                    if (cost[current] + step < cost[node]) (cost[node], via[node]) = (cost[current] + step, current);
                var next = end;
                for (var i = 0; i < points.Length; i++)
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

        /// The nearest point on any road, and the two intersections at the ends of that stretch.
        static (Vector3 point, int near, int far) Join(Vector3 position)
        {
            var lines = Town.RoadLines;
            var size = lines.Length;
            float Clamp(float value) => Mathf.Clamp(value, lines[0], lines[^1]);
            int Stretch(float value)
            {
                var index = 0;
                while (index < size - 2 && value > lines[index + 1]) index++;
                return index;
            }

            var best = (point: Vector3.zero, near: 0, far: 0);
            var nearest = float.MaxValue;
            for (var i = 0; i < size; i++)
            {
                var onColumn = new Vector3(lines[i], 0, Clamp(position.z));
                var onRow = new Vector3(Clamp(position.x), 0, lines[i]);
                if (Vector3.Distance(position, onColumn) < nearest)
                {
                    nearest = Vector3.Distance(position, onColumn);
                    var z = Stretch(onColumn.z);
                    best = (onColumn, i * size + z, i * size + z + 1);
                }
                if (Vector3.Distance(position, onRow) < nearest)
                {
                    nearest = Vector3.Distance(position, onRow);
                    var x = Stretch(onRow.x);
                    best = (onRow, x * size + i, (x + 1) * size + i);
                }
            }
            return best;
        }
    }
}
