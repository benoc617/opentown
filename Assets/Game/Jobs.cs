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
        const float Near = 80, Far = 320, StopWithin = 9;
        /// How fast a fare expects to be driven along the route, in metres a second, and the seconds allowed on top
        /// for getting going and pulling up. A car flat out does 28, so lights and corners leave little to spare.
        public float Pace = 12, Grace = 6;
        /// What a fare tips for each second left on the clock at the door.
        public const int Tip = 1;

        class Fare
        {
            public Npc Rider;
            public Vector3 Pickup, Dropoff;
            public bool Aboard;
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

        static int Pay(Fare fare) => Flag + Mathf.RoundToInt(Vector3.Distance(fare.Pickup, fare.Dropoff) * Rate);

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
                var clock = $"{(int)left / 60}:{(int)left % 60:00}";
                driver.Brief = fare.Aboard
                    ? $"TAXI\nTake your fare to the marker and stop there before the clock runs out. Each second to spare is a ${Tip} tip.\nGet out of the cab at any time to stop taking fares."
                    : "TAXI\nDrive to the marker and stop beside your fare before they give up waiting.\nGet out of the cab at any time to stop taking fares.";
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
                    driver.Status = $"Taxi: pick up your fare   {clock}";
                    if (!stopped || Vector3.Distance(cab.transform.position, fare.Pickup) > StopWithin) continue;
                    game.Retire(fare.Rider);
                    fare.Aboard = true;
                    fare.Due = Time.time + Allowed(fare.Pickup, fare.Dropoff);
                    driver.Guide(fare.Dropoff);
                    Sound.Play(Sfx.Door, cab.transform.position);
                }
                else
                {
                    driver.Status = $"Taxi: ${Pay(fare)} fare   {clock}";
                    if (!stopped || Vector3.Distance(cab.transform.position, fare.Dropoff) > StopWithin) continue;
                    var tip = (int)left * Tip;
                    driver.Earn(Pay(fare) + tip);
                    driver.Say($"Fare paid: ${Pay(fare)} and a ${tip} tip");
                    (driver.Status, driver.Brief) = (null, null);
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
            if (driver != null) driver.Brief = null;
            // Someone left waiting gives up and walks on; someone already in the cab gets out where it stands.
            if (fare.Rider != null) fare.Rider.Waiting = false;
            if (driver == null) return;
            driver.Status = null;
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
        public const float Allowed = 240;

        class Round
        {
            public List<Vector3> Stops;
            public int Done;
            public float EndsAt;
        }

        public Vector3 Start { get; private set; }

        Game game;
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
            var doors = game.Layout.Addresses.Where(door => Vector3.Distance(door, Start) > 60).OrderBy(_ => Random.value).Take(Stops).ToList();
            if (doors.Count < Stops) return;
            if (!player.Pack.Add(load, Stops))
            {
                player.Say("Make room in your backpack first");
                return;
            }
            rounds[player] = new Round { Stops = doors, EndsAt = Time.time + Allowed };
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
                else player.Status = $"{title}: {round.Stops.Count - round.Done} to deliver   {(int)left / 60}:{(int)left % 60:00}";
            }
        }

        void Finish(Player player, string news)
        {
            rounds.Remove(player);
            if (player == null) return;
            player.Pack.RemoveAll(load);
            (player.Status, player.OnRound) = (null, false);
            player.Say(news);
        }
    }
}
