using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public class Game : MonoBehaviour
    {
        public const int MaxPlayers = 4;
        public readonly List<Player> Players = new();
        public readonly List<Vehicle> Vehicles = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
        }

        void Awake()
        {
            foreach (var other in FindObjectsByType<Camera>()) other.gameObject.SetActive(false);
            Town.Create(transform);
            var curb = Town.ParkCenter + new Vector3(0, 0, 18);
            Vehicles.Add(Vehicle.Spawn(transform, VehicleKind.Car, curb + Vector3.left * 12, 0));
            Vehicles.Add(Vehicle.Spawn(transform, VehicleKind.Truck, curb, 0));
            Vehicles.Add(Vehicle.Spawn(transform, VehicleKind.Motorcycle, curb + Vector3.right * 12, 0));
            Vehicles.Add(Vehicle.Spawn(transform, VehicleKind.Helicopter, Town.ParkCenter + new Vector3(12, 0, -10), 0));
            SyncPlayers();
        }

        void Update() => SyncPlayers();

        /// One player per connected gamepad; with none, a single keyboard player.
        void SyncPlayers()
        {
            var pads = Gamepad.all;
            var wanted = Mathf.Clamp(pads.Count, 1, MaxPlayers);
            while (Players.Count < wanted) Players.Add(Player.Spawn(this, Players.Count));
            while (Players.Count > wanted)
            {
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
            .Where(v => v.Driver == null && Vector3.Distance(v.transform.position, position) < reach + v.HalfWidth)
            .OrderBy(v => Vector3.Distance(v.transform.position, position))
            .FirstOrDefault();
    }
}
