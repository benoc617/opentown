using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    public enum VehicleKind { Car, Truck, Motorcycle, Helicopter, Bicycle }

    [RequireComponent(typeof(Rigidbody))]
    public class Vehicle : MonoBehaviour
    {
        public const float MaxHealth = 100;

        public VehicleKind Kind { get; private set; }
        public Character Driver { get; set; }
        /// The player whose home this vehicle returns to when destroyed.
        public Player Owner { get; set; }
        public float Health { get; private set; } = MaxHealth;
        public bool Operable => Health > 0;
        public Controls Input { get; set; }
        public float Speed { get; private set; }
        public bool Airborne { get; private set; }
        public bool Flies => Kind == VehicleKind.Helicopter;
        public bool ShowsRider => Kind is VehicleKind.Motorcycle or VehicleKind.Bicycle;
        /// Bicycles shrug off everything, so a player's first vehicle can't be lost.
        public bool Destructible => Kind != VehicleKind.Bicycle;
        public Vector3 Velocity => body.linearVelocity;
        public float HalfWidth => size.x / 2;
        public float HalfLength => size.z / 2;
        public float Height => size.y;
        /// Where a rider's feet would be if they stood; the riding pose folds the legs up from there.
        public Vector3 Seat => transform.TransformPoint(0, 0.05f, -0.2f);

        const float ClimbRate = 8, SinkLimit = -10, FloodRate = 25;
        const float StrikeSpeed = 4, StrikeReach = 0.6f, StrikeDamage = 2.5f, CrashSpeed = 5, CrashDamage = 3, RiderDamage = 4;
        const int Scenery = ~(1 << Build.ActorLayer);

        Game game;
        Rigidbody body;
        Transform model, rotor, smoke;
        Color bodyPaint;
        List<(Renderer part, Color paint)> paintwork;
        float wreckedFor;
        Vector3 size;
        float topSpeed, acceleration, turnRate, heading, wheelTop = 0.5f;

        public static Vehicle Spawn(Game game, VehicleKind kind, Vector3 position, float heading, Color? paint = null)
        {
            var vehicle = Build.Group(game.transform, kind.ToString(), Build.ActorLayer).gameObject.AddComponent<Vehicle>();
            vehicle.game = game;
            vehicle.Kind = kind;
            vehicle.bodyPaint = paint ?? kind switch
            {
                VehicleKind.Truck => new Color(0.2f, 0.6f, 0.35f),
                VehicleKind.Motorcycle => new Color(0.95f, 0.5f, 0.1f),
                VehicleKind.Helicopter => new Color(0.95f, 0.75f, 0.1f),
                VehicleKind.Bicycle => new Color(0.2f, 0.7f, 0.75f),
                _ => new Color(0.85f, 0.2f, 0.2f),
            };
            vehicle.heading = heading;
            (vehicle.size, vehicle.topSpeed, vehicle.acceleration, vehicle.turnRate) = kind switch
            {
                VehicleKind.Truck => (new Vector3(2.4f, 2.6f, 6.4f), 20f, 9f, 80f),
                VehicleKind.Motorcycle => (new Vector3(0.8f, 1.3f, 2.2f), 34f, 18f, 140f),
                VehicleKind.Helicopter => (new Vector3(2.2f, 2.4f, 4.6f), 24f, 14f, 90f),
                VehicleKind.Bicycle => (new Vector3(0.6f, 1.2f, 1.8f), 11f, 8f, 150f),
                _ => (new Vector3(1.9f, 1.4f, 4.2f), 28f, 14f, 110f),
            };
            vehicle.model = Build.Group(vehicle.transform, "Model", Build.ActorLayer);
            vehicle.CreateModel();

            var box = vehicle.gameObject.AddComponent<BoxCollider>();
            box.size = vehicle.size;
            box.center = Vector3.up * (vehicle.size.y / 2 + 0.05f);
            // Speed is driven directly, so surface friction would only fight it.
            box.material = new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum };

            vehicle.body = vehicle.GetComponent<Rigidbody>();
            vehicle.body.mass = 1000;
            vehicle.body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            vehicle.body.interpolation = RigidbodyInterpolation.Interpolate;
            vehicle.body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            vehicle.Place(position, heading);
            game.Vehicles.Add(vehicle);
            return vehicle;
        }

        /// A showroom model: looks like the real thing but can't be driven, hit or damaged.
        public static void SpawnDisplay(Game game, VehicleKind kind, Vector3 position, float heading)
        {
            var display = Spawn(game, kind, position, heading);
            game.Vehicles.Remove(display);
            display.body.isKinematic = true;
            display.enabled = false;
        }

        public void Place(Vector3 position, float facing)
        {
            heading = facing;
            // Interpolation restores the body's own pose each frame, so place the body as well as the transform.
            var rotation = Quaternion.Euler(0, heading, 0);
            transform.SetPositionAndRotation(position, rotation);
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
        }

        public void Damage(float amount)
        {
            if (Destructible && !game.IsSafe(transform.position)) Health = Mathf.Max(0, Health - amount);
        }

        public void Repair() => Health = MaxHealth;

        void OnCollisionEnter(Collision collision)
        {
            var impact = collision.relativeVelocity.magnitude;
            if (collision.collider is CharacterController || impact <= CrashSpeed) return;
            // Nothing protects someone on a bicycle or motorcycle: a crash pitches them over the handlebars.
            if (ShowsRider && Driver != null)
                Driver.Unseat((impact - CrashSpeed) * RiderDamage, transform.forward * (impact * 0.6f) + Vector3.up * 5);
            if (impact > CrashSpeed) Damage((impact - CrashSpeed) * CrashDamage);
        }

        /// A clear spot beside the vehicle, or on top of it when both sides are blocked.
        public Vector3 ExitPoint()
        {
            foreach (var side in new[] { transform.right, -transform.right })
            {
                var point = transform.position + side * (HalfWidth + 1.2f);
                if (!Physics.CheckCapsule(point + Vector3.up * 0.5f, point + Vector3.up * 1.5f, 0.4f, Scenery)) return point;
            }
            return transform.position + Vector3.up * (size.y + 0.2f);
        }

        void FixedUpdate()
        {
            var manned = Driver != null && Operable;
            var input = manned ? Input : default;
            var drive = Mathf.Clamp(input.Move.y + input.Throttle, -1, 1);
            var step = Time.fixedDeltaTime;
            // Reading speed back from physics lets walls and other cars stop us.
            Speed = Vector3.Dot(body.linearVelocity, transform.forward);
            var rise = body.linearVelocity.y;
            var steering = Mathf.Clamp(Speed / 6, -1, 1);

            if (Flies)
            {
                Airborne = !Physics.Raycast(body.position + Vector3.up * 0.5f, Vector3.down, 1, Scenery);
                // With nobody at the controls it sinks gently instead of hovering.
                body.useGravity = !manned;
                rise = manned ? (input.Jump ? ClimbRate : 0) - (input.Descend ? ClimbRate : 0) : Mathf.Max(rise, SinkLimit);
                Speed = Mathf.MoveTowards(Speed, Airborne ? drive * topSpeed : 0, acceleration * step);
                steering = Airborne ? 1 : 0;
            }
            else
            {
                if (input.Jump) Speed = Mathf.MoveTowards(Speed, 0, 30 * step);
                else if (Mathf.Abs(drive) > 0.05f) Speed += drive * acceleration * step;
                else Speed = Mathf.MoveTowards(Speed, 0, 6 * step);
                Speed = Mathf.Clamp(Speed, -topSpeed * 0.35f, topSpeed);
            }

            heading += input.Move.x * turnRate * steering * step;
            var rotation = Quaternion.Euler(0, heading, 0);
            body.MoveRotation(rotation);
            body.angularVelocity = Vector3.zero;
            var velocity = rotation * Vector3.forward * Speed;
            velocity.y = rise;
            body.linearVelocity = velocity;
            if (Mathf.Abs(Speed) > StrikeSpeed) Strike(velocity);
            // Water over the wheels floods the engine.
            if (body.position.y + wheelTop < Town.WaterLevel) Damage(FloodRate * step);
        }

        /// Knocks down anyone on foot that the moving vehicle is about to touch.
        void Strike(Vector3 velocity)
        {
            // Reaching two physics steps ahead lands the hit before their body can stop the vehicle.
            var lead = Speed * Time.fixedDeltaTime * 2;
            foreach (var character in game.Characters)
            {
                if (character.Riding || character.Tumbling || character.KnockedOut) continue;
                var local = transform.InverseTransformPoint(character.transform.position);
                var ahead = local.z - Mathf.Clamp(local.z, Mathf.Min(0, lead), Mathf.Max(0, lead));
                if (Mathf.Abs(local.x) > HalfWidth + StrikeReach || Mathf.Abs(ahead) > HalfLength + StrikeReach) continue;
                if (local.y < -1.9f || local.y > size.y) continue;
                var aside = transform.right * (local.x < 0 ? -3 : 3);
                character.Hit(Mathf.Abs(Speed) * StrikeDamage, velocity * 1.1f + Vector3.up * 4 + aside);
            }
        }

        void Update()
        {
            if (!Operable) Smoulder();
            if (!Flies) return;
            if (Operable && (Driver != null || Airborne)) rotor.Rotate(0, 1080 * Time.deltaTime, 0);
            model.localRotation = Quaternion.Euler(Speed / topSpeed * 12, 0, 0);
        }

        /// A wreck smokes and pulses red, faster and faster until it blows up.
        void Smoulder()
        {
            if (smoke == null)
            {
                paintwork = Build.Paintwork(model);
                smoke = Build.Group(transform, "Smoke", Build.ActorLayer);
                smoke.localPosition = new Vector3(0, size.y * 0.7f, size.z * 0.25f);
                for (var i = 0; i < 4; i++) Build.Part(smoke, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Color(0.2f, 0.2f, 0.2f));
            }

            wreckedFor += Time.deltaTime;
            if (wreckedFor >= game.FuseTime)
            {
                game.Explode(this);
                return;
            }
            var urgency = Mathf.Lerp(2, 12, wreckedFor / game.FuseTime);
            Build.Tint(paintwork, Color.red, Mathf.PingPong(wreckedFor * urgency, 1) * 0.8f);

            for (var i = 0; i < smoke.childCount; i++)
            {
                var age = Mathf.Repeat(Time.time * 0.5f + i / (float)smoke.childCount, 1);
                var puff = smoke.GetChild(i);
                puff.localPosition = new Vector3(Mathf.Sin(i * 2.1f) * 0.4f * age, age * 3.5f, 0);
                puff.localScale = Vector3.one * (Mathf.Sin(age * Mathf.PI) * 1.6f);
            }
        }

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
            if (ShowsRider)
            {
                var slim = Kind == VehicleKind.Bicycle;
                Wheel(0, -axle, wheel, slim ? 0.04f : 0.16f, spoked: slim);
                Wheel(0, axle, wheel, slim ? 0.04f : 0.14f, spoked: slim);
                return;
            }
            foreach (var x in new[] { -size.x / 2 + 0.1f, size.x / 2 - 0.1f })
            foreach (var z in new[] { -axle, axle })
                Wheel(x, z, wheel, Kind == VehicleKind.Truck ? 0.34f : 0.24f);
        }
    }
}
