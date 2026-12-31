using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// The harmless arsenal: a foam bat, a toy zapper and water balloons. Each knocks people about and none
    /// does anything a nap won't fix. Nothing works on a home lot or inside a workplace.
    public partial class Player
    {
        public const float BatDamage = 15, ZapDamage = 25, SplashDamage = 10;
        const float BatReach = 2.1f, ZapRange = 25, ZapWidth = 0.9f, BatRest = 0.5f, ZapRest = 0.9f, ThrowRest = 0.6f;

        float readyAt;

        /// A swing at whoever is in arm's reach in front.
        void Swing(bool right)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + BatRest;
            Flourish(right);
            var struck = false;
            foreach (var other in game.Characters.ToArray())
            {
                var away = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up);
                if (other == this || other.Riding || away.magnitude > BatReach || Vector3.Dot(away.normalized, Facing) < 0.3f) continue;
                other.Hit(BatDamage, Facing * 6 + Vector3.up * 3);
                struck = true;
            }
            Sound.Play(struck ? Sfx.Whack : Sfx.Cast, transform.position);
        }

        /// Where a bolt from this player's zapper goes: from the muzzle to the first thing in its way, which may
        /// be a person, a vehicle, a wall or nothing at all.
        (Vector3 from, Vector3 to, Character victim, Vehicle rattled) Sight()
        {
            var from = transform.position + Vector3.up * 1.2f;
            var reach = Physics.Raycast(from, Facing, out var wall, ZapRange, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore) ? wall.distance : ZapRange;
            // How far along the bolt something stands, if it is inside the bolt's width at all.
            float Along(Vector3 at, float girth)
            {
                var ahead = Vector3.Dot(at - from, Facing);
                return ahead > 0.5f && ahead < reach && Vector3.ProjectOnPlane(at - from, Facing).magnitude < girth ? ahead : float.MaxValue;
            }
            Character victim = null;
            Vehicle rattled = null;
            foreach (var other in game.Characters)
                if (other != this && !other.Riding && Along(other.transform.position + Vector3.up, ZapWidth) < reach) (victim, reach) = (other, Along(other.transform.position + Vector3.up, ZapWidth));
            foreach (var vehicle in game.Vehicles)
                if (vehicle != Vehicle && Along(vehicle.transform.position + Vector3.up * 0.8f, vehicle.HalfLength) < reach) (rattled, victim, reach) = (vehicle, null, Along(vehicle.transform.position + Vector3.up * 0.8f, vehicle.HalfLength));
            return (from + Facing * 0.5f, from + Facing * reach, victim, rattled);
        }

        /// A bolt straight ahead that stuns the first person it reaches, or rattles the first vehicle.
        void Zap(bool right)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + ZapRest;
            Flourish(right);
            var (_, _, victim, rattled) = Sight();
            victim?.Hit(ZapDamage, Facing * 3 + Vector3.up * 2);
            rattled?.Damage(ZapDamage * 0.4f);
            Flash();
            Sound.Play(Sfx.Zap, transform.position);
        }

        /// Draws the bolt of this player's zapper. A joined device calls it on hearing the zap, since only the
        /// sound is sent: it works out for itself where the bolt went.
        public Bolt Flash()
        {
            var (from, to, _, _) = Sight();
            return Bolt.Fire(game.Layout.Moving, from, to);
        }

        const float ThrowSpeed = 14, ThrowLift = 5, ThrowHeight = 1.4f;

        /// Where each toy in hand is pointed, for the marks on screen: the end of the zapper's bolt, and the
        /// spot a balloon thrown now would come down.
        public List<Vector3> Aims()
        {
            var aims = new List<Vector3>();
            if (Riding || KnockedOut || Panel != null || MapOpen) return aims;
            if (Pack.Holding(Item.Zapper)) aims.Add(Sight().to);
            // Up and over: the time to fall back to the ground from the hand, at the speed it leaves.
            var aloft = (ThrowLift + Mathf.Sqrt(ThrowLift * ThrowLift + 2 * 9.8f * ThrowHeight)) / 9.8f;
            if (Pack.Holding(Item.Balloon)) aims.Add(transform.position + Facing * (0.5f + ThrowSpeed * aloft));
            return aims;
        }

        /// Lobs a water balloon, and takes the next one out of the backpack if there is one.
        void Throw(bool right)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + ThrowRest;
            Flourish(right);
            Pack.Release(right);
            if (Pack.Count(Item.Balloon) > 0) Pack.Take(Item.Balloon);
            Effect.Lob(game, this, transform.position + Vector3.up * ThrowHeight + Facing * 0.5f, Facing * ThrowSpeed + Vector3.up * ThrowLift);
            Sound.Play(Sfx.Cast, transform.position);
        }
    }

    /// Short-lived things the toys leave in the air: a zapper's bolt, a balloon in flight and its splash.
    public class Effect : MonoBehaviour
    {
        const float SplashReach = 3, Gravity = 9.8f, OverRoof = 1.6f;

        Game game;
        Character thrower;
        Vector3 velocity;
        float age, life;
        bool flying;

        /// The burst a balloon leaves, for a device that only heard it land.
        public static void Splash(Transform parent, Vector3 at)
        {
            var splash = Build.Part(parent, PrimitiveType.Sphere, at, Vector3.zero, new Color(0.6f, 0.85f, 1, 0.5f)).AddComponent<Effect>();
            splash.life = 0.35f;
        }

        public static void Lob(Game game, Character thrower, Vector3 from, Vector3 velocity)
        {
            var balloon = Build.Part(game.Layout.Moving, PrimitiveType.Sphere, from, new Vector3(0.3f, 0.36f, 0.3f), new Color(0.2f, 0.6f, 1)).AddComponent<Effect>();
            (balloon.game, balloon.thrower, balloon.velocity, balloon.flying, balloon.life) = (game, thrower, velocity, true, 6);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (flying) Fly();
            else if (life > 0.3f) transform.localScale = Vector3.one * (age / life * SplashReach * 2);
            if (age > life) Destroy(gameObject);
        }

        /// Falls in an arc until it meets the ground, the water, or somebody who isn't the one who threw it.
        void Fly()
        {
            velocity += Vector3.down * (Gravity * Time.deltaTime);
            transform.position += velocity * Time.deltaTime;
            var here = transform.position;
            var landed = here.y < 0.15f - Mathf.Min(Water.Depth(here), 0.6f);
            foreach (var other in game.Characters)
                landed |= other != thrower && !other.Riding && Vector3.Distance(other.transform.position + Vector3.up, here) < 1.1f;
            landed |= game.Missions != null && game.Missions.Ablaze(here);
            // A vehicle under the arc is hit, not flown over: a throw from beside a car would otherwise clear it.
            foreach (var vehicle in game.Vehicles)
            {
                var box = vehicle.GetComponent<Collider>().bounds;
                box.Encapsulate(box.center + Vector3.up * (box.extents.y + OverRoof));
                landed |= vehicle.Driver != thrower && box.Contains(here);
            }
            if (!landed) return;

            foreach (var other in game.Characters.ToArray())
            {
                var away = other.transform.position - here;
                if (away.magnitude < SplashReach && !other.Riding) other.Hit(Player.SplashDamage, Vector3.ProjectOnPlane(away, Vector3.up).normalized * 5 + Vector3.up * 3);
            }
            game.Missions?.Splash(here);
            Sound.Play(Sfx.Splat, here);
            // The same object becomes the splash: a pale ball that swells and is gone.
            (flying, age, life) = (false, 0, 0.35f);
            GetComponent<Renderer>().sharedMaterial = Build.Paint(new Color(0.6f, 0.85f, 1, 0.5f));
        }
    }

    /// A zapper's bolt: a crackling line that runs out from the muzzle to whatever it reaches, and sparks there.
    public class Bolt : MonoBehaviour
    {
        const int Links = 8;
        const float Flight = 0.11f, Life = 0.34f, Wander = 0.28f;

        readonly Transform[] links = new Transform[Links];
        Transform spark;
        Vector3 from, to;
        float age;

        /// Where the front of the bolt has got to.
        public Vector3 Tip { get; private set; }

        public static Bolt Fire(Transform parent, Vector3 from, Vector3 to)
        {
            if (Props.Unseen) return null;
            var bolt = Build.Group(parent, "Bolt", Build.ActorLayer).gameObject.AddComponent<Bolt>();
            (bolt.from, bolt.to, bolt.Tip) = (from, to, from);
            Color core = new(0.75f, 1, 1), glow = new(0.35f, 0.85f, 1);
            for (var i = 0; i < Links; i++) bolt.links[i] = Build.Part(bolt.transform, PrimitiveType.Cube, from, Vector3.zero, i % 2 == 0 ? core : glow, finish: Finish.Glow).transform;
            bolt.spark = Build.Part(bolt.transform, PrimitiveType.Sphere, from, Vector3.zero, core, finish: Finish.Glow).transform;
            return bolt;
        }

        void Update()
        {
            age += Time.deltaTime;
            Tip = Vector3.Lerp(from, to, Mathf.Clamp01(age / Flight));
            // Once it has arrived it thins away, and the spark where it struck flares and dies.
            var spent = Mathf.Clamp01((age - Flight) / (Life - Flight));
            var across = Vector3.Cross(to - from, Vector3.up).normalized;
            var last = from;
            for (var i = 0; i < Links; i++)
            {
                // Each joint strays from the straight line, afresh every frame: that is the crackle.
                var along = Vector3.Lerp(from, Tip, (i + 1f) / Links);
                var next = i == Links - 1 ? along : along + (across * Random.Range(-Wander, Wander) + Vector3.up * Random.Range(-Wander, Wander));
                links[i].SetPositionAndRotation((last + next) / 2, next == last ? Quaternion.identity : Quaternion.LookRotation(next - last));
                links[i].localScale = new Vector3(0.09f, 0.09f, Vector3.Distance(last, next)) * 1f - new Vector3(0.09f, 0.09f, 0) * spent;
                last = next;
            }
            spark.position = Tip;
            spark.localScale = Vector3.one * (age < Flight ? 0.3f : Mathf.Sin(spent * Mathf.PI) * 1.4f + 0.2f * (1 - spent));
            if (age > Life) Destroy(gameObject);
        }
    }
}
