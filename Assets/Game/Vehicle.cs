using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OpenTown
{
    /// New kinds go at the end: saves store these as numbers.
    public enum VehicleKind { Car, Truck, Motorcycle, Helicopter, Bicycle, SportsCar, SportBike, Pickup, Van, Bus, Scooter, Rowboat, Speedboat, Taxi, Suv, Limo, Quad, Kart, JetSki }

    /// The parts the auto shop upgrades: top speed, acceleration, braking and turning, in that order.
    public enum Tune { Engine, Transmission, Brakes, Steering }

    /// What one model of vehicle is like before any tuning. Speeds are metres a second, turning degrees a second.
    public class VehicleSpec
    {
        public string Name;
        public int Price;
        public Vector3 Size;
        public Color Paint;
        public float Health = 100, TopSpeed, Acceleration, Braking = 30, Turning;
        public bool ShowsRider, Flies, Destructible = true;
        /// A boat: it goes only where there is water under it. Oversize won't fit a garage. Silent has no engine.
        public bool Floats, Oversize, Silent;
        /// Built for rough ground: grass and sand don't slow it.
        public bool OffRoad;
    }

    /// One vehicle's kind, paint and upgrades, as kept in a save and for a wreck's replacement.
    [System.Serializable]
    public class VehicleSave
    {
        public VehicleKind Kind;
        /// An entry in VehicleSpecs.Paints, or -1 for the model's own colour.
        public int Paint = -1;
        public int[] Tuning = new int[4];
    }

    // Fixed tables only, so there is nothing to reset between runs.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class VehicleSpecs
    {
        public const int MaxTune = 3;
        /// How much of the model's own figure each upgrade level adds.
        public const float TuneGain = 0.08f;

        public static readonly (string name, Color color)[] Paints =
        {
            ("Red", new(0.85f, 0.2f, 0.2f)), ("Blue", new(0.15f, 0.4f, 0.9f)), ("Green", new(0.2f, 0.6f, 0.35f)), ("Yellow", new(0.95f, 0.75f, 0.1f)),
            ("Orange", new(0.95f, 0.5f, 0.1f)), ("Teal", new(0.2f, 0.7f, 0.75f)), ("Black", new(0.1f, 0.1f, 0.12f)), ("White", new(0.93f, 0.93f, 0.93f)),
            ("Silver", new(0.7f, 0.72f, 0.75f)), ("Pink", new(0.95f, 0.5f, 0.7f)), ("Purple", new(0.55f, 0.3f, 0.8f)),
        };

        static readonly Dictionary<VehicleKind, VehicleSpec> specs = new()
        {
            [VehicleKind.Car] = new() { Name = "Car", Price = 3000, Size = new(1.9f, 1.4f, 4.2f), Paint = Paints[0].color, TopSpeed = 28, Acceleration = 14, Turning = 110 },
            [VehicleKind.SportsCar] = new()
            {
                Name = "Sports car", Price = 8000, Size = new(2, 1.2f, 4.3f), Paint = Paints[1].color,
                Health = 90, TopSpeed = 40, Acceleration = 20, Braking = 38, Turning = 125,
            },
            [VehicleKind.Truck] = new()
            {
                Name = "Truck", Price = 5000, Size = new(2.4f, 2.6f, 6.4f), Paint = Paints[2].color,
                Health = 150, TopSpeed = 20, Acceleration = 9, Braking = 22, Turning = 80,
            },
            [VehicleKind.Motorcycle] = new()
            {
                Name = "Motorcycle", Price = 1000, Size = new(0.8f, 1.3f, 2.2f), Paint = Paints[4].color,
                Health = 80, TopSpeed = 26, Acceleration = 13, Braking = 28, Turning = 130, ShowsRider = true,
            },
            [VehicleKind.SportBike] = new()
            {
                Name = "Sport bike", Price = 4000, Size = new(0.8f, 1.25f, 2.2f), Paint = new(0.45f, 0.85f, 0.15f),
                Health = 80, TopSpeed = 42, Acceleration = 22, Braking = 36, Turning = 150, ShowsRider = true,
            },
            [VehicleKind.Helicopter] = new() { Name = "Helicopter", Price = 10000, Size = new(2.2f, 2.4f, 4.6f), Paint = Paints[3].color, TopSpeed = 24, Acceleration = 14, Turning = 90, Flies = true },
            [VehicleKind.Pickup] = new()
            {
                Name = "Pickup", Price = 4000, Size = new(2, 1.7f, 4.8f), Paint = Paints[8].color,
                Health = 120, TopSpeed = 26, Acceleration = 12, Braking = 28, Turning = 100,
            },
            [VehicleKind.Van] = new()
            {
                Name = "Van", Price = 4500, Size = new(2.1f, 2.2f, 5), Paint = Paints[7].color,
                Health = 130, TopSpeed = 22, Acceleration = 10, Braking = 26, Turning = 90,
            },
            [VehicleKind.Bus] = new()
            {
                Name = "Bus", Price = 9000, Size = new(2.6f, 3.1f, 9.5f), Paint = Paints[3].color,
                Health = 200, TopSpeed = 18, Acceleration = 7, Braking = 20, Turning = 60, Oversize = true,
            },
            [VehicleKind.Scooter] = new()
            {
                Name = "Scooter", Price = 600, Size = new(0.7f, 1.2f, 1.8f), Paint = Paints[9].color,
                Health = 70, TopSpeed = 18, Acceleration = 10, Braking = 26, Turning = 150, ShowsRider = true,
            },
            [VehicleKind.Rowboat] = new()
            {
                Name = "Rowboat", Price = 500, Size = new(1.5f, 0.7f, 3.4f), Paint = Paints[2].color,
                TopSpeed = 6, Acceleration = 3, Braking = 6, Turning = 70, ShowsRider = true, Floats = true, Silent = true,
            },
            [VehicleKind.Speedboat] = new()
            {
                Name = "Speedboat", Price = 6000, Size = new(2.1f, 1.1f, 5.2f), Paint = Paints[7].color,
                TopSpeed = 24, Acceleration = 10, Braking = 14, Turning = 80, ShowsRider = true, Floats = true,
            },
            [VehicleKind.Taxi] = new() { Name = "Taxi", Price = 3500, Size = new(1.9f, 1.5f, 4.2f), Paint = Paints[3].color, TopSpeed = 28, Acceleration = 14, Turning = 110 },
            [VehicleKind.Suv] = new()
            {
                Name = "SUV", Price = 5500, Size = new(2.05f, 1.8f, 4.6f), Paint = Paints[6].color,
                Health = 130, TopSpeed = 27, Acceleration = 12, Braking = 28, Turning = 100,
            },
            [VehicleKind.Limo] = new()
            {
                Name = "Limousine", Price = 12000, Size = new(1.95f, 1.4f, 7), Paint = Paints[7].color,
                Health = 110, TopSpeed = 26, Acceleration = 10, Braking = 24, Turning = 70, Oversize = true,
            },
            [VehicleKind.Quad] = new()
            {
                Name = "Quad bike", Price = 1500, Size = new(1.2f, 1.1f, 1.9f), Paint = Paints[0].color,
                Health = 80, TopSpeed = 22, Acceleration = 14, Braking = 28, Turning = 140, ShowsRider = true, OffRoad = true,
            },
            [VehicleKind.Kart] = new()
            {
                Name = "Go-kart", Price = 800, Size = new(1.2f, 0.7f, 1.8f), Paint = Paints[1].color,
                Health = 60, TopSpeed = 24, Acceleration = 16, Braking = 30, Turning = 160, ShowsRider = true,
            },
            [VehicleKind.JetSki] = new()
            {
                Name = "Jet ski", Price = 2500, Size = new(1, 0.9f, 2.6f), Paint = Paints[9].color,
                TopSpeed = 28, Acceleration = 16, Braking = 16, Turning = 120, ShowsRider = true, Floats = true,
            },
            // Bicycles shrug off everything, so a player's first vehicle can't be lost.
            [VehicleKind.Bicycle] = new()
            {
                Name = "Bicycle", Price = 100, Size = new(0.6f, 1.2f, 1.8f), Paint = Paints[5].color,
                TopSpeed = 11, Acceleration = 8, Turning = 150, ShowsRider = true, Destructible = false, Silent = true,
            },
        };

        public static VehicleSpec Of(VehicleKind kind) => specs[kind];

        /// What the next upgrade level costs: a tenth of the vehicle's price for the first, more for each after.
        public static int TunePrice(VehicleKind kind, int level) => Mathf.Max(50, Of(kind).Price / 10) * (level + 1);
    }

    [RequireComponent(typeof(Rigidbody))]
    public class Vehicle : MonoBehaviour
    {
        public VehicleKind Kind { get; private set; }
        public VehicleSpec Spec { get; private set; }
        /// What the host calls this vehicle when describing it to other devices.
        public int NetId;
        /// What the last crash was against and how hard, for working out why one happened.
        public string LastCrash { get; private set; }
        /// A copy on a device that isn't running the town.
        public bool Puppet { get; private set; }
        public string Name => Spec.Name;
        public float MaxHealth => Spec.Health;
        /// Upgrade level of each part, indexed by Tune.
        public int[] Tuning { get; } = new int[4];
        public int PaintIndex { get; private set; } = -1;
        public float TopSpeed => Tuned(Spec.TopSpeed, Tune.Engine);
        public float Acceleration => Tuned(Spec.Acceleration, Tune.Transmission);
        public float Braking => Tuned(Spec.Braking, Tune.Brakes);
        public float Turning => Tuned(Spec.Turning, Tune.Steering);
        public VehicleSave State => new() { Kind = Kind, Paint = PaintIndex, Tuning = (int[])Tuning.Clone() };
        public Character Driver { get; set; }
        /// The player whose home this vehicle returns to when destroyed.
        public Player Owner { get; set; }
        public float Health { get; private set; }
        public bool Operable => Health > 0;
        public Controls Input { get; set; }
        public float Speed { get; private set; }
        public bool Airborne { get; private set; }
        public bool Flies => Spec.Flies;
        public bool ShowsRider => Spec.ShowsRider;
        public bool Destructible => Spec.Destructible;
        public bool Floats => Spec.Floats;
        public Vector3 Velocity => body.linearVelocity;
        public float HalfWidth => size.x / 2;
        public float HalfLength => size.z / 2;
        public float Height => size.y;
        /// Where a rider's feet would be if they stood; the riding pose folds the legs up from there.
        public Vector3 Seat => transform.TransformPoint(0, 0.05f, -0.2f);

        const float ClimbRate = 8, SinkLimit = -10, FloodRate = 25;
        /// A vehicle can come down on its wheels this fast, off a hump or a kerb, without it counting as a crash.
        const float LandingSpeed = 12;
        const float StrikeSpeed = 4, StrikeReach = 0.6f, StrikeDamage = 2.5f, CrashSpeed = 5, CrashDamage = 3, RiderDamage = 4;
        const int Scenery = ~(1 << Build.ActorLayer);

        Game game;
        Rigidbody body;
        Transform model, rotor, smoke;
        Color bodyPaint;
        List<(Renderer part, Color paint)> paintwork;
        float wreckedFor;
        Vector3 size;
        float heading, wheelTop = 0.5f;
        Vector3 toldPlace, toldFrom;
        Quaternion toldTurn = Quaternion.identity, toldTurnFrom = Quaternion.identity;
        float toldAt, toldEvery = 0.05f;
        AudioSource engine;

        public float EnginePitch => 0.6f + Mathf.Abs(Speed) / TopSpeed * 1.3f;

        float Tuned(float figure, Tune part) => figure * (1 + VehicleSpecs.TuneGain * Tuning[(int)part]);

        /// Takes on a saved vehicle's paint and upgrades.
        public void Restore(VehicleSave saved)
        {
            for (var part = 0; part < Tuning.Length && part < saved.Tuning.Length; part++) Tuning[part] = Mathf.Clamp(saved.Tuning[part], 0, VehicleSpecs.MaxTune);
            if (saved.Paint >= 0 && saved.Paint < VehicleSpecs.Paints.Length) Repaint(saved.Paint);
        }

        /// Rebuilds the model in one of the shop's colours.
        public void Repaint(int paint)
        {
            (PaintIndex, bodyPaint) = (paint, VehicleSpecs.Paints[paint].color);
            foreach (Transform part in model) Destroy(part.gameObject);
            CreateModel();
        }

        public static Vehicle Spawn(Game game, VehicleKind kind, Vector3 position, float heading, Color? paint = null)
        {
            var vehicle = Build.Group(game.transform, kind.ToString(), Build.ActorLayer).gameObject.AddComponent<Vehicle>();
            vehicle.game = game;
            vehicle.Kind = kind;
            var spec = vehicle.Spec = VehicleSpecs.Of(kind);
            (vehicle.bodyPaint, vehicle.size, vehicle.Health, vehicle.heading) = (paint ?? spec.Paint, spec.Size, spec.Health, heading);
            if (!spec.Silent) vehicle.engine = Sound.Loop(vehicle.transform, spec.Flies);
            if (spec.Floats) vehicle.GetComponent<Rigidbody>().useGravity = false;
            vehicle.model = Build.Group(vehicle.transform, "Model", Build.ActorLayer);
            vehicle.CreateModel();

            var box = vehicle.gameObject.AddComponent<BoxCollider>();
            box.size = vehicle.size;
            box.center = Vector3.up * (vehicle.size.y / 2 + 0.05f);
            // Speed is driven directly, so surface friction would only fight it.
            box.sharedMaterial = Build.Slick;

            vehicle.body = vehicle.GetComponent<Rigidbody>();
            vehicle.body.mass = 1000;
            vehicle.body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            vehicle.body.interpolation = RigidbodyInterpolation.Interpolate;
            vehicle.body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            vehicle.Place(position, heading);
            game.Vehicles.Add(vehicle);
            return vehicle;
        }

        /// A copy of a vehicle in someone else's game: no physics of its own, placed wherever the host says.
        public static Vehicle SpawnGhost(Game game, VehicleKind kind, Color paint)
        {
            var ghost = Spawn(game, kind, Vector3.down * 100, 0, paint);
            ghost.Puppet = ghost.body.isKinematic = true;
            ghost.GetComponent<BoxCollider>().enabled = false;
            return ghost;
        }

        /// Writes what another device needs to draw this vehicle. Peek and Mirror read it back in the same order.
        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        public void Describe(BinaryWriter writer)
        {
            Color32 paint = bodyPaint;
            writer.Write((byte)Kind);
            writer.Write(paint.r);
            writer.Write(paint.g);
            writer.Write(paint.b);
            writer.Write((sbyte)PaintIndex);
            writer.Put(transform.position);
            writer.Put(transform.rotation);
            writer.Write(Health);
            writer.Write(Speed);
            writer.Write(Airborne);
            writer.Write((sbyte)(Owner != null ? Owner.Index : -1));
        }

        public static (VehicleKind kind, Color paint) Peek(BinaryReader reader)
        {
            var kind = (VehicleKind)reader.ReadByte();
            if (!System.Enum.IsDefined(typeof(VehicleKind), kind)) throw new System.FormatException("Unknown vehicle");
            return (kind, new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255));
        }

        public void Mirror(BinaryReader reader, Game town)
        {
            var paint = reader.ReadSByte();
            if (paint != PaintIndex && paint >= 0 && paint < VehicleSpecs.Paints.Length) Repaint(paint);
            (toldFrom, toldTurnFrom) = (transform.position, transform.rotation);
            (toldPlace, toldTurn) = (reader.Point(), reader.Turn());
            (toldEvery, toldAt) = (Mathf.Clamp(Time.unscaledTime - toldAt, 0.03f, 0.25f), Time.unscaledTime);
            (Health, Speed, Airborne) = (reader.ReadSingle(), reader.ReadSingle(), reader.ReadBoolean());
            var owner = reader.ReadSByte();
            Owner = town.Players.Find(player => player.Index == owner);
            if (transform.position.y < -50 || Vector3.Distance(toldFrom, toldPlace) > 20) (toldFrom, toldTurnFrom) = (toldPlace, toldTurn);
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
            // Only the speed going into the surface counts: rolling onto a bridge deck or a kerb is no crash.
            var impact = collision.contactCount == 0 ? 0 : Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
            // Coming down onto a surface is forgiven far more than running into one.
            var spare = collision.contactCount > 0 && collision.GetContact(0).normal.y > 0.7f ? LandingSpeed : CrashSpeed;
            if (collision.collider is CharacterController || impact <= spare) return;
            LastCrash = $"{collision.collider.name} at {collision.GetContact(0).point:0.0}, normal {collision.GetContact(0).normal:0.00}, {impact:0} m/s";
            Sound.Play(Sfx.Crash, transform.position, impact / 20);
            // Nothing protects someone on a bicycle or motorcycle: a crash pitches them over the handlebars.
            if (ShowsRider && !Floats && Driver != null)
                Driver.Unseat((impact - spare) * RiderDamage, transform.forward * (impact * 0.6f) + Vector3.up * 5);
            Damage((impact - spare) * CrashDamage);
        }

        /// A clear spot beside the vehicle, or on top of it when both sides are blocked.
        public Vector3 ExitPoint()
        {
            // From a boat the way off is onto a dock within a stride, or failing that the nearest dry ground.
            if (Floats)
            {
                foreach (var dock in game.Layout.Docks)
                    if (Vector3.Distance(dock.Nearest(transform.position), transform.position) < HalfLength + 3.5f) return dock.Nearest(transform.position);
                for (var reach = 2f; reach <= 6; reach += 2)
                for (var turn = 0; turn < 8; turn++)
                {
                    var ashore = transform.position + Quaternion.Euler(0, turn * 45, 0) * Vector3.forward * (HalfLength + reach);
                    if (Water.Depth(ashore) <= 0) return new Vector3(ashore.x, 0, ashore.z);
                }
            }
            foreach (var side in new[] { transform.right, -transform.right })
            {
                var point = transform.position + side * (HalfWidth + 1.2f);
                if (!Physics.CheckCapsule(point + Vector3.up * 0.5f, point + Vector3.up * 1.5f, 0.4f, Scenery)) return point;
            }
            return transform.position + Vector3.up * (size.y + 0.2f);
        }

        /// The share of the wheels on a paved surface, from 0 to 1. Only a player's driving is judged: traffic
        /// keeps to the road.
        public float Grip { get; private set; } = 1;

        /// How much of its top speed, pull, braking and steering a vehicle keeps with every wheel on grass.
        public const float RoughSpeed = 0.5f, RoughPull = 0.5f, RoughBraking = 0.6f, RoughSteering = 0.6f;
        float gripChecked;

        void Feel()
        {
            if (Time.time < gripChecked) return;
            gripChecked = Time.time + 0.1f;
            Grip = 1;
            if (!game.RoughGround || Flies || Floats || Spec.OffRoad || Driver is not Player) return;
            // Four wheels near the corners; a two-wheeler's are in line.
            float across = HalfWidth < 0.5f ? 0 : HalfWidth - 0.15f, along = HalfLength * 0.65f;
            int wheels = 0, paved = 0;
            foreach (var side in across > 0 ? new[] { -1, 1 } : new[] { 0 })
            foreach (var end in new[] { -1, 1 })
            {
                wheels++;
                if (game.Layout.IsPaved(transform.TransformPoint(side * across, 0, end * along))) paved++;
            }
            Grip = (float)paved / wheels;
        }

        void FixedUpdate()
        {
            if (Puppet) return;
            var manned = Driver != null && Operable;
            // Left alone and at rest, a vehicle is physics' to settle and put to sleep.
            if (!manned && !Flies && !Floats && body.linearVelocity.sqrMagnitude < 0.0004f)
            {
                Speed = 0;
                if (body.position.y + wheelTop < Town.WaterLevel) Damage(FloodRate * Time.fixedDeltaTime);
                return;
            }
            Feel();
            float top = TopSpeed * Mathf.Lerp(RoughSpeed, 1, Grip), pull = Acceleration * Mathf.Lerp(RoughPull, 1, Grip);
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
                Speed = Mathf.MoveTowards(Speed, Airborne ? drive * TopSpeed : 0, Acceleration * step);
                steering = Airborne ? 1 : 0;
            }
            else
            {
                // A hull can't leave the water: it noses up to the shallows and stops there.
                var bow = body.position + transform.forward * (Mathf.Sign(Speed + drive * 0.01f) * (HalfLength + 0.6f));
                if (Floats && Water.Depth(bow) < Water.Navigable) (Speed, drive) = (0, 0);
                if (Floats) rise = (Town.WaterLevel - Water.Draught - body.position.y) * 4;
                // Coming off the road at speed, the grass drags it down to what it allows instead of stopping it short.
                var limit = Mathf.Max(top, Speed - 15 * step);
                if (input.Jump) Speed = Mathf.MoveTowards(Speed, 0, Braking * Mathf.Lerp(RoughBraking, 1, Grip) * step);
                else if (Mathf.Abs(drive) > 0.05f) Speed += drive * pull * step;
                else Speed = Mathf.MoveTowards(Speed, 0, 6 * step);
                Speed = Mathf.Clamp(Speed, -top * 0.35f, limit);
            }

            heading += input.Move.x * Turning * Mathf.Lerp(RoughSteering, 1, Grip) * steering * step;
            var rotation = Quaternion.Euler(0, heading, 0);
            body.MoveRotation(rotation);
            body.angularVelocity = Vector3.zero;
            var velocity = rotation * Vector3.forward * Speed;
            velocity.y = rise;
            body.linearVelocity = velocity;
            if (Mathf.Abs(Speed) > StrikeSpeed) Strike(velocity);
            // Water over the wheels floods the engine.
            if (!Floats && body.position.y + wheelTop < Town.WaterLevel) Damage(FloodRate * step);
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
            if (Puppet)
            {
                var along = Mathf.Min((Time.unscaledTime - toldAt) / toldEvery, 1.4f);
                transform.SetPositionAndRotation(Vector3.LerpUnclamped(toldFrom, toldPlace, along), Quaternion.SlerpUnclamped(toldTurnFrom, toldTurn, Mathf.Min(along, 1)));
            }
            if (engine != null)
            {
                // The engine runs while someone is aboard, rising in pitch with speed.
                var running = Operable && Driver != null;
                if (running && !engine.isPlaying) engine.Play();
                if (!running && engine.isPlaying) engine.Stop();
                engine.pitch = EnginePitch;
            }
            if (!Flies) return;
            if (Operable && (Driver != null || Airborne)) rotor.Rotate(0, 1080 * Time.deltaTime, 0);
            model.localRotation = Quaternion.Euler(Speed / TopSpeed * 12, 0, 0);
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
            if (wreckedFor >= game.FuseTime && !Puppet)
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
