using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OpenTown
{
    /// How each model of vehicle is put together from primitives.
    public partial class Vehicle
    {
        void CreateModel()
        {
            Color dark = new(0.12f, 0.12f, 0.14f), glass = new(0.65f, 0.85f, 0.95f), chrome = new(0.8f, 0.82f, 0.85f),
                lamp = new(1, 0.95f, 0.7f), red = new(0.85f, 0.1f, 0.1f), trim = Color.Lerp(bodyPaint, Color.black, 0.35f);
            var t = model;
            GameObject Box(float x, float y, float z, float sx, float sy, float sz, Color color, float tilt = 0)
            {
                var part = Build.Part(t, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), color);
                part.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
                return part;
            }
            // The same part on both sides.
            void Pair(float x, float y, float z, float sx, float sy, float sz, Color color, float tilt = 0)
            {
                Box(x, y, z, sx, sy, sz, color, tilt);
                Box(-x, y, z, sx, sy, sz, color, tilt);
            }
            void Ball(float x, float y, float z, float sx, float sy, float sz, Color color) =>
                Build.Part(t, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(sx, sy, sz), color);
            // A cylinder lying along Z (or along X when across is set).
            void Tube(float x, float y, float z, float width, float length, Color color, bool across = false) =>
                Build.Part(t, PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(width, length / 2, width), color)
                    .transform.localRotation = across ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(90, 0, 0);
            void Wheel(float x, float z, float radius, float width, bool spoked = false)
            {
                Tube(x, radius, z, radius * 2, width, dark, across: true);
                Tube(x, radius, z, radius * (spoked ? 1.7f : 1.1f), width + 0.02f, spoked ? new Color(0.75f, 0.76f, 0.78f, 0.35f) : chrome, across: true);
                if (spoked) Tube(x, radius, z, 0.1f, width + 0.06f, chrome, across: true);
            }

            var wheel = 0.4f;
            var axle = size.z * 0.32f;
            switch (Kind)
            {
                case VehicleKind.Truck:
                    wheel = 0.5f;
                    Box(0, 0.62f, -0.2f, 2.1f, 0.26f, 6, dark);
                    // Cab, with a raked windscreen above the grille.
                    Box(0, 1.2f, 2.35f, 2.3f, 1.1f, 1.7f, bodyPaint);
                    Box(0, 2, 2.2f, 2.3f, 0.6f, 1.4f, bodyPaint);
                    Box(0, 2.34f, 2.1f, 2.1f, 0.12f, 1.2f, trim);
                    Box(0, 1.95f, 2.98f, 2.05f, 0.62f, 0.06f, glass, tilt: -14);
                    Pair(1.155f, 1.95f, 2.3f, 0.02f, 0.46f, 0.9f, glass);
                    Pair(1.16f, 1.25f, 2.3f, 0.015f, 0.9f, 0.02f, dark);
                    Pair(1.3f, 1.9f, 2.95f, 0.12f, 0.3f, 0.06f, dark);
                    Box(0, 1.05f, 3.21f, 1.5f, 0.5f, 0.04f, dark);
                    Pair(0.9f, 1.05f, 3.21f, 0.34f, 0.26f, 0.05f, lamp);
                    Box(0, 0.6f, 3.25f, 2.4f, 0.26f, 0.14f, chrome);
                    // The box body, edged and striped in the truck's colour.
                    Box(0, 1.85f, -0.95f, 2.4f, 2.1f, 4.4f, Color.white);
                    Pair(1.205f, 1.35f, -0.95f, 0.01f, 0.3f, 4.4f, bodyPaint);
                    Pair(1.17f, 1.85f, 1.22f, 0.08f, 2.14f, 0.08f, chrome);
                    Pair(1.17f, 1.85f, -3.12f, 0.08f, 2.14f, 0.08f, chrome);
                    Box(0, 2.9f, -0.95f, 2.44f, 0.06f, 4.44f, chrome);
                    Box(0, 1.85f, -3.16f, 0.03f, 2, 0.02f, dark);
                    Pair(0.25f, 1.6f, -3.17f, 0.04f, 0.4f, 0.03f, chrome);
                    Pair(0.95f, 0.72f, -3.17f, 0.3f, 0.16f, 0.04f, red);
                    Box(0, 0.5f, -3.2f, 2.3f, 0.14f, 0.1f, dark);
                    Tube(0.95f, 0.62f, 0.6f, 0.44f, 1, chrome);
                    Pair(1.1f, 0.62f, -2.75f, 0.03f, 0.5f, 0.5f, dark);
                    break;
                case VehicleKind.Motorcycle:
                    Box(0, 0.5f, 0.02f, 0.3f, 0.34f, 0.5f, dark);
                    Pair(0.17f, 0.5f, 0.02f, 0.06f, 0.2f, 0.3f, chrome);
                    Ball(0, 0.9f, 0.22f, 0.4f, 0.32f, 0.72f, bodyPaint);
                    Box(0, 0.88f, -0.36f, 0.3f, 0.1f, 0.72f, dark);
                    Box(0, 0.8f, -0.78f, 0.22f, 0.05f, 0.5f, bodyPaint, tilt: 12);
                    Box(0, 0.74f, -1.0f, 0.16f, 0.07f, 0.04f, red);
                    Box(0, 0.68f, -0.3f, 0.1f, 0.1f, 0.9f, trim);
                    // Forks from the handlebars down to the front axle, and a swing arm to the back one.
                    Pair(0.1f, 0.78f, 0.6f, 0.05f, 0.82f, 0.05f, chrome, tilt: 17);
                    Pair(0.09f, 0.42f, -0.42f, 0.04f, 0.06f, 0.6f, dark);
                    Box(0, 0.85f, 0.72f, 0.2f, 0.05f, 0.42f, bodyPaint, tilt: -8);
                    Box(0, 1.15f, 0.5f, 0.8f, 0.05f, 0.05f, chrome);
                    Pair(0.36f, 1.15f, 0.5f, 0.12f, 0.07f, 0.07f, dark);
                    Pair(0.3f, 1.27f, 0.52f, 0.1f, 0.07f, 0.02f, chrome);
                    Ball(0, 1.02f, 0.66f, 0.2f, 0.2f, 0.16f, lamp);
                    Tube(0.2f, 0.4f, -0.5f, 0.1f, 0.9f, chrome);
                    Pair(0.2f, 0.36f, 0.05f, 0.14f, 0.03f, 0.1f, dark);
                    break;
                case VehicleKind.Bicycle:
                    wheel = 0.35f;
                    // A diamond frame: top tube, down tube, seat tube and stays, with the fork ahead.
                    Box(0, 0.86f, 0.12f, 0.05f, 0.05f, 0.76f, bodyPaint, tilt: -6);
                    Box(0, 0.63f, 0.13f, 0.05f, 0.05f, 0.78f, bodyPaint, tilt: 42);
                    Box(0, 0.68f, -0.2f, 0.05f, 0.62f, 0.05f, bodyPaint, tilt: -12);
                    Pair(0.04f, 0.37f, -0.36f, 0.03f, 0.03f, 0.46f, bodyPaint);
                    Pair(0.04f, 0.6f, -0.42f, 0.03f, 0.03f, 0.62f, bodyPaint, tilt: -50);
                    Pair(0.045f, 0.62f, axle - 0.04f, 0.03f, 0.6f, 0.03f, bodyPaint, tilt: 14);
                    Box(0, 1, 0.46f, 0.05f, 0.24f, 0.05f, dark, tilt: 14);
                    Box(0, 1.1f, 0.48f, 0.56f, 0.04f, 0.04f, chrome);
                    Pair(0.25f, 1.1f, 0.48f, 0.1f, 0.055f, 0.055f, dark);
                    Ball(0, 1.02f, -0.27f, 0.2f, 0.07f, 0.32f, dark);
                    Tube(0, 0.36f, -0.12f, 0.2f, 0.03f, chrome, across: true);
                    Box(0.1f, 0.3f, -0.07f, 0.03f, 0.2f, 0.03f, chrome);
                    Box(-0.1f, 0.42f, -0.17f, 0.03f, 0.2f, 0.03f, chrome);
                    Box(0.16f, 0.2f, -0.07f, 0.1f, 0.03f, 0.07f, dark);
                    Box(-0.16f, 0.52f, -0.17f, 0.1f, 0.03f, 0.07f, dark);
                    break;
                case VehicleKind.Helicopter:
                    Ball(0, 1.4f, 0, 2.2f, 2.1f, 3.6f, bodyPaint);
                    Ball(0, 1.55f, 1, 1.9f, 1.5f, 1.9f, glass);
                    Pair(1.02f, 1.3f, -0.1f, 0.06f, 1.1f, 0.03f, trim);
                    Pair(1.08f, 1.05f, -0.4f, 0.02f, 0.22f, 2.2f, trim);
                    Box(0, 2.2f, -0.2f, 0.9f, 0.4f, 1.6f, trim);
                    Build.Part(t, PrimitiveType.Cylinder, new Vector3(0, 2.55f, 0), new Vector3(0.2f, 0.25f, 0.2f), dark);
                    // The tail boom narrows toward the fin, which carries the tail rotor.
                    Tube(0, 1.7f, -2.3f, 0.42f, 2.2f, bodyPaint);
                    Tube(0, 1.72f, -3.9f, 0.26f, 1.6f, bodyPaint);
                    Box(0, 2.15f, -4.55f, 0.1f, 1.3f, 0.55f, bodyPaint, tilt: -18);
                    Box(0, 1.75f, -4.2f, 1.3f, 0.06f, 0.4f, trim);
                    Box(0.12f, 2.2f, -4.6f, 0.03f, 1.1f, 0.12f, dark, tilt: 35);
                    Box(0.12f, 2.2f, -4.6f, 0.03f, 1.1f, 0.12f, dark, tilt: -55);
                    Ball(0, 1.05f, 1.72f, 0.2f, 0.2f, 0.2f, lamp);
                    foreach (var x in new[] { -0.9f, 0.9f })
                    {
                        Tube(x, 0.12f, 0.2f, 0.12f, 3.2f, dark);
                        Box(x, 0.2f, 1.86f, 0.1f, 0.1f, 0.3f, dark, tilt: -35);
                        foreach (var z in new[] { -0.6f, 0.9f }) Box(x * 0.92f, 0.4f, z, 0.07f, 0.6f, 0.07f, dark);
                    }
                    rotor = Build.Group(t, "Rotor", Build.ActorLayer);
                    rotor.localPosition = Vector3.up * 2.8f;
                    Build.Part(rotor, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.06f, 0.5f), chrome);
                    Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(9, 0.05f, 0.32f), dark);
                    Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(0.32f, 0.05f, 9), dark);
                    return;
                case VehicleKind.Rowboat:
                    // A clinker hull, two thwarts and a pair of oars resting on the gunwales.
                    Ball(0, 0.28f, 0, 1.45f, 0.7f, 3.4f, bodyPaint);
                    Box(0, 0.5f, 0, 1.2f, 0.16f, 2.9f, new Color(0.75f, 0.6f, 0.4f));
                    Pair(0.7f, 0.56f, 0, 0.06f, 0.1f, 2.9f, trim);
                    foreach (var z in new[] { -0.6f, 0.6f }) Box(0, 0.6f, z, 1.3f, 0.05f, 0.28f, new Color(0.6f, 0.45f, 0.28f));
                    Pair(0.95f, 0.66f, 0.1f, 1.5f, 0.05f, 0.05f, new Color(0.6f, 0.45f, 0.28f));
                    Pair(1.65f, 0.62f, 0.1f, 0.4f, 0.03f, 0.16f, new Color(0.6f, 0.45f, 0.28f));
                    return;
                case VehicleKind.Speedboat:
                    // A planing hull with a foredeck, a raked screen, seats and an outboard on the transom.
                    Ball(0, 0.35f, 0.3f, 2.05f, 0.9f, 4.9f, bodyPaint);
                    Box(0, 0.5f, -1.2f, 1.9f, 0.6f, 2.6f, bodyPaint);
                    Box(0, 0.83f, -1.2f, 1.6f, 0.06f, 2.3f, new Color(0.75f, 0.6f, 0.4f));
                    Box(0, 0.83f, 1.2f, 1.7f, 0.08f, 2, trim);
                    Box(0, 1.1f, 0.25f, 1.6f, 0.5f, 0.05f, glass, tilt: -35);
                    Pair(1.03f, 0.6f, -0.2f, 0.02f, 0.16f, 4, Color.white);
                    foreach (var z in new[] { -0.9f, -1.9f }) Box(0, 1, z, 1.4f, 0.3f, 0.5f, dark);
                    Box(0, 0.9f, -2.75f, 0.5f, 0.7f, 0.5f, dark);
                    Box(0, 1.28f, -2.75f, 0.56f, 0.12f, 0.6f, chrome);
                    Box(0, 0.3f, -2.85f, 0.14f, 0.7f, 0.14f, dark);
                    return;
                case VehicleKind.Pickup:
                    wheel = 0.44f;
                    // A cab up front and an open bed with a tailgate behind.
                    Box(0, 0.72f, 0, 1.96f, 0.5f, 4.8f, bodyPaint);
                    Box(0, 1.3f, 0.75f, 1.9f, 0.7f, 1.7f, bodyPaint);
                    Box(0, 1.42f, 0.75f, 1.92f, 0.36f, 1.4f, glass);
                    Box(0, 1.68f, 0.75f, 1.94f, 0.06f, 1.76f, trim);
                    Box(0, 1.02f, 1.95f, 1.9f, 0.12f, 0.9f, bodyPaint, tilt: 4);
                    Pair(0.93f, 1.15f, -1.35f, 0.08f, 0.4f, 2.1f, bodyPaint);
                    Box(0, 1.15f, -2.36f, 1.9f, 0.4f, 0.08f, bodyPaint);
                    Box(0, 0.99f, -1.35f, 1.78f, 0.04f, 2, dark);
                    Box(0, 0.7f, 2.41f, 1.2f, 0.26f, 0.03f, dark);
                    Pair(0.72f, 0.78f, 2.41f, 0.36f, 0.16f, 0.04f, lamp);
                    Pair(0.8f, 0.8f, -2.41f, 0.24f, 0.2f, 0.04f, red);
                    Box(0, 0.48f, 2.43f, 2, 0.18f, 0.14f, chrome);
                    Box(0, 0.48f, -2.43f, 2, 0.18f, 0.14f, chrome);
                    Pair(1.05f, 1.3f, 1.45f, 0.14f, 0.12f, 0.06f, dark);
                    break;
                case VehicleKind.Van:
                    wheel = 0.42f;
                    // One tall box with a short sloping nose, a sliding door line and windows only up front.
                    Box(0, 1.25f, -0.4f, 2.06f, 1.7f, 4.1f, bodyPaint);
                    Box(0, 0.9f, 2.05f, 2.02f, 1, 0.9f, bodyPaint);
                    Box(0, 1.72f, 1.78f, 1.9f, 0.7f, 0.06f, glass, tilt: -24);
                    Pair(1.035f, 1.65f, 1.1f, 0.02f, 0.5f, 0.9f, glass);
                    Pair(1.04f, 1.2f, -0.2f, 0.012f, 1.5f, 0.02f, dark);
                    Pair(1.04f, 1.2f, -2.05f, 0.012f, 1.5f, 0.02f, dark);
                    Pair(1.04f, 1.25f, 0.25f, 0.03f, 0.04f, 0.16f, chrome);
                    Box(0, 2.13f, -0.4f, 2.1f, 0.06f, 4.14f, trim);
                    Box(0, 0.8f, 2.51f, 1.3f, 0.28f, 0.03f, dark);
                    Pair(0.78f, 0.9f, 2.51f, 0.34f, 0.18f, 0.04f, lamp);
                    Pair(0.9f, 1.1f, -2.46f, 0.16f, 0.5f, 0.04f, red);
                    Box(0, 1.25f, -2.46f, 0.02f, 1.6f, 0.02f, dark);
                    Box(0, 0.45f, 2.52f, 2.1f, 0.18f, 0.12f, dark);
                    Box(0, 0.45f, -2.48f, 2.1f, 0.18f, 0.12f, dark);
                    Pair(1.12f, 1.6f, 1.7f, 0.14f, 0.2f, 0.06f, dark);
                    break;
                case VehicleKind.Bus:
                    wheel = 0.52f;
                    // A long body with a band of windows, two doors on the kerb side and a route board on the front.
                    Box(0, 1.75f, 0, 2.56f, 2.5f, 9.5f, bodyPaint);
                    Box(0, 3.03f, 0, 2.4f, 0.1f, 9.2f, Color.white);
                    Box(0, 0.62f, 0, 2.58f, 0.3f, 9.52f, trim);
                    Pair(1.285f, 2.15f, -0.3f, 0.02f, 0.9f, 8, glass);
                    for (var post = 0; post < 7; post++) Pair(1.29f, 2.15f, -3.9f + post * 1.2f, 0.02f, 0.9f, 0.12f, bodyPaint);
                    Box(0, 2.1f, 4.76f, 2.3f, 1.2f, 0.04f, glass);
                    Box(0, 2.85f, 4.77f, 1.6f, 0.26f, 0.04f, dark);
                    Box(0, 2.1f, -4.76f, 2.1f, 0.9f, 0.04f, glass);
                    foreach (var z in new[] { 3.6f, -1.2f }) Box(1.29f, 1.5f, z, 0.02f, 2, 1, dark);
                    Pair(0.9f, 0.95f, 4.77f, 0.4f, 0.2f, 0.04f, lamp);
                    Pair(1, 1, -4.77f, 0.3f, 0.3f, 0.04f, red);
                    Box(0, 0.5f, 4.8f, 2.6f, 0.22f, 0.14f, dark);
                    Box(0, 0.5f, -4.8f, 2.6f, 0.22f, 0.14f, dark);
                    Pair(1.45f, 2.3f, 4.5f, 0.16f, 0.4f, 0.08f, dark);
                    break;
                case VehicleKind.JetSki:
                    // A short hull with a raised saddle, handlebars on a column and a stripe down each side.
                    Ball(0, 0.3f, 0.1f, 1, 0.7f, 2.6f, bodyPaint);
                    Box(0, 0.6f, -0.35f, 0.5f, 0.3f, 1.2f, dark);
                    Box(0, 0.75f, 0.45f, 0.5f, 0.5f, 0.5f, bodyPaint, tilt: -20);
                    Box(0, 1.05f, 0.42f, 0.7f, 0.05f, 0.05f, chrome);
                    Pair(0.32f, 1.05f, 0.42f, 0.1f, 0.07f, 0.07f, dark);
                    Pair(0.5f, 0.42f, 0, 0.02f, 0.1f, 2, Color.white);
                    return;
                case VehicleKind.Taxi:
                    // The ordinary car with a roof light and a chequered band.
                    Box(0, 1.5f, -0.25f, 0.6f, 0.18f, 0.3f, Color.white);
                    for (var check = 0; check < 8; check++) Pair(0.94f, 0.82f, -1.4f + check * 0.4f, 0.01f, 0.1f, 0.2f, check % 2 == 0 ? dark : Color.white);
                    goto default;
                case VehicleKind.Suv:
                    wheel = 0.46f;
                    // Tall and square, with a roof rack and a spare on the back.
                    Box(0, 0.85f, 0, 2, 0.6f, 4.6f, bodyPaint);
                    Box(0, 1.42f, -0.35f, 1.9f, 0.6f, 3.1f, glass);
                    Box(0, 1.75f, -0.35f, 1.96f, 0.08f, 3.2f, bodyPaint);
                    foreach (var z in new[] { -1.85f, -0.9f, 0.1f, 1.15f }) Pair(0.95f, 1.42f, z, 0.07f, 0.6f, 0.09f, bodyPaint);
                    Pair(0.8f, 1.85f, -0.35f, 0.05f, 0.06f, 2.6f, chrome);
                    Box(0, 1.14f, 1.75f, 1.92f, 0.1f, 1.1f, bodyPaint, tilt: 4);
                    Build.Part(t, PrimitiveType.Cylinder, new Vector3(0, 1.05f, -2.4f), new Vector3(0.8f, 0.12f, 0.8f), dark).transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Box(0, 0.8f, 2.31f, 1.3f, 0.3f, 0.03f, dark);
                    Pair(0.75f, 0.9f, 2.31f, 0.34f, 0.2f, 0.04f, lamp);
                    Pair(0.85f, 1, -2.31f, 0.2f, 0.4f, 0.04f, red);
                    Box(0, 0.5f, 2.33f, 2.06f, 0.2f, 0.14f, dark);
                    Box(0, 0.5f, -2.33f, 2.06f, 0.2f, 0.14f, dark);
                    Pair(1.07f, 1.3f, 1, 0.14f, 0.14f, 0.06f, dark);
                    break;
                case VehicleKind.Limo:
                    // A car stretched to three rows of windows, with a chrome strip the whole way along.
                    Box(0, 0.6f, 0, 1.9f, 0.44f, 7, bodyPaint);
                    Box(0, 1.12f, -0.3f, 1.66f, 0.5f, 4.8f, glass);
                    Box(0, 1.39f, -0.3f, 1.72f, 0.06f, 4.7f, bodyPaint);
                    foreach (var z in new[] { -2.65f, -1.5f, -0.3f, 0.9f, 2.05f }) Pair(0.84f, 1.12f, z, 0.06f, 0.5f, 0.1f, bodyPaint);
                    Pair(0.955f, 0.82f, 0, 0.01f, 0.05f, 6.8f, chrome);
                    Box(0, 0.86f, 2.85f, 1.8f, 0.1f, 1.2f, bodyPaint, tilt: 3);
                    Box(0, 0.6f, 3.505f, 1, 0.2f, 0.03f, chrome);
                    Pair(0.7f, 0.66f, 3.505f, 0.34f, 0.14f, 0.04f, lamp);
                    Pair(0.72f, 0.68f, -3.505f, 0.32f, 0.12f, 0.04f, red);
                    Box(0, 0.42f, 3.52f, 1.94f, 0.16f, 0.14f, chrome);
                    Box(0, 0.42f, -3.52f, 1.94f, 0.16f, 0.14f, chrome);
                    break;
                case VehicleKind.Quad:
                    wheel = 0.3f;
                    // A saddle over a wide frame, with mudguards over fat tyres.
                    Box(0, 0.55f, 0, 0.6f, 0.3f, 1.5f, dark);
                    Ball(0, 0.8f, 0.25f, 0.6f, 0.34f, 0.7f, bodyPaint);
                    Box(0, 0.78f, -0.4f, 0.44f, 0.12f, 0.7f, dark);
                    Pair(0.52f, 0.66f, 0.6f, 0.36f, 0.06f, 0.6f, bodyPaint);
                    Pair(0.52f, 0.66f, -0.6f, 0.36f, 0.06f, 0.6f, bodyPaint);
                    Box(0, 1.05f, 0.5f, 0.8f, 0.05f, 0.05f, chrome);
                    Pair(0.36f, 1.05f, 0.5f, 0.12f, 0.07f, 0.07f, dark);
                    Box(0, 0.9f, 0.52f, 0.06f, 0.3f, 0.06f, chrome, tilt: 15);
                    Ball(0, 0.8f, 0.9f, 0.26f, 0.2f, 0.12f, lamp);
                    Box(0, 0.6f, -0.92f, 0.5f, 0.04f, 0.3f, chrome);
                    break;
                case VehicleKind.Kart:
                    wheel = 0.2f;
                    // Barely more than a floor pan, a bucket seat, a wheel and a bumper at each end.
                    Box(0, 0.24f, 0, 0.8f, 0.08f, 1.7f, dark);
                    Box(0, 0.36f, 0.6f, 0.7f, 0.2f, 0.5f, bodyPaint, tilt: -14);
                    Box(0, 0.5f, -0.45f, 0.5f, 0.5f, 0.1f, bodyPaint, tilt: 12);
                    Pair(0.28f, 0.4f, -0.3f, 0.06f, 0.3f, 0.5f, bodyPaint);
                    Box(0, 0.62f, 0.28f, 0.05f, 0.36f, 0.05f, chrome, tilt: -35);
                    Build.Part(t, PrimitiveType.Cylinder, new Vector3(0, 0.76f, 0.16f), new Vector3(0.34f, 0.02f, 0.34f), dark).transform.localRotation = Quaternion.Euler(55, 0, 0);
                    Box(0, 0.34f, -0.72f, 0.5f, 0.3f, 0.3f, chrome);
                    Box(0, 0.26f, 0.93f, 1.1f, 0.08f, 0.08f, chrome);
                    Box(0, 0.26f, -0.93f, 1.1f, 0.08f, 0.08f, chrome);
                    break;
                case VehicleKind.Scooter:
                    wheel = 0.25f;
                    // A step-through: leg shield, flat footboard, and a seat over the engine cover.
                    Box(0, 0.75f, 0.5f, 0.42f, 0.8f, 0.08f, bodyPaint, tilt: -14);
                    Box(0, 0.3f, 0.1f, 0.36f, 0.06f, 0.7f, dark);
                    Ball(0, 0.56f, -0.45f, 0.46f, 0.5f, 0.9f, bodyPaint);
                    Box(0, 0.86f, -0.42f, 0.3f, 0.1f, 0.66f, dark);
                    Box(0, 1.12f, 0.42f, 0.05f, 0.34f, 0.05f, chrome, tilt: -14);
                    Box(0, 1.18f, 0.4f, 0.62f, 0.05f, 0.05f, chrome);
                    Pair(0.27f, 1.18f, 0.4f, 0.1f, 0.07f, 0.07f, dark);
                    Ball(0, 1.02f, 0.58f, 0.2f, 0.18f, 0.12f, lamp);
                    Box(0, 0.52f, 0.62f, 0.2f, 0.05f, 0.4f, bodyPaint, tilt: -10);
                    Box(0, 0.62f, -0.9f, 0.14f, 0.07f, 0.04f, red);
                    break;
                case VehicleKind.SportsCar:
                    wheel = 0.38f;
                    // Low and wide: a sloping bonnet, a small cabin set back under a raked screen, and a rear wing.
                    Box(0, 0.5f, 0, 1.96f, 0.34f, 4.3f, bodyPaint);
                    Box(0, 0.69f, 1.25f, 1.8f, 0.1f, 1.7f, bodyPaint, tilt: 5);
                    Box(0, 0.74f, -1.55f, 1.84f, 0.16f, 1.1f, bodyPaint);
                    Box(0, 0.92f, -0.4f, 1.5f, 0.34f, 1.4f, glass);
                    Box(0, 1.11f, -0.45f, 1.46f, 0.05f, 1.05f, bodyPaint);
                    Box(0, 0.93f, 0.48f, 1.46f, 0.5f, 0.05f, glass, tilt: -55);
                    Pair(0.72f, 0.92f, -1, 0.06f, 0.34f, 0.3f, bodyPaint);
                    Box(0, 1.1f, -1.95f, 1.84f, 0.05f, 0.42f, trim);
                    Pair(0.8f, 0.95f, -1.95f, 0.05f, 0.28f, 0.1f, trim);
                    Pair(0.2f, 0.75f, 1.25f, 0.14f, 0.02f, 1.7f, Color.white, tilt: 5);
                    Pair(0.7f, 0.56f, 2.155f, 0.42f, 0.1f, 0.04f, lamp);
                    Box(0, 0.44f, 2.16f, 1.2f, 0.14f, 0.03f, dark);
                    Box(0, 0.31f, 2.08f, 1.9f, 0.05f, 0.3f, dark);
                    Pair(0.68f, 0.62f, -2.155f, 0.46f, 0.08f, 0.04f, red);
                    Box(0, 0.36f, -2.14f, 1.2f, 0.12f, 0.05f, dark);
                    Tube(0.4f, 0.36f, -2.16f, 0.13f, 0.2f, chrome);
                    Tube(-0.4f, 0.36f, -2.16f, 0.13f, 0.2f, chrome);
                    Pair(0.985f, 0.52f, -0.2f, 0.02f, 0.1f, 1.5f, dark);
                    Pair(0.96f, 0.88f, 0.3f, 0.14f, 0.08f, 0.06f, bodyPaint);
                    break;
                case VehicleKind.SportBike:
                    // A full fairing with a screen, low bars, and a tail that kicks up behind the seat.
                    Box(0, 0.52f, 0, 0.3f, 0.36f, 0.6f, dark);
                    Ball(0, 0.92f, 0.2f, 0.42f, 0.34f, 0.8f, bodyPaint);
                    Box(0, 0.74f, 0.56f, 0.36f, 0.6f, 0.5f, bodyPaint, tilt: 25);
                    Box(0, 0.58f, 0.1f, 0.34f, 0.3f, 0.8f, trim);
                    Box(0, 1.13f, 0.7f, 0.3f, 0.26f, 0.04f, glass, tilt: -30);
                    Box(0, 0.9f, -0.38f, 0.28f, 0.1f, 0.56f, dark);
                    Box(0, 0.99f, -0.85f, 0.24f, 0.14f, 0.5f, bodyPaint, tilt: -12);
                    Box(0, 0.98f, -1.1f, 0.16f, 0.06f, 0.04f, red);
                    Pair(0.1f, 0.74f, 0.62f, 0.05f, 0.74f, 0.05f, chrome, tilt: 22);
                    Box(0, 1.05f, 0.5f, 0.62f, 0.05f, 0.05f, dark);
                    Ball(0, 0.9f, 0.82f, 0.22f, 0.14f, 0.1f, lamp);
                    Tube(0.17f, 0.64f, -0.7f, 0.13f, 0.6f, chrome);
                    Pair(0.09f, 0.42f, -0.42f, 0.04f, 0.06f, 0.6f, dark);
                    break;
                default:
                    // Body with a raised bonnet line, then the cabin: glass with a roof, pillars and a beltline.
                    Box(0, 0.6f, 0, 1.86f, 0.44f, 4.2f, bodyPaint);
                    Box(0, 0.85f, 1.42f, 1.78f, 0.1f, 1.3f, bodyPaint, tilt: 3);
                    Box(0, 0.85f, -1.72f, 1.78f, 0.1f, 0.7f, bodyPaint);
                    Box(0, 1.12f, -0.25f, 1.64f, 0.5f, 2, glass);
                    Box(0, 1.39f, -0.25f, 1.7f, 0.06f, 1.9f, bodyPaint);
                    Box(0, 0.85f, -0.25f, 1.88f, 0.08f, 2.1f, trim);
                    foreach (var z in new[] { -1.22f, -0.2f, 0.72f }) Pair(0.83f, 1.12f, z, 0.06f, 0.5f, 0.08f, bodyPaint);
                    Pair(0.935f, 0.62f, -0.2f, 0.01f, 0.4f, 0.02f, dark);
                    Pair(0.94f, 0.76f, 0.05f, 0.02f, 0.03f, 0.14f, chrome);
                    Pair(0.94f, 0.76f, -0.85f, 0.02f, 0.03f, 0.14f, chrome);
                    Pair(1, 1, 0.68f, 0.14f, 0.1f, 0.06f, bodyPaint);
                    Box(0, 0.6f, 2.105f, 0.9f, 0.16f, 0.03f, dark);
                    Pair(0.68f, 0.66f, 2.105f, 0.34f, 0.14f, 0.04f, lamp);
                    Pair(0.7f, 0.68f, -2.105f, 0.32f, 0.12f, 0.04f, red);
                    Box(0, 0.56f, -2.11f, 0.5f, 0.12f, 0.02f, Color.white);
                    Box(0, 0.42f, 2.12f, 1.9f, 0.16f, 0.14f, dark);
                    Box(0, 0.42f, -2.12f, 1.9f, 0.16f, 0.14f, dark);
                    // Dark arches over each wheel.
                    foreach (var z in new[] { -axle, axle }) Pair(0.935f, 0.52f, z, 0.02f, 0.34f, 1, dark);
                    break;
            }

            wheelTop = wheel * 2;
            // Two wheels in line for anything ridden, bar the quad and the kart, which have four.
            if (ShowsRider && Kind is not (VehicleKind.Quad or VehicleKind.Kart))
            {
                var slim = Kind == VehicleKind.Bicycle;
                Wheel(0, -axle, wheel, slim ? 0.04f : 0.16f, spoked: slim);
                Wheel(0, axle, wheel, slim ? 0.04f : 0.14f, spoked: slim);
                return;
            }
            foreach (var x in new[] { -size.x / 2 + 0.1f, size.x / 2 - 0.1f })
            foreach (var z in new[] { -axle, axle })
                Wheel(x, z, wheel, Kind is VehicleKind.Truck or VehicleKind.Bus or VehicleKind.Quad ? 0.34f : Kind == VehicleKind.Kart ? 0.18f : 0.24f);
        }
    }
}
