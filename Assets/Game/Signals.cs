using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// Traffic lights and walk signs for the grid's intersections, all running on one clock.
    /// North-south traffic goes, then east-west; a walk sign shows at the start of the green running alongside it.
    public class Signals : MonoBehaviour
    {
        public const float Green = 14, Yellow = 2.5f, AllRed = 1.5f, WalkTime = 5;
        const float Half = Green + Yellow + AllRed, Cycle = Half * 2, Curb = 5.9f;

        /// Seconds into the cycle, and how fast it runs; a rate of zero holds the lights as they are.
        public float Clock, Rate = 1;

        static readonly Color go = new(0.2f, 0.9f, 0.3f), caution = new(1, 0.8f, 0.1f), stop = new(0.95f, 0.15f, 0.15f),
            walk = Color.white, wait = new(1, 0.45f, 0.1f);

        readonly List<Renderer> northSouthLamps = new(), eastWestLamps = new(), crossNorthSouthSigns = new(), crossEastWestSigns = new();

        public static Signals Create(Transform town, TownLayout layout)
        {
            var signals = Build.Group(layout.Moving, "Signals").gameObject.AddComponent<Signals>();
            Color steel = new(0.3f, 0.3f, 0.33f);
            for (var node = 0; node < layout.Roads.Nodes.Count; node++)
            {
                if (!layout.Roads.Signal[node]) continue;
                foreach (var x in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                {
                    var foot = layout.Roads.Nodes[node] + new Vector3(x * Curb, 0, z * Curb);
                    Build.Part(town, PrimitiveType.Cylinder, foot + Vector3.up * 2.6f, new Vector3(0.18f, 2.6f, 0.18f), steel);
                    Build.Part(town, PrimitiveType.Cube, foot + Vector3.up * 5.4f, new Vector3(0.7f, 0.9f, 0.7f), steel);
                    // Drivers keep right, so the corner to their right as they arrive carries their light.
                    var lamp = Build.Part(signals.transform, PrimitiveType.Sphere, foot + Vector3.up * 5.4f, Vector3.one * 0.85f, stop);
                    (x * z < 0 ? signals.northSouthLamps : signals.eastWestLamps).Add(lamp.GetComponent<Renderer>());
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

        Color Lamp(bool alongZ) => Phase(alongZ) < Green ? go : Phase(alongZ) < Green + Yellow ? caution : stop;

        void Update()
        {
            Clock += Time.deltaTime * Rate;
            Show();
        }

        void Show()
        {
            Paint(northSouthLamps, Lamp(true));
            Paint(eastWestLamps, Lamp(false));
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
