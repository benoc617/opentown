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

        protected Game game;
        protected CharacterController body;
        protected Transform model;
        float fallSpeed, tumble, recovery;
        Vector3 momentum, rollDirection = Vector3.forward;

        protected void CreateBody(Color shirt)
        {
            body = GetComponent<CharacterController>();
            body.height = 1.9f;
            body.radius = 0.4f;
            body.center = Vector3.up * 0.95f;
            // The default threshold drops per-frame steps at very high frame rates.
            body.minMoveDistance = 0;

            model = Build.Group(transform, "Model", Build.ActorLayer);
            Build.Part(model, PrimitiveType.Capsule, Vector3.up * 0.7f, new Vector3(0.7f, 0.7f, 0.7f), shirt);
            Build.Part(model, PrimitiveType.Sphere, Vector3.up * 1.6f, Vector3.one * 0.6f, new Color(0.96f, 0.8f, 0.65f));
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
                if (!Tumbling) Pose(lying: KnockedOut);
            }
            else if ((recovery -= Time.deltaTime) <= 0)
            {
                Health = MaxHealth;
                Pose(lying: false);
                Recover();
            }
            body.detectCollisions = !Tumbling && !KnockedOut;
            return true;
        }

        void Pose(bool lying)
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
