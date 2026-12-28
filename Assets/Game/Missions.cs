using System;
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
            public float EndsAt;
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


        /// The first mission is always open; each of the others opens when the one before it is done.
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
                player.Earn(run.Mission.Reward);
                if (!player.Finished.Contains(run.Mission.Id)) player.Finished.Add(run.Mission.Id);
                End(player, $"Mission complete: ${run.Mission.Reward}");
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
                if (prop is Npc guest) guest.Waiting = false;
                else if (prop is Vehicle lent && lent.Driver == null) game.Forget(lent);
            }
            if (player == null) return;
            player.Dismiss(this);
            player.Say(news);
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
                // A fare, shift or round the player takes on meanwhile is shown in its place.
                player.Instruct(this, run.Mission.Title, step.Text, "Give it up at the notice board.", $"step {run.At + 1} of {run.Steps.Count}", run.EndsAt, yields: true);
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
                    Hint = Unlocked(player, mission) ? mission.Pitch : "Finish the one before this first",
                    Pick = () =>
                    {
                        if (Current(player) != null || !Unlocked(player, mission)) return;
                        Take(player, mission);
                        player.Open(null);
                    },
                }).ToList();
                if (Current(player) != null) rows.Add(new Row { Label = "Give up the mission in hand", Pick = () => Abandon(player) });
                rows.Add(new Row { Label = "Close", Pick = () => player.Open(null) });
                return rows;
            },
        };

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
                    Id = "bearings", Title = "Getting your bearings", Reward = 100, Pitch = "A walk round the places worth knowing. Your map shows the way to each.",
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
                                Text = "Catch three fish. Cast into a bright patch of water with the pole in hand, and pull on the bite.", Marker = layout.Sea.Areas[2].Center,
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
                                Done = _ => rivals.All(rival => rival == null || rival.Health < Character.MaxHealth),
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
            // On the board each mission opens when the one before it is done; then come the heist's own.
            for (var place = 1; place < written.Count; place++) written[place].Needs = written[place - 1].Id;
            written.AddRange(game.Layout.Heist.Write());
            return written;
        }
    }
}
