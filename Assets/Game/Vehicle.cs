using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OpenTown
{
    [RequireComponent(typeof(Rigidbody))]
    public partial class Vehicle : MonoBehaviour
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
        /// How many times this vehicle has hit something hard enough to count, for whoever is keeping score.
        public int Crashes { get; private set; }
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
        /// The hardest a ground vehicle or boat can be thrown sideways in a turn, in metres a second squared.
        public const float Cornering = 15;
        /// The speed by which a player's steering has all its lock, and how fast the wheel goes over and comes back,
        /// in full locks a second.
        const float FullLockSpeed = 9, WheelOver = 3.5f, WheelBack = 7;
        float wheel;
        const float StrikeSpeed = 4, StrikeReach = 0.6f, StrikeDamage = 2.5f, CrashSpeed = 5, CrashDamage = 3, RiderDamage = 4;
        const int Scenery = ~(1 << Build.ActorLayer);

        Game game;
        Rigidbody body;
        Transform model, rotor, smoke;
        Color bodyPaint;
        List<(Renderer part, int slot, Color paint)> paintwork;
        float wreckedFor;
        Vector3 size;
        float heading, wheelTop = 0.5f;
        Vector3 toldPlace, toldFrom;
        Quaternion toldTurn = Quaternion.identity, toldTurnFrom = Quaternion.identity;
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
            // A copy is placed every frame; a body smoothing its own motion as well drags it back, and it shakes.
            ghost.body.interpolation = RigidbodyInterpolation.None;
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
            Crash(impact - spare, $"{collision.collider.name} at {collision.GetContact(0).point:0.0}, normal {collision.GetContact(0).normal:0.00}, {impact:0} m/s");
        }

        /// A crash that many metres a second harder than the vehicle shrugs off: counted, heard and paid for.
        public void Crash(float excess, string what)
        {
            Crashes++;
            LastCrash = what;
            Sound.Play(Sfx.Crash, transform.position, excess / 20);
            // Nothing protects someone on a bicycle or motorcycle: a crash pitches them over the handlebars.
            if (ShowsRider && !Floats && Driver != null)
                Driver.Unseat(excess * RiderDamage, transform.forward * (excess * 0.6f) + Vector3.up * 5);
            Damage(excess * CrashDamage);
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
            // Someone at a wheel needs more road to reach full lock than the town's own drivers, who follow a line.
            var handled = Driver is Player;
            var steering = Mathf.Clamp(Speed / (handled ? FullLockSpeed : 6), -1, 1);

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
                // Asking for the other way while still rolling is the brakes, for someone at the wheel.
                else if (handled && Mathf.Abs(drive) > 0.05f && drive * Speed < 0 && Mathf.Abs(Speed) > 1)
                    Speed = Mathf.MoveTowards(Speed, 0, Mathf.Abs(drive) * Braking * Mathf.Lerp(RoughBraking, 1, Grip) * step);
                else if (Mathf.Abs(drive) > 0.05f) Speed += drive * pull * step;
                else Speed = Mathf.MoveTowards(Speed, 0, 6 * step);
                Speed = Mathf.Clamp(Speed, -top * 0.35f, limit);
            }

            // Past the speed where full lock would throw it sideways harder than its tyres hold, it turns only as
            // fast as they allow: the wheel that parks a car neatly would otherwise spin it at speed.
            var turn = Turning * Mathf.Lerp(RoughSteering, 1, Grip);
            if (!Flies && handled) turn = Mathf.Min(turn, Cornering * (Turning / Spec.Turning) / Mathf.Max(1, Mathf.Abs(Speed)) * Mathf.Rad2Deg);
            // The wheel takes a moment to come over and less to come back, so a tap is a nudge and not a swerve.
            var asked = input.Move.x;
            wheel = handled && !Flies ? Mathf.MoveTowards(wheel, asked, (Mathf.Abs(asked) < Mathf.Abs(wheel) ? WheelBack : WheelOver) * step) : asked;
            heading += wheel * turn * steering * step;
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
                var along = Session.Pace.Along;
                transform.SetPositionAndRotation(Vector3.Lerp(toldFrom, toldPlace, along), Quaternion.Slerp(toldTurnFrom, toldTurn, along));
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
    }
}
