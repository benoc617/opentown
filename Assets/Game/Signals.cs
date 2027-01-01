using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    public enum Lamp { Red, Yellow, Green }

    /// What a pedestrian sign shows: walk, a flashing warning to finish crossing, or wait.
    public enum Crossing { Walk, Hurry, Wait }

    /// Traffic lights and walk signs for every signalled junction, all running on one clock. Each junction's
    /// main street goes, then the street crossing it, each with a walk phase for people crossing the other.
    public class Signals : MonoBehaviour
    {
        public const float Green = 20, Yellow = 2.5f, AllRed = 1.5f;
        /// Half is one direction's whole turn. Walk ends CrossingTime before it, enough for the slowest walker.
        public const float Half = Green + Yellow + AllRed, Cycle = Half * 2, CrossingTime = 9, WalkTime = Half - CrossingTime;
        const float Curb = 5.9f, MastHeight = 6.4f;

        /// Seconds into the cycle, and how fast it runs; a rate of zero holds the lights as they are.
        public float Clock, Rate = 1;

        static readonly Color[] lit = { new(0.95f, 0.15f, 0.15f), new(1, 0.8f, 0.1f), new(0.2f, 0.9f, 0.3f) };
        static readonly Color[] unlit = { new(0.28f, 0.06f, 0.06f), new(0.3f, 0.24f, 0.05f), new(0.06f, 0.24f, 0.1f) };
        static readonly Color walk = Color.white, wait = new(1, 0.45f, 0.1f), dark = new(0.1f, 0.1f, 0.11f);

        /// The red, yellow and green lamps of every head facing north-south traffic, and of every east-west one.
        readonly List<Renderer>[] mainLamps = { new(), new(), new() }, sideLamps = { new(), new(), new() };
        readonly List<Renderer> crossMainSigns = new(), crossSideSigns = new();

        /// Where every mast stands.
        public readonly List<Vector3> Masts = new();

        public static Signals Create(Transform town, TownLayout layout)
        {
            var signals = Build.Group(layout.Moving, "Signals").gameObject.AddComponent<Signals>();
            Color steel = Palette.Steel, housing = new(0.12f, 0.12f, 0.14f);
            for (var node = 0; node < layout.Roads.Nodes.Count; node++)
            {
                if (!layout.Roads.Signal[node]) continue;
                // Everything is laid out for a north-south main street and then turned to the junction's own.
                var turn = Quaternion.LookRotation(layout.Roads.Axis[node]);
                void Fix(GameObject part) => part.transform.localRotation = turn;
                foreach (var x in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                {
                    // Where streets meet askew the corner is not where a square one would be: the mast goes to the
                    // nearest ground off the asphalt, looking further out and then to either side.
                    Vector3 corner = turn * new Vector3(x * Curb, 0, z * Curb), foot = layout.Roads.Nodes[node] + corner;
                    var tries = from further in new[] { 0f, 1, 2, 3, 4.5f, 6, 8 } from swing in new[] { 0f, -15, 15, -30, 30, -45, 45 }
                                select layout.Roads.Nodes[node] + Quaternion.Euler(0, swing, 0) * corner.normalized * (corner.magnitude + further);
                    foreach (var spot in tries)
                        if (!layout.Roads.OnRoad(spot, 0.3f))
                        {
                            foot = spot;
                            break;
                        }
                    signals.Masts.Add(foot);
                    Build.Part(town, PrimitiveType.Cylinder, foot + Vector3.up * (MastHeight / 2), new Vector3(0.22f, MastHeight / 2, 0.22f), steel, solid: true);

                    // Drivers keep right, and their light hangs over their lane on the far side of the junction.
                    // So each corner's arm reaches back over the lane arriving on its right-hand side.
                    var forMain = x * z > 0;
                    Vector3 reachFlat = forMain ? Vector3.left * x : Vector3.back * z, reach = turn * reachFlat;
                    var facing = turn * (forMain ? Vector3.back * z : Vector3.left * x);
                    var span = Curb - RoadGraph.Lane;
                    Fix(Build.Part(town, PrimitiveType.Cube, foot + reach * ((span + 0.6f) / 2) + Vector3.up * MastHeight, Vector3.one * 0.16f + new Vector3(Mathf.Abs(reachFlat.x), 0, Mathf.Abs(reachFlat.z)) * (span + 0.6f), steel));
                    var head = foot + reach * span + Vector3.up * (MastHeight - 0.9f);
                    Fix(Build.Soften(Build.Part(town, PrimitiveType.Cube, head, new Vector3(0.5f, 1.5f, 0.45f), housing, finish: Finish.Satin), 0.09f));
                    for (var lamp = 0; lamp < 3; lamp++)
                    {
                        var bulb = Build.Part(signals.transform, PrimitiveType.Sphere, head + facing * 0.24f + Vector3.up * (0.48f - lamp * 0.48f), Vector3.one * 0.4f, unlit[lamp]);
                        (forMain ? signals.mainLamps : signals.sideLamps)[lamp].Add(bulb.GetComponent<Renderer>());
                    }

                    // Two walk signs a corner. Each is a dark box with one lit face, turned toward the people
                    // waiting on the far side of the crossing it governs, so nobody reads the wrong one.
                    foreach (var overMain in new[] { true, false })
                    {
                        Vector3 towardFlat = overMain ? Vector3.left * x : Vector3.back * z, toward = turn * towardFlat;
                        var flat = Vector3.one * 0.44f - new Vector3(Mathf.Abs(towardFlat.x), 0, Mathf.Abs(towardFlat.z)) * 0.4f;
                        Fix(Build.Part(town, PrimitiveType.Cube, foot + toward * 0.3f + Vector3.up * 2.8f, Vector3.one * 0.5f - (Vector3.one * 0.44f - flat) * 0.4f, housing));
                        var face = Build.Part(signals.transform, PrimitiveType.Cube, foot + toward * 0.5f + Vector3.up * 2.8f, flat, wait);
                        Fix(face);
                        (overMain ? signals.crossMainSigns : signals.crossSideSigns).Add(face.GetComponent<Renderer>());
                    }
                }
            }
            signals.Show();
            return signals;
        }

        float Phase(bool alongZ) => Mathf.Repeat(Clock - (alongZ ? 0 : Half), Cycle);

        /// The light shown to traffic heading north-south (alongZ) or east-west.
        public Lamp Light(bool alongZ) => Phase(alongZ) < Green ? Lamp.Green : Phase(alongZ) < Green + Yellow ? Lamp.Yellow : Lamp.Red;

        public bool CarsGo(bool alongZ) => Light(alongZ) == Lamp.Green;

        /// The sign for crossing a north-south street, or an east-west one. It follows the traffic running
        /// alongside the pedestrian: walk for most of that green, then a warning until the cross traffic is due.
        public Crossing Sign(bool crossesMain)
        {
            var phase = Phase(!crossesMain);
            return phase < WalkTime ? Crossing.Walk : phase < Half ? Crossing.Hurry : Crossing.Wait;
        }

        /// May a pedestrian set off across that street?
        public bool Walk(bool crossesMain) => Sign(crossesMain) == Crossing.Walk;

        void Update()
        {
            Clock += Time.deltaTime * Rate;
            Show();
        }

        void Show()
        {
            for (var lamp = 0; lamp < 3; lamp++)
            {
                Paint(mainLamps[lamp], (int)Light(true) == lamp ? lit[lamp] : unlit[lamp]);
                Paint(sideLamps[lamp], (int)Light(false) == lamp ? lit[lamp] : unlit[lamp]);
            }
            Paint(crossMainSigns, Face(Sign(true)));
            Paint(crossSideSigns, Face(Sign(false)));
        }

        /// White to walk, orange to wait, and orange blinking twice a second while there is still time to finish.
        Color Face(Crossing sign) => sign == Crossing.Walk ? walk : sign == Crossing.Hurry && Clock % 0.5f < 0.25f ? dark : wait;

        static void Paint(List<Renderer> lamps, Color color)
        {
            var material = Build.Paint(color, System.Array.IndexOf(unlit, color) < 0 && color != dark ? Finish.Glow : Finish.Satin);
            if (lamps.Count == 0 || lamps[0].sharedMaterial == material) return;
            foreach (var lamp in lamps) lamp.sharedMaterial = material;
        }
    }
}
