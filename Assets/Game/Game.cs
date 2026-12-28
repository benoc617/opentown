using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public class Game : MonoBehaviour
    {
        public const int MaxPlayers = 4, Walkers = 60, Drivers = 14, DriverSlots = 24, CashValue = 10;
        public const float BlastRadius = 10, BlastDamage = 120;
        const float CashReach = 1.5f, ClearRoad = 12, OutOfSight = 40, ClearBay = 4, ClearSpot = 1.6f;

        /// Seconds until a wreck explodes, a downed townsperson vanishes, and an owned vehicle returns home.
        public float FuseTime = 30, VanishAfter = 90, RespawnDelay = 20;
        /// How long a shift at the diner lasts, and the range of seconds a fish takes to bite.
        public float ShiftLength = 180;
        public Vector2 BiteWait = new(2, 6);
        /// How long a townsperson rests on a bench, and how likely one is to head for a free bench at each corner.
        public Vector2 RestTime = new(15, 40);
        public float RestChance = 0.2f;
        /// How long a diner customer waits to be served, and how long an emptied fishing area takes to restock.
        public float CustomerPatience = 25, FishRestock = 240;

        public readonly List<Player> Players = new();
        public readonly List<Npc> Townspeople = new();
        public readonly List<Character> Characters = new();
        public readonly List<Vehicle> Vehicles = new();
        public readonly List<Transform> Cash = new();
        public TownLayout Layout { get; private set; }
        /// True while the pointer is captured for looking around, not free to click.
        public bool MouseHeld { get; private set; }

        readonly List<(Player owner, VehicleSave vehicle, float due)> lost = new();
        int walkerGoal, driverGoal, spawned;
        bool mouseFreed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            Saves.Folder = System.IO.Path.Combine(Application.persistentDataPath, "Characters");
            if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
        }

        public static int Price(VehicleKind kind) => VehicleSpecs.Of(kind).Price;

        /// Where at home a kind of vehicle lives. Each place holds one.
        enum Berth { Garage, Roof, Stand }

        static Berth BerthFor(VehicleKind kind) =>
            VehicleSpecs.Of(kind).Flies ? Berth.Roof : kind == VehicleKind.Bicycle ? Berth.Stand : Berth.Garage;

        /// A free place for that berth at the home, or null when it is occupied.
        Vector3? Place(Home home, Berth berth)
        {
            if (berth != Berth.Garage) return Clear(berth == Berth.Roof ? home.Roof : home.BikeStand) ? berth == Berth.Roof ? home.Roof : home.BikeStand : null;
            foreach (var spot in home.GarageSpots)
                if (Clear(spot, ClearSpot)) return spot;
            return null;
        }

        int Capacity(Home home, Berth berth) => berth == Berth.Garage ? home.GarageSpots.Length : 1;

        IEnumerable<Vehicle> Owned(Player player, Berth berth) => Vehicles.Where(v => v.Owner == player && BerthFor(v.Kind) == berth);

        const float SaveInterval = 2;
        readonly Dictionary<Player, string> written = new();
        float nextSave;

        void Awake()
        {
            foreach (var other in FindObjectsByType<Camera>()) other.gameObject.SetActive(false);
            Layout = Town.Create(transform);

            foreach (var (kind, position) in Layout.Displays)
            {
                Vehicle.SpawnDisplay(this, kind, position, 0);
                Layout.Spots.Add(new Spot
                {
                    Position = position + Vector3.forward * 3.5f,
                    Label = player => Refusal(player, kind) ?? $"Buy {VehicleSpecs.Of(kind).Name} ${Price(kind)}",
                    Use = player => Buy(player, kind),
                });
            }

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
            if (Time.unscaledTime >= nextSave)
            {
                nextSave = Time.unscaledTime + SaveInterval;
                SaveAll();
            }
            CaptureMouse();
            foreach (var coin in Cash) coin.Rotate(0, 120 * Time.deltaTime, 0);
            Upkeep();
        }

        /// Holds the pointer for mouse look, and frees it for the map. Escape lets go; a click takes it back.
        void CaptureMouse()
        {
            if (Mouse.current == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) mouseFreed = true;
            else if (Mouse.current.leftButton.wasPressedThisFrame) mouseFreed = false;
            MouseHeld = !mouseFreed && !Players[0].MapOpen;
            Cursor.lockState = MouseHeld ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !MouseHeld;
        }

        /// True on any home's lot and inside the workplaces, where nothing takes damage.
        public bool IsSafe(Vector3 point)
        {
            foreach (var home in Layout.Homes)
                if (home.Contains(point)) return true;
            foreach (var zone in Layout.SafeZones)
                if (zone.Contains(point)) return true;
            return false;
        }

        /// A label to float over each vehicle for sale, so its price shows whatever the player can afford.
        public IEnumerable<(Vector3 at, string text)> PriceTags => Layout.Displays.Select((display, index) =>
            // Neighbouring tags sit at different heights so they don't run together.
            (display.position + Vector3.up * (VehicleSpecs.Of(display.kind).Size.y + 1.3f + index % 2 * 0.7f),
                $"{VehicleSpecs.Of(display.kind).Name}  ${Price(display.kind):N0}"));

        /// Why this player can't buy that kind of vehicle right now, or null if they can.
        public string Refusal(Player player, VehicleKind kind)
        {
            var berth = BerthFor(kind);
            var taken = Owned(player, berth).Count() >= Capacity(player.Home, berth) || Place(player.Home, berth) == null;
            if (taken) return berth == Berth.Roof ? "Roof pad full" : berth == Berth.Stand ? "Bicycle stand full" : "Garage full";
            return player.Cash < Price(kind) ? "Not enough cash" : null;
        }

        /// Sells the player a vehicle and delivers it to their home.
        public void Buy(Player player, VehicleKind kind)
        {
            if (Refusal(player, kind) == null && player.Spend(Price(kind))) Deliver(player, kind);
        }

        bool Clear(Vector3 point, float radius = ClearBay) => !Vehicles.Any(v => Vector3.Distance(v.transform.position, point) < radius);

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

        /// Keeps the town stocked, and looks after garages and owned vehicles.
        void Upkeep()
        {
            foreach (var home in Layout.Homes)
            {
                var owner = home.Index < Players.Count ? Players[home.Index] : null;
                foreach (var vehicle in Vehicles)
                {
                    if (vehicle.Driver != null || !home.InGarage(vehicle.transform.position)) continue;
                    vehicle.Repair();
                    if (owner == null || vehicle.Owner == owner || BerthFor(vehicle.Kind) != Berth.Garage) continue;
                    // The garage is full of what's parked in it, so a newcomer displaces vehicles left elsewhere first.
                    var displaced = Owned(owner, Berth.Garage).OrderBy(v => home.InGarage(v.transform.position)).ToList();
                    foreach (var previous in displaced.Take(displaced.Count - home.GarageSpots.Length + 1)) previous.Owner = null;
                    vehicle.Owner = owner;
                }
            }

            // The auto shop mends any owned vehicle that is brought in, and tells its owner.
            foreach (var vehicle in Vehicles)
            {
                if (vehicle.Health >= vehicle.MaxHealth || !Layout.AutoShop.Serves(vehicle)) continue;
                vehicle.Repair();
                vehicle.Owner.Say($"{vehicle.Name} repaired");
            }

            for (var i = lost.Count - 1; i >= 0; i--)
            {
                var (owner, vehicle, due) = lost[i];
                if (owner != null && Time.time < due) continue;
                lost.RemoveAt(i);
                if (owner != null) Deliver(owner, vehicle);
            }

            if (Count(riding: false) < walkerGoal)
            {
                var index = spawned++;
                // Newcomers appear where no player is looking.
                if (!PlayerWithin(Npc.WalkerSpot(this, index), OutOfSight)) Add(Npc.SpawnWalker(this, index));
            }
            if (Count(riding: true) < driverGoal)
            {
                var slot = spawned++ % DriverSlots;
                var start = Npc.DriverStart(this, slot);
                if (!PlayerWithin(start, OutOfSight) && Clear(start) && !Vehicles.Any(v => Vector3.Distance(v.transform.position, start) < ClearRoad))
                    Add(Npc.SpawnDriver(this, slot));
            }
        }

        /// Puts an owned vehicle in its place at home, or on the driveway if something is in the garage.
        void Deliver(Player owner, VehicleKind kind) => Deliver(owner, new VehicleSave { Kind = kind });

        /// The same, for a vehicle that keeps the paint and upgrades it had.
        void Deliver(Player owner, VehicleSave saved)
        {
            var kind = saved.Kind;
            var home = owner.Home;
            var berth = BerthFor(kind);
            // A vehicle coming back to a garage that has filled up waits on the driveway.
            var place = Place(home, berth) ?? (berth == Berth.Roof ? home.Roof : berth == Berth.Stand ? home.BikeStand : home.Driveway);
            var vehicle = Vehicle.Spawn(this, kind, place, home.Yaw + (berth == Berth.Stand ? 90 : 0));
            vehicle.Owner = owner;
            vehicle.Restore(saved);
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
            if (vehicle.Owner != null) lost.Add((vehicle.Owner, vehicle.State, Time.time + RespawnDelay));
            Remove(vehicle);
            Blast.Spawn(transform, center);
            Sound.Play(Sfx.Explosion, center, 1, 160);

            float Force(Vector3 point) => BlastDamage * Mathf.Clamp01(1 - Vector3.Distance(point, center) / BlastRadius);
            foreach (var character in Characters)
            {
                var away = character.transform.position - center;
                if (away.magnitude < BlastRadius) character.Hit(Force(character.transform.position), away.normalized * 10 + Vector3.up * 6);
            }
            foreach (var other in Vehicles) other.Damage(Force(other.transform.position));
        }

        /// One player per connected gamepad; with none, a single keyboard player. Each gets a home and a bicycle.
        void SyncPlayers()
        {
            var pads = Gamepad.all;
            var wanted = Mathf.Clamp(pads.Count, 1, MaxPlayers);
            while (Players.Count < wanted)
            {
                var player = Player.Spawn(this, Layout.Homes[Players.Count]);
                Players.Add(player);
                Characters.Add(player);
                Deliver(player, VehicleKind.Bicycle);
                // A joining player chooses who to be; with nobody saved yet they go straight to making someone.
                if (Saves.On) player.Open(Available().Count > 0 ? Panels.Characters(this, player) : Panels.Fresh(this, player));
            }
            while (Players.Count > wanted)
            {
                var leaving = Players[^1];
                Save(leaving);
                // A saved character takes everything with them, leaving the home empty for whoever joins next.
                var theirs = Vehicles.Where(v => v.Owner == leaving && (v.Kind == VehicleKind.Bicycle || leaving.SaveId != null)).ToList();
                foreach (var vehicle in theirs) Remove(vehicle);
                if (leaving.SaveId != null) Furnish(leaving.Home, new List<Upgrade>());
                Characters.Remove(leaving);
                Players.RemoveAt(Players.Count - 1);
                Destroy(leaving.gameObject);
            }
            for (var i = 0; i < Players.Count; i++)
            {
                Players[i].Pad = i < pads.Count ? pads[i] : null;
                Players[i].View.rect = Viewport(i, Players.Count);
            }
        }

        /// Saved characters nobody is playing right now.
        public List<CharacterSave> Available() => Saves.All().Where(save => Players.All(player => player.SaveId != save.Id)).ToList();

        /// Makes a new character of this player as they stand, and saves it for the first time.
        public void Enrol(Player player)
        {
            player.SaveId = System.Guid.NewGuid().ToString("N");
            Save(player);
        }

        /// Turns a player into a saved character and gives their home what that character owns.
        public void Load(Player player, CharacterSave save)
        {
            player.Become(save);
            Furnish(player.Home, save.Upgrades);
            foreach (var vehicle in Vehicles.Where(v => v.Owner == player).ToList()) Remove(vehicle);
            // Saves from before the auto shop list only the kinds.
            foreach (var kind in save.Garage.Count == 0 ? save.Vehicles : new List<VehicleKind>()) Deliver(player, kind);
            foreach (var saved in save.Garage) Deliver(player, saved);
            written[player] = Record(player);
        }

        void Furnish(Home home, List<Upgrade> owned)
        {
            foreach (Upgrade upgrade in System.Enum.GetValues(typeof(Upgrade))) home.Install(upgrade, owned.Contains(upgrade));
        }

        string Record(Player player) => JsonUtility.ToJson(new CharacterSave
        {
            Id = player.SaveId, Look = player.Look, Closet = player.Closet, Worn = player.Worn, Cash = player.Cash,
            Left = (int?)player.Pack.Left ?? -1, Right = (int?)player.Pack.Right ?? -1,
            Pack = player.Pack.Contents.SelectMany(entry => Enumerable.Repeat(entry.item, entry.count)).ToList(),
            Upgrades = System.Enum.GetValues(typeof(Upgrade)).Cast<Upgrade>().Where(player.Home.Owns).ToList(),
            Garage = Vehicles.Where(v => v.Owner == player).Select(v => v.State).ToList(),
        });

        /// Writes a character's file if anything about them has changed. A shift's borrowed goods are never saved.
        void Save(Player player)
        {
            if (!Saves.On || player.SaveId == null || player.Job != null) return;
            var record = Record(player);
            if (written.TryGetValue(player, out var last) && last == record) return;
            written[player] = record;
            var save = JsonUtility.FromJson<CharacterSave>(record);
            save.Played = System.DateTime.UtcNow.Ticks;
            Saves.Write(save);
        }

        public void SaveAll()
        {
            foreach (var player in Players) Save(player);
        }

        void OnApplicationQuit() => SaveAll();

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
            if (total > 0) Sound.Play(Sfx.Cash, position);
            return total;
        }
    }
}
