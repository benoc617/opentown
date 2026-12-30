using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static OpenTown.ArtSlot;

namespace OpenTown.Art
{
    /// Every vehicle's model, in metres with +Z forward and the ground at zero, to the sizes in `VehicleSpecs`.
    /// The designs are our own and stand for no real make. Near and far versions are saved for each.
    public static class VehicleArt
    {
        public static void All()
        {
            foreach (VehicleKind kind in Enum.GetValues(typeof(VehicleKind)))
                ArtAssets.Model($"{ArtAssets.Folder}/Vehicles/{kind}.asset", Build(kind, false), Build(kind, true));
        }

        static (Mesh, ArtSlot[]) Build(VehicleKind kind, bool far)
        {
            var m = new Model { Far = far };
            switch (kind)
            {
                case VehicleKind.Car: m.Saloon(); break;
                case VehicleKind.Taxi: m.Saloon(); m.TaxiTrim(); break;
                case VehicleKind.SportsCar: m.Sports(); break;
                case VehicleKind.Suv: m.Suv(); break;
                case VehicleKind.Limo: m.Limo(); break;
                case VehicleKind.Pickup: m.Pickup(); break;
                case VehicleKind.Van: m.Van(); break;
                case VehicleKind.Truck: m.Truck(); break;
                case VehicleKind.Bus: m.Bus(); break;
                case VehicleKind.Motorcycle: m.Motorbike(); break;
                case VehicleKind.SportBike: m.SportBike(); break;
                case VehicleKind.Scooter: m.Scooter(); break;
                case VehicleKind.Bicycle: m.Bicycle(); break;
                case VehicleKind.Quad: m.Quad(); break;
                case VehicleKind.Kart: m.Kart(); break;
                case VehicleKind.Helicopter: m.Helicopter(); break;
                case VehicleKind.Rowboat: m.Rowboat(); break;
                case VehicleKind.Speedboat: m.Speedboat(); break;
                case VehicleKind.JetSki: m.JetSki(); break;
            }
            var mesh = m.Shape.Finish(out var slots);
            return (mesh, slots);
        }

        /// A station along a body: where it is, how high its bottom and top are, and how wide it is.
        readonly struct Cut
        {
            public readonly float Z, Low, High, Half;
            public Cut(float z, float low, float high, float half) => (Z, Low, High, Half) = (z, low, high, half);
        }

        class Model
        {
            public readonly Sculpt Shape = new();
            public bool Far;
            int Steps => Far ? 1 : 2;
            int Round => Far ? 8 : 24;

            static Vector3 V(float x, float y, float z) => new(x, y, z);

            // ---- Bodies ----

            static float At(Cut[] profile, float z, Func<Cut, float> of)
            {
                if (z <= profile[0].Z) return of(profile[0]);
                for (var i = 1; i < profile.Length; i++)
                    if (z <= profile[i].Z) return Mathf.Lerp(of(profile[i - 1]), of(profile[i]), Mathf.InverseLerp(profile[i - 1].Z, profile[i].Z, z));
                return of(profile[^1]);
            }

            /// The body below the windows: a skin over a side profile, rounded at the shoulders and sills, with an
            /// arch cut over each axle. Cuts go from tail to nose.
            void Hull(Cut[] profile, float[] axles, float wheel, ArtSlot slot, float shoulder = 0.12f)
            {
                var stations = profile.Select(cut => cut.Z).ToList();
                var arch = wheel + 0.075f;
                foreach (var axle in axles)
                    for (var i = 0; i <= (Far ? 4 : 12); i++)
                    {
                        var z = axle - Mathf.Cos(i * Mathf.PI / (Far ? 4 : 12)) * arch;
                        if (z > profile[0].Z && z < profile[^1].Z) stations.Add(z);
                    }
                stations.Sort();
                var rows = new List<Vector3[]>();
                var heights = new List<(float low, float high, float half)>();
                foreach (var z in stations)
                {
                    float low = At(profile, z, c => c.Low), high = At(profile, z, c => c.High), half = At(profile, z, c => c.Half);
                    foreach (var axle in axles)
                        if (Mathf.Abs(z - axle) < arch) low = Mathf.Max(low, wheel + Mathf.Sqrt(arch * arch - (z - axle) * (z - axle)));
                    low = Mathf.Min(low, high - 0.06f);
                    rows.Add(Section(z, low, high, half, Mathf.Min(shoulder, (high - low) * 0.45f), 0.06f, 0.025f));
                }
                var middle = (profile[0].Low + profile.Max(c => c.High)) / 2;
                // The underside of an arch is in the dark of the well.
                var skin = rows.ToArray();
                var around = skin[0].Length;
                var under = Far ? 2 : 3;
                Shape.Skin(skin, (r, c) => (c < under || c >= around - 1 - under) && axles.Any(axle => Mathf.Abs((stations[r] + stations[r + 1]) / 2 - axle) < arch) ? Dark : slot,
                    point => V(0, Mathf.Min(point.y - 0.01f, middle), point.z));
                Shape.Cap(rows[0], Vector3.back, slot);
                Shape.Cap(rows[^1], Vector3.forward, slot);
                // The dark of the wheel wells.
                foreach (var axle in axles)
                    Shape.Box(V(0, wheel - 0.04f, axle), V(At(profile, axle, c => c.Half) * 1.4f, arch * 1.05f, arch * 1.7f), 0.1f, Dark, 1);
            }

            /// Once round a body's cross-section.
            Vector3[] Section(float z, float low, float high, float half, float shoulder, float sill, float crown)
            {
                var n = Far ? 2 : 4;
                var right = new List<Vector3> { V(0, low, z) };
                for (var i = 0; i <= n; i++)
                {
                    var a = i * Mathf.PI / 2 / n;
                    right.Add(V(half - sill + Mathf.Sin(a) * sill, low + sill - Mathf.Cos(a) * sill, z));
                }
                right.Add(V(half + 0.018f, Mathf.Lerp(low, high, 0.55f), z));
                for (var i = 0; i <= n; i++)
                {
                    var a = i * Mathf.PI / 2 / n;
                    right.Add(V(half - shoulder + Mathf.Cos(a) * shoulder, high - shoulder + Mathf.Sin(a) * shoulder, z));
                }
                right.Add(V(0, high + crown, z));
                var ring = new List<Vector3>(right);
                for (var i = right.Count - 2; i >= 0; i--) ring.Add(V(-right[i].x, right[i].y, z));
                return ring.ToArray();
            }

            /// The glasshouse: from the foot of the windscreen to the foot of the back window, leaning in toward
            /// the roof. Pillars are painted, and everything else between belt and roof is glass.
            void Cabin(float screenFoot, float screenTop, float backTop, float backFoot, float belt, float roof, float wide, float narrow, params float[] pillars)
            {
                var stations = new List<(float z, float top, bool glassAfter)> { (backFoot, belt + 0.02f, true), (backTop, roof, false) };
                foreach (var pillar in pillars.OrderBy(z => z))
                {
                    stations.Add((pillar - 0.05f, roof, false));
                    stations.Add((pillar + 0.05f, roof, false));
                }
                stations.Add((screenTop, roof, true));
                stations.Add((screenFoot, belt + 0.02f, false));
                Vector3[] Ring(float z, float top)
                {
                    var rise = top - belt;
                    var lean = Mathf.Clamp01(rise / (roof - belt));
                    var upper = Mathf.Lerp(wide, narrow, lean);
                    var right = new List<Vector3>
                    {
                        V(wide, belt - 0.03f, z), V(Mathf.Lerp(wide, upper, 0.1f), belt + rise * 0.1f, z), V(Mathf.Lerp(wide, upper, 0.82f), belt + rise * 0.82f, z),
                        V(upper, top - rise * 0.07f, z), V(upper - 0.07f * lean, top, z), V(0, top + 0.04f * lean, z),
                    };
                    var ring = new List<Vector3>(right);
                    for (var i = right.Count - 2; i >= 0; i--) ring.Add(V(-right[i].x, right[i].y, z));
                    return ring.ToArray();
                }
                var rows = stations.Select(s => Ring(s.z, s.top)).ToArray();
                var last = rows[0].Length - 2;
                Shape.Skin(rows, (r, c) =>
                {
                    var (from, to) = (stations[r], stations[r + 1]);
                    var sloped = Mathf.Abs(from.top - to.top) > 0.01f;
                    var side = c == 1 || c == last - 1;
                    var over = c >= 4 && c <= last - 4;
                    if (sloped) return over ? Glass : c is 0 or 1 || c == last || c == last - 1 ? (side ? Glass : Paint) : Paint;
                    var pillar = pillars.Any(z => Mathf.Abs((from.z + to.z) / 2 - z) < 0.05f);
                    return side && !pillar ? Glass : Paint;
                }, point => V(0, belt - 0.2f, point.z));
                // A dark line round the foot of the glass.
                if (!Far) Shape.Pair(V(wide + 0.004f, belt + 0.012f, (screenFoot + backFoot) / 2), V(0.012f, 0.025f, screenFoot - backFoot - 0.1f), 0.005f, Dark, 0);
            }

