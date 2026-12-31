using UnityEngine;

namespace OpenTown
{
    /// An explosion built from primitives like everything else: a flash, a fireball that boils outward, smoke
    /// that rises after it, wreckage thrown clear, and a scorch left on the ground.
    public class Blast : MonoBehaviour
    {
        const float FlashTime = 0.14f, FireTime = 0.9f, SmokeTime = 3.6f, Life = 4.6f, Fall = 16, Bounce = 0.35f;
        const int Flames = 12, Puffs = 8;
        public const int Chunks = 14;

        struct Piece
        {
            public Transform Part;
            public Vector3 Velocity, Spin, Size;
        }

        readonly Piece[] pieces = new Piece[Chunks];
        readonly (Transform part, Vector3 way, float size)[] flames = new (Transform, Vector3, float)[Flames], puffs = new (Transform, Vector3, float)[Puffs];
        Transform flash, scorch;
        Light glare;
        float age, ground;

        /// How many pieces of wreckage are still in the air.
        public int Flying { get; private set; }
        /// How far the furthest piece has been thrown from the middle, along the ground.
        public float Thrown { get; private set; }

        public static Blast Spawn(Transform root, Vector3 position)
        {
            // A world server's town is never looked at.
            if (Props.Unseen) return null;
            var blast = Build.Group(root, "Blast", Build.ActorLayer).gameObject.AddComponent<Blast>();
            blast.transform.position = position + Vector3.up;
            blast.ground = position.y;
            blast.Make();
            return blast;
        }

        void Make()
        {
            Transform Ball(Color colour, Finish finish) => Build.Part(transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, colour, finish: finish).transform;
            // Up and outward, never into the ground.
            static Vector3 Way() => (Random.onUnitSphere + Vector3.up * 0.6f).normalized is var way && way.y < 0.1f ? new Vector3(way.x, 0.1f, way.z).normalized : way;

            flash = Ball(new Color(1, 0.97f, 0.85f), Finish.Glow);
            for (var i = 0; i < Flames; i++)
                flames[i] = (Ball(Color.Lerp(new Color(1, 0.32f, 0.04f), new Color(1, 0.78f, 0.2f), i / (Flames - 1f)), Finish.Glow), Way(), Random.Range(1.1f, 3.2f));
            for (var i = 0; i < Puffs; i++)
                puffs[i] = (Ball(Color.Lerp(new Color(0.14f, 0.14f, 0.14f), new Color(0.4f, 0.39f, 0.37f), i / (Puffs - 1f)), Finish.Matte), Way(), Random.Range(1.4f, 3.2f));
            for (var i = 0; i < Chunks; i++)
            {
                // Mostly torn metal; every third still glowing.
                var ember = i % 3 == 0;
                var size = ember ? Vector3.one * Random.Range(0.1f, 0.2f) : new Vector3(Random.Range(0.15f, 0.55f), Random.Range(0.06f, 0.25f), Random.Range(0.15f, 0.5f));
                var colour = ember ? new Color(1, 0.5f, 0.1f) : Color.Lerp(new Color(0.07f, 0.07f, 0.08f), new Color(0.3f, 0.29f, 0.28f), Random.value);
                pieces[i] = new Piece
                {
                    Part = Build.Part(transform, PrimitiveType.Cube, Vector3.zero, size, colour, finish: ember ? Finish.Glow : Finish.Matte).transform,
                    Velocity = Way() * Random.Range(7f, 17f), Spin = Random.onUnitSphere * Random.Range(200f, 700f), Size = size,
                };
            }
            if (Water.Depth(transform.position) <= 0)
            {
                scorch = Build.Part(transform, PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, new Color(0.06f, 0.06f, 0.06f), finish: Finish.Matte).transform;
                scorch.position = new Vector3(transform.position.x, ground + 0.07f, transform.position.z);
            }
            glare = gameObject.AddComponent<Light>();
            (glare.type, glare.color, glare.range, glare.intensity, glare.shadows) = (LightType.Point, new Color(1, 0.7f, 0.35f), 28, 0, LightShadows.None);
            Update();
        }

        void Update()
        {
            age += Time.deltaTime;
            // The flash is over almost before it is seen, and lights everything round it as it goes.
            var lit = Mathf.Clamp01(age / FlashTime);
            flash.localScale = Vector3.one * (lit < 1 ? lit * 9 : 0);
            glare.intensity = Mathf.Max(0, 1 - age / (FireTime * 0.6f)) * 60;

            // Fire boils outward and is gone; smoke follows it out, then climbs and thins.
            var burn = Mathf.Clamp01(age / FireTime);
            foreach (var (part, way, size) in flames)
            {
                part.localPosition = way * (3.2f * Mathf.Sqrt(burn)) + Vector3.up * (burn * 1.5f);
                part.localScale = Vector3.one * (size * Mathf.Sin(Mathf.Sqrt(burn) * Mathf.PI));
            }
            var drift = Mathf.Clamp01((age - FireTime * 0.25f) / SmokeTime);
            foreach (var (part, way, size) in puffs)
            {
                part.localPosition = way * (1 + 2.6f * Mathf.Sqrt(drift)) + Vector3.up * (drift * 7);
                part.localScale = Vector3.one * (size * Mathf.Sin(Mathf.Pow(drift, 0.6f) * Mathf.PI));
            }

            var fading = Mathf.Clamp01((Life - age) / 0.6f);
            (Flying, Thrown) = (0, 0);
            for (var i = 0; i < Chunks; i++)
            {
                ref var piece = ref pieces[i];
                var rest = ground + piece.Size.y / 2 + 0.02f;
                if (piece.Velocity != Vector3.zero)
                {
                    piece.Velocity += Vector3.down * (Fall * Time.deltaTime);
                    piece.Part.position += piece.Velocity * Time.deltaTime;
                    piece.Part.Rotate(piece.Spin * Time.deltaTime, Space.World);
                    if (piece.Part.position.y <= rest && piece.Velocity.y < 0)
                    {
                        // One bounce, then it lies where it fell.
                        piece.Part.position = new Vector3(piece.Part.position.x, rest, piece.Part.position.z);
                        piece.Velocity = piece.Velocity.y > -4 ? Vector3.zero : new Vector3(piece.Velocity.x * 0.5f, -piece.Velocity.y * Bounce, piece.Velocity.z * 0.5f);
                        piece.Spin *= 0.4f;
                    }
                    else Flying++;
                }
                piece.Part.localScale = piece.Size * fading;
                Thrown = Mathf.Max(Thrown, Vector3.ProjectOnPlane(piece.Part.position - transform.position, Vector3.up).magnitude);
            }
            if (scorch != null) scorch.localScale = new Vector3(6.5f, 0.01f, 6.5f) * (Mathf.Clamp01(age / 0.25f) * fading);
            if (age > Life) Destroy(gameObject);
        }
    }
}
