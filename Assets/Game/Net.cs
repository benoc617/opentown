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
        public const int Version = 15;
        public const byte Hello = 1, Welcome = 2, Refuse = 3, Input = 4, State = 5, Save = 6, SoundMessage = 7;
        /// A world server's messages: a device asks to come in, the server tells the town to admit them, and
        /// the device is told who it is there. See docs/vworld.md.
        public const byte Enter = 8, Admit = 9, Credential = 10;
        /// Between a world server and its owners' devices: who is asking to join, and the answer.
        public const byte Pending = 11, Decide = 12;
        /// And for running the world from the game: an owner's instruction, the world as it stands, and the answer.
        public const byte Manage = 13, RosterMessage = 14, Told = 15;
        const float SendEvery = 0.05f, SaveEvery = 2, BeaconEvery = 1, Sight = 220;
        /// A device that says nothing for this long has gone, even if its connection never closed.
        const float Silence = 6, BeaconLife = 3.5f;
        const string BeaconTag = "OpenTown1";

        public NetRole Role { get; private set; }
        /// On a client, the player this device controls, once the host has let it in.
        public Player Mine { get; private set; }
        /// On a client in a world server's town, that world as it named itself.
        public World In { get; private set; }
        /// There, what this player is (owner, admin, member, guest), and for owners and admins who is asking to join.
        public string Standing { get; private set; } = "";
        public readonly List<(string id, string name)> Requests = new();

        /// The world as its server last described it; null for anyone who doesn't help run it.
        public Roster Board { get; private set; }
        /// The server's answer to the last thing asked of it.
        public string Reply { get; private set; } = "";

        /// Asks the world server to do something (docs/vworld.md lists what, and who may).
        public void Ask(string action, string target = "", string value = "")
        {
            Reply = "";
            link?.Send(Manage, writer =>
            {
                writer.Write(action);
                writer.Write(target);
                writer.Write(value);
            });
        }

        /// An owner's answer to someone asking to join.
        public void Answer(string id, bool yes)
        {
            Requests.RemoveAll(request => request.id == id);
            link?.Send(Decide, writer =>
            {
                writer.Write(id);
                writer.Write(yes);
            });
        }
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
        UdpClient beacon, ear;
        Link link;
        int mineHome = -1, nextId;
        float nextSend, nextSave, nextBeacon;

        public Session(Game game, (string address, string save)? joining)
        {
            this.game = game;
            if (joining is not { } target) return;
            Role = NetRole.Client;
            hello = target.save ?? "";
            lastState = Time.unscaledTime;
            try
            {
                if (target.address.StartsWith(Worlds.Scheme, StringComparison.OrdinalIgnoreCase)) Knock(target.address);
                else
                {
                    // A town on this network, by its own address.
                    var socket = new TcpClient();
                    if (!socket.ConnectAsync(target.address.Trim(), Port).Wait(3000)) throw new SocketException();
                    Greet(socket);
                }
            }
            catch (Exception problem) when (problem is SocketException or AggregateException or ArgumentException or IOException or System.Security.Authentication.AuthenticationException)
            {
                Debug.Log($"Couldn't reach the town to join: {problem.GetBaseException().Message}");
                link = null;
            }
        }

        /// Why joining failed, when there is more to say than that it couldn't be reached.
        string failure;
        string shown, brought;
        bool byGameCenter;

        /// Asks a world server to let this device in: an encrypted connection whose certificate must be the one
        /// remembered or named in the invite, then who we are there, or the invite that says we may come.
        void Knock(string address)
        {
            if (Worlds.Parse(address) is not { } door) throw new ArgumentException("Not a world server's address");
            var key = $"{door.host}:{door.port}";
            var known = Worlds.At(key);
            // An invite is a fresh introduction from the owner: its fingerprint stands and the old token stays home.
            // Without one, only the certificate seen before will do, or the token could be handed to an impostor.
            var fresh = door.invite.Length > 0;
            var pin = !fresh && known?.fingerprint is { Length: > 0 } remembered ? remembered : door.pin;
            var socket = new TcpClient();
            if (!socket.ConnectAsync(door.host, door.port).Wait(3000)) throw new SocketException();
            System.Net.Security.SslStream secure = null;
            if (door.tls)
            {
                secure = new System.Net.Security.SslStream(socket.GetStream(), false, (_, certificate, _, _) =>
                {
                    // The server signs its own certificate, so what is checked is that it is the same one as before.
                    using var hash = System.Security.Cryptography.SHA256.Create();
                    shown = string.Concat(hash.ComputeHash(certificate.GetRawCertData()).Select(part => part.ToString("x2")));
                    if (pin.Length == 0 || pin == shown) return true;
                    failure = "That server is not the one this device met before. Ask its owner for a new invite link";
                    return false;
                });
                if (!secure.AuthenticateAsClientAsync(door.host).Wait(5000)) throw new IOException("The server didn't answer in time");
            }
            In = new World { address = key, fingerprint = shown ?? "", playerId = fresh ? "" : known?.playerId ?? "", token = fresh ? "" : known?.token ?? "", name = known?.name ?? key, worldId = known?.worldId ?? "" };
            link = new Link(socket, secure);
            var mine = hello.Length > 0 ? JsonUtility.FromJson<CharacterSave>(hello) : null;
            brought = mine?.Id;
            var name = mine?.Look?.Name ?? "";
            // Game Center's word for who this is, asked for just before coming here. An invite still comes first.
            var signed = Game.Signed;
            (Game.Signed, byGameCenter) = (null, signed != null);
            if (signed != null) name = signed.Name;
            link.Send(Enter, writer =>
            {
                writer.Write(Version);
                writer.Write("");
                // A token from an earlier visit says who we are; failing that, an invite says we may come.
                var (credential, id, secret) = signed != null ? ((byte)3, signed.Id, signed.Proof + (fresh ? "\n" + door.invite : "")) : In.token.Length > 0 ? ((byte)1, In.playerId, In.token) : door.invite.Length > 0 ? ((byte)2, "", door.invite) : ((byte)0, "", "");
                writer.Write(credential);
                writer.Write(id);
                writer.Write(secret);
                writer.Write(name);
                writer.Write(hello);
            });
        }

        /// Starts talking to the host over a connection that now reaches it.
        void Greet(TcpClient socket)
        {
            link = new Link(socket);
            brought = hello.Length > 0 ? JsonUtility.FromJson<CharacterSave>(hello)?.Id : null;
            link.Send(Hello, writer =>
            {
                writer.Write(Version);
                writer.Write(hello);
            });
        }

        string hello;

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
                    // A world server's town listens only to the server beside it and announces itself to nobody.
                    listener = new TcpListener(game.Dedicated ? IPAddress.Parse(Game.Server.bind) : IPAddress.Any, Port);
                    listener.Start();
                    if (!game.Dedicated) beacon = new UdpClient { EnableBroadcast = true };
                }
                catch (SocketException problem)
                {
                    Debug.LogWarning($"Can't host on port {Port}: {problem.Message}");
                    listener = null;
                    // The server watching over a world's town needs to see that it never started.
                    if (game.Dedicated) Application.Quit(1);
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
            (listener, beacon, ear, link) = (null, null, null, null);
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
            foreach (var peer in peers.ToList())
            {
                try
                {
                    foreach (var (kind, reader) in peer.Link.Receive())
                    {
                        peer.Heard = Time.unscaledTime;
                        // A town of a player's own takes devices as they come; a world server's town takes only
                        // those the server sends in, each to the home it names.
                        if (kind == Hello && peer.Player == null && !game.Dedicated) Let(peer, reader.ReadInt32(), null, reader.ReadString());
                        if (kind == Admit && peer.Player == null && game.Dedicated)
                        {
                            var (version, home) = (reader.ReadInt32(), reader.ReadSByte());
                            Let(peer, version, home < 0 ? null : home, reader.ReadString());
                        }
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

            if (beacon != null && Time.unscaledTime >= nextBeacon)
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

        void Let(Peer peer, int version, int? home, string save)
        {
            var player = version == Version ? game.AddPlayer(peer, home) : null;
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
                // The character belongs to whoever sent it in, who keeps the save. Not mid-shift: borrowed goods aren't theirs.
                if (peer.Player.Job != null) continue;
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
            if (link == null || !link.Alive || quiet)
            {
                game.Leave(failure ?? (link == null ? "Couldn't reach that game" : quiet ? "Lost touch with the game you were in" : "The game you were in has ended"));
                return;
            }
            try
            {
                foreach (var (kind, reader) in link.Receive())
                {
                    if (kind == Welcome) mineHome = reader.ReadByte();
                    if (kind == Credential && In != null)
                    {
                        // Who we are in this world. A new token comes once, when an invite is spent, so it is kept at once.
                        (In.worldId, In.name, In.playerId) = (reader.ReadString(), reader.ReadString(), reader.ReadString());
                        var (role, token) = (reader.ReadString(), reader.ReadString());
                        // A spent code must not ride along on a later join, where it would set aside the remembered certificate.
                        game.InviteCode = "";
                        if (token.Length > 0) In.token = token;
                        if (In.token.Length > 0 || byGameCenter) Worlds.Remember(In);
                        Standing = role;
                        Debug.Log($"In the world {In.name} as {role}");
                    }
                    if (kind == State)
                    {
                        lastState = Time.unscaledTime;
                        Mirror(reader);
                    }
                    if (kind == SoundMessage) Replay(reader);
                    if (kind == Save && Saves.On) Keep(reader.ReadString(), brought);
                    if (kind == Pending)
                    {
                        var before = Requests.Count;
                        Requests.Clear();
                        for (var left = reader.ReadInt32(); left > 0; left--) Requests.Add((reader.ReadString(), reader.ReadString()));
                        if (Requests.Count > before) Mine?.Say($"{Requests[^1].name} is asking to join. Answer from the game menu");
                    }
                    if (kind == RosterMessage)
                    {
                        if (Board == null) Debug.Log("This player helps run the world");
                        Board = JsonUtility.FromJson<Roster>(reader.ReadString());
                        // A promotion or demotion while playing shows here first.
                        Standing = Board.members.Find(member => member.you)?.role ?? Standing;
                    }
                    if (kind == Told)
                    {
                        reader.ReadBoolean();
                        Reply = reader.ReadString();
                    }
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

        /// Writes the character the host says is ours, but only under the name this device brought: a host
        /// must not be able to choose which file it overwrites.
        static void Keep(string record, string own)
        {
            var save = JsonUtility.FromJson<CharacterSave>(record);
            if (string.IsNullOrEmpty(save?.Id) || save.Id != own) return;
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
