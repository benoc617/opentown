using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Traffic lights and walk signs for the grid's intersections, all running on one clock.
    /// North-south traffic goes, then east-west; a walk sign shows at the start of the green running alongside it.
    public class Signals : MonoBehaviour
    {
        public const float Green = 14, Yellow = 2.5f, AllRed = 1.5f, WalkTime = 5;
        const float Half = Green + Yellow + AllRed, Cycle = Half * 2, Curb = 5.9f, MastHeight = 6.4f;

        /// Seconds into the cycle, and how fast it runs; a rate of zero holds the lights as they are.
        public float Clock, Rate = 1;

        static readonly Color[] lit = { new(0.95f, 0.15f, 0.15f), new(1, 0.8f, 0.1f), new(0.2f, 0.9f, 0.3f) };
        static readonly Color[] unlit = { new(0.28f, 0.06f, 0.06f), new(0.3f, 0.24f, 0.05f), new(0.06f, 0.24f, 0.1f) };
        static readonly Color walk = Color.white, wait = new(1, 0.45f, 0.1f);

        /// The red, yellow and green lamps of every head facing north-south traffic, and of every east-west one.
        readonly List<Renderer>[] northSouth = { new(), new(), new() }, eastWest = { new(), new(), new() };
        readonly List<Renderer> crossNorthSouthSigns = new(), crossEastWestSigns = new();

        public static Signals Create(Transform town, TownLayout layout)
        {
            var signals = Build.Group(layout.Moving, "Signals").gameObject.AddComponent<Signals>();
            Color steel = new(0.3f, 0.3f, 0.33f), housing = new(0.12f, 0.12f, 0.14f);
            for (var node = 0; node < layout.Roads.Nodes.Count; node++)
            {
                if (!layout.Roads.Signal[node]) continue;
                foreach (var x in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                {
                    var foot = layout.Roads.Nodes[node] + new Vector3(x * Curb, 0, z * Curb);
                    Build.Part(town, PrimitiveType.Cylinder, foot + Vector3.up * (MastHeight / 2), new Vector3(0.22f, MastHeight / 2, 0.22f), steel);

                    // Drivers keep right, and their light hangs over their lane on the far side of the junction.
                    // So each corner's arm reaches back over the lane arriving on its right-hand side.
                    var forNorthSouth = x * z > 0;
                    var reach = forNorthSouth ? Vector3.left * x : Vector3.back * z;
                    var facing = forNorthSouth ? Vector3.back * z : Vector3.left * x;
                    var span = Curb - RoadGraph.Lane;
                    var arm = Build.Part(town, PrimitiveType.Cube, foot + reach * ((span + 0.6f) / 2) + Vector3.up * MastHeight, Vector3.one * 0.16f + new Vector3(Mathf.Abs(reach.x), 0, Mathf.Abs(reach.z)) * (span + 0.6f), steel);
                    var head = foot + reach * span + Vector3.up * (MastHeight - 0.9f);
                    Build.Part(town, PrimitiveType.Cube, head, new Vector3(0.55f, 1.5f, 0.55f), housing);
                    for (var lamp = 0; lamp < 3; lamp++)
                    {
                        var bulb = Build.Part(signals.transform, PrimitiveType.Sphere, head + facing * 0.24f + Vector3.up * (0.48f - lamp * 0.48f), Vector3.one * 0.4f, unlit[lamp]);
                        (forNorthSouth ? signals.northSouth : signals.eastWest)[lamp].Add(bulb.GetComponent<Renderer>());
                    }

                    // Two walk signs a corner, each facing along the crossing it governs.
                    var across = Build.Part(signals.transform, PrimitiveType.Cube, foot + new Vector3(-x * 0.3f, 2.8f, 0), Vector3.one * 0.4f, wait);
                    signals.crossNorthSouthSigns.Add(across.GetComponent<Renderer>());
                    var along = Build.Part(signals.transform, PrimitiveType.Cube, foot + new Vector3(0, 2.8f, -z * 0.3f), Vector3.one * 0.4f, wait);
                    signals.crossEastWestSigns.Add(along.GetComponent<Renderer>());
                }
            }
            signals.Show();
            return signals;
        }

        float Phase(bool alongZ) => Mathf.Repeat(Clock - (alongZ ? 0 : Half), Cycle);

        /// May traffic heading north-south (alongZ) or east-west enter the intersection?
        public bool CarsGo(bool alongZ) => Phase(alongZ) < Green;

        /// May a pedestrian set off across that road? Only early in the green of the traffic running alongside them.
        public bool Walk(bool crossesNorthSouth) => Phase(!crossesNorthSouth) < WalkTime;

        /// Which lamp is lit for that direction: 0 red, 1 yellow, 2 green.
        int Lit(bool alongZ) => Phase(alongZ) < Green ? 2 : Phase(alongZ) < Green + Yellow ? 1 : 0;

        void Update()
        {
            Clock += Time.deltaTime * Rate;
            Show();
        }

        void Show()
        {
            for (var lamp = 0; lamp < 3; lamp++)
            {
                Paint(northSouth[lamp], Lit(true) == lamp ? lit[lamp] : unlit[lamp]);
                Paint(eastWest[lamp], Lit(false) == lamp ? lit[lamp] : unlit[lamp]);
            }
            Paint(crossNorthSouthSigns, Walk(true) ? walk : wait);
            Paint(crossEastWestSigns, Walk(false) ? walk : wait);
        }

        static void Paint(List<Renderer> lamps, Color color)
        {
            var material = Build.Paint(color);
            if (lamps.Count == 0 || lamps[0].sharedMaterial == material) return;
            foreach (var lamp in lamps) lamp.sharedMaterial = material;
        }
    }
}
