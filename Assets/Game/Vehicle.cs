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
            var dark = new Color(0.12f, 0.12f, 0.14f);
            var glass = new Color(0.65f, 0.85f, 0.95f);
            var t = model;
            var wheel = 0.4f;
            switch (Kind)
            {
                case VehicleKind.Truck:
                    wheel = 0.5f;
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.3f, 2.3f), new Vector3(2.3f, 1.6f, 1.7f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.75f, 2.7f), new Vector3(2.1f, 0.6f, 1), glass);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.65f, -0.9f), new Vector3(2.4f, 2.1f, 4.5f), Color.white);
                    break;
                case VehicleKind.Motorcycle:
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 0.75f, 0), new Vector3(0.35f, 0.5f, 1.6f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.15f, 0.6f), new Vector3(0.9f, 0.08f, 0.08f), dark);
                    break;
                case VehicleKind.Bicycle:
                    wheel = 0.35f;
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 0.6f, 0), new Vector3(0.08f, 0.08f, 1.2f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 0.8f, -0.25f), new Vector3(0.08f, 0.4f, 0.08f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 0.85f, 0.5f), new Vector3(0.08f, 0.5f, 0.08f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.1f, 0.5f), new Vector3(0.6f, 0.06f, 0.06f), dark);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.02f, -0.25f), new Vector3(0.2f, 0.06f, 0.3f), dark);
                    break;
                case VehicleKind.Helicopter:
                    var paint = bodyPaint;
                    Build.Part(t, PrimitiveType.Sphere, new Vector3(0, 1.4f, 0), new Vector3(2.2f, 2.1f, 3.6f), paint);
                    Build.Part(t, PrimitiveType.Sphere, new Vector3(0, 1.55f, 1), new Vector3(1.9f, 1.5f, 1.9f), glass);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.7f, -3), new Vector3(0.3f, 0.3f, 3.4f), paint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 2.2f, -4.5f), new Vector3(0.1f, 1.2f, 0.6f), paint);
                    Build.Part(t, PrimitiveType.Cylinder, new Vector3(0, 2.6f, 0), new Vector3(0.2f, 0.2f, 0.2f), dark);
                    foreach (var x in new[] { -0.9f, 0.9f })
                        Build.Part(t, PrimitiveType.Cube, new Vector3(x, 0.15f, 0.2f), new Vector3(0.12f, 0.12f, 3.2f), dark);
                    rotor = Build.Group(t, "Rotor", Build.ActorLayer);
                    rotor.localPosition = Vector3.up * 2.8f;
                    Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(9, 0.06f, 0.35f), dark);
                    Build.Part(rotor, PrimitiveType.Cube, Vector3.zero, new Vector3(0.35f, 0.06f, 9), dark);
                    return;
                default:
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 0.7f, 0), new Vector3(1.9f, 0.6f, 4.2f), bodyPaint);
                    Build.Part(t, PrimitiveType.Cube, new Vector3(0, 1.2f, -0.2f), new Vector3(1.7f, 0.5f, 2.1f), glass);
                    break;
            }

            wheelTop = wheel * 2;
            var axle = size.z * 0.32f;
            var track = ShowsRider ? new[] { 0f } : new[] { -size.x / 2, size.x / 2 };
            var tyre = Kind == VehicleKind.Bicycle ? 0.03f : 0.15f;
            foreach (var x in track)
            foreach (var z in new[] { -axle, axle })
                Build.Part(t, PrimitiveType.Cylinder, new Vector3(x, wheel, z), new Vector3(wheel * 2, tyre, wheel * 2), dark)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90);
        }
    }
}
