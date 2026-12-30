using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// Driving a taxi finds its driver fares: someone waiting at a kerb to be taken somewhere else in town.
    public class TaxiService : MonoBehaviour
    {
        public const int Flag = 20;
        /// Pay per metre of the straight line from pick-up to drop-off, on top of the flag fall.
        public const float Rate = 0.15f;
        const float StopWithin = 9;
        /// How near and how far, in a straight line, a pickup is from the cab and a drop-off from the pickup.
        public const float Near = 180, Far = 480;
        /// How fast a fare expects to be driven along the route, in metres a second, and the seconds allowed on top
        /// for getting going and pulling up. A car flat out does 28, so lights and corners leave little to spare.
        public float Pace = 12, Grace = 6;
        /// What a fare tips for each second left on the clock at the door.
        public const int TipRate = 1;
        /// What each crash with a fare aboard takes off what they pay, and the crash at which they get out.
        public const int Dock = 8, Patience = 4;

        class Fare
        {
            public Npc Rider;
            public Vector3 Pickup, Dropoff;
            public bool Aboard;
            /// The cab's crash count as they got in, and how many crashes since they have complained of.
            public int Before, Counted;
            /// When the fare gives up waiting, or once aboard, gets out without paying.
            public float Due;
        }

        Game game;
        readonly Dictionary<Player, Fare> fares = new();
        int hailed;

        public static TaxiService Create(Game game)
        {
            var service = game.gameObject.AddComponent<TaxiService>();
            service.game = game;
            return service;
        }

        /// Where this driver's fare is waiting and going, and whether they are in the cab yet. Null with no fare.
        public (Vector3 pickup, Vector3 dropoff, bool aboard)? FareOf(Player driver) =>
            fares.TryGetValue(driver, out var fare) ? (fare.Pickup, fare.Dropoff, fare.Aboard) : null;

        static int Pay(Fare fare) => Mathf.Max(0, Flag + Mathf.RoundToInt(Vector3.Distance(fare.Pickup, fare.Dropoff) * Rate) - fare.Counted * Dock);

        void Update()
        {
            if (game.IsClient) return;
            foreach (var driver in fares.Keys.Where(driver => driver == null || driver.Vehicle is not { Kind: VehicleKind.Taxi }).ToList()) Lose(driver);
            foreach (var driver in game.Players)
            {
                if (driver.Vehicle is not { Kind: VehicleKind.Taxi } cab) continue;
                if (!fares.TryGetValue(driver, out var fare)) fare = Hail(driver, cab);
                if (fare == null) continue;
                var stopped = Mathf.Abs(cab.Speed) < 1;
                var left = Mathf.Max(0, fare.Due - Time.time);
                driver.Instruct(this, "Taxi",
                    fare.Aboard ? $"Take your fare to the marker and stop there before the clock runs out. Each second to spare is a ${TipRate} tip. Each crash takes ${Dock} off, and at the fourth they get out."
                        : "Drive to the marker and stop beside your fare before they give up waiting.",
                    "Get out of the cab at any time to stop taking fares.", fare.Aboard ? $"${Pay(fare)} fare" : "pick up your fare", fare.Due);
                if (left <= 0)
                {
                    driver.Say(fare.Aboard ? "Too slow: your fare got out without paying" : "Too slow: your fare took another cab");
                    Lose(driver, quietly: true);
                    continue;
                }
                if (!fare.Aboard)
                {
                    // A fare who was knocked down or wandered off the map is replaced by another.
                    if (fare.Rider == null || fare.Rider.KnockedOut)
                    {
                        Lose(driver);
                        continue;
                    }
                    if (!stopped || Vector3.Distance(cab.transform.position, fare.Pickup) > StopWithin) continue;
                    game.Retire(fare.Rider);
                    (fare.Aboard, fare.Before) = (true, cab.Crashes);
                    fare.Due = Time.time + Allowed(fare.Pickup, fare.Dropoff);
                    driver.Guide(fare.Dropoff);
                    Sound.Play(Sfx.Door, cab.transform.position);
                }
                else
                {
                    if (cab.Crashes - fare.Before > fare.Counted)
                    {
                        fare.Counted = cab.Crashes - fare.Before;
                        if (fare.Counted >= Patience)
                        {
                            driver.Say("That's enough! Your fare got out without paying");
                            Lose(driver, quietly: true);
                            continue;
                        }
                        driver.Say($"Careful! ${Dock} off the fare");
                    }
                    if (!stopped || Vector3.Distance(cab.transform.position, fare.Dropoff) > StopWithin) continue;
                    var tip = (int)left * TipRate;
                    driver.Earn(Pay(fare) + tip);
                    driver.Say($"Fare paid: ${Pay(fare)} and a ${tip} tip");
                    driver.Dismiss(this);
                    // The passenger gets out and goes on their way.
                    game.Summon(game.Layout.Roads.NearestWalk(fare.Dropoff), ++hailed * 17, waiting: false);
                    fares.Remove(driver);
                }
            }
        }

        /// Finds a kerb a fair drive away, stands someone there, and marks it on the driver's map.
        Fare Hail(Player driver, Vehicle cab)
        {
            var kerbs = game.Layout.Roads.Walk;
            bool Suits(Vector3 kerb, Vector3 from) => Vector3.Distance(kerb, from) is > Near and < Far && Water.Depth(kerb) <= 0;
            var here = cab.transform.position;
            var pickups = Enumerable.Range(0, kerbs.Count).Where(kerb => Suits(kerbs[kerb].At, here)).ToList();
            if (pickups.Count == 0) return null;
            var pickup = pickups[Random.Range(0, pickups.Count)];
            var dropoffs = kerbs.Where(kerb => Suits(kerb.At, kerbs[pickup].At)).ToList();
            if (dropoffs.Count == 0) return null;
            var fare = new Fare { Pickup = kerbs[pickup].At, Dropoff = dropoffs[Random.Range(0, dropoffs.Count)].At, Rider = game.Summon(pickup, ++hailed * 17, waiting: true) };
            fare.Due = Time.time + Allowed(here, fare.Pickup);
            fares[driver] = fare;
            driver.Guide(fare.Pickup);
            return fare;
        }

        /// Sets the clock on a driver's fare again from where the cab is now. Tests use it after changing the pace.
        public void Rush(Player driver)
        {
            if (fares.TryGetValue(driver, out var fare)) fare.Due = Time.time + Allowed(driver.transform.position, fare.Aboard ? fare.Dropoff : fare.Pickup);
        }

        /// The seconds a fare allows for a drive: the length of the way there by road at the pace they expect.
        float Allowed(Vector3 from, Vector3 to)
        {
            var way = Routing.Route(game.Layout.Roads, from, to);
            var length = 0f;
            for (var leg = 1; leg < way.Count; leg++) length += Vector3.Distance(way[leg - 1], way[leg]);
            return Grace + Mathf.Max(length, Vector3.Distance(from, to)) / Pace;
        }

        void Lose(Player driver, bool quietly = false)
        {
            var fare = fares[driver];
            fares.Remove(driver);
            // Someone left waiting gives up and walks on; someone already in the cab gets out where it stands.
            if (fare.Rider != null) fare.Rider.Waiting = false;
            if (driver == null) return;
            driver.Dismiss(this);
            if (!fare.Aboard) return;
            if (!quietly) driver.Say("Your fare got out");
            game.Summon(game.Layout.Roads.NearestWalk(driver.transform.position), ++hailed * 17, waiting: false);
        }
    }

    /// A delivery round: collect a load, take it to a handful of addresses against the clock, and be paid for
    /// each one handed over. Parcels from the post office and pizzas from the diner are the same job.
    public class DeliveryJob : MonoBehaviour
    {
        public const int Stops = 4, Pay = 30;
        public const float Allowed = 300, Apart = 130;

        class Round
        {
            public List<Vector3> Stops;
            public int Done;
            public float EndsAt;
        }

        public Vector3 Start { get; private set; }

        Game game;
        /// The seconds a round is given.
        public float Limit = Allowed;
        Item load;
        string title;
        readonly Dictionary<Player, Round> rounds = new();

        public static DeliveryJob Fit(TownLayout layout, Vector3 start, Item load, string title)
        {
            var job = Build.Group(layout.Moving, title).gameObject.AddComponent<DeliveryJob>();
            (job.game, job.Start, job.load, job.title) = (layout.Moving.GetComponentInParent<Game>(), start, load, title);
            layout.Spots.Add(new Spot
            {
                Position = start,
                Label = player => player.OnRound || player.Job != null ? null : $"Start a {title} round: {Stops} to deliver",
                Use = job.Begin,
            });
            layout.Deliveries.Add(job);
            return job;
        }

        /// Where this player's next delivery is due, or null when they aren't on a round from here.
        public Vector3? NextStop(Player player) => rounds.TryGetValue(player, out var round) ? round.Stops[round.Done] : null;

        /// What a door says to someone standing at it: an offer to hand over the load if it is theirs to deliver here.
        public string Offer(Player player, Vector3 door) =>
            NextStop(player) is { } stop && Vector3.Distance(stop, door) < 0.5f ? $"Deliver the {Items.Name(load).ToLowerInvariant()}" : null;

        void Begin(Player player)
        {
            // Each door is a fair way from the start and from every other door on the round.
            var doors = new List<Vector3>();
            foreach (var door in game.Layout.Addresses.OrderBy(_ => Random.value))
                if (doors.Count < Stops && doors.Append(Start).All(other => Vector3.Distance(door, other) > Apart)) doors.Add(door);
            if (doors.Count < Stops) return;
            if (!player.Pack.Add(load, Stops))
            {
                player.Say("Make room in your backpack first");
                return;
            }
            rounds[player] = new Round { Stops = doors, EndsAt = Time.time + Limit };
            player.OnRound = true;
            player.Guide(doors[0]);
            Sound.Play(Sfx.Coins, Start);
        }

        public void Deliver(Player player)
        {
            if (!rounds.TryGetValue(player, out var round) || !player.Pack.Spend(load)) return;
            player.Earn(Pay);
            if (++round.Done < round.Stops.Count)
            {
                player.Guide(round.Stops[round.Done]);
                return;
            }
            // Everything delivered: a bonus for the time left on the clock.
            var bonus = Mathf.Max(0, Mathf.RoundToInt((round.EndsAt - Time.time) / 4));
            player.Earn(bonus);
            Finish(player, $"Round done: ${Stops * Pay + bonus} with the bonus");
        }

        void Update()
        {
            foreach (var (player, round) in rounds.ToList())
            {
                var left = round.EndsAt - Time.time;
                if (player == null || left <= 0) Finish(player, $"Out of time: {round.Done} delivered");
                else player.Instruct(this, title, $"Carry each one to the door marked on your map and hand it over there. ${Pay} a door, and a bonus for time to spare.",
                    "Whatever is left when the time runs out is taken back.", $"{round.Stops.Count - round.Done} to deliver", round.EndsAt);
            }
        }

        void Finish(Player player, string news)
        {
            rounds.Remove(player);
            if (player == null) return;
            player.Pack.RemoveAll(load);
            player.Dismiss(this);
            player.OnRound = false;
            player.Say(news);
        }
    }
}
