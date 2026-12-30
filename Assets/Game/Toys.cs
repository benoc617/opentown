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

        /// A bolt straight ahead that stuns the first person it reaches, or rattles the first vehicle.
        void Zap(bool right)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + ZapRest;
            Flourish(right);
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
            victim?.Hit(ZapDamage, Facing * 3 + Vector3.up * 2);
            rattled?.Damage(ZapDamage * 0.4f);
            Effect.Bolt(game.Layout.Moving, from + Facing * 0.5f, from + Facing * reach);
            Sound.Play(Sfx.Zap, transform.position);
        }

        /// Lobs a water balloon, and takes the next one out of the backpack if there is one.
        void Throw(bool right)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + ThrowRest;
            Flourish(right);
            Pack.Release(right);
            if (Pack.Count(Item.Balloon) > 0) Pack.Take(Item.Balloon);
            Effect.Lob(game, this, transform.position + Vector3.up * 1.4f + Facing * 0.5f, Facing * 14 + Vector3.up * 5);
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

        public static void Bolt(Transform parent, Vector3 from, Vector3 to)
        {
            var bolt = Build.Part(parent, PrimitiveType.Cube, (from + to) / 2, new Vector3(0.12f, 0.12f, Vector3.Distance(from, to)), new Color(0.5f, 1, 1)).AddComponent<Effect>();
            bolt.transform.rotation = Quaternion.LookRotation(to - from);
            bolt.life = 0.15f;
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
}
