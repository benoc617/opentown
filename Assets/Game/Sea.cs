using UnityEngine;

namespace OpenTown
{
    /// Fish swimming loops in the sea. They are scenery: what you catch doesn't depend on them.
    public class Sea : MonoBehaviour
    {
        const int Count = 30;
        Transform[] fish;

        public static void Create(TownLayout layout)
        {
            var sea = Build.Group(layout.Moving, "Sea").gameObject.AddComponent<Sea>();
            sea.fish = new Transform[Count];
            for (var i = 0; i < Count; i++)
            {
                sea.fish[i] = Items.Model(sea.transform, Item.Fish);
                sea.fish[i].localScale = Vector3.one * (1 + i % 3 * 0.4f);
            }
        }

        /// How deep the sea bed is at a given X; zero at the shore.
        public static float Bed(float x) => -Mathf.Max(0, x - Town.Shore) * Town.SeaDepth / (Town.HalfSize - Town.Shore);

        void Update()
        {
            for (var i = 0; i < fish.Length; i++)
            {
                // Each fish circles its own point, slower for the bigger loops.
                var radius = 3 + i % 5;
                var turn = Time.time * (0.9f - radius * 0.08f) + i * 1.7f;
                var home = new Vector3(Town.Shore + 10 + i * 37 % 16, 0, -160 + i * 320f / Count);
                var at = home + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * radius;
                at.y = Mathf.Lerp(Bed(at.x) + 0.4f, Town.WaterLevel - 0.4f, 0.3f + i % 4 * 0.15f);
                fish[i].SetPositionAndRotation(at, Quaternion.LookRotation(new Vector3(-Mathf.Sin(turn), 0, Mathf.Cos(turn))));
            }
        }
    }
}
