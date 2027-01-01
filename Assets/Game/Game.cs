using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    // First in a frame, so what the network brought is in place before anything moves by it.
    [DefaultExecutionOrder(-100)]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Game : MonoBehaviour
    {
        public const int MaxPlayers = 4, Walkers = 110, Drivers = 52, DriverSlots = 88, CashValue = 10;
        public const float BlastRadius = 10, BlastDamage = 120;
        const float CashReach = 1.5f, ClearRoad = 12, OutOfSight = 40, ClearBay = 4, ClearSpot = 1.6f;

        /// Seconds until a wreck explodes, a downed townsperson vanishes, and an owned vehicle returns home.
        public float FuseTime = 20, VanishAfter = 90, RespawnDelay = 20;
        /// How long a shift at the diner lasts, and the range of seconds a fish takes to bite.
        public float ShiftLength = 180;
        public Vector2 BiteWait = new(2, 6);
        /// How long a townsperson rests on a bench, and how likely one is to head for a free bench at each corner.
        public Vector2 RestTime = new(15, 40);
        public float RestChance = 0.2f;
        /// How often a bite turns out to be the water's prize fish.
        public float RareCatch = 0.2f;
        public TaxiService Taxis { get; private set; }
        public Missions Missions { get; private set; }
        /// How long a diner customer waits to be served, and how long an emptied fishing area takes to restock.
        public float CustomerPatience = 25, FishRestock = 240;

        public readonly List<Player> Players = new();
        public readonly List<Npc> Townspeople = new();
        public readonly List<Character> Characters = new();
        public readonly List<Vehicle> Vehicles = new();
        public readonly List<Transform> Cash = new();
        /// Which of the town's coins each entry of Cash is, counted from when the town was built.
        public readonly List<int> CashIds = new();
        /// This game's connection to other devices.
        public Session Net { get; private set; }
        public bool IsClient => Net.Role == NetRole.Client;
        /// Whoever is playing at this device with the keyboard or the touchscreen.
        public Player Mine => IsClient ? Net.Mine : Players.Find(player => player.Remote == null);
        public const string Home = "https://github.com/benoc617/opentown";
        /// The address typed into the game menu for joining a town directly.
        public string JoinAddress = "";
        /// The world server last typed into the game menu, for playing over the internet; kept between runs.
        public string ServerAddress
        {
            get => serverAddress ??= PlayerPrefs.GetString("server", "");
            set => PlayerPrefs.SetString("server", serverAddress = value.Trim());
        }

        string serverAddress;
        /// An invite code typed into the game menu, used once to get into a world server.
        public string InviteCode = "";

        /// Starts towns with nobody in them. Tests set it: most want empty streets, and filling them only to clear them is slow.
        public static bool Deserted;
        /// Set when the game was started by a world server to be its town: nobody plays at this machine.
        public static ServerConfig Server;
        /// True for a world server's town. A device playing in one is not that, whatever else is set.
        public bool Dedicated => Server != null && !IsClient;

        /// How solid the on-screen display is drawn, from 0.2 to 1; kept between runs.
        public float HudOpacity
        {
            get => hudOpacity ??= PlayerPrefs.GetFloat("hud", 1);
            set => PlayerPrefs.SetFloat("hud", (hudOpacity = Mathf.Clamp(Mathf.Round(value * 10) / 10, 0.2f, 1)).Value);
        }

        float? hudOpacity;
        /// Set before a game starts to make it play in the town at that address, as the saved character given.
        public static (string address, string save)? Joining;
        /// Something to tell the first player once the next game has started.
        public static string Notice;
        /// The saved character to carry straight on as when the next game starts, after visiting another town.
        public static string Resume;
        static bool hostAtStart, stats;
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
            // Uncapped, a desktop draws frames nobody sees and a joined device sends its controls with each one.
            Application.targetFrameRate = 60;
            // A test run or a server has no one listening, and its town would otherwise be heard over a real game.
            if (Application.isBatchMode) AudioListener.volume = 0;
            // "-host" opens the town to other devices from the start; "-join <address>" starts in someone else's.
            var options = System.Environment.GetCommandLineArgs();
            hostAtStart = System.Array.IndexOf(options, "-host") >= 0;
            Worlds.File = System.IO.Path.Combine(Application.persistentDataPath, "Worlds.json");
            // "-vworld -config <file>" is how a world server starts the game as its town: no one plays here,
            // nothing is saved here, and the server says where to listen and how fast to run.
            var config = System.Array.IndexOf(options, "-config");
            if (System.Array.IndexOf(options, "-vworld") >= 0 && config >= 0 && config + 1 < options.Length)
            {
                Server = JsonUtility.FromJson<ServerConfig>(System.IO.File.ReadAllText(options[config + 1]));
                (Saves.Folder, Worlds.File, hostAtStart, Session.Port) = (null, null, false, Server.port);
                Application.targetFrameRate = Server.frameRate > 0 ? Server.frameRate : 30;
                // Every line a server's town logs is kept, and on a cloud host paid for: one line each, no stack.
                foreach (LogType kind in System.Enum.GetValues(typeof(LogType))) Application.SetStackTraceLogType(kind, StackTraceLogType.None);
            }
            // "-stats", or OPENTOWN_STATS=1 where arguments don't reach the game (iOS), logs frame rate and memory
            // every few seconds, for measuring on a device with no profiler.
            stats = System.Array.IndexOf(options, "-stats") >= 0 || System.Environment.GetEnvironmentVariable("OPENTOWN_STATS") == "1";
            if (stats) Vitals.LogEvery = 20;
            Measure.Read(options);
            Demo.On = System.Array.IndexOf(options, "-demo") >= 0 || System.Environment.GetEnvironmentVariable("OPENTOWN_DEMO") == "1";
            if (Demo.On) Saves.Folder = null;
            Picture.Read(options);
            var join = System.Array.IndexOf(options, "-join");
            // A world server is joined once the game is up, so Game Center can be asked first.
            if (join >= 0 && join + 1 < options.Length && Server == null && Worlds.Expand(options[join + 1]).StartsWith(Worlds.Scheme)) joinAtStart = options[join + 1];
            else if (join >= 0 && join + 1 < options.Length && Server == null) Joining = (options[join + 1], "");
            // A link opened from elsewhere on the device (a message, a web page) is followed the same way.
            // That includes a short link on the world's own web address, which the device hands straight to the game.
            if (Application.absoluteURL is { Length: > 0 } opened && Worlds.Expand(opened).StartsWith(Worlds.Scheme)) joinAtStart = opened;
            Application.deepLinkActivated += link => joinAtStart = Worlds.Expand(link).StartsWith(Worlds.Scheme) ? link : joinAtStart;
            if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>();
        }

        public static int Price(VehicleKind kind) => VehicleSpecs.Of(kind).Price;

        /// Where at home a kind of vehicle lives. Each place holds one.
        enum Berth { Garage, Roof, Stand, Slip, Drive }

        static Berth BerthFor(VehicleKind kind)
        {
            var spec = VehicleSpecs.Of(kind);
            return spec.Flies ? Berth.Roof : spec.Floats ? Berth.Slip : spec.Oversize ? Berth.Drive : kind == VehicleKind.Bicycle ? Berth.Stand : Berth.Garage;
        }

        /// Where a berth other than the garage is: the roof pad, the bicycle stand, the marina slip or the driveway.
        Vector3 Spot(Home home, Berth berth) =>
            berth == Berth.Roof ? home.Roof : berth == Berth.Stand ? home.BikeStand : berth == Berth.Slip ? Layout.Slips[home.Index] : home.Driveway;

        /// A free place for that berth at the home, or null when it is occupied.
        Vector3? Place(Home home, Berth berth)
        {
            if (berth != Berth.Garage) return Clear(Spot(home, berth), ClearSpot) ? Spot(home, berth) : null;
            foreach (var spot in home.GarageSpots)
                if (Clear(spot, ClearSpot)) return spot;
            return null;
        }

        int Capacity(Home home, Berth berth) => berth == Berth.Garage ? home.GarageSpots.Length : 1;

        IEnumerable<Vehicle> Owned(Player player, Berth berth) => Vehicles.Where(v => v.Owner == player && BerthFor(v.Kind) == berth);

        const float SaveInterval = 2;
        readonly Dictionary<Player, string> written = new();
        float nextSave, nextRank;
        Vehicle rankCab;

        void Awake()
        {
            foreach (var other in FindObjectsByType<Camera>()) other.gameObject.SetActive(false);
            Measure.Attach(this, stats);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Props.Unseen = Server != null && Joining == null;
            Layout = Town.Create(transform);
            if (stats) Debug.Log($"STATS town built in {clock.Elapsed.TotalSeconds:0.0} s: {GetComponentsInChildren<Renderer>().Length} renderers, {GetComponentsInChildren<Collider>().Length} colliders");

            // A world server's town is never looked at.
            if (!Props.Unseen) picture = Picture.Create(this, Sun());

            foreach (var (kind, position, turn, spot) in Layout.Displays)
            {
                Vehicle.SpawnDisplay(this, kind, position, turn);
                Layout.Spots.Add(new Spot
                {
                    Position = spot,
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
                CashIds.Add(Cash.Count);
                Cash.Add(coin);
            }

            Taxis = TaxiService.Create(this);
            Missions = Missions.Create(this, Layout.Moving);
            // Every address a delivery might be for gets a door that offers to take it.
            foreach (var door in Layout.Addresses)
                Layout.Spots.Add(new Spot
                {
                    Position = door,
                    Label = player => Layout.Deliveries.Select(job => job.Offer(player, door)).FirstOrDefault(offer => offer != null),
                    Use = player => Layout.Deliveries.First(job => job.Offer(player, door) != null).Deliver(player),
                });
            Net = new Session(this, Joining);
            gameObject.AddComponent<Sender>().game = this;
            Joining = null;
            // A device playing in someone else's town has no people or traffic of its own: the host describes them.
            if (IsClient)
            {
                Layout.Sea.Puppet = true;
                return;
            }
            // A world server's town has nobody at this machine, and is as busy as the server asks.
            if (!Dedicated) SyncPlayers();
            if (Dedicated) Populate(Server.walkers, Server.drivers);
            else if (!Deserted) Populate(Walkers, Drivers);
            if (Dedicated || !Deserted) ParkAbandoned();
            // A rowboat anyone may take waits at each river dock and on the north shore.
            foreach (var mooring in Layout.Moorings) Vehicle.Spawn(this, VehicleKind.Rowboat, mooring, 0);
            if (Notice != null && Mine != null)
            {
                Mine.Say(Notice);
                Mine.Warn(Notice);
            }
            Notice = null;
            if (hostAtStart || Dedicated) Net.Host(true);
            hostAtStart = false;
        }

        /// Sends the town's state once everything in it, cameras included, has moved for the frame.
        [DefaultExecutionOrder(10000)]
        class Sender : MonoBehaviour
        {
            public Game game;

            void LateUpdate() => game.Net?.Late();
        }

        /// Which commit this copy of the game was built from, and when; written by the build.
        public static string Stamp => Resources.Load<TextAsset>("Stamp") is { } stamp ? stamp.text.Trim() : "not from a build";

        Picture picture;

        /// How finely the town is being drawn just now.
        public Detail Quality => picture != null ? picture.Now : Picture.Chosen;

        /// The scene's own sun, or one made for a scene without.
        Light Sun()
        {
            // Never the sun of the town this one replaces: that town, and its sun, are gone by the next frame.
            var found = FindObjectsByType<Light>().FirstOrDefault(light => light.type == LightType.Directional && light.GetComponentInParent<Game>() == null);
            if (found != null) return found;
            var sun = Build.Group(transform, "Sun").gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            return sun;
        }

        /// On the way into someone else's town there is no player yet to draw a screen for: this says what is
        /// happening, and takes a way out.
        void OnGUI()
        {
            if (!IsClient || Net.Mine != null) return;
            var unit = Player.HudUnit;
            var words = new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 1.1f), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            var box = new Rect(Screen.width / 2 - unit * 14, Screen.height / 2 - unit * 4, unit * 28, unit * 8);
            GUI.DrawTexture(box, Build.Backing);
            GUI.Label(new Rect(box.x + unit, box.y + unit * 0.5f, box.width - unit * 2, unit * 4), Net.Held ?? $"Joining {Net.Joining}…", words);
            var button = new GUIStyle(GUI.skin.button) { fontSize = (int)unit };
            if (GUI.Button(new Rect(box.center.x - unit * 4, box.yMax - unit * 2.8f, unit * 8, unit * 2), "Cancel", button) || Leaving()) Leave();
        }

        /// Whether the player at a keyboard or controller has asked to stop joining.
        static bool Leaving() => UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true || UnityEngine.InputSystem.Gamepad.current?.buttonEast.wasPressedThisFrame == true;

        /// Lets go of what building the town left behind. Thousands of meshes are made and then merged, and
        /// nothing frees the originals without a change of scene, which this game never has: each new town,
        /// and so each join, would otherwise leave a quarter of a gigabyte behind for good.
        System.Collections.IEnumerator Start()
        {
            // By now the town this one replaced has gone too.
            yield return null;
            yield return null;
            Walls.Rest();
            yield return Resources.UnloadUnusedAssets();
            Tidied = true;
        }

        /// True once the leftovers of building this town have been freed.
        public bool Tidied { get; private set; }

        void OnDestroy() => Net?.Close();

        /// Leaves this town to play in the one at that address, taking the first player's character along.
        public void Join(string address)
        {
            SaveAll();
            Resume = Mine.SaveId;
            Restart((address.Trim(), Record(Mine)), null);
        }

        /// Game Center's answer to who is playing, for the world server about to be joined.
        public static Identity Signed;
        static string joinAtStart;
        string knocking;

        /// True while a link to a world is waiting for this device's player to have a character to take there.
        public bool Invited => joinAtStart != null && !IsClient;
        float knockingUntil;

        /// Joins a world server. Where there is Game Center it says who this is, unless an invite or an
        /// earlier visit's token already does.
        /// A sleeping world being woken, for the menu to show.
        public Waker Waking { get; private set; }


        /// Where a world that was asleep said it now is, and the certificate it said it shows. Set only here,
        /// from the wake address's answer, for the join that follows.
        public static (string host, int port, string pin)? Woken;

        /// Joins a world server, waking it first if it sleeps while empty. One join at a time: a new one ends
        /// whatever was under way.
        public void JoinWorld(string link, bool awake = false)
        {
            if (!awake) StopJoining();
            link = Worlds.Expand(link);
            var door = Worlds.Parse(link);
            var remembered = door is { } named ? Worlds.At($"{named.host}:{named.port}") : null;
            // How a known world is woken is what this device remembers of it, whatever the link in hand says.
            var (wake, key) = remembered?.wake is { Length: > 0 } ? (remembered.wake, remembered.key ?? "") : Worlds.Extras(link);
            if (wake.Length > 0 && !awake && door is { } asleep)
            {
                Waking = new Waker(link, wake, key);
                Mine.Open(Panels.Waking(this, Mine));
                return;
            }
            // A token from an earlier visit is enough by itself; an invite goes along with Game Center's word, to be tied to it.
            if (!GameCenter.Available || (remembered is { token: { Length: > 0 } } && door is { invite: { Length: 0 } }))
            {
                Join(link);
                return;
            }
            // Long enough to sign in to Game Center on its own sheet, the first time.
            (knocking, knockingUntil) = (link, Time.unscaledTime + 120);
            GameCenter.Begin();
            Mine.Open(Panels.Asking(this, Mine));
        }

        /// Leaves the town being played in for the world a link names.
        public void Follow(string link)
        {
            joinAtStart = link;
            Leave();
        }

        /// Gives up whatever join is under way: waking, or waiting on Game Center.
        public void StopJoining()
        {
            Waking?.Stop();
            (Waking, knocking, Woken, Signed) = (null, null, null, null);
        }

        void Knock()
        {
            // A link that arrives while playing somewhere else is put to the player; it never moves them by itself.
            if (joinAtStart is { } elsewhere && IsClient)
            {
                joinAtStart = null;
                if (Net.Mine != null && Net.Mine.Panel == null) Net.Mine.Open(Panels.Elsewhere(this, Net.Mine, elsewhere));
            }
            // A link is followed once a character has been chosen to take along (Invited says so on screen meanwhile).
            if (joinAtStart is { } waiting && Mine != null && !IsClient && (Mine.SaveId != null || !Saves.On || Application.isBatchMode))
            {
                joinAtStart = null;
                JoinWorld(waiting);
            }
            if (Waking != null)
            {
                Waking.Tick();
                if (Waking.State == "ready")
                {
                    var (woken, at, pin) = (Waking.Link, Waking.At, Waking.Pin);
                    Waking = null;
                    // Handed on as it was found, beside the link and never inside it.
                    Woken = (at.host, at.port, pin);
                    JoinWorld(woken, awake: true);
                    return;
                }
            }
            if (knocking == null) return;
            var answer = GameCenter.Poll() ?? (Time.unscaledTime > knockingUntil ? (null, "no answer") : ((Identity, string)?)null);
            if (answer is not var (who, problem)) return;
            var link = knocking;
            (knocking, Signed) = (null, who);
            if (who == null) Debug.Log($"Game Center: {problem}");
            // Without Game Center's word an invite can speak for this device, and so can a token from a world it
            // knows under another name, which only shows once connected; with neither, the player is told why.
            if (who != null || Worlds.Parse(link) is { invite: { Length: > 0 } } || Worlds.All.Exists(world => world.token is { Length: > 0 })) Join(link);
            else
            {
                Mine?.Open(null);
                Mine?.Warn($"Game Center couldn't say who you are ({problem}). Sign in to Game Center in the device's Settings, then try again");
            }
        }

        /// Goes back to playing alone in this device's own town.
        public void Leave(string notice = null) => Restart(null, notice);

        void Restart((string, string)? joining, string notice)
        {
            Debug.Log(joining is { } to ? $"Joining the town at {to.Item1.Split('?')[0]}" : $"Back to this device's own town: {notice ?? "left"}");
            (Joining, Notice) = (joining, notice);
            Net.Close();
            Destroy(gameObject);
            new GameObject("Game").AddComponent<Game>();
        }

        /// Adds a player in the first free home: someone at this device, or with a peer, someone on another.
        /// A world server may say which home; then it is that one or nothing.
        public Player AddPlayer(Peer remote, int? wanted = null)
        {
            bool Free(Home house) => Players.All(player => player.Home != house);
            var home = wanted is { } index ? (index < Layout.Homes.Count && Free(Layout.Homes[index]) ? Layout.Homes[index] : null) : Layout.Homes.Find(Free);
            if (home == null) return null;
            var player = Player.Spawn(this, home);
            player.Remote = remote;
            player.Appear(remote == null);
            Players.Add(player);
            Characters.Add(player);
            Deliver(player, VehicleKind.Bicycle);
            return player;
        }

        public void RemovePlayer(Player leaving)
        {
            Save(leaving);
            // A saved character takes everything with them, leaving the home empty for whoever joins next.
            var packed = leaving.SaveId != null || leaving.Remote != null;
            foreach (var vehicle in Vehicles.Where(v => v.Owner == leaving && (v.Kind == VehicleKind.Bicycle || packed)).ToList()) Remove(vehicle);
            if (packed) Furnish(leaving.Home, new List<Upgrade>());
            Characters.Remove(leaving);
            Players.Remove(leaving);
            Destroy(leaving.gameObject);
        }

        /// On a device in someone else's town: a copy of a player (by home) or of a townsperson (-1).
        public Character AddGhost(int home)
        {
            Character ghost = home >= 0 && home < Layout.Homes.Count ? Player.Spawn(this, Layout.Homes[home]) : Npc.SpawnGhost(this);
            ghost.Ghost();
            Characters.Add(ghost);
            if (ghost is Player player)
            {
                player.Appear(false);
                Players.Add(player);
            }
            else Townspeople.Add((Npc)ghost);
            return ghost;
        }

        public void Forget(Character ghost)
        {
            Characters.Remove(ghost);
            if (ghost is Player player) Players.Remove(player);
            else Townspeople.Remove((Npc)ghost);
            Destroy(ghost.gameObject);
        }

        public void Forget(Vehicle ghost) => Remove(ghost);

        /// Removes every coin the host no longer has.
        public void KeepCash(HashSet<int> left)
        {
            for (var i = Cash.Count - 1; i >= 0; i--)
            {
                if (left.Contains(CashIds[i])) continue;
                Destroy(Cash[i].gameObject);
                Cash.RemoveAt(i);
                CashIds.RemoveAt(i);
            }
        }

        /// Whether grass and sand slow a player's vehicle. Tests that drive across country turn it off.
        public bool RoughGround = true;

        const float LampRange = 70, LampCheck = 0.5f;
        float lampsChecked;

        /// Indoor lamps are lit only near someone playing at this device: a hundred always on is more than a
        /// phone or an Apple TV will draw.
        void SwitchLamps()
        {
            if (Time.unscaledTime < lampsChecked) return;
            lampsChecked = Time.unscaledTime + LampCheck;
            var watching = IsClient ? new List<Player> { Mine } : Players.Where(player => player.Remote == null).ToList();
            foreach (var lamp in Layout.Lamps)
                lamp.enabled = watching.Any(player => player != null && (player.transform.position - lamp.transform.position).sqrMagnitude < LampRange * LampRange);
        }

        const float StatsEvery = 5;
        float statsSince, slowest;
        int frames;

        /// Every few seconds: average and worst frame, memory in use, and how much there is to draw and move.
        void Report()
        {
            if (!stats) return;
            frames++;
            statsSince += Time.unscaledDeltaTime;
            slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            if (statsSince < StatsEvery) return;
            var where = Mine != null ? Mine.transform.position : Vector3.zero;
            Debug.Log($"STATS {frames / statsSince:0} fps, worst frame {slowest * 1000:0} ms, {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB allocated, " +
                $"{System.GC.GetTotalMemory(false) >> 20} MB managed, {Players.Count} players, {Townspeople.Count} people, {Vehicles.Count} vehicles, at ({where.x:0}, {where.z:0}), {Screen.width}x{Screen.height}, {Measure.Drawn}");
            (frames, statsSince, slowest) = (0, 0, 0);
        }

        void Update()
        {
            Vitals.Tick(log: !Dedicated && !Application.isBatchMode);
            Report();
            SwitchLamps();
            Knock();
            Net.Tick();
            if (IsClient)
            {
                CaptureMouse();
                foreach (var coin in Cash) coin.Rotate(0, 120 * Time.deltaTime, 0);
                return;
            }
            if (Dedicated) Beat();
            else
            {
                SyncPlayers();
                if (Time.unscaledTime >= nextSave)
                {
                    nextSave = Time.unscaledTime + SaveInterval;
                    SaveAll();
                }
                CaptureMouse();
            }
            foreach (var coin in Cash) coin.Rotate(0, 120 * Time.deltaTime, 0);
            Upkeep();
        }

        /// Holds the pointer for mouse look, and frees it for the map. Escape lets go; a click takes it back.
        void CaptureMouse()
        {
            if (Mouse.current == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) mouseFreed = true;
            // A click takes the pointer back for looking round, unless it was on a button of the top bar or in a menu.
            else if (Mouse.current.leftButton.wasPressedThisFrame && Mine != null && Mine.Panel == null && Mine.OverBar(Mouse.current.position.ReadValue()) == null) mouseFreed = false;
            // The map and every panel are pointed at, so the pointer is let go while one is open.
            MouseHeld = !mouseFreed && Mine != null && !Mine.MapOpen && Mine.Panel == null;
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
            if (taken)
                return berth switch
                {
                    Berth.Roof => "Roof pad full", Berth.Stand => "Bicycle stand full", Berth.Slip => "Your marina slip is full",
                    Berth.Drive => "Your driveway is full", _ => "Garage full",
                };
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

        /// A car nobody owns, the lot it was left in and the bay it stands in. Null once it is gone or claimed.
        readonly List<(ParkingLot lot, Bay bay, Vehicle car)> abandoned = new();
        readonly System.Random leftovers = new(7);
        /// How far from every player a car driven off and left has to be before it is towed back.
        const float TowRange = 100;

        static readonly VehicleKind[] leftKinds =
        {
            VehicleKind.Car, VehicleKind.Car, VehicleKind.Car, VehicleKind.Car, VehicleKind.Car,
            VehicleKind.Pickup, VehicleKind.Pickup, VehicleKind.Van, VehicleKind.Van, VehicleKind.Suv, VehicleKind.Taxi,
        };

        /// Whether a bay has room: no vehicle standing in it or reaching into it.
        public bool Free(Bay bay) => !Vehicles.Any(v => Vector3.Distance(v.transform.position, bay.At) < v.HalfLength + 0.5f);

        /// Leaves abandoned cars about the parking lots: one in each, more in a big one, and most bays empty.
        public void ParkAbandoned()
        {
            if (abandoned.Count > 0) return;
            foreach (var lot in Layout.Parking)
                for (var wanted = 1 + lot.Bays.Count / BaysPerCar; wanted > 0; wanted--)
                {
                    var free = lot.Bays.Where(Free).ToList();
                    if (free.Count > 0) abandoned.Add(LeaveCar(lot, free[leftovers.Next(free.Count)]));
                }
        }

        const int BaysPerCar = 16;

        (ParkingLot, Bay, Vehicle) LeaveCar(ParkingLot lot, Bay bay)
        {
            var kind = leftKinds[leftovers.Next(leftKinds.Length)];
            var car = Vehicle.Spawn(this, kind, bay.At, bay.Heading + leftovers.Next(2) * 180);
            // A shop colour, so it stays that colour for whoever takes it home. A taxi stays a taxi's yellow.
            if (kind != VehicleKind.Taxi) car.Repaint(leftovers.Next(VehicleSpecs.Paints.Length));
            return (lot, bay, car);
        }

        /// Puts another abandoned car in a lot for each one destroyed, taken home or driven off and left.
        void RestockLots()
        {
            for (var i = 0; i < abandoned.Count; i++)
            {
                var (lot, bay, car) = abandoned[i];
                if (car != null && (!Vehicles.Contains(car) || car.Owner != null)) abandoned[i] = (lot, bay, car = null);
                if (car != null)
                {
                    var at = car.transform.position;
                    if (car.Driver != null || Vector3.Distance(at, bay.At) < ClearBay || PlayerWithin(at, TowRange)) continue;
                }
                var free = lot.Bays.Where(place => Free(place) && !PlayerWithin(place.At, OutOfSight)).ToList();
                if (free.Count == 0) continue;
                if (car != null) Remove(car);
                abandoned[i] = LeaveCar(lot, free[leftovers.Next(free.Count)]);
            }
        }

        /// Keeps the town stocked, and looks after garages and owned vehicles.
        void Upkeep()
        {
            foreach (var home in Layout.Homes)
            {
                var owner = Players.Find(player => player.Home == home);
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

            foreach (var home in Layout.Homes)
            {
                // Once, each time the garage door comes down: whatever was left inside is set square in its bay.
                if (!home.GarageDoor.Shut) parked.Remove(home);
                else if (parked.Add(home)) Straighten(home);
            }

            // The auto shop mends any owned vehicle that is brought in, and tells its owner.
            foreach (var vehicle in Vehicles)
            {
                if (vehicle.Health >= vehicle.MaxHealth || !Layout.AutoShops.Any(shop => shop.Serves(vehicle))) continue;
                vehicle.Repair();
                vehicle.Owner.Say($"{vehicle.Name} repaired");
            }

            // A populated town keeps a taxi anyone may drive waiting at the rank.
            if (walkerGoal + driverGoal > 0 && Time.time >= nextRank)
            {
                nextRank = Time.time + 20;
                // The rank has one cab of its own. Left empty somewhere out of sight, it is brought back.
                var strayed = rankCab != null && rankCab.Driver == null && Vector3.Distance(rankCab.transform.position, Layout.TaxiRank) > 40;
                if (strayed && !PlayerWithin(rankCab.transform.position, OutOfSight)) Remove(rankCab);
                if (rankCab == null && Clear(Layout.TaxiRank, ClearSpot)) rankCab = Vehicle.Spawn(this, VehicleKind.Taxi, Layout.TaxiRank, 0);
            }

            for (var i = lost.Count - 1; i >= 0; i--)
            {
                var (owner, vehicle, due) = lost[i];
                if (owner != null && Time.time < due) continue;
                lost.RemoveAt(i);
                if (owner != null) Deliver(owner, vehicle);
            }

            RestockLots();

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
            var place = Place(home, berth) ?? (berth == Berth.Garage ? home.Driveway : Spot(home, berth));
            var vehicle = Vehicle.Spawn(this, kind, place, home.Yaw + (berth == Berth.Stand ? 90 : 0));
            vehicle.Owner = owner;
            vehicle.Restore(saved);
        }

        readonly HashSet<Home> parked = new();

        /// Lines up what stands in a home's garage, each in the bay nearest it, nose the way it was left.
        void Straighten(Home home)
        {
            var bays = home.GarageSpots.ToList();
            foreach (var vehicle in Vehicles.Where(v => v.Driver == null && BerthFor(v.Kind) == Berth.Garage && home.InGarage(v.transform.position)).ToList())
            {
                if (bays.Count == 0) break;
                var bay = bays.OrderBy(spot => Vector3.Distance(spot, vehicle.transform.position)).First();
                bays.Remove(bay);
                var reversed = Mathf.Abs(Mathf.DeltaAngle(vehicle.transform.eulerAngles.y, home.Yaw)) > 90;
                vehicle.Place(bay, home.Yaw + (reversed ? 180 : 0));
            }
        }

        int Count(bool riding) => Townspeople.Count(n => n.Riding == riding);

        bool PlayerWithin(Vector3 point, float distance) => Players.Any(p => Vector3.Distance(p.transform.position, point) < distance);

        /// Puts a townsperson at a sidewalk point: one more than the town's usual number.
        public Npc Summon(int walk, int seed, bool waiting)
        {
            var npc = Npc.SpawnAt(this, walk, seed, waiting);
            Add(npc);
            return npc;
        }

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

        public void Remove(Vehicle vehicle)
        {
            // Whoever is in it is set down first, or they would be left unable to move.
            if (vehicle.Driver != null) vehicle.Driver.Dismount();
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
            Sound.Play(Sfx.Explosion, center, 1, 90);

            float Force(Vector3 point) => BlastDamage * Mathf.Clamp01(1 - Vector3.Distance(point, center) / BlastRadius);
            foreach (var character in Characters)
            {
                var away = character.transform.position - center;
                if (away.magnitude < BlastRadius) character.Hit(Force(character.transform.position), away.normalized * 10 + Vector3.up * 6);
            }
            foreach (var other in Vehicles) other.Damage(Force(other.transform.position));
        }

        /// Keeps one player at this device for each gamepad (one for the keyboard when there are none),
        /// in whatever homes those on other devices have left free.
        void SyncPlayers()
        {
            var pads = Gamepad.all;
            var here = Players.Where(player => player.Remote == null).ToList();
            var wanted = Mathf.Clamp(pads.Count, 1, Mathf.Max(1, MaxPlayers - (Players.Count - here.Count)));
            while (here.Count < wanted)
            {
                var player = AddPlayer(null);
                here.Add(player);
                // Back from someone else's town, a player carries on as who they were. Otherwise they choose who
                // to be, or with nobody saved yet go straight to making someone.
                var back = Resume != null ? Available().Find(save => save.Id == Resume) : null;
                Resume = null;
                if (back != null) Load(player, back);
                else if (Saves.On) player.Open(Available().Count > 0 ? Panels.Characters(this, player) : Panels.Fresh(this, player));
            }
            while (here.Count > wanted)
            {
                RemovePlayer(here[^1]);
                here.RemoveAt(here.Count - 1);
            }
            for (var i = 0; i < here.Count; i++)
            {
                here[i].Pad = i < pads.Count ? pads[i] : null;
                here[i].View.rect = Viewport(i, here.Count);
            }
        }

        /// Saved characters nobody is playing right now.
        public List<CharacterSave> Available()
        {
            // An open character list asks every frame; the files are only read again once one has changed.
            if (savesRead != (Saves.Folder, Saves.Changes) || saved == null) (saved, savesRead) = (Saves.All(), (Saves.Folder, Saves.Changes));
            return saved.Where(save => Players.All(player => player.SaveId != save.Id)).ToList();
        }

        List<CharacterSave> saved;
        (string, int) savesRead;

        /// Puts a player's character away and leaves them a newcomer, ready to pick another or start afresh.
        public void Switch(Player player)
        {
            Save(player);
            foreach (var vehicle in Vehicles.Where(v => v.Owner == player).ToList()) Remove(vehicle);
            Furnish(player.Home, new List<Upgrade>());
            player.Renew();
            written.Remove(player);
            Deliver(player, VehicleKind.Bicycle);
            player.Teleport(player.Home.Spawn, player.Home.Yaw);
            player.Open(Available().Count > 0 ? Panels.Characters(this, player) : Panels.Fresh(this, player));
        }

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
            foreach (var upgrade in HomeUpgrades.All) home.Install(upgrade, owned.Contains(upgrade));
        }

        public string Record(Player player) => JsonUtility.ToJson(new CharacterSave
        {
            Id = player.SaveId, Look = player.Look, Closet = player.Closet, Worn = player.Worn, Outfits = player.Outfits, Missions = player.Finished, Cash = player.Cash,
            Left = (int?)player.Pack.Left ?? -1, Right = (int?)player.Pack.Right ?? -1,
            Pack = player.Pack.Contents.SelectMany(entry => Enumerable.Repeat(entry.item, entry.count)).ToList(),
            Upgrades = HomeUpgrades.All.Where(player.Home.Owns).ToList(),
            // A wrecked one waiting to come home is still theirs.
            Garage = Vehicles.Where(v => v.Owner == player).Select(v => v.State).Concat(lost.Where(wreck => wreck.owner == player).Select(wreck => wreck.vehicle)).ToList(),
        });

        /// Writes a character's file if anything about them has changed. A shift's borrowed goods are never saved.
        void Save(Player player)
        {
            // Someone on another device keeps their own save file there.
            if (!Saves.On || player.SaveId == null || player.Job != null || player.Remote != null) return;
            var record = Record(player);
            if (written.TryGetValue(player, out var last) && last == record) return;
            var save = JsonUtility.FromJson<CharacterSave>(record);
            save.Played = System.DateTime.UtcNow.Ticks;
            Saves.Write(save);
            // Only once it is on disk, so a write that fails is tried again.
            written[player] = record;
        }

        public void SaveAll()
        {
            foreach (var player in Players) Save(player);
        }

        void OnApplicationQuit() => SaveAll();

        float beatAt;

        /// Tells the world server this town is alive: a small file rewritten every second, swapped into place
        /// so it is never read half-written.
        void Beat()
        {
            if (Time.unscaledTime < beatAt || string.IsNullOrEmpty(Server.status)) return;
            beatAt = Time.unscaledTime + 1;
            try
            {
                var draft = Server.status + ".new";
                System.IO.File.WriteAllText(draft, $"{{\"version\": {Session.Version}, \"map\": \"default\", \"mapHash\": \"\", \"players\": {Players.Count}}}");
                if (System.IO.File.Exists(Server.status)) System.IO.File.Replace(draft, Server.status, null);
                else System.IO.File.Move(draft, Server.status);
            }
            catch (System.IO.IOException problem)
            {
                Debug.LogWarning($"Couldn't write the heartbeat: {problem.Message}");
            }
        }

        /// True once someone has chosen to quit from the menu.
        public bool Closing { get; private set; }

        /// Saves every character here and closes the game. A phone or tablet only saves: there, an app that
        /// closes itself looks like one that crashed, and the home gesture is how to leave.
        public void Quit()
        {
            SaveAll();
            if (Application.isMobilePlatform)
            {
                foreach (var player in Players.Where(player => player.Remote == null)) player.Say("Saved");
                return;
            }
            Closing = true;
            Application.Quit();
        }

        public static Rect Viewport(int index, int count) => count switch
        {
            1 => new Rect(0, 0, 1, 1),
            2 => new Rect(index * 0.5f, 0, 0.5f, 1),
            _ => new Rect(index % 2 * 0.5f, index < 2 ? 0.5f : 0, 0.5f, 0.5f),
        };

        /// A boat is reached from the dock beside it, which is further from its middle than a car's door is.
        public Vehicle FreeVehicleNear(Vector3 position, float reach) => Vehicles
            .Where(v => v.Driver == null && v.Operable && Vector3.Distance(v.transform.position, position) < reach + (v.Floats ? v.HalfLength + 1 : v.HalfWidth))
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
                CashIds.RemoveAt(i);
                total += CashValue;
            }
            if (total > 0) Sound.Play(Sfx.Cash, position);
            return total;
        }
    }
}
