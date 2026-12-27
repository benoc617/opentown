using UnityEngine;

namespace OpenTown
{
    /// A short fireball with rising smoke, built from primitives like everything else.
    public class Blast : MonoBehaviour
    {
        const float FireTime = 0.5f, SmokeTime = 2.5f;

        Transform fire, smoke;
        float age;

        public static void Spawn(Transform root, Vector3 position)
        {
            var blast = Build.Group(root, "Blast", Build.ActorLayer).gameObject.AddComponent<Blast>();
            blast.transform.position = position + Vector3.up;
            blast.fire = Build.Part(blast.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Color(1, 0.55f, 0.1f)).transform;
            blast.smoke = Build.Group(blast.transform, "Smoke", Build.ActorLayer);
            for (var i = 0; i < 5; i++)
                Build.Part(blast.smoke, PrimitiveType.Sphere, Quaternion.Euler(0, i * 72, 0) * Vector3.forward * 1.5f, Vector3.one, new Color(0.15f, 0.15f, 0.15f));
        }

        void Update()
        {
            age += Time.deltaTime;
            fire.localScale = Vector3.one * (Mathf.Sin(Mathf.Clamp01(age / FireTime) * Mathf.PI) * 7);
            var drift = Mathf.Clamp01(age / SmokeTime);
            smoke.localPosition = Vector3.up * (drift * 6);
            smoke.localScale = Vector3.one * (Mathf.Sin(drift * Mathf.PI) * 2.5f);
            if (age > SmokeTime) Destroy(gameObject);
        }
    }
}
