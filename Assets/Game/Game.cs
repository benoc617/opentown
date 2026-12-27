using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public class Game : MonoBehaviour
    {
        public const int MaxPlayers = 4, Walkers = 40, Drivers = 10, DriverSlots = 10, CashValue = 10;
        public const float BlastRadius = 10, BlastDamage = 120;
        const float CashReach = 1.5f, ClearRoad = 12, OutOfSight = 40;

        /// Seconds until a wreck explodes, a downed townsperson vanishes, and a parked vehicle returns.
        public float FuseTime = 30, VanishAfter = 90, RespawnDelay = 20;

        public readonly List<Player> Players = new();
        public readonly List<Npc> Townspeople = new();
        public readonly List<Character> Characters = new();
        public readonly List<Vehicle> Vehicles = new();
        public readonly List<Transform> Cash = new();
        public TownLayout Layout { get; private set; }

        class Parking
        {
            public VehicleKind Kind;
            public Vector3 Position;
            public Vehicle Vehicle;
            public float Empty;
        }

        readonly List<Parking> parking = new();
        int walkerGoal, driverGoal, spawned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            foreach (var other in FindObjectsByType<Camera>()) other.gameObject.SetActive(false);
            Layout = Town.Create(transform);
            var curb = Town.ParkCenter + new Vector3(0, 0, 18);
            Park(VehicleKind.Car, curb + Vector3.left * 12);
            Park(VehicleKind.Truck, curb);
            Park(VehicleKind.Motorcycle, curb + Vector3.right * 12);
            Park(VehicleKind.Helicopter, Town.ParkCenter + new Vector3(12, 0, -10));

            foreach (var spot in Layout.CashSpots)
            {
                var coin = Build.Group(transform, "Cash");
                coin.localPosition = spot + Vector3.up;
                Build.Part(coin, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.8f, 0.05f, 0.8f), new Color(1, 0.82f, 0.2f))
                    .transform.localRotation = Quaternion.Euler(90, 0, 0);
                Cash.Add(coin);
            }

            SyncPlayers();
            Populate(Walkers, Drivers);
        }

        void Park(VehicleKind kind, Vector3 position) =>
            parking.Add(new Parking { Kind = kind, Position = position, Vehicle = Vehicle.Spawn(this, kind, position, 0) });

        void Update()
        {
            SyncPlayers();
            foreach (var coin in Cash) coin.Rotate(0, 120 * Time.deltaTime, 0);
            Upkeep();
        }

        /// Sets how many townspeople are on foot and how many are driving, and makes it so at once.
        public void Populate(int onFoot, int driving)
        {
            (walkerGoal, driverGoal) = (onFoot, driving);
            foreach (var npc in Townspeople.Where(n => n.Riding).Skip(driving).Concat(Townspeople.Where(n => !n.Riding).Skip(onFoot)).ToList())
            {
                if (npc.Riding) Remove(npc.Vehicle);
                Retire(npc);
            }
            while (Count(riding: false) < onFoot) Add(Npc.SpawnWalker(this, spawned++));
            for (var slot = 0; Count(riding: true) < driving && slot < DriverSlots; slot++) Add(Npc.SpawnDriver(this, slot));
        }

        /// Replaces townspeople who vanished, traffic that was wrecked, and parked vehicles that blew up.
        void Upkeep()
        {
            foreach (var bay in parking)
            {
                bay.Empty = bay.Vehicle == null ? bay.Empty + Time.deltaTime : 0;
                if (bay.Empty > RespawnDelay) bay.Vehicle = Vehicle.Spawn(this, bay.Kind, bay.Position, 0);
            }

            if (Count(riding: false) < walkerGoal)
            {
                var index = spawned++;
                // Newcomers appear where no player is looking.
                if (!PlayerWithin(Town.Corner(Npc.WalkerNode(index)), OutOfSight)) Add(Npc.SpawnWalker(this, index));
            }
            if (Count(riding: true) < driverGoal)
            {
                var slot = spawned++ % DriverSlots;
                var start = Npc.DriverStart(slot);
                if (!PlayerWithin(start, OutOfSight) && !Vehicles.Any(v => Vector3.Distance(v.transform.position, start) < ClearRoad))
                    Add(Npc.SpawnDriver(this, slot));
            }
        }

        int Count(bool riding) => Townspeople.Count(n => n.Riding == riding);

        bool PlayerWithin(Vector3 point, float distance) => Players.Any(p => Vector3.Distance(p.transform.position, point) < distance);

        void Add(Npc npc)
        {
            Townspeople.Add(npc);
            Characters.Add(npc);
        }

        /// Takes a townsperson out of the game.
        public void Retire(Npc npc)
        {
            Townspeople.Remove(npc);
            Characters.Remove(npc);
            Destroy(npc.gameObject);
        }

        void Remove(Vehicle vehicle)
        {
            Vehicles.Remove(vehicle);
            Destroy(vehicle.gameObject);
        }

        /// Destroys a vehicle in a fireball that hurts and throws everything nearby.
        public void Explode(Vehicle vehicle)
        {
            var center = vehicle.transform.position;
            if (vehicle.Driver != null) vehicle.Driver.Dismount();
            Remove(vehicle);
            Blast.Spawn(transform, center);

            float Force(Vector3 point) => BlastDamage * Mathf.Clamp01(1 - Vector3.Distance(point, center) / BlastRadius);
            foreach (var character in Characters)
            {
                var away = character.transform.position - center;
                if (away.magnitude < BlastRadius) character.Hit(Force(character.transform.position), away.normalized * 10 + Vector3.up * 6);
            }
            foreach (var other in Vehicles) other.Damage(Force(other.transform.position));
        }

        /// One player per connected gamepad; with none, a single keyboard player.
        void SyncPlayers()
        {
            var pads = Gamepad.all;
            var wanted = Mathf.Clamp(pads.Count, 1, MaxPlayers);
            while (Players.Count < wanted)
            {
                Players.Add(Player.Spawn(this, Players.Count));
                Characters.Add(Players[^1]);
            }
            while (Players.Count > wanted)
            {
                Characters.Remove(Players[^1]);
                Destroy(Players[^1].gameObject);
                Players.RemoveAt(Players.Count - 1);
            }
            for (var i = 0; i < Players.Count; i++)
            {
                Players[i].Pad = i < pads.Count ? pads[i] : null;
                Players[i].View.rect = Viewport(i, Players.Count);
            }
        }

        public static Rect Viewport(int index, int count) => count switch
        {
            1 => new Rect(0, 0, 1, 1),
            2 => new Rect(index * 0.5f, 0, 0.5f, 1),
            _ => new Rect(index % 2 * 0.5f, index < 2 ? 0.5f : 0, 0.5f, 0.5f),
        };

        public Vehicle FreeVehicleNear(Vector3 position, float reach) => Vehicles
            .Where(v => v.Driver == null && v.Operable && Vector3.Distance(v.transform.position, position) < reach + v.HalfWidth)
            .OrderBy(v => Vector3.Distance(v.transform.position, position))
            .FirstOrDefault();

        /// Picks up any cash within reach and returns its value.
        public int CollectCash(Vector3 position)
        {
            var total = 0;
            for (var i = Cash.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(Cash[i].position, position + Vector3.up) > CashReach) continue;
                Destroy(Cash[i].gameObject);
                Cash.RemoveAt(i);
                total += CashValue;
            }
            return total;
        }
    }
}
