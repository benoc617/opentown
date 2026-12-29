using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    /// A game's connection to others: hosting for players on other devices, or playing in someone else's game.
    /// The host runs the whole town. A client sends its controls and draws what the host describes.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Session
    {
        public const int DefaultPort = 47600;
        /// The TCP port towns are joined on; announcements go out on the one after it. Tests use their own.
        public static int Port = DefaultPort;
        static int BeaconPort => Port + 1;
        /// Goes up whenever what is sent changes, so two builds that would misread each other don't try.
        public const int Version = 13;
        /// The port a relay listens on. Tests run one of their own on another.
        public static int RelayPort = 47700;
        public const byte Hello = 1, Welcome = 2, Refuse = 3, Input = 4, State = 5, Save = 6, SoundMessage = 7;
        const float SendEvery = 0.05f, SaveEvery = 2, BeaconEvery = 1, Sight = 220;
        /// A device that says nothing for this long has gone, even if its connection never closed.
        const float Silence = 6, BeaconLife = 3.5f;
        const string BeaconTag = "OpenTown1";

        public NetRole Role { get; private set; }
        /// On a client, the player this device controls, once the host has let it in.
        public Player Mine { get; private set; }
        /// While hosting through a relay, the code others type to find this town.
        public string Code { get; private set; }
        /// Other games heard announcing themselves on this network lately: address and name.
        public IEnumerable<KeyValuePair<string, string>> Found =>
            heard.Where(town => Time.unscaledTime - town.Value.at < BeaconLife).Select(town => new KeyValuePair<string, string>(town.Key, town.Value.name));

        readonly Dictionary<string, (string name, float at)> heard = new();
        /// Sent with each announcement, so a town can tell its own from another's.
        readonly string self = Guid.NewGuid().ToString("N");
        float lastState;

        readonly Game game;
        readonly List<Peer> peers = new();
        readonly Dictionary<int, Character> people = new();
        readonly Dictionary<int, Vehicle> vehicles = new();
        TcpListener listener;
        TcpClient relay;
        UdpClient beacon, ear;
        float nextPing;
        Link link;
        int mineHome = -1, nextId;
        float nextSend, nextSave, nextBeacon;

        public Session(Game game, (string address, string save)? joining)
        {
            this.game = game;
            if (joining is not { } target) return;
            Role = NetRole.Client;
            try
            {
                // "CODE@relay" asks a relay for the town with that code; anything else is the town's own address.
                var parts = target.address.Split('@');
                var socket = new TcpClient();
                if (!socket.ConnectAsync(parts[^1], parts.Length > 1 ? RelayPort : Port).Wait(3000)) throw new SocketException();
                hello = target.save ?? "";
                lastState = Time.unscaledTime;
                if (parts.Length == 1) Greet(socket);
                else
                {
                    // The relay answers once the town's host has picked up, which Follow waits for without holding the game up.
                    var ask = Encoding.ASCII.GetBytes($"JOIN {parts[0].ToUpperInvariant()}\n");
                    socket.GetStream().Write(ask, 0, ask.Length);
                    (knocking, lastState) = (socket, Time.unscaledTime + 12);
                }
            }
            catch (Exception problem) when (problem is SocketException or AggregateException or ArgumentException or IOException)
            {
                Debug.Log($"Couldn't reach the town to join: {problem.Message}");
                link = null;
            }
        }

        /// Starts talking to the host over a connection that now reaches it.
        void Greet(TcpClient socket)
        {
            link = new Link(socket);
            link.Send(Hello, writer =>
            {
                writer.Write(Version);
                writer.Write(hello);
            });
        }

        TcpClient knocking;
        string hello;

        /// Sends a relay one line and waits a few seconds for its one-line answer.
        static string Ask(TcpClient socket, string line)
        {
            var stream = socket.GetStream();
            var bytes = Encoding.ASCII.GetBytes(line + "\n");
            stream.Write(bytes, 0, bytes.Length);
            stream.ReadTimeout = 16000;
            var answer = new StringBuilder();
            for (var letter = stream.ReadByte(); letter >= 0 && letter != '\n' && answer.Length < 16; letter = stream.ReadByte()) answer.Append((char)letter);
            stream.ReadTimeout = System.Threading.Timeout.Infinite;
            return answer.ToString();
        }

        /// Names this town on a relay so players elsewhere can reach it. False if the relay can't be reached.
        public bool Publish(string address)
        {
            if (Role != NetRole.Host || relay != null || address.Length == 0) return false;
            try
            {
                var letters = "ABCDEFGHJKLMNPQRSTUVWXYZ";
                var code = new string(Enumerable.Range(0, 5).Select(_ => letters[UnityEngine.Random.Range(0, letters.Length)]).ToArray());
                var socket = new TcpClient();
                if (!socket.ConnectAsync(address, RelayPort).Wait(3000) || Ask(socket, $"HOST {code}") != "OK") throw new SocketException();
                (relay, relayAddress, Code) = (socket, address, code);
                return true;
            }
            catch (Exception problem) when (problem is SocketException or AggregateException or ArgumentException or IOException)
            {
                Debug.Log($"Couldn't reach the relay: {problem.Message}");
                return false;
            }
        }

        /// A relay says "CLIENT n" for each player asking for this town; a fresh connection saying "ACCEPT n" becomes theirs.
        void Usher()
        {
            try
            {
                var stream = relay.GetStream();
                while (relay.Available > 0)
                {
                    var letter = (char)stream.ReadByte();
                    if (letter != '\n')
                    {
                        relayLine.Append(letter);
                        continue;
                    }
                    var words = relayLine.ToString().Split(' ');
                    relayLine.Clear();
                    if (words.Length != 2 || words[0] != "CLIENT") continue;
                    var socket = new TcpClient();
                    if (!socket.ConnectAsync(relayAddress, RelayPort).Wait(3000)) continue;
                    var accept = Encoding.ASCII.GetBytes($"ACCEPT {words[1]}\n");
                    socket.GetStream().Write(accept, 0, accept.Length);
                    peers.Add(new Peer { Link = new Link(socket) });
                }
                if (Time.unscaledTime < nextPing) return;
                nextPing = Time.unscaledTime + 10;
                stream.Write(Encoding.ASCII.GetBytes("PING\n"), 0, 5);
            }
            catch (Exception problem) when (problem is SocketException or AggregateException or IOException or ObjectDisposedException)
            {
                Debug.Log($"Lost the relay: {problem.Message}");
                relay?.Close();
                (relay, Code) = (null, null);
            }
        }

        string relayAddress;
        readonly StringBuilder relayLine = new();

        /// This device's address on the local network, to tell someone who wants to join.
        public static string Address()
        {
            try
            {
                using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                probe.Connect("10.255.255.255", 1);
                return ((IPEndPoint)probe.LocalEndPoint).Address.ToString();
            }
            catch (SocketException)
            {
                return "unknown";
            }
        }

        /// Starts or stops letting other devices join.
        public void Host(bool on)
        {
            if (Role == NetRole.Client || on == (Role == NetRole.Host)) return;
            if (on)
            {
                try
                {
                    listener = new TcpListener(IPAddress.Any, Port);
                    listener.Start();
                    beacon = new UdpClient { EnableBroadcast = true };
                }
                catch (SocketException problem)
                {
                    Debug.LogWarning($"Can't host on port {Port}: {problem.Message}");
                    listener = null;
                    return;
                }
                Role = NetRole.Host;
                Sound.Shared += Broadcast;
                return;
            }
            // Whoever was visiting goes home, and their characters leave with them.
            foreach (var peer in peers.Where(peer => peer.Player != null)) game.RemovePlayer(peer.Player);
            Debug.Log($"Hosting off; {peers.Count} devices let go");
            Close();
            Role = NetRole.Solo;
        }

        /// Starts listening for games announcing themselves nearby.
        public void Listen()
        {
            if (ear != null) return;
            try
            {
                ear = new UdpClient();
                ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                ear.Client.Bind(new IPEndPoint(IPAddress.Any, BeaconPort));
            }
            catch (SocketException problem)
            {
                Debug.Log($"Can't listen for towns on this network: {problem.Message}");
                ear = null;
            }
        }

        public void Close()
        {
            Sound.Shared -= Broadcast;
            foreach (var peer in peers) peer.Link.Close();
            peers.Clear();
            listener?.Stop();
            beacon?.Close();
            ear?.Close();
            link?.Close();
            relay?.Close();
            (listener, beacon, ear, link, relay, Code) = (null, null, null, null, null, null);
        }

        public void Tick()
        {
            if (ear != null) Overhear();
            if (Role == NetRole.Host) Serve();
            if (Role == NetRole.Client) Follow();
        }

        void Overhear()
        {
            try
            {
                while (ear.Available > 0)
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var words = Encoding.UTF8.GetString(ear.Receive(ref from)).Split('|');
                    if (words.Length >= 4 && words[0] == BeaconTag && words[3] != self) heard[from.Address.ToString()] = (words[1], Time.unscaledTime);
                }
            }
            catch (SocketException)
            {
                // No network to announce on just now; the next beacon tries again.
            }
        }

        // ---- Hosting ----

        void Serve()
        {
            while (listener.Pending()) peers.Add(new Peer { Link = new Link(listener.AcceptTcpClient()) });
            if (relay != null) Usher();
            foreach (var peer in peers.ToList())
            {
                try
                {
                    foreach (var (kind, reader) in peer.Link.Receive())
                    {
                        peer.Heard = Time.unscaledTime;
                        if (kind == Hello && peer.Player == null) Admit(peer, reader.ReadInt32(), reader.ReadString());
                        if (kind == Input && peer.Player != null) peer.Latch(ReadInput(reader, peer));
                    }
                }
                catch (Exception problem) when (problem is IOException or ArgumentException or FormatException)
                {
                    // Anything a device sends that can't be read ends its visit.
                    Debug.Log($"Dropping a device that sent something unreadable: {problem.Message}");
                    peer.Link.Close();
                }
                var silent = Time.unscaledTime - peer.Heard > Silence;
                if (peer.Link.Alive && !silent) continue;
                Debug.Log($"{(peer.Player != null ? peer.Player.Look.Name : "A device")} has gone: {(silent ? "nothing heard from it" : "connection closed")}");
                peer.Link.Close();
                if (peer.Player != null) game.RemovePlayer(peer.Player);
                peers.Remove(peer);
            }

            if (Time.unscaledTime >= nextBeacon)
            {
                nextBeacon = Time.unscaledTime + BeaconEvery;
                var words = Encoding.UTF8.GetBytes($"{BeaconTag}|{game.Mine.Look.Name}'s town|{game.Players.Count}|{self}");
                try
                {
                    beacon.Send(words, words.Length, new IPEndPoint(IPAddress.Broadcast, BeaconPort));
                }
                catch (SocketException)
                {
                    // A beacon that can't be read is skipped; another follows within the second.
                }
            }
        }

        void Admit(Peer peer, int version, string save)
        {
            var player = version == Version ? game.AddPlayer(peer) : null;
            if (player == null)
            {
                peer.Link.Send(Refuse, writer => writer.Write(version == Version ? "That game is full" : "That town is running a different version of the game"));
                peer.Link.Close();
                return;
            }
            peer.Player = player;
            if (save.Length > 0) game.Load(player, JsonUtility.FromJson<CharacterSave>(save).Checked());
            peer.Link.Send(Welcome, writer => writer.Write((byte)player.Index));
            Debug.Log($"{player.Look.Name} joined from another device, in home {player.Index + 1}");
        }

        static Controls ReadInput(BinaryReader reader, Peer peer)
        {
            var input = new Controls
            {
                Move = new Vector2(reader.ReadSingle(), reader.ReadSingle()), Look = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                Swipe = new Vector2(reader.ReadSingle(), reader.ReadSingle()), Pointer = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                Throttle = reader.ReadSingle(),
            };
            var held = reader.ReadUInt16();
            bool Bit(int place) => (held & 1 << place) != 0;
            (input.Jump, input.Descend, input.Interact, input.Map, input.Next, input.Previous) = (Bit(0), Bit(1), Bit(2), Bit(3), Bit(4), Bit(5));
            (input.UseLeft, input.UseRight, input.Inventory, input.Click, input.AltClick) = (Bit(6), Bit(7), Bit(8), Bit(9), Bit(10));
            if (Bit(11)) input.Aim = reader.Point();
            if (Bit(12)) input.RowTap = (reader.ReadSByte(), reader.ReadSByte());
            peer.Device = (Device)Mathf.Clamp(reader.ReadByte(), 0, 2);
            input.Move = Vector2.ClampMagnitude(input.Move, 1);
            input.Throttle = Mathf.Clamp(input.Throttle, -1, 1);
            return input;
        }

        /// Sends each device the state of the town round its player. Called after everything has moved.
        public void Late()
        {
            if (Role != NetRole.Host || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + SendEvery;
            var saving = Time.unscaledTime >= nextSave;
            if (saving) nextSave = Time.unscaledTime + SaveEvery;
            foreach (var peer in peers)
            {
                if (peer.Player == null) continue;
                if (peer.Link.Ready) peer.Link.Send(State, writer => Describe(writer, peer.Player));
                if (!saving) continue;
                // The character belongs to the device playing it, which keeps the save file.
                var record = game.Record(peer.Player);
                if (record != peer.Saved) peer.Link.Send(Save, writer => writer.Write(peer.Saved = record));
            }
        }

        void Broadcast(Sfx sound, Vector3 at, float volume, float reach)
        {
            foreach (var peer in peers)
                if (peer.Player != null && Vector3.Distance(peer.Player.transform.position, at) < reach)
                    peer.Link.Send(SoundMessage, writer =>
                    {
                        writer.Write((byte)sound);
                        writer.Write(false);
                        writer.Put(at);
                        writer.Write(volume);
                        writer.Write(reach);
                    });
        }

        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        void Describe(BinaryWriter writer, Player viewer)
        {
            var layout = game.Layout;
            writer.Write(layout.Signals.Clock);
            foreach (var home in layout.Homes)
                writer.Write((byte)HomeUpgrades.All.Sum(upgrade => home.Owns(upgrade) ? 1 << (int)upgrade : 0));
            writer.Write((ushort)game.CashIds.Count);
            foreach (var coin in game.CashIds) writer.Write((ushort)coin);
            foreach (var elevator in layout.Elevators) elevator.Describe(writer);
            foreach (var area in layout.Sea.Areas) writer.Write((byte)area.Stock);
            foreach (var job in layout.Counters) job.Describe(writer);

            // Only what is near enough to matter is sent, plus every player and whatever they own or drive.
            var here = viewer.transform.position;
            var near = game.Vehicles.Where(v => v.Owner != null || v.Driver is Player || Vector3.Distance(v.transform.position, here) < Sight).ToList();
            writer.Write((ushort)near.Count);
            foreach (var vehicle in near)
            {
                if (vehicle.NetId == 0) vehicle.NetId = ++nextId;
                writer.Write(vehicle.NetId);
                vehicle.Describe(writer);
            }
            var seen = game.Characters.Where(c => c is Player || Vector3.Distance(c.transform.position, here) < Sight).ToList();
            writer.Write((ushort)seen.Count);
            foreach (var character in seen)
            {
                if (character.NetId == 0) character.NetId = ++nextId;
                writer.Write(character.NetId);
                writer.Write((byte)(character is Player player ? 1 + player.Index : 0));
                character.Describe(writer);
            }
            viewer.DescribeHud(writer);
        }

        // ---- Playing in someone else's game ----

        void Follow()
        {
            var quiet = Time.unscaledTime - lastState > Silence;
            if (knocking != null && !quiet)
            {
                // Still waiting on the relay: "OK" and a line end means the host is on the other end.
                try
                {
                    while (knocking != null && knocking.Available > 0)
                    {
                        var letter = (char)knocking.GetStream().ReadByte();
                        if (letter != '\n') relayLine.Append(letter);
                        else if (relayLine.ToString() == "OK") (knocking, quiet) = (null, Greeted(knocking));
                        else lastState = float.MinValue;
                    }
                }
                catch (Exception problem) when (problem is SocketException or IOException or ObjectDisposedException)
                {
                    Debug.Log($"Lost the town while sending controls: {problem.Message}");
                    lastState = float.MinValue;
                }
                return;
            }
            if (link == null || !link.Alive || quiet)
            {
                knocking?.Close();
                game.Leave(link == null ? "Couldn't reach that game" : quiet ? "Lost touch with the game you were in" : "The game you were in has ended");
                return;
            }
            try
            {
                foreach (var (kind, reader) in link.Receive())
                {
                    if (kind == Welcome) mineHome = reader.ReadByte();
                    if (kind == State)
                    {
                        lastState = Time.unscaledTime;
                        Mirror(reader);
                    }
                    if (kind == SoundMessage) Replay(reader);
                    if (kind == Save && Saves.On) Keep(reader.ReadString());
                    if (kind == Refuse)
                    {
                        game.Leave(reader.ReadString());
                        return;
                    }
                }
            }
            catch (Exception problem) when (problem is IOException or ArgumentException or FormatException or IndexOutOfRangeException)
            {
                game.Leave("The game you were in sent something unreadable");
                return;
            }
            if (Mine != null) SendInput();
        }

        bool Greeted(TcpClient socket)
        {
            relayLine.Clear();
            lastState = Time.unscaledTime;
            Greet(socket);
            return false;
        }

        static void Keep(string record)
        {
            var save = JsonUtility.FromJson<CharacterSave>(record);
            if (string.IsNullOrEmpty(save?.Id)) return;
            save.Played = DateTime.UtcNow.Ticks;
            Saves.Write(save);
        }

        void Replay(BinaryReader reader)
        {
            var sound = (Sfx)reader.ReadByte();
            if (reader.ReadBoolean())
            {
                Sound.Play(sound);
                return;
            }
            var at = reader.Point();
            Sound.Play(sound, at, reader.ReadSingle(), reader.ReadSingle(), share: false);
            if (sound == Sfx.Explosion) Blast.Spawn(game.transform, at);
        }

        void SendInput()
        {
            var pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : null;
            Mine.Pad = pad;
            if (Mine != null) TouchPad.Modal = Mine.Panel != null;
            var input = Controls.Read(pad, true);
            Mine.Notice();
            if (Mine.TapsPrompt(input)) input.Interact = true;
            // The menu is this device's own: while it is open nothing goes to the host.
            if (!game.MouseHeld && input.Click && Mine.OverGear(input.Pointer)) input.Menu = true;
            if (input.Menu && !Mine.Local) Mine.Open(Panels.Network(game, Mine));
            if (Mine.Local)
            {
                Mine.RunPanel(input);
                input = default;
            }
            if (!game.MouseHeld) input.MouseLook = default;
            input.Swipe += input.MouseLook;
            // Where the pointer falls on the map, and which row of a panel was tapped, only this device can tell.
            if (Mine.MapOpen) input.Aim = Mine.MapPoint(input.Pointer);
            if (Mine.Panel != null && !Mine.Local) input.RowTap = Mine.TapRow(TouchPad.Tap ?? (input.Click ? input.Pointer : (Vector2?)null));

            link.Send(Input, writer =>
            {
                foreach (var value in new[] { input.Move.x, input.Move.y, input.Look.x, input.Look.y, input.Swipe.x, input.Swipe.y, input.Pointer.x, input.Pointer.y, input.Throttle })
                    writer.Write(value);
                var held = new[]
                {
                    input.Jump, input.Descend, input.Interact, input.Map, input.Next, input.Previous, input.UseLeft, input.UseRight,
                    input.Inventory, input.Click, input.AltClick, input.Aim != null, input.RowTap != null,
                };
                writer.Write((ushort)held.Select((on, place) => on ? 1 << place : 0).Sum());
                if (input.Aim is { } aim) writer.Put(aim);
                if (input.RowTap is { } tap)
                {
                    writer.Write((sbyte)tap.row);
                    writer.Write((sbyte)tap.side);
                }
                writer.Write((byte)Mine.Uses);
            });
        }

        /// Makes this device's town match what the host described.
        void Mirror(BinaryReader reader)
        {
            var layout = game.Layout;
            layout.Signals.Clock = reader.ReadSingle();
            foreach (var home in layout.Homes)
            {
                var owned = reader.ReadByte();
                foreach (var upgrade in HomeUpgrades.All) home.Install(upgrade, (owned & 1 << (int)upgrade) != 0);
            }
            var coins = new HashSet<int>();
            for (var left = reader.ReadUInt16(); left > 0; left--) coins.Add(reader.ReadUInt16());
            game.KeepCash(coins);
            foreach (var elevator in layout.Elevators) elevator.Mirror(reader);
            foreach (var area in layout.Sea.Areas) area.Stock = reader.ReadByte();
            foreach (var job in layout.Counters) job.Mirror(reader);

            var present = new HashSet<int>();
            for (var left = reader.ReadUInt16(); left > 0; left--)
            {
                var id = reader.ReadInt32();
                var (kind, paint) = Vehicle.Peek(reader);
                present.Add(id);
                if (!vehicles.TryGetValue(id, out var vehicle) || vehicle == null || vehicle.Kind != kind)
                {
                    if (vehicle != null) game.Forget(vehicle);
                    vehicles[id] = vehicle = Vehicle.SpawnGhost(game, kind, paint);
                }
                vehicle.Mirror(reader, game);
                vehicle.Driver = null;
            }
            foreach (var gone in vehicles.Keys.Where(id => !present.Contains(id)).ToList())
            {
                if (vehicles[gone] != null) game.Forget(vehicles[gone]);
                vehicles.Remove(gone);
            }

            present.Clear();
            for (var left = reader.ReadUInt16(); left > 0; left--)
            {
                var id = reader.ReadInt32();
                var seat = reader.ReadByte();
                present.Add(id);
                if (!people.TryGetValue(id, out var character) || character == null) people[id] = character = game.AddGhost(seat - 1);
                character.Mirror(reader, ride => vehicles.GetValueOrDefault(ride));
                if (seat - 1 == mineHome && Mine == null) Claim((Player)character);
            }
            foreach (var gone in people.Keys.Where(id => !present.Contains(id)).ToList())
            {
                if (people[gone] != null) game.Forget(people[gone]);
                people.Remove(gone);
            }
            if (Mine != null) Mine.MirrorHud(reader, game);
        }

        void Claim(Player player)
        {
            Mine = player;
            player.Appear(true);
        }
    }
}
