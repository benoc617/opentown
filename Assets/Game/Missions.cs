using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// One thing to do on the way through a mission: what to tell the player, where to send them, and how to
    /// know it is done.
    public class Step
    {
        public string Text;
        public Vector3? Marker;
        public Func<Player, bool> Done;
        /// Run once as the step begins, to hand something over or set the scene.
        public Action<Player> Begin;
        /// Where the marker should be now, for a step whose goal moves or is one of several.
        public Func<Player, Vector3?> Follow;
        /// Why the mission has just been lost, or null while it hasn't.
        public Func<Player, string> Failed;
        /// What this step adds to the reward at the end, or takes off it.
        public Func<Player, int> Adjust;
        /// Run if the mission is lost or given up during this step, to take back what only it had a use for.
        public Action<Player> Cancel;
        /// What the hand buttons do for this player while riding, or null if this step has no use for them.
        public Func<Player, Action> Release;
    }

    /// A mission as written: a name, what it pays, and the steps, made afresh each time it is taken on.
    public class Mission
    {
        public string Id, Title, Pitch;
        /// Who hands it out: the notice board, or someone met along the way.
        public string Giver = "board";
        /// The mission that must be finished first, or null if this one is open from the start.
        public string Needs;
        public int Reward;
        /// Seconds allowed from start to finish, or zero for no limit.
        public float Limit;
        public Func<Game, Player, List<Step>> Steps;
        /// Why this player can't take it on just now, or null if they can.
        public Func<Player, string> Refuse;
    }

    /// The town's missions, taken from the notice board in the park. One at a time for each player, each
    /// unlocked by finishing the one before; what has been finished is saved with the character.
    public class Missions : MonoBehaviour
    {
        const float Arrive = 6;

        class Run
        {
            public Mission Mission;
            public List<Step> Steps;
            public int At = -1;
            public float EndsAt, GuidedAt;
            /// Whatever was brought in for this mission and should go when it ends.
            public readonly List<UnityEngine.Object> Props = new();
        }

        public Vector3 Board { get; private set; }
        public List<Mission> All { get; private set; }

        Game game;
        readonly Dictionary<Player, Run> runs = new();

        public static Missions Create(Game game, Transform town)
        {
            var missions = game.gameObject.AddComponent<Missions>();
            (missions.game, missions.Board) = (game, Town.ParkCenter + new Vector3(-18, 0, -20));
            missions.All = missions.Write();

            foreach (var at in game.Layout.Boards.Prepend(missions.Board)) missions.Post(town, at);
            game.Layout.Landmarks.Add(missions.Board);
            return missions;
        }

        /// Stands a notice board at a place: two posts, a panel and a few pinned notices.
        void Post(Transform town, Vector3 place)
        {
            Color wood = new(0.5f, 0.36f, 0.22f), cork = new(0.75f, 0.6f, 0.4f);
            var at = place + Vector3.back * 1.2f;
            foreach (var x in new[] { -1.3f, 1.3f }) Build.Part(town, PrimitiveType.Cube, at + new Vector3(x, 1.2f, 0), new Vector3(0.14f, 2.4f, 0.14f), wood, solid: true);
            Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 1.6f, new Vector3(2.6f, 1.4f, 0.1f), cork, solid: true);
            Build.Part(town, PrimitiveType.Cube, at + Vector3.up * 2.4f, new Vector3(3, 0.14f, 0.5f), wood);
            for (var note = 0; note < 5; note++)
                Build.Part(town, PrimitiveType.Cube, at + new Vector3(-0.9f + note * 0.45f, 1.5f + note % 2 * 0.3f, 0.06f), new Vector3(0.34f, 0.42f, 0.02f), Color.HSVToRGB(note * 0.19f, 0.25f, 1));
            game.Layout.Spots.Add(new Spot { Position = place, Label = _ => "Notice board", Use = player => player.Open(Notices(player)) });
            game.Layout.Icons.Add((place, MapIcon.Board, MapView.IconColor(MapIcon.Board)));
        }

        public Mission Current(Player player) => runs.TryGetValue(player, out var run) ? run.Mission : null;


        /// A mission is open once the one it needs is done: for the board's, that is the tutorial.
        public bool Unlocked(Player player, Mission mission)
        {
            return mission.Needs == null || player.Finished.Contains(mission.Needs);
        }

        public void Take(Player player, Mission mission)
        {
            if (runs.ContainsKey(player) || !Unlocked(player, mission)) return;
            if (mission.Refuse?.Invoke(player) is { } reason)
            {
                player.Say(reason);
                return;
            }
            var run = runs[player] = new Run { Mission = mission, EndsAt = mission.Limit > 0 ? Time.time + mission.Limit : 0 };
            run.Steps = mission.Steps(game, player);
            player.Say($"Mission: {mission.Title}");
            Advance(player, run);
        }

        public void Abandon(Player player)
        {
            if (runs.ContainsKey(player)) End(player, "Mission abandoned");
        }

        /// Keeps something for as long as this player's mission lasts, and returns it.
        public T Lend<T>(Player player, T prop) where T : UnityEngine.Object
        {
            runs[player].Props.Add(prop);
            return prop;
        }

        void Advance(Player player, Run run)
        {
            if (++run.At >= run.Steps.Count)
            {
                var pay = Mathf.Max(0, run.Mission.Reward + run.Steps.Sum(step => step.Adjust?.Invoke(player) ?? 0));
                player.Earn(pay);
                if (!player.Finished.Contains(run.Mission.Id)) player.Finished.Add(run.Mission.Id);
                End(player, $"Mission complete: ${pay}");
                Sound.Play(Sfx.Ding, player.transform.position);
                return;
            }
            var step = run.Steps[run.At];
            step.Begin?.Invoke(player);
            if (step.Marker is { } marker) player.Guide(marker);
        }

        void End(Player player, string news)
        {
            var run = runs[player];
            runs.Remove(player);
            foreach (var prop in run.Props.Where(prop => prop != null))
            {
                // Someone brought in to wait goes on their way; a vehicle that was lent is taken back unless it is in use.
                // Anyone up on a roof would walk off the edge, so they stay put a while and then are gone.
                if (prop is Npc guest && guest.transform.position.y > 2) StartCoroutine(SeeOff(guest));
                else if (prop is Npc walker) (walker.Waiting, _) = (false, Stroll(walker));
                else if (prop is Vehicle lent && lent.Driver == null) game.Forget(lent);
                else if (prop is GameObject scenery) Destroy(scenery);
            }
            if (player == null) return;
            if (run.At < run.Steps.Count) run.Steps[run.At].Cancel?.Invoke(player);
            player.Dismiss(this);
            player.Say(news);
        }

        IEnumerator SeeOff(Npc guest)
        {
            yield return new WaitForSeconds(game.VanishAfter);
            if (guest != null) game.Retire(guest);
        }

        void Update()
        {
            if (game.IsClient) return;
            foreach (var (player, run) in runs.ToList())
            {
                if (player == null)
                {
                    End(player, null);
                    continue;
                }
                var left = run.EndsAt - Time.time;
                if (run.EndsAt > 0 && left <= 0)
                {
                    End(player, "Out of time: mission failed");
                    continue;
                }
                var step = run.Steps[run.At];
                if (step.Failed?.Invoke(player) is { } why)
                {
                    End(player, $"Mission failed: {why}");
                    continue;
                }
                if (step.Follow != null && Time.time > run.GuidedAt && step.Follow(player) is { } goal)
                {
                    run.GuidedAt = Time.time + 2;
                    player.Guide(goal);
                }
                // A fare, shift or round the player takes on meanwhile is shown in its place.
                player.Instruct(this, run.Mission.Title, step.Text, "To quit this mission, go back to a notice board.", $"step {run.At + 1} of {run.Steps.Count}", run.EndsAt, yields: true);
                if (step.Done(player))
                {
                    Sound.Play(Sfx.Coins, player.transform.position);
                    Advance(player, run);
                }
            }
        }

        /// The notice board's list: what is on offer, what is done, and a way out of the one in hand.
        public Panel Notices(Player player, string giver = "board", string title = "Notice board") => new()
        {
            Title = title,
            Rows = () =>
            {
                var rows = All.Where(mission => mission.Giver == giver).Select(mission => new Row
                {
                    Label = mission.Title,
                    Value = Current(player) == mission ? "in hand" : player.Finished.Contains(mission.Id) ? $"done    ${mission.Reward}" : Unlocked(player, mission) ? $"${mission.Reward}" : "locked",
                    Hint = Unlocked(player, mission) ? mission.Pitch : $"Finish {All.Find(first => first.Id == mission.Needs)?.Title} first",
                    Pick = () =>
                    {
                        if (Current(player) != null || !Unlocked(player, mission)) return;
                        Take(player, mission);
                        player.Open(null);
                    },
                }).ToList();
                if (Current(player) != null) rows.Add(new Row { Label = "Quit the mission in hand", Pick = () => Abandon(player) });
                rows.Add(new Row { Label = "Close", Pick = () => player.Open(null) });
                return rows;
            },
        };

        static bool Stroll(Npc guest)
        {
            guest.Run(1.8f);
            return true;
        }

        readonly List<(Vector3 at, float when)> splashes = new();

        /// Told of every water balloon that bursts, for the missions that are about soaking something.
        public void Splash(Vector3 at)
        {
            if (splashes.Count > 40) splashes.RemoveAt(0);
            splashes.Add((at, Time.time));
        }

        public bool Soaked(Vector3 place, float since) => splashes.Any(splash => splash.when >= since && Vector3.Distance(Vector3.ProjectOnPlane(splash.at - place, Vector3.up), Vector3.zero) < 4);

        readonly List<Scenery> staged = new(), shown = new();

        /// What a mission has put in the town, for the devices that only watch it.
        public List<(SceneryKind kind, Vector3 at, float size)> Staged =>
            staged.Where(piece => piece != null).Take(MostScenery).Select(piece => (piece.Kind, piece.transform.position, piece.Size)).ToList();
        public const int MostScenery = 32;

        Scenery Stage(SceneryKind kind, Vector3 at, float size = 0)
        {
            var piece = Scenery.Make(game.Layout.Moving, kind, at, size);
            staged.RemoveAll(gone => gone == null);
            staged.Add(piece);
            return piece;
        }

        /// Sets a bin alight at a place. Whoever lit it puts it out by destroying it.
        public GameObject Light(Vector3 at) => Stage(SceneryKind.Fire, at).gameObject;

        /// Marks a circle on the ground to drop something into.
        public GameObject Zone(Vector3 at, float radius) => Stage(SceneryKind.Zone, at, radius).gameObject;

        /// Lets a parcel go, to fall from here at this speed; `landed` is told where it came down.
        public GameObject Parcel(Vector3 at, Vector3 velocity, Action<Vector3> landed)
        {
            var piece = Stage(SceneryKind.Parcel, at);
            piece.gameObject.AddComponent<Fall>().Begin(velocity, landed);
            return piece.gameObject;
        }

        /// On a joined device: stands up what the host describes and takes away the rest. Pieces of a kind are
        /// matched in order, so one that has moved is carried on rather than made again.
        public void Show(List<(SceneryKind kind, Vector3 at, float size)> told)
        {
            var spare = shown.Where(piece => piece != null).ToList();
            shown.Clear();
            foreach (var (kind, at, size) in told)
            {
                var piece = spare.Find(old => old.Kind == kind && old.Size == size);
                if (piece == null) piece = Scenery.Make(game.Layout.Moving, kind, at, size);
                else spare.Remove(piece);
                piece.Head(at);
                shown.Add(piece);
            }
            foreach (var gone in spare) Destroy(gone.gameObject);
        }

        /// Whether a balloon in the air has met a fire. It bursts there rather than sailing over it.
        public bool Ablaze(Vector3 at) => staged.Any(fire => fire != null && fire.Kind == SceneryKind.Fire && at.y - fire.transform.position.y < 4 && Vector3.ProjectOnPlane(at - fire.transform.position, Vector3.up).magnitude < 1.5f);

        /// What a rider's hand buttons do in the mission in hand, or null if it has no use for them.
        public Action Release(Player player) => runs.TryGetValue(player, out var run) ? run.Steps[run.At].Release?.Invoke(player) : null;

        static bool Near(Player player, Vector3 place, float within = Arrive) => Vector3.Distance(player.transform.position, place) < within;

        static Step Visit(string text, Vector3 place) => new() { Text = text, Marker = place, Done = player => !player.Riding && Near(player, place) };

        List<Mission> Write()
        {
            var layout = game.Layout;
            var board = Board;
            var written = new List<Mission>
            {
                new()
                {
                    Id = "bearings", Title = "Walking around: tutorial", Reward = 100, Pitch = "A walk round the places worth knowing. Your map shows the way to each.",
                    Steps = (_, _) => new List<Step>
                    {
                        Visit("Go to the vehicle store. Everything with wheels, and a helicopter, is sold here.", layout.Store),
                        Visit("Go to the toy shop for a foam bat, a zapper or water balloons.", layout.ToyCounter),
                        Visit("Go to the auto shop. It mends and tunes anything you own.", layout.AutoShop.Bay),
                        Visit("Go to the fish market, which sells a fishing pole and buys what you catch.", layout.FishMarket.SellSpot),
                        Visit("Come back to the notice board.", board),
                    },
                },
                new()
                {
                    Id = "fishing", Title = "Gone fishing", Reward = 150, Pitch = "The fish market wants three fish of any kind. A pole is lent if you have none.",
                    Steps = (_, starter) =>
                    {
                        var before = FishMarket.Haul(starter).count;
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Catch three fish. Cast into a bright patch of water with the pole in hand, pull on the bite, then wind it in.", Marker = layout.Sea.Areas[2].Center,
                                Begin = player =>
                                {
                                    if (!player.Pack.Has(Item.FishingPole)) player.Pack.Receive(Item.FishingPole);
                                },
                                Done = player => FishMarket.Haul(player).count >= before + 3,
                            },
                            new() { Text = "Sell your catch at the fish market.", Marker = layout.FishMarket.SellSpot, Done = player => Near(player, layout.FishMarket.SellSpot) && FishMarket.Haul(player).count == 0 },
                        };
                    },
                },
                new()
                {
                    Id = "pilot", Title = "River pilot", Reward = 250, Pitch = "Take a boat the length of the river, under all three bridges, and tie up at the north dock.",
                    Steps = (_, _) =>
                    {
                        Vector3 Pier(float z) => new(West.RiverEast - 6, OpenTown.Dock.Height, z);
                        return new List<Step>
                        {
                            new() { Text = "Board the rowboat at the southern river dock.", Marker = Pier(Water.RiverDocks[0]), Done = player => player.Vehicle is { Floats: true } },
                            new()
                            {
                                Text = "Head north under the three bridges. Keep clear of the pier in the middle of each.", Marker = Pier(Water.RiverDocks[^1]),
                                Done = player => player.Vehicle is { Floats: true } && player.transform.position.z > West.Bridges[^1] + 20,
                            },
                            new() { Text = "Tie up and step ashore at the north dock.", Marker = Pier(Water.RiverDocks[^1]), Done = player => !player.Riding && Near(player, Pier(Water.RiverDocks[^1]), 12) },
                        };
                    },
                },
                new()
                {
                    Id = "waterfight", Title = "Water fight", Reward = 300, Pitch = "Three challengers are waiting in the park. Soak every one of them. Balloons are provided.",
                    Refuse = player => player.Pack.Packed + 6 > Inventory.Capacity ? "Make room in your backpack for six balloons first" : null,
                    Steps = (town, starter) =>
                    {
                        var rivals = new List<Npc>();
                        // They dry off and heal, so a soaking is remembered.
                        var soaked = new HashSet<Npc>();
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Soak all three challengers in the park with water balloons. The balloon in your hand is thrown with that hand's button.", Marker = Town.ParkCenter,
                                Begin = player =>
                                {
                                    player.Pack.Add(Item.Balloon, 6);
                                    if (player.Pack.HandFree) player.Pack.Take(Item.Balloon);
                                    for (var rival = 0; rival < 3; rival++)
                                    {
                                        var challenger = Lend(player, town.Summon(town.Layout.Roads.NearestWalk(Town.ParkCenter), 300 + rival * 7, waiting: true));
                                        challenger.Teleport(Town.ParkCenter + Quaternion.Euler(0, rival * 120 + 40, 0) * Vector3.forward * 13, rival * 120 + 220);
                                        rivals.Add(challenger);
                                    }
                                },
                                Done = _ =>
                                {
                                    soaked.UnionWith(rivals.Where(rival => rival != null && rival.Health < Character.MaxHealth));
                                    return rivals.All(rival => rival == null || soaked.Contains(rival));
                                },
                            },
                        };
                    },
                },
                new()
                {
                    Id = "busroute", Title = "The number 9", Reward = 400, Limit = 210, Pitch = "The bus driver is off sick. Run the route: four stops, three and a half minutes.",
                    Steps = (town, starter) =>
                    {
                        Vehicle bus = null;
                        Step Stop(string name, Vector3 at) => new()
                        {
                            Text = $"Drive to the {name} stop and come to a halt.", Marker = at,
                            Done = player => player.Vehicle == bus && Mathf.Abs(bus.Speed) < 1 && Near(player, at, 10),
                        };
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Board the bus waiting by the vehicle store.", Marker = layout.Store + new Vector3(0, 0, 16),
                                Begin = player => bus = Lend(player, Vehicle.Spawn(town, VehicleKind.Bus, layout.Store + new Vector3(0, 0, 16), 90)),
                                Done = player => player.Vehicle == bus,
                            },
                            Stop("park", new Vector3(-30, 0, -2.5f)),
                            Stop("market", new Vector3(57.5f, 0, 30)),
                            Stop("north", new Vector3(0, 0, 117.5f)),
                            Stop("homes", new Vector3(-117.5f, 0, -30)),
                        };
                    },
                },
            };
            written.AddRange(More());
            written.AddRange(game.Layout.Heist.Write());
            // Everything on the board opens once the tutorial is done; the Chief's missions keep their own order.
            foreach (var mission in written.Skip(1).Where(mission => mission.Giver == "board")) mission.Needs = written[0].Id;
            return written;
        }

        public const float DropRadius = 8;
        public const int Parcels = 7;

        /// The second run of board missions, which lean on the subway, the roofs, the three waters and the traffic.
        List<Mission> More()
        {
            var layout = game.Layout;
            var roads = layout.Roads;
            Vector3 Kerb(Vector3 near) => roads.Walk[roads.NearestWalk(near)].At;
            // The near-side lane of the road beside a place, and the heading traffic has there.
            (Vector3 at, float heading) Parking(Vector3 near)
            {
                var (road, a, b) = roads.NearestRoad(near);
                var aside = Vector3.ProjectOnPlane(near - road, Vector3.up).normalized;
                return (road + aside * roads.LaneOn(a, b), Quaternion.LookRotation(Vector3.Cross(aside, Vector3.up)).eulerAngles.y);
            }
            static void Balloons(Player player, int count)
            {
                player.Pack.Add(Item.Balloon, count);
                if (player.Pack.HandFree) player.Pack.Take(Item.Balloon);
            }
            static string RoomFor(Player player, int count, string what) => player.Pack.Packed + count > Inventory.Capacity ? $"Make room in your backpack for {what} first" : null;

            return new List<Mission>
            {
                new()
                {
                    Id = "lostfound", Title = "Lost and found", Reward = 400, Pitch = "A traveller left a suitcase somewhere on the subway. Find it and take it back to them.",
                    Refuse = player => player.Pack.HasRoom ? null : "Free a hand for the suitcase first",
                    Steps = (town, _) =>
                    {
                        var stations = layout.Subway.Stations;
                        var door = Kerb(layout.Cafe.StartSpot);
                        Npc owner = null;
                        return new List<Step>
                        {
                            Visit($"Look for the suitcase at {stations[0].name} station.", stations[0].at),
                            Visit($"Not here. Try {stations[^1].name} station: a ride is ${Subway.Fare}.", stations[^1].at),
                            Visit($"Not here either. Try {stations[1].name} station.", stations[1].at),
                            new()
                            {
                                Text = "There it is. Carry the suitcase to its owner, waiting outside the café.", Marker = door,
                                Begin = player =>
                                {
                                    player.Pack.Receive(Item.Suitcase);
                                    owner = Lend(player, town.Summon(roads.NearestWalk(door), 411, waiting: true));
                                },
                                Done = player => owner != null && !player.Riding && Near(player, owner.transform.position, 4) && player.Pack.Spend(Item.Suitcase),
                                Cancel = player => player.Pack.Spend(Item.Suitcase),
                            },
                        };
                    },
                },
                new()
                {
                    Id = "catering", Title = "Special delivery", Reward = 700, Limit = 240, Pitch = "A party on a roof has ordered three pizzas. Get them up there before they go cold.",
                    Refuse = player => RoomFor(player, 3, "three pizzas"),
                    Steps = (town, _) =>
                    {
                        var diner = layout.Diner.StartSpot;
                        var tower = layout.Towers.OrderBy(place => Vector3.Distance(place.Center, diner)).Skip(1).First();
                        var guests = new List<Npc>();
                        return new List<Step>
                        {
                            Visit("Collect the three pizzas from the diner.", diner),
                            new()
                            {
                                Text = "Take the pizzas up to the roof of the tower marked (the stairs go all the way) and hand one to each guest by walking up to them.", Marker = tower.Center,
                                Begin = player =>
                                {
                                    player.Pack.Add(Item.Pizza, 3);
                                    for (var guest = 0; guest < 3; guest++)
                                    {
                                        var hungry = Lend(player, town.Summon(roads.NearestWalk(tower.Center), 520 + guest * 9, waiting: true));
                                        hungry.Teleport(tower.Center + new Vector3(-5 + guest * 5, tower.RoofHeight + 0.2f, 6), 180);
                                        guests.Add(hungry);
                                    }
                                },
                                Done = player =>
                                {
                                    guests.RemoveAll(guest => guest == null || (Near(player, guest.transform.position, 3) && player.Pack.Spend(Item.Pizza)));
                                    return guests.Count == 0;
                                },
                                // One for each guest still hungry, leaving any that belong to a delivery round.
                                Cancel = player => guests.ForEach(_ => player.Pack.Spend(Item.Pizza)),
                            },
                        };
                    },
                },
                new()
                {
                    Id = "dodger", Title = "Fare dodger", Reward = 600, Pitch = "A fare has run off from the taxi rank without paying. Catch them up and zap them. A zapper is lent if you have none.",
                    Refuse = player => player.Pack.Has(Item.Zapper) || player.Pack.HasRoom ? null : "Free a hand for the zapper first",
                    Steps = (town, _) =>
                    {
                        Npc dodger = null;
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Chase the fare dodger and zap them, or catch them with a foam bat. They run: a bicycle helps.", Marker = layout.TaxiRank,
                                Begin = player =>
                                {
                                    if (!player.Pack.Has(Item.Zapper)) player.Pack.Receive(Item.Zapper);
                                    dodger = Lend(player, town.Summon(roads.NearestWalk(layout.TaxiRank), 613, waiting: false));
                                    dodger.Run(5);
                                },
                                Follow = _ => dodger == null ? null : dodger.transform.position,
                                Done = _ => dodger == null || dodger.Health < Character.MaxHealth,
                            },
                        };
                    },
                },
                new()
                {
                    Id = "carwash", Title = "Car wash", Reward = 500, Limit = 240, Pitch = "Five filthy cars are parked round Central Square. Wash each with a water balloon before their owners come back.",
                    Refuse = player => RoomFor(player, 8, "eight balloons"),
                    Steps = (town, _) =>
                    {
                        var mud = new Color(0.36f, 0.29f, 0.2f);
                        var square = layout.Subway.Stations[0].at;
                        var lots = layout.Parking.OrderBy(lot => Vector3.Distance(lot.Center, square)).ToList();
                        var cars = new List<Vehicle>();
                        var since = 0f;
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Burst a water balloon on each of the five muddy cars in the parking lots. Throw from a few steps away, facing the car.", Marker = lots[0].Center,
                                Begin = player =>
                                {
                                    since = Time.time;
                                    Balloons(player, 8);
                                    // A free bay in each of the five nearest lots that still have one.
                                    foreach (var bay in lots.SelectMany(lot => lot.Bays.Where(town.Free).Take(1)).Take(5).ToList())
                                        cars.Add(Lend(player, Vehicle.Spawn(town, VehicleKind.Car, bay.At, bay.Heading, mud)));
                                },
                                Follow = player => cars.Where(car => car != null).OrderBy(car => Vector3.Distance(car.transform.position, player.transform.position)).FirstOrDefault()?.transform.position,
                                Done = _ =>
                                {
                                    foreach (var washed in cars.Where(car => car != null && Soaked(car.transform.position, since)).ToList())
                                    {
                                        washed.Repaint(0);
                                        cars.Remove(washed);
                                    }
                                    return cars.Count == 0;
                                },
                            },
                        };
                    },
                },
                new()
                {
                    Id = "bigcatch", Title = "The big catch", Reward = 1000, Pitch = "The fish market wants the prize fish of all three waters: a tuna, a pike and a catfish. They don't bite often.",
                    Steps = (_, _) =>
                    {
                        var market = layout.FishMarket.SellSpot;
                        var prizes = new[] { (Item.Tuna, 0), (Item.Pike, 1), (Item.Catfish, 2) };
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Catch a tuna from the sea shore, a pike from a river dock and a catfish from the lake, in any order, then bring all three to the fish market. Most of what bites will be something else. The market won't buy these three from you until you have them all.",
                                Marker = market,
                                Begin = player =>
                                {
                                    if (!player.Pack.Has(Item.FishingPole)) player.Pack.Receive(Item.FishingPole);
                                    foreach (var (prize, _) in prizes) player.Reserved.Add(prize);
                                },
                                Cancel = player => player.Reserved.Clear(),
                                // The marker leads to the nearest water still owing its prize, and then to the market.
                                Follow = player => prizes.Where(prize => !player.Pack.Has(prize.Item1))
                                    .Select(prize => layout.Sea.Areas.Where(area => area.Water == prize.Item2).OrderBy(area => Vector3.Distance(area.Center, player.transform.position)).First().Center)
                                    .OrderBy(water => Vector3.Distance(water, player.transform.position)).Cast<Vector3?>().FirstOrDefault() ?? market,
                                Done = player =>
                                {
                                    if (player.Riding || !Near(player, market) || !prizes.All(prize => player.Pack.Has(prize.Item1))) return false;
                                    foreach (var (prize, _) in prizes) player.Pack.Spend(prize);
                                    player.Reserved.Clear();
                                    return true;
                                },
                            },
                        };
                    },
                },
                new()
                {
                    Id = "firedrill", Title = "Fire drill", Reward = 800, Limit = 300, Pitch = "The fire station is a driver short. Take the engine to three bins on fire and put each out with water balloons.",
                    Refuse = player => RoomFor(player, 9, "nine balloons"),
                    Steps = (town, _) =>
                    {
                        var station = layout.District.Map.buildings.First(building => building.name != null && building.name.Contains("Fire Station"));
                        var (bay, facing) = Parking(new Vector3(station.x, 0, station.z));
                        Vehicle engine = null;
                        var since = 0f;
                        Step Fire(string where, Vector3 near)
                        {
                            var at = Kerb(near);
                            GameObject blaze = null;
                            return new Step
                            {
                                Text = $"Drive the engine to the fire {where}, get out and burst water balloons on it.", Marker = at,
                                Begin = player =>
                                {
                                    since = Time.time;
                                    blaze = Lend(player, Light(at));
                                },
                                Failed = _ => engine != null && !engine.Operable ? "the engine is wrecked" : null,
                                Done = _ =>
                                {
                                    // Balloons burst with the engine away don't count once it arrives.
                                    if (engine == null || Vector3.Distance(engine.transform.position, at) > 30) since = Time.time;
                                    else if (Soaked(at, since))
                                    {
                                        Destroy(blaze);
                                        return true;
                                    }
                                    return false;
                                },
                            };
                        }
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Board the fire engine waiting outside the Lafayette Square fire station.", Marker = bay,
                                Begin = player =>
                                {
                                    Balloons(player, 9);
                                    engine = Lend(player, Vehicle.Spawn(town, VehicleKind.Truck, bay, facing, new Color(0.8f, 0.08f, 0.06f)));
                                },
                                Done = player => player.Vehicle == engine,
                            },
                            Fire("by the fish market", layout.FishMarket.SellSpot), Fire("by the vehicle store", layout.Store), Fire("by the park", Town.ParkCenter + new Vector3(0, 0, 40)),
                        };
                    },
                },
                new()
                {
                    Id = "rooftops", Title = "Roof to roof", Reward = 900, Pitch = "A window cleaner needs their bucket taken round three roofs. A helicopter is lent: set it down on each roof in turn.",
                    Steps = (town, _) =>
                    {
                        var pad = Town.ParkCenter + new Vector3(12, 0, -16);
                        Vehicle chopper = null;
                        bool Landed(Player player, Vector3 at) => player.Vehicle == chopper && !chopper.Airborne && Mathf.Abs(chopper.Speed) < 1 && Vector3.Distance(chopper.transform.position, at) < 9;
                        Step Roof(string which, Tower tower) => new()
                        {
                            Text = $"Fly to the {which} roof marked and set the helicopter down on it.", Marker = tower.Center,
                            Failed = _ => chopper != null && !chopper.Operable ? "the helicopter is wrecked" : null,
                            Done = player => Landed(player, tower.Center + Vector3.up * tower.RoofHeight),
                        };
                        var towers = layout.Towers.OrderBy(tower => Vector3.Distance(tower.Center, pad)).ToList();
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Board the helicopter waiting in the park.", Marker = pad,
                                Begin = player => chopper = Lend(player, Vehicle.Spawn(town, VehicleKind.Helicopter, pad, 0)),
                                Done = player => player.Vehicle == chopper,
                            },
                            Roof("first", towers[0]), Roof("second", towers[towers.Count / 2]), Roof("third", towers[^1]),
                            new()
                            {
                                Text = "Bring the helicopter back to the park and land.", Marker = pad,
                                Failed = _ => chopper != null && !chopper.Operable ? "the helicopter is wrecked" : null,
                                Done = player => Landed(player, pad),
                            },
                        };
                    },
                },
                new()
                {
                    Id = "airmail", Title = "Air mail", Reward = 1200, Limit = 360, Pitch = "Some parcels won't go through any door. Collect seven from a roof and drop one on each of five marks from a helicopter.",
                    Refuse = player => RoomFor(player, Parcels, "seven parcels"),
                    Steps = (town, _) =>
                    {
                        var pad = Town.ParkCenter + new Vector3(12, 0, -16);
                        var tower = layout.Towers.OrderBy(place => Vector3.Distance(place.Center, pad)).First();
                        var roof = tower.Center + Vector3.up * tower.RoofHeight;
                        var sennott = layout.District.Map.parks.First(park => park.name == "Sennott Park");
                        Vehicle chopper = null;
                        // Parcels still to drop, and whether one is on its way down.
                        var (left, falling) = (0, false);
                        string Wrecked(Player _) => chopper != null && !chopper.Operable ? "the helicopter is wrecked" : null;

                        Step Drop(string where, Vector3 at, bool last = false)
                        {
                            GameObject zone = null;
                            var made = false;
                            var step = new Step { Marker = at, Follow = _ => at };
                            // Worded afresh, as the player may change what they are playing with.
                            string Words(Player player) => $"Fly over the circle {where} and drop a parcel into it: {player.Says("Q or R", "LT or RT (the stick flies you)", "Left or Right")}. It keeps your speed as it falls.";
                            void Landed(Player player, Vector3 spot)
                            {
                                falling = false;
                                if (Vector3.ProjectOnPlane(spot - at, Vector3.up).magnitude <= DropRadius) made = true;
                                else player.Say($"Missed! {left} {(left == 1 ? "parcel" : "parcels")} left");
                            }
                            step.Begin = player => (zone, step.Text) = (Lend(player, Zone(at, DropRadius)), Words(player));
                            step.Release = player => player.Vehicle != chopper ? null : () =>
                            {
                                if (falling) return;
                                if (!chopper.Airborne) player.Say("Take off before dropping a parcel");
                                else if (left > 0 && player.Pack.Spend(Item.Parcel))
                                {
                                    (left, falling) = (left - 1, true);
                                    Sound.Play(Sfx.Cast, chopper.transform.position);
                                    Lend(player, Parcel(chopper.transform.position, chopper.Velocity, spot => Landed(player, spot)));
                                }
                            };
                            step.Done = player =>
                            {
                                step.Text = Words(player);
                                if (made) Destroy(zone);
                                // The spares go back with the job done.
                                while (made && last && left > 0 && player.Pack.Spend(Item.Parcel)) left--;
                                return made;
                            };
                            step.Failed = player => Wrecked(player) ?? (!made && !falling && (left == 0 || !player.Pack.Has(Item.Parcel)) ? "out of parcels with drops still to make" : null);
                            step.Cancel = player =>
                            {
                                while (left > 0 && player.Pack.Spend(Item.Parcel)) left--;
                            };
                            return step;
                        }

                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Board the helicopter waiting in the park.", Marker = pad,
                                Begin = player => chopper = Lend(player, Vehicle.Spawn(town, VehicleKind.Helicopter, pad, 0)),
                                Done = player => player.Vehicle == chopper,
                            },
                            new()
                            {
                                Text = "Fly to the roof marked and set down on it to collect the seven parcels: five to deliver and two to spare.", Marker = tower.Center, Failed = Wrecked,
                                Done = player =>
                                {
                                    if (player.Vehicle != chopper || chopper.Airborne || Mathf.Abs(chopper.Speed) >= 1 || Vector3.Distance(chopper.transform.position, roof) >= 9) return false;
                                    if (!player.Pack.Add(Item.Parcel, Parcels))
                                    {
                                        player.Say("Make room in your backpack for seven parcels");
                                        return false;
                                    }
                                    left = Parcels;
                                    return true;
                                },
                            },
                            Drop("by the sea front", new Vector3(146, 0, -30)),
                            Drop("in Sennott Park", new Vector3(sennott.x, 0, sennott.z - 5)),
                            // Clear of the fountain in the middle.
                            Drop("in the park", Town.ParkCenter + new Vector3(10, 0, 10)),
                            Drop("on the west bank", new Vector3(-262, 0, 60)),
                            Drop("north of Old Town", new Vector3(0, 0, 400), last: true),
                        };
                    },
                },
                new()
                {
                    Id = "rushhour", Title = "Rush hour", Reward = 800, Limit = 300, Pitch = "A nervous councillor must get from City Hall to Old Town's plaza through the traffic. Every crash on the way takes $100 off your pay.",
                    Steps = (town, _) =>
                    {
                        var hall = layout.District.Map.buildings.First(building => building.kind == "cityhall");
                        // City Hall stands east of Massachusetts Avenue.
                        var (start, north) = Parking(new Vector3(Town.RoadLines[0] + RoadGraph.HalfWidth, 0, hall.z));
                        Vehicle car = null;
                        var before = 0;
                        return new List<Step>
                        {
                            new()
                            {
                                Text = "Board the councillor's car waiting outside City Hall.", Marker = start,
                                Begin = player => car = Lend(player, Vehicle.Spawn(town, VehicleKind.Car, start, north, new Color(0.1f, 0.1f, 0.12f))),
                                Done = player => player.Vehicle == car,
                            },
                            new()
                            {
                                Text = "Drive to the plaza in Old Town and stop. Every crash takes $100 off your pay.", Marker = OldTown.Plaza,
                                Failed = _ => car != null && !car.Operable ? "the councillor's car is wrecked" : null,
                                // Knocks taken while it waited aren't the driver's.
                                Begin = _ => before = car.Crashes,
                                Adjust = _ => car == null ? 0 : -100 * (car.Crashes - before),
                                Done = player => player.Vehicle == car && Mathf.Abs(car.Speed) < 1 && Near(player, OldTown.Plaza, 30),
                            },
                        };
                    },
                },
            };
        }
    }

    /// Sent as numbers: add at the end.
    public enum SceneryKind : byte { Fire, Zone, Parcel }

    /// One thing a mission has put in the town. The host makes the real one; a joined device makes a copy of
    /// its own from the kind, place and size.
    public class Scenery : MonoBehaviour
    {
        public SceneryKind Kind { get; private set; }
        public float Size { get; private set; }

        Vector3 from, to;
        bool told;

        public static Scenery Make(Transform parent, SceneryKind kind, Vector3 at, float size)
        {
            var piece = Build.Group(parent, kind.ToString()).gameObject.AddComponent<Scenery>();
            (piece.Kind, piece.Size, piece.transform.position) = (kind, size, at);
            if (Props.Unseen) return piece;
            if (kind == SceneryKind.Fire) piece.gameObject.AddComponent<Blaze>();
            if (kind == SceneryKind.Zone) piece.Ring();
            // Well over life size, to be followed down from the air.
            if (kind == SceneryKind.Parcel) Items.Model(piece.transform, Item.Parcel).localScale = Vector3.one * 3;
            return piece;
        }

        /// A circle to see from above, and a column of light to find it by from across town.
        void Ring()
        {
            const int Sides = 32;
            Color hot = new(1, 0.08f, 0.6f);
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 0.06f, new Vector3(Size * 2, 0.01f, Size * 2), new Color(1, 0.08f, 0.6f, 0.35f));
            for (var side = 0; side < Sides; side++)
            {
                var round = Quaternion.Euler(0, side * 360f / Sides, 0);
                var edge = Build.Part(transform, PrimitiveType.Cube, round * Vector3.forward * (Size - 0.45f) + Vector3.up * 0.14f, new Vector3(2 * Mathf.PI * Size / Sides, 0.12f, 0.9f), side % 2 == 0 ? hot : Color.white, finish: Finish.Glow);
                edge.transform.localRotation = round;
            }
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 0.12f, new Vector3(2, 0.04f, 2), hot, finish: Finish.Glow);
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 25, new Vector3(0.35f, 25, 0.35f), hot, finish: Finish.Glow);
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 25, new Vector3(1.8f, 25, 1.8f), new Color(1, 0.4f, 0.75f, 0.3f));
        }

        /// On a joined device: where the host now says this is.
        public void Head(Vector3 at) => (from, to, told) = (transform.position, at, true);

        void Update()
        {
            if (told) transform.position = Vector3.Lerp(from, to, Session.Pace.Along);
        }
    }

    /// A parcel let go in the air: it falls with the speed it left with, lies where it lands a moment and is gone.
    public class Fall : MonoBehaviour
    {
        const float Gravity = 9.8f, Lies = 4;

        Vector3 velocity;
        Action<Vector3> landed;
        float lain;

        public void Begin(Vector3 speed, Action<Vector3> told) => (velocity, landed) = (speed, told);

        void Update()
        {
            if (landed == null)
            {
                if ((lain += Time.deltaTime) > Lies) Destroy(gameObject);
                return;
            }
            var here = transform.position;
            velocity += Vector3.down * (Gravity * Time.deltaTime);
            var next = here + velocity * Time.deltaTime;
            // Whatever is under it stops it: ground, roof or deck. Over water it stops at the surface.
            var down = Physics.Linecast(here, next, out var hit, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore);
            if (down) next = hit.point;
            else if (next.y < Town.WaterLevel && Water.Depth(next) > 0 || next.y < -30) (down, next.y) = (true, Town.WaterLevel);
            transform.position = next;
            if (!down) return;
            Sound.Play(Sfx.Whack, next);
            var tell = landed;
            landed = null;
            tell(next);
        }
    }

    /// A bin on fire: flames that lick and smoke that climbs, made of primitives.
    public class Blaze : MonoBehaviour
    {
        const int Flames = 7, Puffs = 6;
        readonly Transform[] flames = new Transform[Flames], puffs = new Transform[Puffs];

        void Start()
        {
            Color bin = new(0.16f, 0.3f, 0.2f), rim = new(0.08f, 0.1f, 0.09f);
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 0.55f, new Vector3(0.9f, 0.55f, 0.9f), bin);
            Build.Part(transform, PrimitiveType.Cylinder, Vector3.up * 1.1f, new Vector3(1, 0.05f, 1), rim);
            for (var i = 0; i < Flames; i++)
                flames[i] = Build.Part(transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Color.Lerp(new Color(1, 0.25f, 0.03f), new Color(1, 0.85f, 0.15f), i % 3 / 2f)).transform;
            for (var i = 0; i < Puffs; i++) puffs[i] = Build.Part(transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Color(0.38f, 0.37f, 0.36f)).transform;
        }

        void Update()
        {
            for (var i = 0; i < Flames; i++)
            {
                // The first stands tall in the middle; the rest ring it.
                var lick = 0.75f + Mathf.PerlinNoise(Time.time * 4, i * 7.3f) * 0.6f;
                var tall = (i == 0 ? 1.8f : 1) * lick;
                var round = i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 0.32f;
                flames[i].localPosition = round + Vector3.up * (1.05f + tall * 0.4f);
                flames[i].localScale = new Vector3(0.36f, tall, 0.36f);
            }
            for (var i = 0; i < Puffs; i++)
            {
                var age = Mathf.Repeat(Time.time * 0.35f + i / (float)Puffs, 1);
                puffs[i].localPosition = new Vector3(Mathf.Sin(i * 2.1f) * 0.6f * age, 2.6f + age * 4.5f, Mathf.Cos(i * 1.7f) * 0.4f * age);
                puffs[i].localScale = Vector3.one * (Mathf.Sin(age * Mathf.PI) * 1.5f);
            }
        }
    }
}