            // ---- Wheels and fittings ----

            public void Wheel(float x, float y, float z, float radius, float width, int spokes = 5)
            {
                var side = x < 0 ? -1f : 1f;
                var w = width / 2;
                Vector3 centre = V(x, y, z), axis = V(side, 0, 0);
                // Tyre: a rounded shoulder either side of a slightly grooved tread.
                Shape.Lathe(centre, axis, Far
                    ? new[] { (-w, radius * 0.62f), (-w * 0.8f, radius), (w * 0.8f, radius), (w, radius * 0.62f) }
                    : new[] { (-w, radius * 0.62f), (-w, radius * 0.87f), (-w * 0.82f, radius * 0.97f), (-w * 0.55f, radius), (-w * 0.12f, radius), (-w * 0.08f, radius * 0.975f),
                        (w * 0.08f, radius * 0.975f), (w * 0.12f, radius), (w * 0.55f, radius), (w * 0.82f, radius * 0.97f), (w, radius * 0.87f), (w, radius * 0.62f) }, Round, Dark);
                // Rim: a lip, a dark well behind the spokes and a hub cap.
                var rim = radius * 0.62f;
                Shape.Lathe(centre, axis, new[] { (w - 0.01f, rim), (w + 0.006f, rim * 0.96f), (w - 0.012f, rim * 0.86f), (w - 0.07f, rim * 0.84f) }, Round, Chrome);
                Shape.Lathe(centre, axis, new[] { (w - 0.07f, rim * 0.84f), (w - 0.07f, 0f) }, Round, Dark);
                Shape.Lathe(centre, axis, new[] { (-w + 0.01f, rim), (-w + 0.01f, 0f) }, Round, Dark);
                if (Far) { Shape.Lathe(centre, axis, new[] { (w + 0.008f, rim * 0.95f), (w + 0.008f, 0f) }, Round, Chrome); return; }
                for (var spoke = 0; spoke < spokes; spoke++)
                {
                    var turn = Quaternion.Euler(spoke * 360f / spokes, 0, 0);
                    Shape.Box(centre + V(side * (w - 0.032f), 0, 0) + turn * V(0, rim * 0.45f, 0), V(0.026f, rim * 0.82f, radius * 0.14f), 0.012f, Chrome, 1, turn);
                }
                Shape.Lathe(centre, axis, new[] { (w - 0.06f, rim * 0.24f), (w - 0.008f, rim * 0.22f), (w, rim * 0.12f), (w + 0.002f, 0f) }, 12, Chrome);
            }

            void Wheels(float track, float[] axles, float radius, float width, int spokes = 5)
            {
                foreach (var z in axles)
                foreach (var x in new[] { -track, track })
                    Wheel(x, radius, z, radius, width, spokes);
            }

            /// Lamps, grille, bumpers and plates for a squared-off nose and tail.
            void Ends(float nose, float tail, float half, float lampAt, float bumperAt, ArtSlot bumper = Dark)
            {
                Shape.Box(V(0, bumperAt, nose - 0.02f), V(half * 2 + 0.04f, 0.2f, 0.16f), 0.07f, bumper, Steps);
                Shape.Box(V(0, bumperAt, tail + 0.02f), V(half * 2 + 0.04f, 0.2f, 0.16f), 0.07f, bumper, Steps);
                Shape.Pair(V(half - 0.24f, lampAt, nose - 0.015f), V(0.36f, 0.13f, 0.06f), 0.03f, Chrome);
                Shape.Pair(V(half - 0.24f, lampAt, nose + 0.01f), V(0.3f, 0.095f, 0.03f), 0.015f, Lens);
                Shape.Pair(V(half - 0.18f, lampAt + 0.03f, tail + 0.005f), V(0.26f, 0.15f, 0.05f), 0.025f, Red);
                Shape.Box(V(0, lampAt - 0.02f, nose - 0.01f), V(half * 0.9f, 0.14f, 0.05f), 0.02f, Dark, 1);
                if (Far) return;
                Shape.Pair(V(half - 0.11f, lampAt, nose + 0.012f), V(0.06f, 0.06f, 0.03f), 0.015f, Accent);
                for (var slat = -1; slat <= 1; slat++) Shape.Box(V(0, lampAt - 0.02f + slat * 0.04f, nose + 0.018f), V(half * 0.82f, 0.012f, 0.012f), 0.004f, Chrome, 0);
                Shape.Box(V(0, bumperAt + 0.01f, nose + 0.065f), V(0.46f, 0.11f, 0.012f), 0.004f, White, 0);
                Shape.Box(V(0, lampAt - 0.08f, tail - 0.012f), V(0.46f, 0.12f, 0.012f), 0.004f, White, 0);
            }

