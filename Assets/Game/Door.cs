using UnityEngine;

namespace OpenTown
{
    /// A panel that retracts when someone allowed comes near. A locked door only opens for one home's player.
    public class Door : MonoBehaviour
    {
        public bool Open => openness > 0.9f;
        public bool Shut => openness <= 0;

        Game game;
        int? owner;
        float reach, openness;
        bool opening;
        Vector3 closed, size, slide;

        /// Centre and size are in world space; the panel retracts toward the slide direction.
        public static Door Create(TownLayout layout, Vector3 center, Vector3 size, Vector3 slide, Color color, int? owner = null, float reach = 3)
        {
            var door = Build.Part(layout.Moving, PrimitiveType.Cube, center, size, color, solid: true, finish: Finish.Satin).AddComponent<Door>();
            if (!Props.Unseen) Panelled(door.transform, size, color);
            door.game = layout.Moving.GetComponentInParent<Game>();
            (door.closed, door.size, door.slide, door.owner, door.reach) = (center, size, slide, owner, reach);
            layout.Doors.Add(door);
            return door;
        }

        /// Grooves across a roller door, or raised panels and a handle on an ordinary one. They are children, so
        /// they shrink away with it.
        static void Panelled(Transform door, Vector3 size, Color color)
        {
            var thin = size.x < size.z ? 0 : 2;
            var wide = 2 - thin;
            void Strip(float along, float up, float width, float height, float proud, Color paint, Finish finish)
            {
                foreach (var face in new[] { -1, 1 })
                {
                    Vector3 at = new(0, up / size.y, 0), scale = new(0, height / size.y, 0);
                    at[thin] = face * 0.5f;
                    scale[thin] = proud / size[thin];
                    at[wide] = along / size[wide];
                    scale[wide] = width / size[wide];
                    Build.Part(door, PrimitiveType.Cube, at, scale, paint, finish: finish);
                }
            }
            var shade = Color.Lerp(color, Color.black, 0.35f);
            if (size[wide] > 3)
            {
                for (var groove = 1; groove < 5; groove++) Strip(0, size.y * (groove / 5f - 0.5f), size[wide] * 0.98f, 0.06f, 0.05f, shade, Finish.Matte);
                Strip(0, -size.y * 0.4f, 0.3f, 0.05f, 0.06f, new Color(0.75f, 0.76f, 0.78f), Finish.Chrome);
                return;
            }
            foreach (var up in new[] { -0.23f, 0.23f })
            {
                Strip(0, up * size.y, size[wide] * 0.68f, size.y * 0.36f, 0.012f, shade, Finish.Satin);
                Strip(0, up * size.y, size[wide] * 0.6f, size.y * 0.32f, 0.026f, color, Finish.Satin);
            }
            Strip(size[wide] * 0.38f, -0.05f, 0.05f, 0.16f, 0.09f, new Color(0.75f, 0.76f, 0.78f), Finish.Chrome);
        }

        void Update()
        {
            var wanted = false;
            foreach (var player in game.Players)
            {
                if (owner != null && player.Index != owner) continue;
                var away = player.transform.position - closed;
                wanted |= Mathf.Abs(away.y) < 3 && Vector3.ProjectOnPlane(away, Vector3.up).magnitude < reach;
            }
            // A device in someone else's game hears the host's doors, so its own stay quiet.
            if (wanted != opening && !game.IsClient) Sound.Play(Sfx.Door, closed, 0.6f, 14);
            opening = wanted;
            var target = wanted ? 1 : 0;
            if (openness == target) return;
            openness = Mathf.MoveTowards(openness, target, 3 * Time.deltaTime);

            // Shrinking toward one edge reads as sliding into the wall, or rolling up for a garage.
            var axis = new Vector3(Mathf.Abs(slide.x), Mathf.Abs(slide.y), Mathf.Abs(slide.z));
            var gone = Vector3.Scale(size, axis) * (0.96f * openness);
            transform.localScale = size - gone;
            transform.position = closed + Vector3.Scale(slide, gone) / 2;
        }
    }
}
