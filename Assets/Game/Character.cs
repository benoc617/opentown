using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// Shared by players and townspeople: a body, health, being thrown, and riding in vehicles.
    [RequireComponent(typeof(CharacterController))]
    public abstract class Character : MonoBehaviour
    {
        public const float MaxHealth = 100, RecoveryTime = 4;

        /// How long a knockout lasts before Recover is called.
        protected virtual float DownTime => RecoveryTime;

        public float Health { get; private set; } = MaxHealth;
        public Vehicle Vehicle { get; private set; }
        public bool KnockedOut => Health <= 0;
        public bool Tumbling => tumble > 0;
        public bool Riding => Vehicle != null;

        const float JumpSpeed = 7, Gravity = 20, TumbleTime = 1.2f, TumbleFriction = 25;
        const float SafeLanding = 12, LandingDamage = 3, NeckHeight = 1.45f, DrownRate = 15;

        /// A copy on a device that isn't running the town: it is told where to be and does nothing of its own.
        public bool Puppet { get; private set; }
        /// What the host calls this character when describing it to other devices.
        public int NetId;
        /// What the figure was last doing and how fast, for copies of it elsewhere to do the same.
        public Pose Stance { get; private set; }
        public float Pace { get; private set; }
        public Seat Sitting { get; private set; }
        public Appearance Look { get; private set; }
        /// What the character has on, which the figure shows.
        public List<Garment> Worn { get; private set; }

        protected Game game;
        protected CharacterController body;
        protected Transform model;
        protected Figure figure;
        /// Set for the frame by whoever is climbing, so the figure can show it.
        protected bool climbing;
        const float StrikeTime = 0.3f;
        float strikeUntil;
        int strikeHand;

        /// Swings an arm, as for a bat or a throw.
        protected void Flourish(bool right) => (strikeHand, strikeUntil) = (right ? 1 : 0, Time.time + StrikeTime);

        Vector3 lastPlace, toldPlace, toldFrom;
        float toldAt, toldEvery = 0.05f;
        int toldLook;
        float fallSpeed, tumble, recovery;
        Vector3 momentum, rollDirection = Vector3.forward;

        protected void CreateBody(Appearance look, List<Garment> worn)
        {
            (Look, Worn) = (look, worn);
            body = GetComponent<CharacterController>();
            body.height = 1.9f;
            body.radius = 0.4f;
            body.center = Vector3.up * 0.95f;
            // The default threshold drops per-frame steps at very high frame rates.
            body.minMoveDistance = 0;

            figure = Figure.Create(transform, look, worn);
            model = figure.Root;
        }

        public virtual void Teleport(Vector3 position, float facing)
        {
            // A CharacterController overrides transform moves unless it is disabled first.
            body.enabled = false;
            transform.position = position;
            model.localRotation = Quaternion.Euler(0, facing, 0);
            fallSpeed = 0;
            body.enabled = !Riding;
        }

        /// Takes health off and throws the character with the given velocity.
        public void Hit(float damage, Vector3 velocity)
        {
            if (KnockedOut || Riding || game.IsSafe(transform.position)) return;
            Stand();
            if (damage >= 1) Sound.Play(Sfx.Thump, transform.position);
            Health = Mathf.Max(0, Health - damage);
            momentum = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (momentum.sqrMagnitude > 1) rollDirection = momentum.normalized;
            fallSpeed = velocity.y;
            tumble = TumbleTime;
            recovery = DownTime;
            // Vehicles roll over anyone who is down instead of stopping against them.
            body.detectCollisions = false;
        }

        public void Heal() => Health = MaxHealth;

        /// Makes this a copy that only goes where it is told.
        public void Ghost()
        {
            Puppet = true;
            body.enabled = false;
            toldPlace = transform.position;
        }

        /// Moves a copy smoothly toward where the host last said it was.
        protected void Glide()
        {
            // Steadily from where it was to where it was last said to be, in the time between tellings, and a
            // little on past that if the next one is late.
            var along = Mathf.Min((Time.unscaledTime - toldAt) / toldEvery, 1.4f);
            transform.position = Vector3.Distance(toldFrom, toldPlace) > 8 ? toldPlace : Vector3.LerpUnclamped(toldFrom, toldPlace, along);
        }

        /// Writes what another device needs to draw this character. Mirror reads it back in the same order.
        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        public virtual void Describe(BinaryWriter writer)
        {
            writer.Put(transform.position);
            writer.Put(model.localPosition);
            writer.Put(model.localRotation);
            writer.Write(model.gameObject.activeSelf);
            writer.Write((byte)Stance);
            writer.Write(Pace);
            writer.Write(Health);
            writer.Write(Vehicle != null ? Vehicle.NetId : -1);
            writer.Write(Look.Name ?? "");
            foreach (var part in new[] { Look.Height, Look.Build, Look.Skin, Look.Hair, Look.Eyes, Look.Cut }) writer.Write((byte)part);
            writer.Write((byte)Worn.Count);
            foreach (var garment in Worn)
            {
                writer.Write((byte)garment.Style);
                writer.Write((byte)garment.Color);
            }
        }

        public virtual void Mirror(BinaryReader reader, System.Func<int, Vehicle> vehicles)
        {
            (toldFrom, toldPlace) = (transform.position, reader.Point());
            (toldEvery, toldAt) = (Mathf.Clamp(Time.unscaledTime - toldAt, 0.03f, 0.25f), Time.unscaledTime);
            model.SetLocalPositionAndRotation(reader.Point(), reader.Turn());
            model.gameObject.SetActive(reader.ReadBoolean());
            (Stance, Pace, Health) = ((Pose)reader.ReadByte(), reader.ReadSingle(), reader.ReadSingle());
            Vehicle = vehicles(reader.ReadInt32());
            if (Vehicle != null) Vehicle.Driver = this;

            var look = new Appearance { Name = reader.ReadString(), Height = reader.ReadByte(), Build = reader.ReadByte(), Skin = reader.ReadByte(), Hair = reader.ReadByte(), Eyes = reader.ReadByte(), Cut = reader.ReadByte() };
            var worn = Enumerable.Range(0, reader.ReadByte()).Select(_ => new Garment((Style)reader.ReadByte(), reader.ReadByte())).ToList();
            // Redressing the figure is only worth doing when something about it has changed.
            var stamp = worn.Aggregate(look.Name.GetHashCode() ^ look.Height ^ look.Build << 3 ^ look.Skin << 6 ^ look.Hair << 9 ^ look.Eyes << 12 ^ look.Cut << 15, (sum, garment) => sum * 31 + (int)garment.Style * 16 + garment.Color);
            if (stamp == toldLook) return;
            toldLook = stamp;
            (Look.Name, Look.Height, Look.Build, Look.Skin, Look.Hair, Look.Eyes, Look.Cut) = (look.Name, look.Height, look.Build, look.Skin, look.Hair, look.Eyes, look.Cut);
            Worn.Clear();
            Worn.AddRange(worn);
            Looks.Check(Look, Worn);
            Show(Look, Worn);
        }

        public void Sit(Seat seat)
        {
            if (Riding || Sitting != null || (seat.Sitter != null && seat.Sitter != this)) return;
            (Sitting, seat.Sitter) = (seat, this);
            body.enabled = false;
            transform.position = seat.Position;
            // The hips, 0.93 up an unscaled figure, come down to rest just above the seat.
            model.SetLocalPositionAndRotation(Vector3.up * (Seat.Height + 0.1f - 0.93f * model.localScale.y), Quaternion.LookRotation(seat.Facing));
        }

        public void Stand()
        {
            if (Sitting == null) return;
            var seat = Sitting;
            Vacate();
            model.localPosition = Vector3.zero;
            Teleport(seat.StandAt, Quaternion.LookRotation(seat.Facing).eulerAngles.y);
        }

        /// Gives the seat up without moving, for a character who is about to be removed.
        protected void Vacate()
        {
            if (Sitting == null) return;
            (Sitting.Sitter, Sitting) = (null, null);
        }

        /// Shows the figure with a different body or different clothes, without changing what the character has.
        public void Show(Appearance look, List<Garment> worn)
        {
            figure.Apply(look);
            figure.Dress(worn);
        }

        /// Poses the figure for what the character is doing. Call at the end of every frame.
        protected void Animate()
        {
            if (Puppet)
            {
                figure.Animate(Stance, Pace);
                return;
            }
            var moved = Vector3.ProjectOnPlane(transform.position - lastPlace, Vector3.up).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            lastPlace = transform.position;
            var pose = Tumbling ? Pose.Tumble : KnockedOut ? Pose.Down : Riding ? Pose.Ride : Sitting != null ? Pose.Sit : climbing ? Pose.Climb : moved > 0.4f ? Pose.Walk : Pose.Stand;
            var steps = figure.Steps;
            figure.Animate(pose, moved, Time.time < strikeUntil ? (strikeHand, 1 - (strikeUntil - Time.time) / StrikeTime) : null);
            (Stance, Pace) = (pose, moved);
            // Only a player's own footsteps are heard; a street full of townspeople would drown everything else.
            if (this is Player walker && pose == Pose.Walk && figure.Steps != steps) walker.Step();
            climbing = false;
        }

        /// Moves a character standing on something that moves, such as an elevator.
        public void Carry(Vector3 delta)
        {
            if (!body.enabled) return;
            body.Move(delta);
            // Being lifted leaves the controller briefly ungrounded; without this it would count as a long fall.
            fallSpeed = -1;
        }

        /// Which way the character, or the vehicle they are in, is pointing.
        public Vector3 Facing => Riding ? Vehicle.transform.forward : model.forward;

        /// Throws the character off whatever they are riding, hurting them.
        public void Unseat(float damage, Vector3 velocity)
        {
            if (!Riding) return;
            Leave();
            Hit(damage, velocity);
        }

        /// Gets the character out of whatever they are riding.
        public void Dismount()
        {
            if (Riding) Leave();
        }

        /// Called when a knocked-out character comes round with full health.
        protected virtual void Recover() { }

        protected void Face(Vector3 direction) =>
            model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.LookRotation(direction), 12 * Time.deltaTime);

        /// Gravity and landing for this frame; returns the vertical speed to move with.
        protected float Fall(bool jump = false)
        {
            if (!body.isGrounded) return fallSpeed -= Gravity * Time.deltaTime;
            var impact = -fallSpeed;
            fallSpeed = jump ? JumpSpeed : -1;
            if (impact > SafeLanding) Hit((impact - SafeLanding) * LandingDamage, Vector3.zero);
            return fallSpeed;
        }

        /// Water over the neck drains health steadily; call every frame.
        protected void Soak()
        {
            if (KnockedOut || Riding || transform.position.y + NeckHeight > Town.WaterLevel) return;
            Health = Mathf.Max(0, Health - DrownRate * Time.deltaTime);
            if (!KnockedOut) return;
            // A token tumble makes the knockout code lay the character down.
            tumble = 0.01f;
            recovery = DownTime;
        }

        /// On a ladder there is no gravity: returns the given climbing speed.
        protected float Climb(float rate)
        {
            fallSpeed = 0;
            return rate;
        }

        /// Runs a tumble or knockout for this frame; true while the character can't act.
        protected bool Incapacitated()
        {
            if (!Tumbling && !KnockedOut) return false;
            if (Tumbling)
            {
                var vertical = Fall();
                if (body.isGrounded)
                {
                    tumble -= Time.deltaTime;
                    momentum = Vector3.MoveTowards(momentum, Vector3.zero, TumbleFriction * Time.deltaTime);
                }
                body.Move((momentum + Vector3.up * vertical) * Time.deltaTime);
                model.RotateAround(transform.position + Vector3.up * 0.9f, Vector3.Cross(Vector3.up, rollDirection), 540 * Time.deltaTime);
                if (!Tumbling) Settle(lying: KnockedOut);
            }
            else if ((recovery -= Time.deltaTime) <= 0)
            {
                Health = MaxHealth;
                Settle(lying: false);
                Recover();
            }
            body.detectCollisions = !Tumbling && !KnockedOut;
            return true;
        }

        void Settle(bool lying)
        {
            var upright = Quaternion.LookRotation(rollDirection);
            if (lying) model.SetLocalPositionAndRotation(Vector3.up * 0.35f, upright * Quaternion.Euler(-90, 0, 0));
            else model.SetLocalPositionAndRotation(Vector3.zero, upright);
        }

        protected void Board(Vehicle vehicle)
        {
            Vehicle = vehicle;
            vehicle.Driver = this;
            body.enabled = false;
            model.gameObject.SetActive(vehicle.ShowsRider);
        }

        protected Vehicle Leave()
        {
            var vehicle = Vehicle;
            vehicle.Driver = null;
            Vehicle = null;
            model.gameObject.SetActive(true);
            model.localPosition = Vector3.zero;
            Teleport(vehicle.ExitPoint(), vehicle.transform.eulerAngles.y);
            return vehicle;
        }

        protected void RideAlong()
        {
            transform.position = Vehicle.transform.position;
            if (Vehicle.ShowsRider) model.SetPositionAndRotation(Vehicle.Seat, Vehicle.transform.rotation * Quaternion.Euler(15, 0, 0));
        }
    }
}
