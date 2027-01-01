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
        public const int Version = 27;
        public const byte Hello = 1, Welcome = 2, Refuse = 3, Input = 4, State = 5, Save = 6, SoundMessage = 7;
        /// A world server's messages: a device asks to come in, the server tells the town to admit them, and
        /// the device is told who it is there. See docs/vworld.md.
        public const byte Enter = 8, Admit = 9, Credential = 10;
        /// Between a world server and its owners' devices: who is asking to join, and the answer.
        public const byte Pending = 11, Decide = 12;
        /// And for running the world from the game: an owner's instruction, the world as it stands, and the answer.
        public const byte Manage = 13, RosterMessage = 14, Told = 15;
        /// From a world server to someone who has asked to join: stay, the owner is being asked.
        public const byte Wait = 16;
        const float SendEvery = 0.05f, SaveEvery = 2, BeaconEvery = 1, Sight = 220;
        /// A device that says nothing for this long has gone, even if its connection never closed.
        const float Silence = 6, BeaconLife = 3.5f;
        /// How long a joining device waits to be let in: a world server may be checking with Apple.
        const float Patience = 25;
        /// Devices that have connected but not yet joined; more are turned away at the door.
        const int Waiting = 8, DeviceLimit = 1 << 17;
        const string BeaconTag = "OpenTown1";

        public NetRole Role { get; private set; }
        /// On a client, the player this device controls, once the host has let it in.
        public Player Mine { get; private set; }
        /// On a client in a world server's town, that world as it named itself.
        public World In { get; private set; }
        /// There, what this player is (owner, admin, member, guest), and for owners and admins who is asking to join.
        public string Standing { get; private set; } = "";
        public readonly List<(string id, string name)> Requests = new();

        /// While held at a world's door: what the server says is happening. Null once in, or when not waiting.
        public string Held { get; private set; }
        /// The town being joined, by the best name known for it so far.
        public string Joining => In?.name ?? "the town";

        /// The one beat every copy and the camera on a joined device move to, so none drifts against another.
        public static Beat Pace;

        /// The world as its server last described it; null for anyone who doesn't help run it.
        public Roster Board { get; private set; }
        /// The server's answer to the last thing asked of it.
        public string Reply { get; private set; } = "";

        /// What a server sends to be shown is cut to a length that fits, with nothing in it but what prints.
        static string Short(string text, int most) => new string((text ?? "").Where(letter => !char.IsControl(letter)).Take(most).ToArray());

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
            // Game Center's word is for one join only, whether or not that join gets anywhere.
            (signed, Game.Signed) = (Game.Signed, null);
            // Where a woken world said it is, likewise: the game's own finding, never something a link can say.
            var woke = Game.Woken;
            Game.Woken = null;
            if (joining is not { } target) return;
            Role = NetRole.Client;
            hello = target.save ?? "";
            lastState = Time.unscaledTime;
            brought = hello.Length > 0 ? JsonUtility.FromJson<CharacterSave>(hello)?.Id : null;
            var address = Worlds.Expand(target.address);
            var world = address.StartsWith(Worlds.Scheme, StringComparison.OrdinalIgnoreCase);
            // A world that was asleep is wherever it woke; its own name stays what this device knows it by.
            var dialled = world && woke is { } found ? (found.host, found.port) : default;
            if (world && !Plan(address, dialled.host, world ? woke?.pin ?? "" : "")) return;
            var (host, port) = dialled.host != null ? dialled : world ? (door.host, door.port) : (address, Port);
            extras = world ? Worlds.Extras(address) : default;
            // Reaching the other end can take seconds, so it is done beside the game, not in it.
            connecting = System.Threading.Tasks.Task.Run(() => Reach(host, port, world && door.tls));
        }

        /// Why joining failed, when there is more to say than that it couldn't be reached.
        volatile string failure;
        volatile string shown;
        string brought, pin = "";
        readonly Identity signed;
        (string host, int port, string pin, string invite, bool tls) door;
        World known;
        string renamed;
        (string wake, string key) extras;
        bool fresh, safe, welcomed, keeps = true, announce, byGameCenter;
        System.Threading.Tasks.Task<(TcpClient socket, Stream secure)> connecting;

        /// Works out how a world server may be approached, before anything is sent. False if it may not be.
        bool Plan(string address, string dialled, string wakePin)
        {
            if (Worlds.Parse(address) is not { } parsed)
            {
                failure = "That isn't a world server's address";
                return false;
            }
            door = parsed;
            known = Worlds.At($"{door.host}:{door.port}");
            fresh = door.invite.Length > 0;
            bool allowed;
            (pin, allowed, safe) = Approach(known, door, wakePin, dialled ?? door.host);
            if (!allowed) failure = "That link turns encryption off for a server this device already knows, so it wasn't followed";
            return allowed;
        }

        /// How a world server may be approached: the certificate to expect ("" for whichever it shows), whether
        /// to go at all, and whether secrets may be sent.
        public static (string pin, bool allowed, bool safe) Approach(World known, (string host, int port, string pin, string invite, bool tls) door, string wakePin, string dialled)
        {
            // The certificate this device has seen before is the only one that will do, whatever a link or a wake
            // address says: a world whose certificate has really changed has to be forgotten first, by hand.
            // A world never met takes the link's word, or failing that the wake address's.
            var pin = known?.fingerprint is { Length: > 0 } remembered ? remembered : door.pin.Length > 0 ? door.pin : wakePin ?? "";
            // Secrets go only over an encrypted connection, or to this same machine: judged by where the
            // connection really goes, not by the name on the link.
            return (pin, door.tls || known is not { plain: false }, door.tls || dialled is "127.0.0.1" or "localhost");
        }

        /// Runs off the main thread: the connection, and for a world server the encrypted stream over it.
        (TcpClient, Stream) Reach(string host, int port, bool tls)
        {
            var socket = new TcpClient();
            try
            {
                if (!socket.ConnectAsync(host, port).Wait(5000)) throw new SocketException();
                if (!tls) return (socket, null);
                var wanted = pin;
                var secure = new System.Net.Security.SslStream(socket.GetStream(), false, (_, certificate, _, _) =>
                {
                    // The server signs its own certificate, so what is checked is that it is the same one as before.
                    using var hash = System.Security.Cryptography.SHA256.Create();
                    shown = string.Concat(hash.ComputeHash(certificate.GetRawCertData()).Select(part => part.ToString("x2")));
                    if (wanted.Length == 0 || wanted == shown) return true;
                    failure = "That server is not the one this device met before. If its owner says it has changed, press Forget on it in the game menu and join again";
                    return false;
                });
                if (!secure.AuthenticateAsClientAsync(host).Wait(8000)) throw new IOException("The server didn't answer in time");
                return (socket, secure);
            }
            catch
            {
                socket.Close();
                throw;
            }
        }

        /// Once the other end is reached: say who we are.
        void Begin(TcpClient socket, Stream secure)
        {
            if (door.host == null)
            {
                Greet(socket);
                return;
            }
            var key = $"{door.host}:{door.port}";
            In = new World { address = key, fingerprint = shown ?? "", plain = !door.tls, name = known?.name ?? key, worldId = known?.worldId ?? "", playerId = "", token = "" };
            // How a known world is woken is what this device remembers, not what the latest link says.
            (In.wake, In.key) = known?.wake is { Length: > 0 } ? (known.wake, known.key ?? "") : (extras.wake ?? "", extras.key ?? "");
            // An invite stands in for an older token, which stays home.
            if (!fresh && safe) (In.playerId, In.token) = (known?.playerId ?? "", known?.token ?? "");
            // The same certificate under another name is the same server: a world first met by its long link and
            // now by its short one keeps the token it gave this device.
            if (!fresh && safe && In.token.Length == 0 && shown is { Length: > 0 } && Worlds.All.Find(other => other.fingerprint == shown && other.address != key && other.token is { Length: > 0 }) is { } same)
                (In.playerId, In.token, renamed) = (same.playerId, same.token, same.address);
            // A server met for the first time is remembered at once, so its certificate is the one expected next time.
            if (known == null && door.tls) Worlds.Remember(In);
            link = new Link(socket, secure);
            var mine = hello.Length > 0 ? JsonUtility.FromJson<CharacterSave>(hello) : null;
            var proof = safe ? signed : null;
            byGameCenter = proof != null && In.token.Length == 0;
            link.Send(Enter, writer =>
            {
                writer.Write(Version);
                writer.Write("");
                // What this server once gave the device says most; then Game Center's word, with any invite beside it; then an invite alone.
                var (credential, id, secret) = In.token.Length > 0 ? ((byte)1, In.playerId, In.token)
                    : proof != null ? ((byte)3, proof.Id, proof.Proof + (fresh ? "\n" + door.invite : ""))
                    : fresh && safe ? ((byte)2, "", door.invite) : ((byte)0, "", "");
                writer.Write(credential);
                writer.Write(id);
                writer.Write(secret);
                writer.Write(byGameCenter ? proof.Name : mine?.Look?.Name ?? "");
                writer.Write(hello);
            });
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
            foreach (var peer in peers.Where(peer => peer.Player != null))
            {
                Farewell(peer);
                game.RemovePlayer(peer.Player);
            }
            Debug.Log($"Hosting off; {peers.Count} devices let go");
            Close();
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
            (listener, beacon, ear, link, connecting) = (null, null, null, null, null);
            // Nothing more is served or followed this frame: the game may be on its way to another town.
            Role = NetRole.Solo;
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
            while (listener.Pending())
            {
                var arrival = new Peer { Link = new Link(listener.AcceptTcpClient()) { Limit = DeviceLimit } };
                // A crowd at the door that never comes in is turned away, so it can't use the town up.
                if (peers.Count(peer => peer.Player == null) >= Waiting) arrival.Link.Close();
                else peers.Add(arrival);
            }
            foreach (var peer in peers.ToList())
            {
                try
                {
                    foreach (var (kind, reader) in peer.Link.Receive())
                    {
                        // A town of a player's own takes devices as they come; a world server's town takes only
                        // those the server sends in, each to the home it names.
                        if (kind == Hello && peer.Player == null && !game.Dedicated) Let(peer, reader.ReadInt32(), null, reader.ReadString());
                        else if (kind == Admit && peer.Player == null && game.Dedicated)
                        {
                            var (version, home) = (reader.ReadInt32(), reader.ReadSByte());
                            Let(peer, version, home < 0 ? null : home, reader.ReadString());
                        }
                        else if (kind == Input && peer.Player != null) peer.Latch(ReadInput(reader, peer));
                        else continue;
                        // Only what means something counts as being heard from.
                        peer.Heard = Time.unscaledTime;
                    }
                }
                catch (Exception problem)
                {
                    // Anything a device sends that can't be read ends its visit, and only its visit.
                    Debug.Log($"Dropping a device that sent something unreadable: {problem.GetType().Name}: {problem.Message}");
                    peer.Link.Close();
                }
                if (Time.unscaledTime - peer.Heard > 0.5f) peer.Still();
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
            if (save.Length > 0 && JsonUtility.FromJson<CharacterSave>(save) is { } record) game.Load(player, record.Checked());
            peer.Link.Send(Welcome, writer => writer.Write((byte)player.Index));
            Debug.Log($"{player.Look.Name} joined from another device, in home {player.Index + 1}");
        }

        static Controls ReadInput(BinaryReader reader, Peer peer)
        {
            var input = new Controls
            {
                Move = new Vector2(reader.ReadSingle(), reader.ReadSingle()), Look = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                Swipe = new Vector2(reader.ReadSingle(), reader.ReadSingle()), Pointer = new Vector2(reader.ReadSingle(), reader.ReadSingle()),
                Throttle = reader.ReadSingle(), Wind = reader.ReadSingle(),
            };
            // A number that isn't one would spread through the physics to everybody.
            float Sane(float value, float reach) => float.IsFinite(value) ? Mathf.Clamp(value, -reach, reach) : throw new FormatException("input that isn't a number");
            Vector2 Both(Vector2 pair, float reach) => new(Sane(pair.x, reach), Sane(pair.y, reach));
            (input.Move, input.Look, input.Swipe, input.Pointer, input.Throttle) = (Both(input.Move, 1), Both(input.Look, 1), Both(input.Swipe, 4000), Both(input.Pointer, 20000), Sane(input.Throttle, 1));
            input.Wind = Mathf.Max(0, Sane(input.Wind, Player.MostWound));
            var held = reader.ReadUInt16();
            bool Bit(int place) => (held & 1 << place) != 0;
            (input.Jump, input.Descend, input.Interact, input.Map, input.Next, input.Previous) = (Bit(0), Bit(1), Bit(2), Bit(3), Bit(4), Bit(5));
            (input.UseLeft, input.UseRight, input.Inventory, input.Click, input.AltClick) = (Bit(6), Bit(7), Bit(8), Bit(9), Bit(10));
            if (Bit(11)) input.Aim = reader.Point() is var aim && float.IsFinite(aim.sqrMagnitude) ? aim : throw new FormatException("an aim that isn't a place");
            // A row's dial turns one step either way; anything more would walk off the end of its list.
            if (Bit(12)) input.RowTap = (Mathf.Max(0, (int)reader.ReadSByte()), Math.Sign(reader.ReadSByte()));
            peer.Device = (Device)Mathf.Clamp(reader.ReadByte(), 0, 2);
            input.Move = Vector2.ClampMagnitude(input.Move, 1);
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
                if (peer.Player == null || !peer.Link.Ready) continue;
                try
                {
                    peer.Link.Send(State, writer => Describe(writer, peer.Player));
                    // Not mid-shift: borrowed goods aren't theirs.
                    if (saving && peer.Player.Job == null) Farewell(peer);
                }
                catch (Exception problem)
                {
                    // One player whose state can't be told must not silence everyone after them.
                    Debug.LogWarning($"Dropping {peer.Player.Look.Name}: {problem.GetType().Name}: {problem.Message}");
                    peer.Link.Close();
                }
            }
        }

        /// Sends a player's device their character as it now stands: they keep the save.
        void Farewell(Peer peer)
        {
            var record = game.Record(peer.Player);
            if (record != peer.Saved) peer.Link.Send(Save, writer => writer.Write(peer.Saved = record));
        }

        void Broadcast(Sfx sound, Vector3 at, float volume, float reach)
        {
            foreach (var peer in peers)
                if (peer.Player != null && peer.Link.Ready && Vector3.Distance(peer.Player.transform.position, at) < reach)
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
            var scenery = game.Missions.Staged;
            writer.Write((byte)scenery.Count);
            foreach (var (kind, at, size) in scenery)
            {
                writer.Write((byte)kind);
                writer.Put(at);
                writer.Write(size);
            }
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
            if (connecting != null)
            {
                if (!connecting.IsCompleted) return;
                var reached = connecting;
                connecting = null;
                lastState = Time.unscaledTime;
                if (reached.IsFaulted) Debug.Log($"Couldn't reach the town to join: {reached.Exception.GetBaseException().Message}");
                else Begin(reached.Result.socket, reached.Result.secure);
            }
            // Until the first sight of the town, the wait is for being let in, which can take a while.
            var quiet = Time.unscaledTime - lastState > (welcomed ? Silence : Patience);
            if (link == null || !link.Alive || quiet)
            {
                // A sleeping world's link that lost its wake address names nothing that can be connected to.
                var unreached = door.host != null && extras.wake is not { Length: > 0 } ? "Couldn't reach that world. If it sleeps when empty, its link has to be pasted whole" : "Couldn't reach that game";
                game.Leave(failure ?? (link == null ? unreached : quiet ? "Lost touch with the game you were in" : "The game you were in has ended"));
                return;
            }
            try
            {
                BinaryReader newest = null;
                foreach (var (kind, reader) in link.Receive())
                {
                    if (kind == Welcome) mineHome = reader.ReadByte() is var home && home < game.Layout.Homes.Count ? home : throw new FormatException("a home that isn't there");
                    if (kind == Credential && In != null)
                    {
                        // Who we are in this world. A token comes when a code is spent, and is kept at once.
                        (In.worldId, In.name, In.playerId) = (Short(reader.ReadString(), 64), Short(reader.ReadString(), 48), Short(reader.ReadString(), 64));
                        var (role, token, mode) = (reader.ReadString(), reader.ReadString(), reader.ReadString());
                        // A spent code must not ride along on a later join.
                        game.InviteCode = "";
                        if (Worlds.Parse(Worlds.Expand(game.ServerAddress)) is { invite: { Length: > 0 } } typed && $"{typed.host}:{typed.port}" == In.address) game.ServerAddress = Worlds.Uninvited(game.ServerAddress);
                        if (token.Length > 0) In.token = token;
                        if (renamed != null) Worlds.Forget(renamed);
                        Worlds.Remember(In);
                        // Only a world that leaves characters with their players may write this device's save.
                        (Standing, keeps) = (role, mode == "bring");
                        Debug.Log($"In the world {In.name} as {role}");
                    }
                    if (kind == Wait && In != null)
                    {
                        // The server is there and the owner is being asked: this is not the silence that ends a join.
                        var (called, said) = (Short(reader.ReadString(), 48), Short(reader.ReadString(), 160));
                        // Written down only when it is news: a held device hears this every few seconds.
                        var news = In.name != called;
                        (In.name, Held, lastState) = (called, said, Time.unscaledTime);
                        if (news) Worlds.Remember(In);
                    }
                    // Each state is the whole picture, so when several arrive together only the newest is worth drawing.
                    if (kind == State) newest = reader;
                    if (kind == SoundMessage) Replay(reader);
                    if (kind == Save && Saves.On && keeps) Keep(reader.ReadString(), brought);
                    if (kind == Pending)
                    {
                        var before = Requests.Count;
                        Requests.Clear();
                        for (var left = Mathf.Min(reader.ReadInt32(), 50); left > 0; left--) Requests.Add((Short(reader.ReadString(), 64), Short(reader.ReadString(), 32)));
                        announce |= Requests.Count > before;
                    }
                    if (kind == RosterMessage)
                    {
                        // Nothing in it means this player no longer helps run the world.
                        var before = Board;
                        Board = reader.ReadString() is { Length: > 0 } text ? JsonUtility.FromJson<Roster>(text) : null;
                        if (before == null && Board != null) Debug.Log("This device helps run the world");
                        if (Board == null) Requests.Clear();
                        // The link to send a friend must be one for a world, or it isn't offered.
                        if (Board != null && Worlds.Parse(Worlds.Expand(Board.link ?? "")) == null) Board.link = "";
                        // So does a new name for the world, for those who help run it.
                        if (Board?.world is { Length: > 0 } called && In != null && In.name != called)
                        {
                            In.name = called;
                            Worlds.Remember(In);
                        }
                        // A promotion or demotion while playing shows here first.
                        Standing = Board?.members.Find(member => member.you)?.role ?? (Board == null && Standing is "owner" or "admin" ? "member" : Standing);
                    }
                    if (kind == Told)
                    {
                        reader.ReadBoolean();
                        Reply = Short(reader.ReadString(), 160);
                    }
                    if (kind == Refuse)
                    {
                        var reason = reader.ReadString();
                        // The server has forgotten this device: next time Game Center or a code must speak for it.
                        if (In != null && reason.StartsWith("This world doesn't know this device"))
                        {
                            // The same dead token may sit under another name for this server, and would be tried again from there.
                            foreach (var other in Worlds.All.Where(world => world.token == In.token && world.address != In.address).ToArray())
                            {
                                other.token = "";
                                Worlds.Remember(other);
                            }
                            In.token = "";
                            Worlds.Remember(In);
                        }
                        // A spent invite is dropped from the link, so the next try asks the owner instead of failing the same way.
                        if (In != null && reason is "That invite code is wrong, used up or out of date" or "That invite was withdrawn")
                        {
                            (game.ServerAddress, game.InviteCode) = (Worlds.Uninvited(game.ServerAddress), "");
                            if (GameCenter.Available) reason += ". Join again to ask the world's owner to let you in";
                        }
                        game.Leave(reason.Length > 200 ? reason[..200] : reason);
                        return;
                    }
                }
                if (newest != null)
                {
                    (lastState, welcomed, Held) = (Time.unscaledTime, true, null);
                    Pace.Mark();
                    Mirror(newest);
                }
            }
            catch (Exception problem)
            {
                Debug.Log($"Leaving a game that sent something unreadable: {problem.GetType().Name}: {problem.Message}");
                game.Leave("The game you were in sent something unreadable");
                return;
            }
            // The box on screen says who (Player.Asking); this draws the eye to it.
            if (announce && Mine != null && Requests.Count > 0) Sound.Play(Sfx.Ding);
            if (Mine != null) announce = false;
            if (Mine != null) SendInput();
        }

        /// Writes the character the host says is ours, but only under the name this device brought: a host
        /// must not be able to choose which file it overwrites.
        void Keep(string record, string own)
        {
            var save = JsonUtility.FromJson<CharacterSave>(record);
            if (string.IsNullOrEmpty(save?.Id) || save.Id != own || save.Look == null || save.Version > CharacterSave.Current) return;
            // The character as it was before this visit is set aside once, in case the host's idea of it is wrong.
            if (!backedUp) Saves.Backup(own);
            backedUp = true;
            save.Played = DateTime.UtcNow.Ticks;
            Saves.Write(save.Checked());
        }

        bool backedUp;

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
            // Only the sound of a toy is sent: what it looked like is made here, from where and who it came from.
            if (sound == Sfx.Splat) Effect.Splash(game.Layout.Moving, at);
            if (sound == Sfx.Zap) game.Players.OrderBy(player => Vector3.Distance(player.transform.position, at)).FirstOrDefault()?.Flash();
        }

        void SendInput()
        {
            var pad = Gamepad.all.Count > 0 ? Gamepad.all[0] : null;
            Mine.Pad = pad;
            if (Mine != null) (TouchPad.Modal, TouchPad.Mapping, TouchPad.Reeling, TouchPad.Driving, TouchPad.Mini) = (Mine.Panel != null, Mine.MapOpen, Mine.Reeling, Mine.Riding, Mine.MapOpen ? default : Mine.MapFrame);
            var input = Controls.Read(pad, true, Mine.Winding);
            Mine.Notice();
            if (Mine.TapsPrompt(input)) input.Interact = true;
            // The menu is this device's own: while it is open nothing goes to the host.
            if (!game.MouseHeld) input = Mine.Pressing(input);
            // The same rule as at home: the menu's button puts its own panel away, and the map's does too and
            // still reaches the host, who keeps the map.
            var free = Mine.Panel is not { Stays: true } && !Mine.Typing;
            if (input.Menu && !Mine.Local) Mine.Open(Panels.Network(game, Mine));
            else if ((input.Menu || input.Map) && Mine.Local && free) Mine.Open(null);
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
            // The box that says someone wants to join is its own way to the answer.
            if (Mine.Panel == null && (TouchPad.Tap ?? (input.Click && !game.MouseHeld ? input.Pointer : (Vector2?)null)) is { } touched && Mine.OverAsking(touched)) Mine.Open(Panels.Network(game, Mine));

            link.Send(Input, writer =>
            {
                // A pointer that is nowhere reads as not a number, which the host would rightly refuse.
                foreach (var value in new[] { input.Move.x, input.Move.y, input.Look.x, input.Look.y, input.Swipe.x, input.Swipe.y, input.Pointer.x, input.Pointer.y, input.Throttle, input.Wind })
                    writer.Write(float.IsFinite(value) ? value : 0);
                var held = new[]
                {
                    input.Jump, input.Descend, input.Interact, input.Map, input.Next, input.Previous, input.UseLeft, input.UseRight,
                    input.Inventory, input.Click, input.AltClick, input.Aim != null, input.RowTap != null,
                };
                writer.Write((ushort)held.Select((on, place) => on ? 1 << place : 0).Sum());
                if (input.Aim is { } aim) writer.Put(float.IsFinite(aim.sqrMagnitude) ? aim : Vector3.zero);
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
            var scenery = new List<(SceneryKind, Vector3, float)>();
            var pieces = reader.ReadByte();
            if (pieces > Missions.MostScenery) throw new FormatException("too much scenery in a town");
            for (; pieces > 0; pieces--)
            {
                var (kind, at, size) = ((SceneryKind)reader.ReadByte(), reader.Point(), reader.ReadSingle());
                if (!Enum.IsDefined(typeof(SceneryKind), kind) || !float.IsFinite(at.sqrMagnitude) || !float.IsFinite(size)) throw new FormatException("scenery that can't be");
                scenery.Add((kind, at, Mathf.Clamp(size, 0, 30)));
            }
            game.Missions.Show(scenery);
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
            // More than a town could hold is a host trying to bury this device.
            int Count() => reader.ReadUInt16() is var count && count <= 4000 ? count : throw new FormatException("too much in a town");
            for (var left = Count(); left > 0; left--)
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
            for (var left = Count(); left > 0; left--)
            {
                var id = reader.ReadInt32();
                var seat = reader.ReadByte();
                present.Add(id);
                if (!people.TryGetValue(id, out var character) || character == null) people[id] = character = game.AddGhost(seat - 1);
                character.Mirror(reader, ride => vehicles.GetValueOrDefault(ride));
                if (seat - 1 == mineHome && Mine == null && character is Player own) Claim(own);
            }
            foreach (var gone in people.Keys.Where(id => !present.Contains(id)).ToList())
            {
                if (people[gone] != null) game.Forget(people[gone]);
                people.Remove(gone);
            }
            if (Mine == null) return;
            Mine.MirrorHud(reader, game);
            // Anything left over means the two ends disagree about what a town's state is.
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new FormatException("more in a state than this build reads");
        }

        void Claim(Player player)
        {
            Mine = player;
            player.Appear(true);
            player.Listen();
        }
    }
}
