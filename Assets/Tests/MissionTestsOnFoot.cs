using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        static IEnumerator Frames()
        {
            yield return null;
            yield return null;
        }

        Mission Anytime(string id)
        {
            game.Players[0].Finished.AddRange(game.Missions.All.Select(mission => mission.Id));
            return game.Missions.All.First(mission => mission.Id == id);
        }

        /// Nothing solid overlaps the space above this spot, other than whoever or whatever stands there.
        static bool Clear(Component thing, Vector3 half) =>
            Physics.OverlapBox(thing.transform.position + Vector3.up * (half.y + 0.3f), half, thing.transform.rotation, ~0, QueryTriggerInteraction.Ignore)
                .All(hit => hit.transform.IsChildOf(thing.transform));

        [UnityTest]
        public IEnumerator TheSuitcaseAndRoofPartyMissionsPayOutAndTidyUp()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            game.VanishAfter = 0.3f;
            IEnumerator Go()
            {
                player.Teleport(player.Destination.Value, 0);
                yield return Frames();
            }

            // Lost and found: three stations, then the suitcase goes to its owner outside the café.
            var lost = Anytime("lostfound");
            var cash = player.Cash;
            missions.Take(player, lost);
            for (var station = 0; station < 3; station++) yield return Go();
            var owner = game.Townspeople.Single();
            Assert.That((player.Pack.Has(Item.Suitcase), owner.Waiting, Clear(owner, new Vector3(0.3f, 0.7f, 0.3f))), Is.EqualTo((true, true, true)));
            yield return Go();
            Assert.That((missions.Current(player), player.Cash - cash, player.Pack.Has(Item.Suitcase), owner.Waiting), Is.EqualTo(((Mission)null, 400, false, false)));

            // Given up with the suitcase in hand, it doesn't stay with the player.
            missions.Take(player, lost);
            for (var station = 0; station < 3; station++) yield return Go();
            missions.Abandon(player);
            Assert.That(player.Pack.Has(Item.Suitcase), Is.False);
            foreach (var npc in game.Townspeople.ToList()) game.Retire(npc);

            // Special delivery: three pizzas from the diner to three guests standing on open roof.
            cash = player.Cash;
            missions.Take(player, Anytime("catering"));
            yield return Go();
            var guests = game.Townspeople.ToList();
            var roof = game.Layout.Towers.First(tower => Vector3.ProjectOnPlane(tower.Center - player.Destination.Value, Vector3.up).magnitude < 1).RoofHeight;
            yield return new WaitForSeconds(0.5f);
            Assert.That((player.Pack.Count(Item.Pizza), guests.Count,
                    guests.All(guest => Mathf.Abs(guest.transform.position.y - roof) < 0.3f),
                    guests.All(guest => Physics.Raycast(guest.transform.position + Vector3.up * 0.2f, Vector3.down, 0.6f)),
                    guests.All(guest => Clear(guest, new Vector3(0.3f, 0.7f, 0.3f)))),
                Is.EqualTo((3, 3, true, true, true)));
            foreach (var guest in guests)
            {
                player.Teleport(guest.transform.position + Vector3.back * 1.5f, 0);
                yield return Frames();
            }
            Assert.That((missions.Current(player), player.Cash - cash, player.Pack.Count(Item.Pizza)), Is.EqualTo(((Mission)null, 700, 0)));
            yield return new WaitForSeconds(0.6f);
            Assert.That(game.Townspeople, Is.Empty, "nobody is left to walk off the roof");

            // Given up with pizzas in hand, only the mission's own are taken back.
            player.Pack.Add(Item.Pizza, 2);
            missions.Take(player, Anytime("catering"));
            yield return Go();
            missions.Abandon(player);
            Assert.That(player.Pack.Count(Item.Pizza), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TheFareDodgerAndCarWashMissionsPayOutAndTidyUp()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            game.RestChance = 0;

            // Fare dodger: a zapper is lent, the fare runs, and the map goes after them.
            var cash = player.Cash;
            missions.Take(player, Anytime("dodger"));
            var runner = game.Townspeople.Single();
            var start = runner.transform.position;
            yield return new WaitForSeconds(2.5f);
            Assert.That((player.Pack.Has(Item.Zapper),
                    Vector3.Distance(runner.transform.position, start) > 5,
                    Vector3.Distance(player.Destination.Value, game.Layout.TaxiRank) > 4,
                    Vector3.Distance(player.Destination.Value, runner.transform.position) < 11),
                Is.EqualTo((true, true, true, true)));
            runner.Hit(Player.ZapDamage, Vector3.up);
            yield return Frames();
            Assert.That((missions.Current(player), player.Cash - cash, runner.Waiting), Is.EqualTo(((Mission)null, 600, false)));
            game.Retire(runner);

            // Car wash: eight balloons and five muddy cars, each parked clear of everything.
            player.Pack.RemoveAll(Item.Zapper);
            cash = player.Cash;
            var before = game.Vehicles.ToList();
            missions.Take(player, Anytime("carwash"));
            var cars = game.Vehicles.Except(before).ToList();
            var parked = cars.Select(car => car.transform.position).ToList();
            yield return new WaitForSeconds(0.7f);
            Assert.That((player.Pack.Count(Item.Balloon) + (player.Pack.Holding(Item.Balloon) ? 1 : 0), cars.Count,
                    cars.Where((car, i) => Vector3.Distance(car.transform.position, parked[i]) > 0.3f || car.Health < car.MaxHealth).Count(),
                    cars.Count(car => !Clear(car, new Vector3(car.HalfWidth, 0.6f, car.HalfLength)))),
                Is.EqualTo((8, 5, 0, 0)));

            // A balloon thrown from well back washes one; the rest are splashed directly.
            var first = cars[0];
            player.Teleport(first.transform.position + Vector3.back * 17.5f, 0);
            yield return new WaitForSeconds(0.3f);
            yield return Tap(keys.rKey);
            yield return new WaitForSeconds(1.8f);
            Assert.That((first.PaintIndex, missions.Current(player)?.Id), Is.EqualTo((0, "carwash")));
            foreach (var car in cars.Skip(1)) missions.Splash(car.transform.position);
            yield return Frames();
            Assert.That((missions.Current(player), player.Cash - cash, cars.Count(car => game.Vehicles.Contains(car))), Is.EqualTo(((Mission)null, 500, 0)));
        }
    }
}
