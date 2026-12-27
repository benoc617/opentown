using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public class Game : MonoBehaviour
    {
        public const int MaxPlayers = 4, Walkers = 40, Drivers = 10, CashValue = 10;
        const float CashReach = 1.5f;

        public readonly List<Player> Players = new();
        public readonly List<Npc> Townspeople = new();
        public readonly List<Character> Characters = new();
        public readonly List<Vehicle> Vehicles = new();
        public readonly List<Transform> Cash = new();
        public TownLayout Layout { get; private set; }

        readonly List<Npc> walkers = new(), drivers = new();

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
            Vehicle.Spawn(this, VehicleKind.Car, curb + Vector3.left * 12, 0);
            Vehicle.Spawn(this, VehicleKind.Truck, curb, 0);
            Vehicle.Spawn(this, VehicleKind.Motorcycle, curb + Vector3.right * 12, 0);
            Vehicle.Spawn(this, VehicleKind.Helicopter, Town.ParkCenter + new Vector3(12, 0, -10), 0);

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

        void Update()
        {
            SyncPlayers();
            foreach (var coin in Cash) coin.Rotate(0, 120 * Time.deltaTime, 0);
        }

        /// Sets how many townspeople are on foot and how many are driving.
        public void Populate(int onFoot, int driving)
        {
            Resize(walkers, onFoot, index => Npc.SpawnWalker(this, index));
            Resize(drivers, driving, index => Npc.SpawnDriver(this, index));
        }

        void Resize(List<Npc> group, int count, System.Func<int, Npc> spawn)
        {
            while (group.Count < count)
            {
                var npc = spawn(group.Count);
                group.Add(npc);
                Townspeople.Add(npc);
                Characters.Add(npc);
            }
            while (group.Count > count)
            {
                var npc = group[^1];
                if (npc.Riding)
                {
                    Vehicles.Remove(npc.Vehicle);
                    Destroy(npc.Vehicle.gameObject);
                }
                group.RemoveAt(group.Count - 1);
                Townspeople.Remove(npc);
                Characters.Remove(npc);
                Destroy(npc.gameObject);
            }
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
