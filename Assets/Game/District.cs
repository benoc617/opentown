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
        /// The streets important enough for their junctions with each other to be named on screen.
        public string[] majors;
        public Junction[] nodes;
        public Road[] roads;
        public Outline[] buildings;
        public Site[] towers;
        public Named[] places;
        public Kerbside[] docks, stops;
        public Site[] stations;
        public Green[] parks;
        public Lot[] lots;
        public Lane alley;
        /// Railway lines as X and Z in pairs, and where streets cross them.
        public Track[] rails;
        public Point[] crossings;
        /// Repair garages, each open toward +X.
        public Point[] garages;

        /// A junction; one with `existing` at zero or above is a junction the town already has.
        [Serializable] public class Junction { public int existing; public float x, z, ax, az; public bool signal; }
        [Serializable] public class Road { public int a, b; public string name; public bool oneWay, narrow; }
        /// A solid building: corners as X and Z offsets from its own point, in pairs.
        [Serializable] public class Outline
        {
            public long id;
            public string name, kind, use, style;
            /// When it was built (old, mid or new), its roof (flat, gable, hip or mansard) and what covers that.
            public string era, roof, roofing;
            public float x, z, height, r, g, b;
            /// The roof's colour as seen from the air, or below zero where it wasn't read.
            public float tr, tg, tb;
            public float[] outline;
            /// The tightest rectangle round the outline: middle X and Z, half length, half width, bearing in degrees.
            public float[] box;
        }
        /// A parking lot: its outline as offsets from its own point, and its bay lines as pairs of end points.
        [Serializable] public class Lot { public float x, z; public float[] outline, lines; }
        [Serializable] public class Green { public string name; public float x, z, width, depth; public bool court; }
        [Serializable] public class Site { public string name, business; public float x, z, r, g, b; public int floors; }
        [Serializable] public class Named { public float x, y, z; public string text; }
        [Serializable] public class Kerbside { public float x, z; public int side; }
        [Serializable] public class Lane { public string name; public int a, b; }
        [Serializable] public class Track { public float[] line; }
        [Serializable] public class Point { public float x, z; }
    }

    /// Central Square, south of the grid: Massachusetts Avenue from City Hall to Norfolk Street, built from
    /// `Resources/Maps/central.json`. Its junctions come after the grid's in the road network.
    public class District
    {
        const float Storey = 3.6f, LabelRange = 24;
        static readonly Color lawn = Palette.Lawn, paving = Palette.Paving,
            steel = Palette.Steel, stone = new(0.85f, 0.83f, 0.78f);

        public DistrictMap Map { get; private set; }
        /// Where each of the map's junctions is in the road network.
        public int[] Node { get; private set; }

        public static District Load() => new() { Map = JsonUtility.FromJson<DistrictMap>(Resources.Load<TextAsset>("Maps/central").text) };

        public void Roads(RoadGraph roads)
        {
            // Zero or above is a junction by number; -2 is whichever the town already has nearest that point.
            var before = roads.Nodes.Count;
            Node = Map.nodes.Select(node => node.existing >= 0 ? node.existing : node.existing == -2 ? -2 : roads.Add(new Vector3(node.x, 0, node.z), node.signal, new Vector3(node.ax, 0, node.az))).ToArray();
            for (var node = 0; node < Node.Length; node++)
                if (Node[node] == -2) Node[node] = Enumerable.Range(0, before).OrderBy(old => Vector3.Distance(roads.Nodes[old], new Vector3(Map.nodes[node].x, 0, Map.nodes[node].z))).First();
            foreach (var road in Map.roads) roads.Link(Node[road.a], Node[road.b], road.oneWay, road.narrow);
        }

        /// Puts up the buildings and street furniture. The roads must be in the network and finished.
        public void Create(Transform town, TownLayout layout)
        {
            var roads = layout.Roads;
            foreach (var building in Map.buildings)
            {
                var at = new Vector3(building.x, 0, building.z);
                var corners = Enumerable.Range(0, building.outline.Length / 2).Select(i => new Vector2(building.outline[i * 2], building.outline[i * 2 + 1])).ToArray();
                var (paint, shop) = (new Color(building.r, building.g, building.b), building.use == "shop");
                var style = building.style switch
                {
                    "siding" => Walls.Style.Siding, "stone" => Walls.Style.Stone, "shingle" => Walls.Style.Shingle, "stucco" => Walls.Style.Stucco, "glass" => Walls.Style.Glass, _ => Walls.Style.Brick,
                };
                var windows = building.era == "old" ? Walls.Face.Old : building.era == "new" ? Walls.Face.Modern : Walls.Face.Windows;
                // A landmark's block is put up as any other, then hidden behind its own model.
                var known = Landmarks.Key(building.name, building.id);
                var drawnByHand = known != null;
                var before = town.childCount;
                // A shop on the avenue stands on paving that runs out to the sidewalk, not behind a strip of grass.
                float avenue = Town.RoadLines[0], front = at.x + (at.x > avenue ? corners.Min(corner => corner.x) : corners.Max(corner => corner.x));
                float walk = avenue + Mathf.Sign(at.x - avenue) * RoadGraph.Kerb, gap = Mathf.Abs(front - walk);
                if (shop && gap > 0.3f && gap < 12)
                {
                    float south = corners.Min(corner => corner.y), north = corners.Max(corner => corner.y);
                    Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3((front + walk) / 2, Town.PavingHeight - 0.006f, at.z + (south + north) / 2), new Vector3(gap + 0.6f, 0.04f, north - south), paving), Walls.Surface.Paving, paving);
                }
                // A whole number of storeys, and a parapet's worth of plain wall above the top windows.
                var storeys = Mathf.Max(1, Mathf.RoundToInt(building.height / Walls.Storey));
                var top = storeys * Walls.Storey + 0.45f;
                var parlour = building.name == IceCream.Building;
                if (parlour) IceCream.Shell(town, at, corners, top, Walls.Of(paint, style, windows));
                else if (building.name == Market.Building) Market.Stand(town, layout, at, building.box, top, paint, style);
                else if (shop && storeys > 1)
                {
                    Build.Block(town, at, corners, Walls.Storey, Walls.Of(paint, style, Walls.Face.Shop), solid: true, roof: false);
                    Build.Block(town, at + Vector3.up * Walls.Storey, corners, top - Walls.Storey, Walls.Of(paint, style, windows), solid: true);
                }
                else Build.Block(town, at, corners, top, Walls.Of(paint, style, shop ? Walls.Face.Shop : windows), solid: true);
                // A cornice standing just proud of the wall, and dark roofing over the top.
                var proud = corners.Select(corner => corner * 1.02f).ToArray();
                Build.Block(town, at + Vector3.up * (top - 0.35f), proud, 0.35f, Walls.Trim(paint), solid: false, roof: false);
                // The roof the building really has: pitched where its outline is square enough to carry one, else flat.
                var roofing = building.tr >= 0 ? new Color(building.tr, building.tg, building.tb) * 0.85f : building.roofing switch
                {
                    "slate" => new Color(0.33f, 0.36f, 0.4f), "asphalt" => new Color(0.3f, 0.27f, 0.25f), "metal" => new Color(0.5f, 0.55f, 0.55f), "tile" => new Color(0.6f, 0.3f, 0.2f), _ => Walls.Roofing,
                };
                if (building.roof is "gable" or "hip" or "mansard" && building.box is { Length: 5 } box)
                    Build.Roof(town, at + new Vector3(box[0], top, box[1]), new Vector2(box[2], box[3]), box[4], building.roof, roofing, Color.Lerp(paint, Color.black, 0.08f));
                else Build.Block(town, at + Vector3.up * top, proud, 0.08f, Walls.Ground(roofing, Walls.Surface.Gravel, Vector2.one), solid: false);
                if (building.kind == "cityhall") CityHall(town, layout, at, corners, top, building.name);
                if (!drawnByHand) continue;
                for (var made = before; made < town.childCount; made++)
                {
                    var part = town.GetChild(made);
                    // The grounds stay: only what stands on the building's footprint is drawn again by the model.
                    if (part.name is "Block" or "Roof" || part.position.y > 0.1f) foreach (var seen in part.GetComponentsInChildren<Renderer>()) seen.enabled = false;
                }
                Landmarks.Show(layout.Moving, at, known);
                if (parlour) IceCream.Fit(town, layout, at, corners);
            }
            foreach (var site in Map.towers)
            {
                var at = new Vector3(site.x, 0, site.z);
                Tower.Create(town, layout, at, site.floors, new Color(site.r, site.g, site.b), site.business == "clothes" ? Tower.Business.Clothes : site.business == "toys" ? Tower.Business.Toys : Tower.Business.Shop);
                layout.Names.Add((at + new Vector3(Tower.Half + 0.5f, 3.2f, 0), site.name));
            }
            foreach (var garage in Map.garages) AutoShop.Create(town, layout, new Vector3(garage.x, 0, garage.z));
            // City Hall names itself over its front steps: over its middle the name would be inside the roof.
            var hall = Map.buildings.FirstOrDefault(building => building.kind == "cityhall")?.name;
            foreach (var place in Map.places)
                if (place.text != hall) layout.Names.Add((new Vector3(place.x, place.y, place.z), place.text));

            // Only where two main streets meet is a junction named; a label on every corner is clutter.
            for (var node = 0; node < Map.nodes.Length; node++)
            {
                var streets = Map.roads.Where(road => road.a == node || road.b == node).Select(road => road.name).Distinct().Where(Map.majors.Contains).ToList();
                if (Map.nodes[node].existing == -1 && streets.Count > 1) layout.Names.Add((roads.Nodes[Node[node]] + new Vector3(7.5f, 4, 7.5f), string.Join(" & ", streets)));
            }

            Rainbows(town, roads);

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
            }
            foreach (var stop in Map.stops)
            {
                var at = new Vector3(stop.x, 0, stop.z);
                Build.Part(town, PrimitiveType.Cylinder, at + Vector3.up * 1.4f, new Vector3(0.1f, 1.4f, 0.1f), steel);
                Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 2.6f, new Vector3(0.08f, 0.6f, 0.6f), new Color(0.95f, 0.75f, 0.1f));
            }
            Alley(town, layout);
            foreach (var park in Map.parks) Park(town, layout, park);
            Plaza.Lay(town, layout);
            Rails.Lay(town, layout, Map);
            CastleStand.Stand(town);

            // Parking lots lie just above the grass and under the sidewalks, so a street's edge cuts cleanly across them.
            Color tarmac = new(0.3f, 0.3f, 0.32f);
            foreach (var lot in Map.lots)
            {
                var at = new Vector3(lot.x, 0, lot.z);
                var corners = Enumerable.Range(0, lot.outline.Length / 2).Select(i => new Vector2(lot.outline[i * 2], lot.outline[i * 2 + 1])).ToArray();
                Build.Block(town, at, corners, 0.024f, Walls.Ground(tarmac, Walls.Surface.Asphalt, Vector2.one), solid: false);
                layout.Lots.Add(corners.Select(corner => new Vector2(at.x + corner.x, at.z + corner.y)).ToArray());
                layout.Parking.Add(Parking.Between(at, lot.lines));
                for (var line = 0; line + 3 < lot.lines.Length; line += 4)
                {
                    Vector3 from = at + new Vector3(lot.lines[line], 0.027f, lot.lines[line + 1]), to = at + new Vector3(lot.lines[line + 2], 0.027f, lot.lines[line + 3]);
                    Build.Part(town, PrimitiveType.Cube, (from + to) / 2, new Vector3(0.12f, 0.01f, Vector3.Distance(from, to)), Color.white).transform.localRotation = Quaternion.LookRotation(to - from);
                }
            }
        }

        /// A lawn with benches and, where the real park has one, a basketball court to shoot at.
        static void Park(Transform town, TownLayout layout, DistrictMap.Green park)
        {
            var at = new Vector3(park.x, 0, park.z);
            Build.Surface(Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 0.012f, new Vector3(park.width, 0.02f, park.depth), Palette.Lawn), Walls.Surface.Grass, Palette.Lawn);
            layout.Names.Add((at + Vector3.up * 4, park.name));
            layout.Landmarks.Add(at);
            foreach (var side in new[] { -1, 1 }) Furniture.Bench(town, layout, at + new Vector3(side * (park.width / 2 - 2), 0, park.depth / 2 - 2), 180);
            if (!park.court) return;

            var court = at + new Vector3(0, 0, -park.depth / 6);
            Build.Surface(Build.Part(town, PrimitiveType.Cube, court + Vector3.up * Town.PavingHeight, new Vector3(15, 0.04f, 26), new Color(0.3f, 0.42f, 0.36f)), Walls.Surface.Asphalt, new Color(0.3f, 0.42f, 0.36f));
            Build.Part(town, PrimitiveType.Cube, court + Vector3.up * Town.MarkingHeight, new Vector3(15, 0.04f, 0.12f), Color.white);
            foreach (var end in new[] { -1, 1 })
            {
                var post = court + new Vector3(0, 0, end * 12.5f);
                Build.Part(town, PrimitiveType.Cylinder, post + Vector3.up * 1.6f, new Vector3(0.16f, 1.6f, 0.16f), Palette.Steel, solid: true);
                Build.Part(town, PrimitiveType.Cube, post + new Vector3(0, 3.2f, -end * 0.3f), new Vector3(1.8f, 1.1f, 0.06f), Color.white);
                Build.Part(town, PrimitiveType.Cylinder, post + new Vector3(0, 2.9f, -end * 0.65f), new Vector3(0.5f, 0.02f, 0.5f), new Color(0.95f, 0.45f, 0.1f));
                Build.Part(town, PrimitiveType.Cube, court + new Vector3(0, Town.MarkingHeight, end * 8), new Vector3(4, 0.04f, 0.12f), Color.white);
            }
            layout.Spots.Add(new Spot
            {
                Position = court, Label = _ => "Shoot a basket",
                Use = player =>
                {
                    player.Say(UnityEngine.Random.value < 0.5f ? "Swish!" : "Off the rim");
                    Sound.Play(Sfx.Thump, court);
                },
            });
        }

        /// Where Inman Street meets the avenue by City Hall, three of the four crosswalks are painted as
        /// rainbows: both over the avenue and the one over Inman Street. Pleasant Street's is not.
        void Rainbows(Transform town, RoadGraph roads)
        {
            var bands = new Color[] { new(0.86f, 0.12f, 0.14f), new(0.95f, 0.5f, 0.1f), new(0.97f, 0.85f, 0.15f), new(0.15f, 0.6f, 0.25f), new(0.12f, 0.35f, 0.8f), new(0.45f, 0.18f, 0.6f) };
            bool Meets(int node, string street) => Map.roads.Any(road => (road.a == node || road.b == node) && road.name == street);
            var corner = Array.FindIndex(Map.nodes, node => Meets(Array.IndexOf(Map.nodes, node), "Inman Street") && Meets(Array.IndexOf(Map.nodes, node), "Massachusetts Avenue"));
            if (corner < 0) return;
            var at = roads.Nodes[Node[corner]];
            foreach (var road in Map.roads.Where(road => (road.a == corner || road.b == corner) && road.name != "Pleasant Street"))
            {
                var along = (roads.Nodes[Node[road.a == corner ? road.b : road.a]] - at).normalized;
                var across = Vector3.Cross(Vector3.up, along);
                // Each lies where the other street's sidewalk crosses this one.
                float half = road.narrow ? RoadGraph.NarrowHalf : RoadGraph.HalfWidth, back = road.narrow ? RoadGraph.WalkOffset : RoadGraph.NarrowWalk;
                var bars = Mathf.RoundToInt(half * 2);
                for (var bar = 0; bar < bars; bar++)
                    Build.Part(town, PrimitiveType.Cube, at + along * back + across * ((bar + 0.5f) / bars * 2 - 1) * half + Vector3.up * (Town.MarkingHeight + 0.004f),
                        new Vector3(half * 2 / bars * 0.62f, 0.04f, 2.4f), bands[bar % bands.Length]).transform.localRotation = Quaternion.LookRotation(along);
            }
        }

        /// The lawn, steps and clock tower in front of City Hall, and a second notice board on the lawn.
        static void CityHall(Transform town, TownLayout layout, Vector3 at, Vector2[] corners, float height, string name)
        {
            float front = at.x + corners.Min(corner => corner.x), kerb = Town.RoadLines[0] + RoadGraph.Kerb;
            float south = at.z + corners.Min(corner => corner.y), north = at.z + corners.Max(corner => corner.y);
            Build.Surface(Build.Part(town, PrimitiveType.Cube, new Vector3((front + kerb) / 2, 0.012f, (south + north) / 2), new Vector3(front - kerb, 0.02f, north - south), lawn), Walls.Surface.Grass, lawn);
            Build.Part(town, PrimitiveType.Cube, new Vector3((front + kerb) / 2, Town.PavingHeight, at.z), new Vector3(front - kerb, 0.04f, 4), paving);
            Build.Part(town, PrimitiveType.Cube, new Vector3(front - 1.2f, 0.25f, at.z), new Vector3(2.4f, 0.5f, 7), stone, solid: true);
            Build.Part(town, PrimitiveType.Cube, new Vector3(front + 3, height / 2 + 7, at.z), new Vector3(5.5f, height + 14, 5.5f), new Color(0.74f, 0.62f, 0.58f), solid: true);
            Build.Prism(town, new Vector3(front + 3, height + 14, at.z), Build.Polygon(4, 4.6f, 45), 2.5f, new Color(0.35f, 0.42f, 0.4f), solid: false);
            Build.Part(town, PrimitiveType.Cylinder, new Vector3(front + 0.2f, height + 9, at.z), new Vector3(3, 0.05f, 3), Color.white).transform.localRotation = Quaternion.Euler(0, 0, 90);
            layout.Names.Add((new Vector3(front - 3.5f, 4.5f, at.z), name));
            layout.Boards.Add(new Vector3((front + kerb) / 2, 0, at.z + 9));
            layout.Landmarks.Add(new Vector3(kerb + 2, 0, at.z));
        }

        /// The painted alley between the avenue and the street behind: a footpath, walls of colour and a canopy of tinted glass.
        void Alley(Transform town, TownLayout layout)
        {
            var roads = layout.Roads;
            Vector3 from = roads.Nodes[Node[Map.alley.a]], to = roads.Nodes[Node[Map.alley.b]];
            float near = from.x + RoadGraph.Kerb, far = to.x - RoadGraph.Kerb, painted = Mathf.Min(26, far - near);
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
        }
    }
}