            void Mirrors(float x, float y, float z)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.025f, Dark, 6, V(side * (x - 0.06f), y - 0.03f, z), V(side * (x + 0.08f), y + 0.02f, z - 0.02f));
                    Shape.Box(V(side * (x + 0.14f), y + 0.04f, z - 0.03f), V(0.17f, 0.12f, 0.09f), 0.045f, Paint, Steps);
                    if (!Far) Shape.Box(V(side * (x + 0.14f), y + 0.04f, z - 0.078f), V(0.13f, 0.085f, 0.008f), 0.003f, Glass, 0);
                }
            }

            /// Shut lines round the doors and a handle on each.
            void Doors(float half, float low, float belt, params float[] lines)
            {
                if (Far) return;
                foreach (var z in lines) Shape.Pair(V(half + 0.014f, (low + belt) / 2, z), V(0.012f, belt - low - 0.08f, 0.012f), 0.003f, Dark, 0);
                for (var i = 1; i < lines.Length; i++) Shape.Pair(V(half + 0.028f, belt - 0.13f, lines[i - 1] + 0.18f), V(0.025f, 0.035f, 0.16f), 0.012f, Chrome);
            }

            void Exhaust(float x, float y, float tail)
            {
                Shape.Lathe(V(x, y, tail + 0.06f), Vector3.back, new[] { (-0.12f, 0.055f), (0.1f, 0.06f), (0.1f, 0.042f), (0.02f, 0.04f), (0.02f, 0f) }, 12, Chrome);
            }

            // ---- Cars ----

            public void Saloon()
            {
                var axles = new[] { -1.344f, 1.344f };
                Hull(new[] { new Cut(-2.12f, 0.46f, 0.84f, 0.84f), new Cut(-2.0f, 0.36f, 0.93f, 0.91f), new Cut(-1.45f, 0.3f, 0.96f, 0.93f), new Cut(-0.9f, 0.3f, 0.93f, 0.93f),
                    new Cut(0.9f, 0.3f, 0.93f, 0.93f), new Cut(1.55f, 0.3f, 0.87f, 0.92f), new Cut(2.0f, 0.34f, 0.8f, 0.89f), new Cut(2.12f, 0.45f, 0.7f, 0.82f) }, axles, 0.4f, Paint);
                Cabin(1.02f, 0.34f, -0.86f, -1.55f, 0.92f, 1.42f, 0.86f, 0.7f, -0.27f);
                Ends(2.11f, -2.11f, 0.86f, 0.66f, 0.46f);
                Mirrors(0.9f, 0.98f, 0.82f);
                Doors(0.93f, 0.36f, 0.92f, -1.0f, -0.27f, 0.82f);
                Exhaust(-0.55f, 0.36f, -2.12f);
                Wheels(0.82f, axles, 0.4f, 0.25f);
            }

            public void TaxiTrim()
            {
                Shape.Box(V(0, 1.54f, -0.25f), V(0.62f, 0.2f, 0.28f), 0.06f, White, Steps);
                Shape.Box(V(0, 1.54f, -0.25f), V(0.4f, 0.1f, 0.29f), 0.02f, Lens, 1);
                for (var check = 0; check < 10; check++)
                    Shape.Pair(V(0.952f, 0.76f, -0.9f + check * 0.2f), V(0.012f, 0.09f, 0.1f), 0.003f, check % 2 == 0 ? Dark : White, 0);
                for (var check = 0; check < 10; check++)
                    Shape.Pair(V(0.952f, 0.85f, -0.9f + check * 0.2f), V(0.012f, 0.09f, 0.1f), 0.003f, check % 2 == 1 ? Dark : White, 0);
            }

            public void Sports()
            {
                var axles = new[] { -1.376f, 1.376f };
                Hull(new[] { new Cut(-2.16f, 0.4f, 0.8f, 0.88f), new Cut(-2.02f, 0.28f, 0.86f, 0.97f), new Cut(-1.4f, 0.24f, 0.88f, 0.99f), new Cut(-0.6f, 0.24f, 0.8f, 0.95f),
                    new Cut(0.5f, 0.24f, 0.77f, 0.95f), new Cut(1.45f, 0.24f, 0.7f, 0.98f), new Cut(2.0f, 0.27f, 0.56f, 0.92f), new Cut(2.16f, 0.34f, 0.46f, 0.82f) }, axles, 0.38f, Paint, 0.16f);
                Cabin(0.82f, -0.02f, -0.75f, -1.45f, 0.77f, 1.18f, 0.8f, 0.6f, -0.62f);
                // Racing stripes over bonnet and tail, side intakes, a splitter and a wing.
                foreach (var x in new[] { -0.2f, 0.2f })
                {
                    Shape.Box(V(x, 0.752f, 1.43f), V(0.14f, 0.012f, 1.0f), 0.004f, White, 0, Quaternion.Euler(6.5f, 0, 0));
                    Shape.Box(V(x, 1.224f, -0.38f), V(0.14f, 0.012f, 0.7f), 0.004f, White, 0);
                }
                Shape.Pair(V(0.965f, 0.55f, -0.55f), V(0.05f, 0.22f, 0.5f), 0.02f, Dark);
                Shape.Box(V(0, 1.08f, -2.0f), V(1.86f, 0.045f, 0.36f), 0.02f, Trim, Steps, Quaternion.Euler(-5, 0, 0));
                Shape.Pair(V(0.72f, 0.96f, -1.98f), V(0.06f, 0.24f, 0.14f), 0.025f, Trim);
                Shape.Box(V(0, 0.27f, 2.1f), V(1.8f, 0.05f, 0.24f), 0.02f, Dark, 1);
                Shape.Box(V(0, 0.33f, -2.12f), V(1.4f, 0.16f, 0.1f), 0.03f, Dark, 1);
                Shape.Box(V(0, 0.4f, 2.14f), V(1.15f, 0.13f, 0.05f), 0.02f, Dark, 1);
                Shape.Pair(V(0.62f, 0.56f, 2.09f), V(0.38f, 0.08f, 0.1f), 0.03f, Lens, 1, Quaternion.Euler(20, 0, 0));
                Shape.Pair(V(0.6f, 0.7f, -2.16f), V(0.52f, 0.07f, 0.04f), 0.015f, Red);
                Shape.Box(V(0, 0.55f, -2.165f), V(0.46f, 0.11f, 0.012f), 0.004f, White, 0);
                Mirrors(0.91f, 0.82f, 0.62f);
                Doors(0.952f, 0.28f, 0.77f, -0.72f, 0.62f);
                Exhaust(0.42f, 0.33f, -2.16f);
                Exhaust(-0.42f, 0.33f, -2.16f);
                Wheels(0.86f, axles, 0.38f, 0.28f, 7);
            }

            public void Suv()
            {
                var axles = new[] { -1.472f, 1.472f };
                Hull(new[] { new Cut(-2.32f, 0.5f, 1.08f, 0.96f), new Cut(-2.2f, 0.4f, 1.14f, 1.0f), new Cut(0.9f, 0.38f, 1.14f, 1.0f), new Cut(2.05f, 0.4f, 1.04f, 0.97f), new Cut(2.32f, 0.55f, 0.92f, 0.9f) }, axles, 0.46f, Paint);
                Cabin(1.1f, 0.6f, -2.05f, -2.3f, 1.13f, 1.8f, 0.95f, 0.82f, -1.2f, -0.15f);
                Ends(2.31f, -2.31f, 0.92f, 0.85f, 0.56f);
                Shape.Pair(V(0.66f, 1.89f, -0.75f), V(0.05f, 0.05f, 2.3f), 0.02f, Chrome);
                Shape.Pair(V(0.66f, 1.85f, 0.3f), V(0.06f, 0.08f, 0.1f), 0.02f, Dark);
                Shape.Pair(V(0.66f, 1.85f, -1.8f), V(0.06f, 0.08f, 0.1f), 0.02f, Dark);
                // Side steps and the spare on the back door.
                Shape.Pair(V(1.02f, 0.4f, 0), V(0.16f, 0.07f, 1.9f), 0.03f, Dark);
                Shape.Lathe(V(0, 1.02f, -2.42f), Vector3.back, new[] { (-0.1f, 0.2f), (-0.1f, 0.38f), (-0.04f, 0.43f), (0.08f, 0.42f), (0.12f, 0.36f), (0.12f, 0.2f), (0.09f, 0f) }, Round, Dark);
                Mirrors(0.98f, 1.2f, 0.9f);
                Doors(1.0f, 0.44f, 1.13f, -1.2f, -0.15f, 0.92f);
                Exhaust(-0.6f, 0.42f, -2.32f);
                Wheels(0.9f, axles, 0.46f, 0.29f, 6);
            }

            public void Limo()
            {
                var axles = new[] { -2.24f, 2.24f };
                Hull(new[] { new Cut(-3.52f, 0.46f, 0.84f, 0.85f), new Cut(-3.38f, 0.34f, 0.93f, 0.94f), new Cut(-2.7f, 0.28f, 0.95f, 0.96f), new Cut(2.1f, 0.28f, 0.93f, 0.96f),
                    new Cut(3.35f, 0.32f, 0.8f, 0.92f), new Cut(3.52f, 0.45f, 0.7f, 0.84f) }, axles, 0.4f, Paint);
                Cabin(2.15f, 1.55f, -2.35f, -2.95f, 0.92f, 1.42f, 0.89f, 0.73f, -1.45f, -0.55f, 0.55f);
                Ends(3.51f, -3.51f, 0.88f, 0.66f, 0.46f, Chrome);
                Shape.Pair(V(0.985f, 0.62f, 0), V(0.012f, 0.04f, 3.5f), 0.004f, Chrome, 0);
                Mirrors(0.93f, 0.98f, 1.95f);
                Doors(0.96f, 0.34f, 0.92f, -1.45f, -0.55f, 0.55f, 1.85f);
                Exhaust(-0.55f, 0.34f, -3.52f);
                Wheels(0.84f, axles, 0.4f, 0.25f, 8);
            }

            public void Pickup()
            {
                var axles = new[] { -1.536f, 1.536f };
                Hull(new[] { new Cut(-2.4f, 0.48f, 0.8f, 0.96f), new Cut(0.0f, 0.42f, 0.8f, 0.97f), new Cut(0.0f, 0.42f, 1.14f, 0.97f), new Cut(1.55f, 0.4f, 1.14f, 0.98f), new Cut(2.25f, 0.42f, 1.04f, 0.95f), new Cut(2.42f, 0.55f, 0.94f, 0.9f) }, axles, 0.44f, Paint);
                Cabin(1.55f, 1.1f, 0.12f, 0.02f, 1.13f, 1.72f, 0.93f, 0.8f, 0.55f);
                // The open bed: two sides and a tailgate with a capped edge, over a ribbed floor.
                Shape.Pair(V(0.93f, 1.0f, -1.2f), V(0.11f, 0.46f, 2.36f), 0.035f, Paint, Steps);
                Shape.Box(V(0, 1.0f, -2.35f), V(1.9f, 0.46f, 0.1f), 0.035f, Paint, Steps);
                Shape.Pair(V(0.93f, 1.245f, -1.2f), V(0.13f, 0.04f, 2.38f), 0.015f, Dark);
                Shape.Box(V(0, 1.245f, -2.35f), V(1.9f, 0.04f, 0.12f), 0.015f, Dark, 1);
                Shape.Box(V(0, 0.81f, -1.2f), V(1.74f, 0.03f, 2.3f), 0.01f, Dark, 0);
                if (!Far) for (var rib = -3; rib <= 3; rib++) Shape.Box(V(rib * 0.23f, 0.83f, -1.2f), V(0.06f, 0.02f, 2.25f), 0.008f, Dark, 0);
                Ends(2.41f, -2.41f, 0.92f, 0.82f, 0.52f, Chrome);
                Shape.Pair(V(1.02f, 0.42f, 0.4f), V(0.14f, 0.07f, 1.5f), 0.03f, Dark);
                Mirrors(0.97f, 1.22f, 1.35f);
                Doors(0.975f, 0.46f, 1.13f, 0.1f, 1.45f);
                Exhaust(-0.62f, 0.42f, -2.4f);
                Wheels(0.9f, axles, 0.44f, 0.29f, 6);
            }

            public void Van()
            {
                var axles = new[] { -1.6f, 1.6f };
                Hull(new[] { new Cut(-2.48f, 0.48f, 1.18f, 1.0f), new Cut(-2.38f, 0.4f, 1.2f, 1.03f), new Cut(1.7f, 0.4f, 1.2f, 1.03f), new Cut(2.3f, 0.42f, 1.08f, 1.0f), new Cut(2.52f, 0.55f, 0.9f, 0.92f) }, axles, 0.42f, Paint);
                // Tall sides, painted behind the front doors and glazed ahead of them.
                Shape.Box(V(0, 1.66f, -0.93f), V(2.06f, 1.02f, 3.08f), 0.16f, Paint, Steps);
                Cabin(2.2f, 1.55f, 0.62f, 0.6f, 1.18f, 2.16f, 0.99f, 0.93f, 0.72f);
                Shape.Box(V(0, 2.19f, -0.4f), V(1.7f, 0.05f, 3.6f), 0.02f, Trim, 1);
                Ends(2.51f, -2.47f, 0.95f, 0.86f, 0.5f);
                Shape.Pair(V(0.86f, 1.3f, -2.475f), V(0.14f, 0.5f, 0.04f), 0.02f, Red);
                if (!Far)
                {
                    Shape.Box(V(0, 1.3f, -2.475f), V(0.015f, 1.6f, 0.012f), 0.004f, Dark, 0);
                    Shape.Pair(V(1.04f, 1.45f, -1.05f), V(0.012f, 0.025f, 1.5f), 0.004f, Dark, 0);
                }
                Mirrors(1.05f, 1.35f, 1.95f);
                Doors(1.035f, 0.48f, 1.55f, -1.05f, 0.35f, 1.9f);
                Exhaust(-0.65f, 0.42f, -2.48f);
                Wheels(0.93f, axles, 0.42f, 0.27f, 6);
            }

            public void Truck()
            {
                var axles = new[] { -2.048f, 2.048f };
                // Chassis rails, then the cab over the front axle and the box behind.
                Shape.Pair(V(0.55f, 0.66f, -0.3f), V(0.14f, 0.24f, 5.9f), 0.03f, Dark);
                Hull(new[] { new Cut(1.4f, 0.62f, 1.55f, 1.12f), new Cut(2.95f, 0.62f, 1.55f, 1.12f), new Cut(3.2f, 0.72f, 1.42f, 1.04f) }, new[] { axles[1] }, 0.5f, Paint, 0.18f);
                Cabin(3.14f, 2.88f, 1.55f, 1.44f, 1.54f, 2.34f, 1.11f, 1.02f, 2.15f);
                Shape.Box(V(0, 2.5f, 1.9f), V(1.8f, 0.24f, 0.8f), 0.1f, Trim, Steps);
                Shape.Box(V(0, 1.9f, -0.98f), V(2.4f, 2.1f, 4.4f), 0.07f, White, Steps);
                Shape.Pair(V(1.21f, 1.38f, -0.98f), V(0.012f, 0.3f, 4.3f), 0.004f, Paint, 0);
                Shape.Box(V(0, 2.965f, -0.98f), V(2.42f, 0.06f, 4.42f), 0.025f, Metal, 1);
                Shape.Box(V(0, 0.86f, -0.98f), V(2.42f, 0.08f, 4.42f), 0.03f, Metal, 1);
                foreach (var z in new[] { 1.19f, -3.15f }) Shape.Pair(V(1.18f, 1.9f, z), V(0.09f, 2.14f, 0.09f), 0.03f, Metal);
                if (!Far)
                {
                    for (var rib = 0; rib < 7; rib++) Shape.Pair(V(1.202f, 2.25f, -2.7f + rib * 0.58f), V(0.015f, 1.3f, 0.03f), 0.006f, White, 0);
                    Shape.Box(V(0, 1.9f, -3.185f), V(0.02f, 2.0f, 0.012f), 0.004f, Dark, 0);
                    Shape.Pair(V(0.28f, 1.5f, -3.2f), V(0.04f, 0.5f, 0.035f), 0.012f, Chrome);
                    Shape.Pair(V(0.75f, 1.9f, -3.19f), V(0.03f, 2.0f, 0.02f), 0.008f, Metal, 0);
                    for (var step = 0; step < 2; step++) Shape.Pair(V(1.08f, 0.56f + step * 0.26f, 2.75f), V(0.14f, 0.05f, 0.4f), 0.015f, Metal);
                }
                Shape.Box(V(0, 0.62f, 3.22f), V(2.36f, 0.3f, 0.18f), 0.08f, Chrome, Steps);
                Shape.Box(V(0, 1.02f, 3.19f), V(1.3f, 0.52f, 0.06f), 0.025f, Dark, 1);
                if (!Far) for (var slat = 0; slat < 5; slat++) Shape.Box(V(0, 0.84f + slat * 0.09f, 3.225f), V(1.2f, 0.022f, 0.012f), 0.008f, Chrome, 0);
                Shape.Pair(V(0.86f, 1.05f, 3.2f), V(0.28f, 0.22f, 0.07f), 0.06f, Lens, Steps);
                Shape.Pair(V(0.95f, 0.74f, -3.18f), V(0.3f, 0.16f, 0.05f), 0.02f, Red);
                Shape.Box(V(0, 0.46f, -3.2f), V(2.3f, 0.12f, 0.1f), 0.03f, Dark, 1);
                Shape.Tube(0.24f, Metal, Far ? 8 : 16, V(1.0f, 0.62f, 0.2f), V(1.0f, 0.62f, 1.1f));
                Shape.Pair(V(1.13f, 0.66f, -2.82f), V(0.03f, 0.55f, 0.04f), 0.008f, Dark);
                Mirrors(1.16f, 1.8f, 2.95f);
                Doors(1.14f, 0.7f, 1.54f, 1.6f, 2.7f);
                Wheels(1.02f, axles, 0.5f, 0.34f, 8);
            }

            public void Bus()
            {
                var axles = new[] { -3.04f, 3.04f };
                Hull(new[] { new Cut(-4.76f, 0.5f, 1.55f, 1.22f), new Cut(-4.6f, 0.4f, 1.58f, 1.28f), new Cut(4.55f, 0.4f, 1.58f, 1.28f), new Cut(4.77f, 0.5f, 1.5f, 1.2f) }, axles, 0.52f, Paint, 0.2f);
                Cabin(4.74f, 4.6f, -4.66f, -4.72f, 1.56f, 2.8f, 1.27f, 1.22f, -3.6f, -2.4f, -1.2f, 0f, 1.2f, 2.4f, 3.6f);
                Shape.Box(V(0, 2.9f, 0), V(2.46f, 0.28f, 9.34f), 0.13f, White, Steps);
                Shape.Box(V(0, 3.08f, -1.6f), V(1.6f, 0.14f, 2.6f), 0.06f, Metal, 1);
                Shape.Box(V(0, 0.64f, 0), V(2.6f, 0.26f, 8.0f), 0.04f, Trim, 1);
                Shape.Box(V(0, 2.86f, 4.66f), V(1.6f, 0.26f, 0.08f), 0.03f, Dark, 1);
                if (!Far) for (var letter = 0; letter < 7; letter++) Shape.Box(V(-0.48f + letter * 0.16f, 2.86f, 4.705f), V(0.09f, 0.11f, 0.01f), 0.003f, Accent, 0);
                // Two doors on the kerb side, glazed in halves.
                foreach (var z in new[] { 3.95f, -0.6f })
                {
                    Shape.Box(V(1.29f, 1.48f, z), V(0.05f, 2.1f, 1.0f), 0.02f, Dark, 1);
                    foreach (var half in new[] { -0.24f, 0.24f }) Shape.Box(V(1.315f, 1.75f, z + half), V(0.02f, 1.3f, 0.4f), 0.008f, Glass, 0);
                }
                Shape.Box(V(0, 0.52f, 4.77f), V(2.6f, 0.24f, 0.18f), 0.07f, Dark, Steps);
                Shape.Box(V(0, 0.52f, -4.77f), V(2.6f, 0.24f, 0.18f), 0.07f, Dark, Steps);
                Shape.Pair(V(0.86f, 0.95f, 4.76f), V(0.44f, 0.22f, 0.05f), 0.05f, Lens);
                Shape.Pair(V(1.02f, 1.05f, -4.75f), V(0.26f, 0.34f, 0.05f), 0.02f, Red);
                if (!Far) for (var slat = 0; slat < 5; slat++) Shape.Box(V(0, 0.8f + slat * 0.1f, -4.775f), V(1.2f, 0.035f, 0.012f), 0.008f, Dark, 0);
                Mirrors(1.32f, 2.3f, 4.55f);
                Wheels(1.14f, axles, 0.52f, 0.36f, 8);
            }

            // ---- Things ridden ----

            /// A wire wheel: thin tyre, bright rim, many spokes.
            void Spoked(float z, float radius, float tyre, int spokes)
            {
                void Ring(float out_, float thick, ArtSlot slot)
                {
                    var n = Far ? 12 : 28;
                    var path = Enumerable.Range(0, n + 1).Select(i => V(0, radius + Mathf.Sin(i * Mathf.PI * 2 / n) * out_, z + Mathf.Cos(i * Mathf.PI * 2 / n) * out_)).ToArray();
                    Shape.Tube(thick, slot, Far ? 4 : 8, path);
                }
                Ring(radius - tyre, tyre, Dark);
                Ring(radius - tyre * 2.1f, tyre * 0.45f, Chrome);
                Shape.Tube(0.03f, Chrome, 8, V(-0.05f, radius, z), V(0.05f, radius, z));
                for (var i = 0; i < (Far ? 6 : spokes); i++)
                {
                    var a = i * Mathf.PI * 2 / (Far ? 6 : spokes);
                    Shape.Tube(0.004f, Chrome, 3, V(i % 2 == 0 ? -0.03f : 0.03f, radius, z), V(0, radius + Mathf.Sin(a) * (radius - tyre * 2.2f), z + Mathf.Cos(a) * (radius - tyre * 2.2f)));
                }
            }

            /// A mudguard: a strip bent over the top of a wheel.
            void Fender(float x, float z, float radius, float width, float from, float to, ArtSlot slot)
            {
                var n = Far ? 4 : 10;
                var rows = new Vector3[n + 1][];
                for (var i = 0; i <= n; i++)
                {
                    var a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                    Vector3 P(float side, float lift) => V(x + side * width / 2, radius + Mathf.Sin(a) * (radius + lift), z + Mathf.Cos(a) * (radius + lift));
                    rows[i] = new[] { P(-1, 0.03f), P(-0.7f, 0.065f), P(0, 0.08f), P(0.7f, 0.065f), P(1, 0.03f) };
                }
                Shape.Skin(rows, (_, _) => slot, point => V(x, radius, z));
                Shape.Skin(rows, (_, _) => slot, point => point * 2 - V(x, radius, z));
            }

            void Handlebar(float y, float z, float half)
            {
                Shape.Tube(0.018f, Chrome, 8, V(-half, y, z - 0.1f), V(-half * 0.55f, y, z), V(half * 0.55f, y, z), V(half, y, z - 0.1f));
                foreach (var side in new[] { -1f, 1f }) Shape.Tube(0.03f, Dark, 8, V(side * half, y, z - 0.1f), V(side * half * 0.8f, y, z - 0.055f));
                if (Far) return;
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.008f, Chrome, 4, V(side * half * 0.6f, y, z), V(side * half * 0.95f, y + 0.14f, z - 0.02f));
                    Shape.Box(V(side * half * 0.98f, y + 0.16f, z - 0.02f), V(0.11f, 0.065f, 0.035f), 0.016f, Chrome, 2);
                }
            }

            /// A tank, saddle or cowling: a smooth solid through sections given tail to nose.
            void Pod(ArtSlot slot, params (float z, float y, float half, float tall)[] sections)
            {
                var n = Far ? 8 : 18;
                var rows = sections.Select(s => Enumerable.Range(0, n + 1).Select(i =>
                {
                    float a = i * Mathf.PI * 2 / n, c = Mathf.Cos(a), si = Mathf.Sin(a);
                    return V(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.8f) * s.half, s.y + Mathf.Sign(si) * Mathf.Pow(Mathf.Abs(si), 0.8f) * s.tall, s.z);
                }).ToArray()).ToArray();
                Shape.Skin(rows, (_, _) => slot, point =>
                {
                    var near = sections.OrderBy(s => Mathf.Abs(s.z - point.z)).First();
                    return V(0, near.y, point.z);
                });
                Shape.Cap(rows[0].Take(n).ToList(), Vector3.back, slot);
                Shape.Cap(rows[^1].Take(n).ToList(), Vector3.forward, slot);
            }

            void Motor(float wheel, float axle)
            {
                Shape.Box(V(0, 0.46f, 0.04f), V(0.26f, 0.26f, 0.4f), 0.07f, Metal, Steps);
                if (!Far) for (var fin = 0; fin < 5; fin++) Shape.Box(V(0, 0.58f + fin * 0.028f, 0.1f), V(0.29f - fin * 0.008f, 0.012f, 0.2f), 0.005f, Metal, 0);
                Shape.Pair(V(0.14f, 0.45f, -0.02f), V(0.05f, 0.18f, 0.18f), 0.025f, Chrome, 2);
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.03f, Dark, 8, V(side * 0.09f, 0.42f, -0.12f), V(side * 0.09f, wheel, -axle));
                    Shape.Tube(0.022f, Metal, 8, V(side * 0.12f, 0.8f, -0.42f), V(side * 0.11f, wheel + 0.03f, -axle + 0.03f));
                }
                Shape.Tube(0.035f, Chrome, 10, V(0.14f, 0.45f, 0.22f), V(0.17f, 0.3f, 0.2f), V(0.19f, 0.32f, -0.2f));
                Shape.Tube(0.06f, Chrome, 12, V(0.19f, 0.32f, -0.2f), V(0.2f, 0.42f, -0.98f));
            }

            void Forks(float wheel, float axle, float top, float topZ)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.03f, Chrome, 10, V(side * 0.1f, wheel, axle), V(side * 0.1f, top, topZ));
                    Shape.Tube(0.042f, Dark, 10, V(side * 0.1f, wheel, axle), V(side * 0.1f, Mathf.Lerp(wheel, top, 0.35f), Mathf.Lerp(axle, topZ, 0.35f)));
                }
            }

            void Headlamp(float y, float z, float size)
            {
                Shape.Lathe(V(0, y, z), Vector3.forward, new[] { (-size * 0.9f, 0f), (-size * 0.7f, size * 0.55f), (-size * 0.2f, size * 0.92f), (size * 0.3f, size), (size * 0.34f, size * 0.85f) }, Far ? 8 : 16, Chrome);
                Shape.Lathe(V(0, y, z), Vector3.forward, new[] { (size * 0.34f, size * 0.85f), (size * 0.46f, size * 0.5f), (size * 0.5f, 0f) }, Far ? 8 : 16, Lens);
            }

            public void Motorbike()
            {
                const float wheel = 0.4f, axle = 0.704f;
                Wheel(0.001f, wheel, -axle, wheel, 0.17f, 9);
                Wheel(-0.001f, wheel, axle, wheel, 0.14f, 9);
                Motor(wheel, axle);
                Pod(Paint, (-0.12f, 0.86f, 0.09f, 0.08f), (0.02f, 0.92f, 0.17f, 0.13f), (0.26f, 0.95f, 0.19f, 0.14f), (0.46f, 0.92f, 0.12f, 0.09f));
                Pod(Dark, (-0.82f, 0.86f, 0.09f, 0.035f), (-0.55f, 0.83f, 0.13f, 0.055f), (-0.2f, 0.82f, 0.14f, 0.06f), (-0.05f, 0.86f, 0.09f, 0.04f));
                Shape.Tube(0.03f, Trim, 8, V(0, 0.55f, 0.28f), V(0, 0.88f, 0.48f), V(0, 0.86f, 0.0f), V(0, 0.78f, -0.6f), V(0, 0.82f, -0.95f));
                Shape.Pair(V(0.11f, 0.72f, -0.3f), V(0.05f, 0.18f, 0.4f), 0.02f, Paint, 2);
                Fender(0, -axle, wheel, 0.2f, 55, 140, Paint);
                Fender(0, axle, wheel, 0.17f, 35, 125, Paint);
                Forks(wheel, axle, 1.08f, 0.5f);
                Handlebar(1.16f, 0.5f, 0.4f);
                Headlamp(1.0f, 0.66f, 0.11f);
                Shape.Box(V(0, 0.82f, -1.08f), V(0.14f, 0.08f, 0.06f), 0.02f, Red, 2);
                Shape.Pair(V(0.22f, 0.36f, 0.06f), V(0.16f, 0.035f, 0.07f), 0.015f, Dark);
            }

            public void SportBike()
            {
                const float wheel = 0.4f, axle = 0.704f;
                Wheel(0.001f, wheel, -axle, wheel, 0.19f, 6);
                Wheel(-0.001f, wheel, axle, wheel, 0.15f, 6);
                Motor(wheel, axle);
                // A full fairing with a screen, and a tail that kicks up behind the seat.
                Pod(Paint, (-0.1f, 0.62f, 0.12f, 0.2f), (0.2f, 0.66f, 0.2f, 0.27f), (0.55f, 0.78f, 0.21f, 0.25f), (0.82f, 0.86f, 0.14f, 0.16f), (0.93f, 0.86f, 0.06f, 0.07f));
                Pod(Paint, (-0.1f, 0.88f, 0.12f, 0.09f), (0.14f, 0.96f, 0.18f, 0.13f), (0.4f, 0.95f, 0.14f, 0.1f));
                Pod(Trim, (-0.2f, 0.4f, 0.1f, 0.06f), (0.15f, 0.36f, 0.17f, 0.1f), (0.45f, 0.46f, 0.1f, 0.08f));
                Pod(Dark, (-0.6f, 0.9f, 0.1f, 0.035f), (-0.35f, 0.87f, 0.13f, 0.05f), (-0.08f, 0.9f, 0.09f, 0.04f));
                Pod(Paint, (-1.16f, 1.05f, 0.04f, 0.04f), (-0.9f, 1.0f, 0.11f, 0.09f), (-0.6f, 0.86f, 0.13f, 0.08f));
                Pod(Glass, (0.55f, 1.06f, 0.15f, 0.03f), (0.72f, 1.14f, 0.11f, 0.09f), (0.84f, 1.02f, 0.08f, 0.04f));
                Shape.Pair(V(0.202f, 0.74f, 0.42f), V(0.012f, 0.07f, 0.5f), 0.004f, White, 0, Quaternion.Euler(-22, 0, 0));
                Fender(0, axle, wheel, 0.18f, 45, 135, Paint);
                Forks(wheel, axle, 0.98f, 0.52f);
                Handlebar(1.02f, 0.52f, 0.33f);
                Shape.Pair(V(0.07f, 0.88f, 0.89f), V(0.09f, 0.045f, 0.05f), 0.018f, Lens, 2, Quaternion.Euler(-12, 0, 0));
                Shape.Box(V(0, 1.04f, -1.17f), V(0.12f, 0.05f, 0.04f), 0.015f, Red, 2);
                Shape.Pair(V(0.2f, 0.4f, -0.16f), V(0.12f, 0.03f, 0.06f), 0.012f, Dark);
            }

            public void Scooter()
            {
                const float wheel = 0.25f, axle = 0.576f;
                Wheel(0.001f, wheel, -axle, wheel, 0.13f, 5);
                Wheel(-0.001f, wheel, axle, wheel, 0.11f, 5);
                // A step-through: leg shield, flat footboard, and a rounded tail over the engine.
                Pod(Paint, (-0.85f, 0.62f, 0.08f, 0.08f), (-0.68f, 0.55f, 0.2f, 0.19f), (-0.42f, 0.54f, 0.23f, 0.23f), (-0.18f, 0.52f, 0.2f, 0.2f), (-0.08f, 0.4f, 0.12f, 0.09f));
                Pod(Dark, (-0.74f, 0.8f, 0.09f, 0.035f), (-0.5f, 0.82f, 0.14f, 0.055f), (-0.22f, 0.8f, 0.11f, 0.05f), (-0.14f, 0.76f, 0.05f, 0.03f));
                Shape.Box(V(0, 0.27f, 0.1f), V(0.38f, 0.07f, 0.62f), 0.03f, Paint, Steps);
                Shape.Box(V(0, 0.31f, 0.1f), V(0.28f, 0.02f, 0.5f), 0.008f, Dark, 1);
                Shape.Box(V(0, 0.68f, 0.48f), V(0.44f, 0.8f, 0.09f), 0.045f, Paint, Steps, Quaternion.Euler(-13, 0, 0));
                Fender(0, axle, wheel, 0.17f, 30, 150, Paint);
                Shape.Tube(0.03f, Chrome, 10, V(0, wheel + 0.2f, axle - 0.01f), V(0, 1.14f, 0.4f));
                foreach (var side in new[] { -1f, 1f }) Shape.Tube(0.018f, Chrome, 8, V(side * 0.07f, wheel, axle), V(side * 0.05f, 0.52f, 0.55f));
                Shape.Box(V(0, 1.14f, 0.42f), V(0.24f, 0.13f, 0.15f), 0.06f, Paint, Steps);
                Headlamp(1.13f, 0.52f, 0.06f);
                Handlebar(1.18f, 0.4f, 0.33f);
                Shape.Box(V(0, 0.62f, -0.88f), V(0.13f, 0.07f, 0.04f), 0.02f, Red, 2);
                Shape.Tube(0.045f, Chrome, 10, V(0.17f, 0.24f, -0.25f), V(0.19f, 0.3f, -0.72f));
            }

            public void Bicycle()
            {
                const float wheel = 0.35f, axle = 0.576f;
                Spoked(-axle, wheel, 0.022f, 20);
                Spoked(axle, wheel, 0.022f, 20);
                Vector3 crank = V(0, 0.36f, -0.08f), saddle = V(0, 0.9f, -0.26f), head = V(0, 0.9f, 0.43f), neck = V(0, 0.72f, 0.48f);
                Shape.Tube(0.022f, Paint, 8, saddle - V(0, 0.06f, -0.012f), head - V(0, 0.04f, 0));
                Shape.Tube(0.026f, Paint, 8, crank, neck);
                Shape.Tube(0.024f, Paint, 8, crank, saddle);
                Shape.Tube(0.028f, Paint, 8, neck - V(0, 0.04f, -0.01f), head + V(0, 0.03f, -0.008f));
                foreach (var side in new[] { -0.04f, 0.04f })
                {
                    Shape.Tube(0.012f, Paint, 6, crank, V(side, wheel, -axle));
                    Shape.Tube(0.012f, Paint, 6, saddle - V(0, 0.08f, -0.015f), V(side, wheel, -axle));
                    Shape.Tube(0.015f, Paint, 6, neck - V(0, 0.04f, -0.01f), V(side, wheel + 0.18f, axle - 0.04f), V(side, wheel, axle));
                }
                Shape.Tube(0.016f, Chrome, 6, saddle - V(0, 0.02f, 0), saddle + V(0, 0.1f, -0.02f));
                Pod(Dark, (-0.42f, 1.03f, 0.07f, 0.028f), (-0.3f, 1.02f, 0.06f, 0.028f), (-0.14f, 1.02f, 0.022f, 0.018f));
                Shape.Tube(0.018f, Chrome, 8, head, head + V(0, 0.18f, 0.05f));
                Handlebar(1.09f, 0.49f, 0.28f);
                Shape.Lathe(crank, Vector3.right, new[] { (0.045f, 0.1f), (0.055f, 0.1f), (0.055f, 0f) }, Far ? 8 : 20, Chrome);
                Shape.Tube(0.012f, Chrome, 6, crank + V(0.07f, 0, 0), crank + V(0.07f, -0.15f, 0.06f));
                Shape.Tube(0.012f, Chrome, 6, crank - V(0.07f, 0, 0), crank - V(0.07f, -0.15f, 0.06f));
                Shape.Box(crank + V(0.13f, -0.15f, 0.06f), V(0.11f, 0.03f, 0.08f), 0.01f, Dark, 1);
                Shape.Box(crank - V(0.13f, -0.15f, 0.06f), V(0.11f, 0.03f, 0.08f), 0.01f, Dark, 1);
                if (Far) return;
                Shape.Tube(0.006f, Dark, 4, V(0.05f, 0.46f, -0.09f), V(0.04f, wheel + 0.05f, -axle), V(0.04f, wheel - 0.05f, -axle), V(0.05f, 0.26f, -0.09f));
            }

            public void Quad()
            {
                const float wheel = 0.3f, axle = 0.608f;
                foreach (var z in new[] { -axle, axle })
                foreach (var x in new[] { -0.5f, 0.5f })
                    Wheel(x, wheel, z, wheel, 0.3f, 4);
                Shape.Box(V(0, 0.48f, 0), V(0.56f, 0.28f, 1.3f), 0.09f, Dark, Steps);
                Pod(Paint, (-0.1f, 0.74f, 0.16f, 0.1f), (0.2f, 0.8f, 0.3f, 0.15f), (0.55f, 0.76f, 0.26f, 0.12f), (0.86f, 0.68f, 0.18f, 0.07f));
                Pod(Dark, (-0.72f, 0.76f, 0.16f, 0.045f), (-0.4f, 0.76f, 0.22f, 0.07f), (-0.05f, 0.8f, 0.14f, 0.055f));
                foreach (var z in new[] { -axle, axle })
                foreach (var x in new[] { -0.52f, 0.52f })
                    Fender(x, z, wheel, 0.34f, 35, 145, Paint);
                Shape.Tube(0.03f, Chrome, 8, V(0, 0.8f, 0.55f), V(0, 1.05f, 0.48f));
                Handlebar(1.07f, 0.48f, 0.4f);
                Headlamp(0.84f, 0.84f, 0.09f);
                Shape.Box(V(0, 0.72f, -0.95f), V(0.34f, 0.04f, 0.34f), 0.015f, Metal, 1);
                Shape.Tube(0.025f, Metal, 8, V(-0.3f, 0.45f, 0.82f), V(-0.3f, 0.62f, 0.95f), V(0.3f, 0.62f, 0.95f), V(0.3f, 0.45f, 0.82f));
                Shape.Box(V(0, 0.66f, -0.92f), V(0.16f, 0.07f, 0.04f), 0.015f, Red, 1);
                Shape.Tube(0.04f, Chrome, 10, V(0.24f, 0.45f, -0.3f), V(0.26f, 0.5f, -0.98f));
            }

            public void Kart()
            {
                const float wheel = 0.2f, axle = 0.576f;
                foreach (var z in new[] { -axle, axle })
                foreach (var x in new[] { -0.5f, 0.5f })
                    Wheel(x, wheel, z, wheel, z < 0 ? 0.22f : 0.16f, 5);
                Shape.Box(V(0, 0.17f, 0), V(0.74f, 0.05f, 1.66f), 0.02f, Dark, 1);
                Shape.Tube(0.028f, Metal, 8, V(-0.42f, 0.2f, -0.82f), V(-0.42f, 0.2f, 0.82f), V(0.42f, 0.2f, 0.82f), V(0.42f, 0.2f, -0.82f), V(-0.42f, 0.2f, -0.82f));
                Pod(Paint, (0.42f, 0.28f, 0.34f, 0.07f), (0.65f, 0.32f, 0.3f, 0.12f), (0.95f, 0.22f, 0.22f, 0.05f));
                Shape.Pair(V(0.4f, 0.27f, -0.02f), V(0.16f, 0.14f, 0.62f), 0.06f, Paint, Steps);
                // A bucket seat, the wheel on its column, the motor behind and a bumper at each end.
                Shape.Box(V(0, 0.27f, -0.36f), V(0.44f, 0.09f, 0.34f), 0.04f, Dark, Steps);
                Shape.Box(V(0, 0.5f, -0.52f), V(0.46f, 0.46f, 0.08f), 0.04f, Dark, Steps, Quaternion.Euler(-14, 0, 0));
                Shape.Tube(0.02f, Chrome, 8, V(0, 0.3f, 0.42f), V(0, 0.6f, 0.2f));
                var ring = Enumerable.Range(0, 17).Select(i => V(Mathf.Cos(i * Mathf.PI / 8) * 0.15f, 0.62f + Mathf.Sin(i * Mathf.PI / 8) * 0.13f, 0.19f - Mathf.Sin(i * Mathf.PI / 8) * 0.075f)).ToArray();
                Shape.Tube(0.02f, Dark, 8, ring);
                Shape.Box(V(0, 0.34f, -0.75f), V(0.46f, 0.26f, 0.26f), 0.06f, Metal, Steps);
                Shape.Tube(0.04f, Chrome, 10, V(0.2f, 0.4f, -0.76f), V(0.28f, 0.42f, -0.98f));
                Shape.Box(V(0, 0.23f, 0.94f), V(1.08f, 0.09f, 0.09f), 0.04f, Chrome, 2);
                Shape.Box(V(0, 0.23f, -0.94f), V(1.08f, 0.09f, 0.09f), 0.04f, Chrome, 2);
            }

            public void Helicopter()
            {
                // A rounded cabin with a glazed nose, a boom tapering to the fin, and skids.
                Cabin3D();
                Pod(Trim, (-1.0f, 2.22f, 0.2f, 0.12f), (-0.4f, 2.32f, 0.45f, 0.22f), (0.4f, 2.3f, 0.42f, 0.2f), (0.75f, 2.2f, 0.2f, 0.1f));
                Shape.Tube(0.09f, Dark, 10, V(0, 2.4f, 0), V(0, 2.78f, 0));
                Pod(Paint, (-4.6f, 1.76f, 0.07f, 0.08f), (-3.0f, 1.72f, 0.14f, 0.15f), (-1.5f, 1.66f, 0.28f, 0.3f));
                Pod(Paint, (-4.85f, 2.55f, 0.04f, 0.24f), (-4.55f, 2.2f, 0.06f, 0.6f), (-4.25f, 1.82f, 0.05f, 0.22f));
                Shape.Box(V(0, 1.75f, -4.0f), V(1.4f, 0.05f, 0.34f), 0.02f, Trim, 2);
                Shape.Tube(0.05f, Metal, 8, V(0.02f, 2.2f, -4.6f), V(0.16f, 2.2f, -4.6f));
                Shape.Box(V(0.15f, 2.2f, -4.6f), V(0.025f, 1.15f, 0.11f), 0.01f, Dark, 1, Quaternion.Euler(35, 0, 0));
                Shape.Box(V(0.15f, 2.2f, -4.6f), V(0.025f, 1.15f, 0.11f), 0.01f, Dark, 1, Quaternion.Euler(-55, 0, 0));
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.06f, Metal, 10, V(side * 0.9f, 0.1f, -1.4f), V(side * 0.9f, 0.1f, 1.6f), V(side * 0.9f, 0.28f, 1.95f));
                    foreach (var z in new[] { -0.6f, 0.9f }) Shape.Tube(0.045f, Metal, 8, V(side * 0.9f, 0.1f, z), V(side * 0.7f, 0.72f, z));
                }
                Shape.Lathe(V(0, 1.05f, 1.75f), Vector3.forward, new[] { (-0.08f, 0.1f), (0.04f, 0.09f), (0.08f, 0f) }, 12, Lens);
                Shape.Box(V(0, 2.02f, -4.62f), V(0.06f, 0.06f, 0.06f), 0.02f, Red, 1);
            }

            /// The cabin is one egg-shaped skin whose front and side panels are glass.
            void Cabin3D()
            {
                var sections = new (float z, float y, float half, float tall)[]
                {
                    (-1.75f, 1.6f, 0.28f, 0.3f), (-1.35f, 1.5f, 0.72f, 0.66f), (-0.8f, 1.42f, 1.0f, 0.9f), (-0.15f, 1.4f, 1.1f, 0.98f), (-0.05f, 1.4f, 1.1f, 0.98f),
                    (0.55f, 1.4f, 1.08f, 0.96f), (1.15f, 1.36f, 0.92f, 0.82f), (1.55f, 1.3f, 0.66f, 0.6f), (1.8f, 1.24f, 0.3f, 0.3f), (1.86f, 1.22f, 0.02f, 0.02f),
                };
                var n = Far ? 12 : 32;
                var rows = sections.Select(s => Enumerable.Range(0, n + 1).Select(i => V(Mathf.Cos(i * Mathf.PI * 2 / n) * s.half, s.y + Mathf.Sin(i * Mathf.PI * 2 / n) * s.tall, s.z)).ToArray()).ToArray();
                Shape.Skin(rows, (r, c) =>
                {
                    var high = Mathf.Sin((c + 0.5f) * Mathf.PI * 2 / n);
                    var z = (sections[r].z + sections[r + 1].z) / 2;
                    if (z > -0.02f && high > -0.3f) return Mathf.Abs(c - n / 4) < 1 ? Paint : Glass;
                    return z is < -0.12f and > -1.1f && high is > -0.05f and < 0.65f ? Glass : Paint;
                }, point => V(0, 1.4f, point.z * 0.6f));
                Shape.Cap(rows[0].Take(n).ToList(), Vector3.back, Paint);
            }

            // ---- Boats ----

            /// A boat's skin: sections give the half-beam, keel and gunwale at each station from stern to bow.
            Vector3[][] Planking(params (float z, float half, float keel, float rail)[] sections) => sections.Select(s => new[]
            {
                V(-s.half, s.rail, s.z), V(-s.half * 0.95f, Mathf.Lerp(s.keel, s.rail, 0.55f), s.z), V(-s.half * 0.7f, Mathf.Lerp(s.keel, s.rail, 0.14f), s.z), V(0, s.keel, s.z),
                V(s.half * 0.7f, Mathf.Lerp(s.keel, s.rail, 0.14f), s.z), V(s.half * 0.95f, Mathf.Lerp(s.keel, s.rail, 0.55f), s.z), V(s.half, s.rail, s.z),
            }).ToArray();

            public void Rowboat()
            {
                var stations = new (float z, float half, float keel, float rail)[]
                { (-1.55f, 0.5f, 0.14f, 0.6f), (-1.0f, 0.7f, 0.05f, 0.56f), (0, 0.76f, 0.02f, 0.55f), (0.8f, 0.66f, 0.05f, 0.58f), (1.35f, 0.4f, 0.16f, 0.66f), (1.7f, 0.03f, 0.4f, 0.74f) };
                var outside = Planking(stations);
                var inside = Planking(stations.Select(s => (s.z * 0.96f, Mathf.Max(0.01f, s.half - 0.07f), s.keel + 0.09f, s.rail - 0.005f)).ToArray());
                Shape.Skin(outside, (_, _) => Paint, point => V(0, point.y + 0.4f, point.z * 0.9f));
                Shape.Skin(inside, (_, _) => Accent, point => point + (point - V(0, 0.7f, point.z)));
                Shape.Cap(outside[0], Vector3.back, Paint);
                foreach (var side in new[] { 0, 6 }) Shape.Tube(0.04f, Trim, 8, outside.Select(row => row[side]).ToArray());
                foreach (var z in new[] { -1.15f, -0.45f, 0.65f }) Shape.Box(V(0, 0.42f, z), V(1.3f, 0.06f, 0.24f), 0.02f, Accent, 1);
                Shape.Tube(0.035f, Trim, 8, V(-0.5f, 0.6f, -1.55f), V(0.5f, 0.6f, -1.55f));
                foreach (var side in new[] { -1f, 1f })
                {
                    Shape.Tube(0.028f, Accent, 8, V(side * 0.25f, 0.66f, 0.1f), V(side * 1.55f, 0.6f, 0.1f));
                    Shape.Box(V(side * 1.75f, 0.6f, 0.1f), V(0.44f, 0.03f, 0.17f), 0.012f, Accent, 1);
                    Shape.Tube(0.025f, Metal, 6, V(side * 0.72f, 0.56f, 0.1f), V(side * 0.72f, 0.68f, 0.1f));
                }
            }

            public void Speedboat()
            {
                var stations = new (float z, float half, float keel, float rail)[]
                { (-2.55f, 0.95f, 0.12f, 0.8f), (-1.0f, 1.04f, 0.04f, 0.8f), (0.5f, 1.02f, 0.03f, 0.82f), (1.6f, 0.82f, 0.12f, 0.86f), (2.3f, 0.45f, 0.3f, 0.9f), (2.75f, 0.02f, 0.66f, 0.93f) };
                var hull = Planking(stations);
                Shape.Skin(hull, (_, c) => c is 0 or 5 ? Paint : White, point => V(0, point.y + 0.6f, point.z * 0.9f));
                Shape.Cap(hull[0], Vector3.back, Paint);
                // Foredeck over the bow, side decks round the open cockpit.
                var deck = stations.Where(s => s.z >= 0.4f).Select(s => new[] { V(-s.half, s.rail, s.z), V(-s.half * 0.5f, s.rail + 0.07f, s.z), V(0, s.rail + 0.09f, s.z), V(s.half * 0.5f, s.rail + 0.07f, s.z), V(s.half, s.rail, s.z) }).ToArray();
                Shape.Skin(deck, (_, c) => c is 0 or 3 ? Paint : White, point => V(point.x, 0, point.z));
                Shape.Pair(V(0.93f, 0.8f, -1.05f), V(0.18f, 0.07f, 3.0f), 0.03f, White);
                Shape.Box(V(0, 0.47f, -1.05f), V(1.75f, 0.06f, 2.9f), 0.02f, Accent, 1);
                Shape.Box(V(0, 0.82f, -2.45f), V(1.9f, 0.08f, 0.24f), 0.03f, White, 2);
                foreach (var side in new[] { 0, 6 }) Shape.Tube(0.035f, Chrome, 8, hull.Select(row => row[side]).ToArray());
                Shape.Box(V(0, 1.12f, 0.4f), V(1.6f, 0.42f, 0.04f), 0.015f, Glass, 1, Quaternion.Euler(-35, 0, 0));
                Shape.Tube(0.022f, Chrome, 8, V(-0.84f, 0.9f, 0.55f), V(-0.8f, 1.31f, 0.27f), V(0.8f, 1.31f, 0.27f), V(0.84f, 0.9f, 0.55f));
                foreach (var z in new[] { -0.75f, -1.8f })
                {
                    Shape.Box(V(0, 0.7f, z), V(1.45f, 0.2f, 0.46f), 0.08f, Dark, Steps);
                    Shape.Box(V(0, 0.95f, z - 0.22f), V(1.45f, 0.42f, 0.12f), 0.05f, Dark, Steps, Quaternion.Euler(-10, 0, 0));
                }
                Shape.Box(V(0, 0.98f, -2.78f), V(0.46f, 0.55f, 0.46f), 0.15f, Dark, Steps);
                Shape.Box(V(0, 1.27f, -2.78f), V(0.48f, 0.06f, 0.48f), 0.025f, Chrome, 1);
                Shape.Box(V(0, 0.45f, -2.8f), V(0.14f, 0.6f, 0.2f), 0.04f, Dark, 1);
            }

            public void JetSki()
            {
                var stations = new (float z, float half, float keel, float rail)[]
                { (-1.2f, 0.45f, 0.08f, 0.45f), (-0.4f, 0.52f, 0.03f, 0.47f), (0.5f, 0.48f, 0.04f, 0.5f), (1.05f, 0.28f, 0.16f, 0.54f), (1.42f, 0.02f, 0.4f, 0.56f) };
                var hull = Planking(stations);
                Shape.Skin(hull, (_, c) => c is 0 or 5 ? Paint : White, point => V(0, point.y + 0.5f, point.z * 0.9f));
                Shape.Cap(hull[0], Vector3.back, Paint);
                var deck = stations.Select(s => new[] { V(-s.half, s.rail, s.z), V(-s.half * 0.6f, s.rail + 0.08f, s.z), V(0, s.rail + 0.1f, s.z), V(s.half * 0.6f, s.rail + 0.08f, s.z), V(s.half, s.rail, s.z) }).ToArray();
                Shape.Skin(deck, (_, _) => Paint, point => V(point.x, 0, point.z));
                Shape.Pair(V(0.36f, 0.56f, -0.55f), V(0.2f, 0.04f, 1.1f), 0.015f, Dark);
                Pod(Dark, (-1.05f, 0.68f, 0.12f, 0.08f), (-0.6f, 0.72f, 0.18f, 0.12f), (-0.05f, 0.72f, 0.16f, 0.12f), (0.15f, 0.66f, 0.1f, 0.07f));
                Pod(Paint, (0.15f, 0.7f, 0.16f, 0.12f), (0.42f, 0.8f, 0.24f, 0.2f), (0.75f, 0.68f, 0.26f, 0.13f), (1.1f, 0.6f, 0.12f, 0.06f));
                Shape.Box(V(0, 0.99f, 0.58f), V(0.28f, 0.14f, 0.03f), 0.012f, Glass, 1, Quaternion.Euler(-40, 0, 0));
                Shape.Tube(0.035f, Chrome, 8, V(0, 0.9f, 0.45f), V(0, 1.07f, 0.4f));
                Handlebar(1.07f, 0.4f, 0.36f);
                Shape.Box(V(0, 0.45f, -1.25f), V(0.5f, 0.1f, 0.12f), 0.04f, Dark, 2);
            }
        }
    }
}
