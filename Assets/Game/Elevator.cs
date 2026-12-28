using UnityEngine;

namespace OpenTown
{
    /// A car that carries players on foot between a building's floors.
    public class Elevator : MonoBehaviour
    {
        public const float Speed = 3, HalfWidth = 1.1f;

        /// The floor the car is stopped at, or was last stopped at while it moves.
        public int Floor { get; private set; }
        public bool Moving => !Mathf.Approximately(height, target * Tower.Storey);
        public int Floors => gates.Length;

        public static string Name(int floor) => floor == 0 ? "G" : floor.ToString();

        Game game;
        Vector3 foot;
        GameObject[] gates;
        int target;
        float height;

        /// Foot is the centre of the shaft at ground level; the shaft's doorway faces +Z.
        public static Elevator Create(TownLayout layout, Vector3 foot, int floors)
        {
            Color steel = new(0.55f, 0.57f, 0.6f), panel = new(0.8f, 0.75f, 0.6f);
            var car = Build.Group(layout.Moving, "Elevator").gameObject.AddComponent<Elevator>();
            car.game = layout.Moving.GetComponentInParent<Game>();
            car.foot = car.transform.position = foot;
            car.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            Build.Part(car.transform, PrimitiveType.Cube, Vector3.down * 0.1f, new Vector3(HalfWidth * 2, 0.2f, HalfWidth * 2), panel, solid: true);
            Build.Part(car.transform, PrimitiveType.Cube, Vector3.up * 2.7f, new Vector3(HalfWidth * 2, 0.1f, HalfWidth * 2), panel);

            // A gate closes each floor's doorway unless the car is waiting there.
            car.gates = new GameObject[floors];
            for (var floor = 0; floor < floors; floor++)
            {
                var level = foot + Vector3.up * (floor * Tower.Storey);
                car.gates[floor] = Build.Part(layout.Moving, PrimitiveType.Cube, level + new Vector3(0, 1.2f, 1.2f), new Vector3(1.6f, 2.4f, 0.1f), steel, solid: true);
                var stop = floor;
                layout.Spots.Add(new Spot { Position = level + Vector3.forward * 2.1f, Label = _ => "Call elevator", Use = _ => car.Call(stop) });
            }
            layout.Elevators.Add(car);
            return car;
        }

        /// A copy in someone else's game is put where the host says and moves nobody.
        public bool Puppet;

        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        public void Describe(System.IO.BinaryWriter writer)
        {
            writer.Write(height);
            writer.Write((byte)target);
            writer.Write((byte)Floor);
        }

        public void Mirror(System.IO.BinaryReader reader)
        {
            (height, target, Floor) = (reader.ReadSingle(), Mathf.Min(reader.ReadByte(), gates.Length - 1), reader.ReadByte());
            Puppet = true;
            transform.position = foot + Vector3.up * height;
        }

        public void Call(int floor) => target = Mathf.Clamp(floor, 0, gates.Length - 1);

        public bool Holds(Vector3 point)
        {
            var inside = point - transform.position;
            return Mathf.Abs(inside.x) < HalfWidth && Mathf.Abs(inside.z) < HalfWidth && inside.y > -0.5f && inside.y < 2.8f;
        }

        void Update()
        {
            if (Puppet)
            {
                for (var floor = 0; floor < gates.Length; floor++) gates[floor].SetActive(Moving || Floor != floor);
                return;
            }
            var next = Mathf.MoveTowards(height, target * Tower.Storey, Speed * Time.deltaTime);
            var rise = next - height;
            if (rise != 0)
            {
                // A CharacterController isn't pushed by a moving floor, so riders are moved with it.
                var riders = game.Players.FindAll(p => !p.Riding && Holds(p.transform.position));
                height = next;
                transform.position = foot + Vector3.up * height;
                foreach (var rider in riders) rider.Carry(Vector3.up * rise);
            }
            if (!Moving && Floor != target) Sound.Play(Sfx.Ding, transform.position, 0.7f, 14);
            if (!Moving) Floor = target;
            for (var floor = 0; floor < gates.Length; floor++) gates[floor].SetActive(Moving || Floor != floor);
        }
    }
}
