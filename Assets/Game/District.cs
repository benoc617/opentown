using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// A district as `Tools/osm_import.py` writes it from OpenStreetMap and a patch file of hand choices.
    [Serializable]
    public class DistrictMap
    {
        public string name, credit;
        public Junction[] nodes;
        public Road[] roads;
        public Outline[] buildings;
        public Site[] towers;
        public Named[] places;
        public Kerbside[] docks, stops;
        public Lane alley;

        /// A junction; one with `existing` at zero or above is a junction the town already has.
        [Serializable] public class Junction { public int existing; public float x, z; public bool signal; }
        [Serializable] public class Road { public int a, b; public string name; public bool oneWay; }
        /// A solid building: corners as X and Z offsets from its own point, in pairs.
        [Serializable] public class Outline { public long id; public string name, kind; public float x, z, height, r, g, b; public float[] outline; }
        [Serializable] public class Site { public string name; public float x, z, r, g, b; public int floors; }
        [Serializable] public class Named { public float x, y, z; public string text; }
        [Serializable] public class Kerbside { public float x, z; public int side; }
        [Serializable] public class Lane { public string name; public int a, b; }
    }

    /// Central Square, south of the grid: Massachusetts Avenue from City Hall to Norfolk Street, built from
    /// `Resources/Maps/central.json`. Its junctions come after the west district's in the road network.
    public class District
    {
        const float Storey = 3.6f, LabelRange = 24;
        static readonly Color glass = new(0.3f, 0.42f, 0.55f), lawn = new(0.45f, 0.72f, 0.38f), paving = new(0.7f, 0.7f, 0.68f),
            steel = new(0.3f, 0.3f, 0.33f), stone = new(0.85f, 0.83f, 0.78f);

        public DistrictMap Map { get; private set; }
        /// Where each of the map's junctions is in the road network.
        public int[] Node { get; private set; }

        public static District Load() => new() { Map = JsonUtility.FromJson<DistrictMap>(Resources.Load<TextAsset>("Maps/central").text) };

        public void Roads(RoadGraph roads)
        {
            Node = Map.nodes.Select(node => node.existing >= 0 ? node.existing : roads.Add(new Vector3(node.x, 0, node.z), node.signal)).ToArray();
            foreach (var road in Map.roads) roads.Link(Node[road.a], Node[road.b], road.oneWay, road.name);
        }

        /// Puts up the buildings and street furniture. The roads must be in the network and finished.
        public void Create(Transform town, TownLayout layout)
        {
            var roads = layout.Roads;
            foreach (var building in Map.buildings)
            {
                var at = new Vector3(building.x, 0, building.z);
                var corners = Enumerable.Range(0, building.outline.Length / 2).Select(i => new Vector2(building.outline[i * 2], building.outline[i * 2 + 1])).ToArray();
                Build.Block(town, at, corners, building.height, new Color(building.r, building.g, building.b), solid: true);
                // A shopfront band at street level and a ribbon of windows on each floor above, standing just proud of the wall.
                var proud = corners.Select(corner => corner * 1.012f).ToArray();
                Build.Block(town, at + Vector3.up * 0.9f, proud, 2.1f, glass, solid: false, roof: false);
                for (var sill = Storey + 1.2f; sill + 2 < building.height; sill += Storey)
                    Build.Block(town, at + Vector3.up * sill, proud, 1.5f, glass, solid: false, roof: false);
                if (building.kind == "cityhall") CityHall(town, layout, at, corners, building.height);
            }
            foreach (var site in Map.towers)
            {
                var at = new Vector3(site.x, 0, site.z);
                Tower.Create(town, layout, at, site.floors, new Color(site.r, site.g, site.b));
                layout.Names.Add((at + new Vector3(Tower.Half + 0.5f, 3.2f, 0), site.name));
            }
            foreach (var place in Map.places) layout.Names.Add((new Vector3(place.x, place.y, place.z), place.text));

            // Each junction is named for the streets that meet there.
            for (var node = 0; node < Map.nodes.Length; node++)
            {
                var streets = Map.roads.Where(road => road.a == node || road.b == node).Select(road => road.name).Distinct().ToList();
                if (Map.nodes[node].existing < 0 && streets.Count > 1) layout.Names.Add((roads.Nodes[Node[node]] + new Vector3(7.5f, 4, 7.5f), string.Join(" & ", streets)));
            }

            foreach (var dock in Map.docks)
            {
                // A rail of town bikes, parked nose to the wall.
                var at = new Vector3(dock.x, 0, dock.z);
                Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 0.25f, new Vector3(0.3f, 0.5f, 6), steel);
                for (var bike = -2; bike <= 2; bike++)
                {
                    Build.Part(town, PrimitiveType.Cube, at + new Vector3(0, 0.75f, bike * 1.2f), new Vector3(0.9f, 0.12f, 0.12f), new Color(0.15f, 0.45f, 0.85f));
                    Build.Part(town, PrimitiveType.Cylinder, at + new Vector3(0, 0.4f, bike * 1.2f), new Vector3(0.6f, 0.04f, 0.6f), steel).transform.localRotation = Quaternion.Euler(90, 0, 0);
                }
                layout.Names.Add((at + Vector3.up * 2, "Bluebikes"));
            }
            foreach (var stop in Map.stops)
            {
                var at = new Vector3(stop.x, 0, stop.z);
                Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * 1.4f, new Vector3(0.1f, 1.4f, 0.1f), steel);
                Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 2.6f, new Vector3(0.08f, 0.6f, 0.6f), new Color(0.95f, 0.75f, 0.1f));
                layout.Names.Add((at + Vector3.up * 3.2f, "Bus stop"));
            }
            Alley(town, layout);
        }

        /// The lawn, steps and clock tower in front of City Hall, and a second notice board on the lawn.
        static void CityHall(Transform town, TownLayout layout, Vector3 at, Vector2[] corners, float height)
        {
            float front = at.x + corners.Min(corner => corner.x), kerb = -120 + RoadGraph.WalkOffset + 1.25f;
            float south = at.z + corners.Min(corner => corner.y), north = at.z + corners.Max(corner => corner.y);
            Build.Part(town, PrimitiveType.Cube, new Vector3((front + kerb) / 2, 0.012f, (south + north) / 2), new Vector3(front - kerb, 0.02f, north - south), lawn);
            Build.Part(town, PrimitiveType.Cube, new Vector3((front + kerb) / 2, Town.PavingHeight, at.z), new Vector3(front - kerb, 0.04f, 4), paving);
            Build.Part(town, PrimitiveType.Cube, new Vector3(front - 1.2f, 0.25f, at.z), new Vector3(2.4f, 0.5f, 7), stone, solid: true);
            Build.Part(town, PrimitiveType.Cube, new Vector3(front + 3, height / 2 + 7, at.z), new Vector3(5.5f, height + 14, 5.5f), new Color(0.74f, 0.62f, 0.58f), solid: true);
            Build.Prism(town, new Vector3(front + 3, height + 14, at.z), Build.Polygon(4, 4.6f, 45), 2.5f, new Color(0.35f, 0.42f, 0.4f), solid: false);
            Build.Part(town, PrimitiveType.Cylinder, new Vector3(front + 0.2f, height + 9, at.z), new Vector3(3, 0.05f, 3), Color.white).transform.localRotation = Quaternion.Euler(0, 0, 90);
            layout.Boards.Add(new Vector3((front + kerb) / 2, 0, at.z + 9));
            layout.Landmarks.Add(new Vector3(kerb + 2, 0, at.z));
        }

        /// The painted alley between the avenue and the street behind: a footpath, walls of colour and a canopy of tinted glass.
        void Alley(Transform town, TownLayout layout)
        {
            var roads = layout.Roads;
            Vector3 from = roads.Nodes[Node[Map.alley.a]], to = roads.Nodes[Node[Map.alley.b]];
            float kerb = RoadGraph.WalkOffset + 1.25f, near = from.x + kerb, far = to.x - kerb, painted = Mathf.Min(26, far - near);
            Build.Part(town, PrimitiveType.Cube, new Vector3((near + far) / 2, Town.PavingHeight, from.z), new Vector3(far - near, 0.04f, 4.6f), paving);
            roads.Path(new Vector3(from.x + RoadGraph.WalkOffset, 0, from.z), new Vector3(to.x - RoadGraph.WalkOffset, 0, to.z));
            for (var panel = 0; panel * 2 < painted; panel++)
            {
                var x = near + 1.5f + panel * 2;
                foreach (var side in new[] { -1, 1 })
                {
                    Build.Part(town, PrimitiveType.Cube, new Vector3(x, 2, from.z + side * 2.5f), new Vector3(2, 4, 0.3f), Color.HSVToRGB((panel * 0.137f + side * 0.21f + 1) % 1, 0.75f, 0.95f), solid: true);
                    Build.Part(town, PrimitiveType.Cube, new Vector3(x + 0.3f, 1.2f + panel % 3 * 0.7f, from.z + side * 2.33f), new Vector3(1.1f, 0.9f, 0.05f), Color.HSVToRGB((panel * 0.29f + side * 0.4f + 1) % 1, 0.9f, 0.8f));
                }
                var tint = Color.HSVToRGB(panel * 0.11f % 1, 0.7f, 1);
                Build.Part(town, PrimitiveType.Cube, new Vector3(x, 4.6f, from.z), new Vector3(1.9f, 0.08f, 4.8f), new Color(tint.r, tint.g, tint.b, 0.45f));
            }
            layout.Names.Add((new Vector3(near + 2, 5.4f, from.z), "Graffiti Alley"));
            layout.Names.Add((new Vector3(near + painted / 2, 3, from.z), Map.alley.name));
        }
    }
}
