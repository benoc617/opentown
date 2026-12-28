using UnityEngine;

namespace OpenTown
{
    /// A panel that retracts when someone allowed comes near. A locked door only opens for one home's player.
    public class Door : MonoBehaviour
    {
        public bool Open => openness > 0.9f;

        Game game;
        int? owner;
        float reach, openness;
        bool opening;
        Vector3 closed, size, slide;

        /// Centre and size are in world space; the panel retracts toward the slide direction.
        public static Door Create(TownLayout layout, Vector3 center, Vector3 size, Vector3 slide, Color color, int? owner = null, float reach = 3)
        {
            var door = Build.Part(layout.Moving, PrimitiveType.Cube, center, size, color, solid: true).AddComponent<Door>();
            door.game = layout.Moving.GetComponentInParent<Game>();
            (door.closed, door.size, door.slide, door.owner, door.reach) = (center, size, slide, owner, reach);
            layout.Doors.Add(door);
            return door;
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
