using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        static readonly VehicleKind[] LeftKinds = { VehicleKind.Car, VehicleKind.Pickup, VehicleKind.Van, VehicleKind.Suv, VehicleKind.Taxi };

        [UnityTest]
        public IEnumerator HurtTownspeopleHealOverFiveMinutesUnlessKnockedOut()
        {
            game.RestChance = 0;
            game.Populate(2, 0);
            var (hurt, down) = (game.Townspeople[0], game.Townspeople[1]);
            hurt.Hit(50, Vector3.zero);
            down.Hit(Character.MaxHealth, Vector3.zero);
            yield return null;
            var (before, since) = (hurt.Health, Time.time);
            Time.timeScale = 10;
            yield return new WaitForSeconds(30);
            Time.timeScale = 1;
            Assert.That(hurt.Health - before, Is.EqualTo((Time.time - since) * Character.MaxHealth / 300).Within(1.01f), "a point every three seconds");
            Assert.That((down.Health, game.Players[0].Health), Is.EqualTo((0f, Character.MaxHealth)));
        }

        [UnityTest]
        public IEnumerator TheWaterFightRemembersAChallengerWhoHasSinceHealed()
        {
            var player = game.Players[0];
            var fight = game.Missions.All.Find(mission => mission.Id == "waterfight");
            fight.Needs = null;
            game.Missions.Take(player, fight);
            var rivals = game.Townspeople.ToList();
            rivals[0].Hit(10, Vector3.zero);
            yield return null;
            yield return null;
            rivals[0].Heal();
            rivals[1].Hit(10, Vector3.zero);
            rivals[2].Hit(10, Vector3.zero);
            yield return null;
            yield return null;
            Assert.That((rivals.Count, game.Missions.Current(player)), Is.EqualTo((3, (Mission)null)));
        }

        [UnityTest]
        public IEnumerator TheGridHasParkingLotsWithUsableBays()
        {
            yield return null;
            var layout = game.Layout;
            var grid = layout.Parking.Where(lot => Mathf.Abs(lot.Center.x) < 160 && Mathf.Abs(lot.Center.z) < 130).ToList();
            var bays = layout.Parking.SelectMany(lot => lot.Bays).ToList();
            Assert.That((grid.Count, layout.Parking.Count > grid.Count), Is.EqualTo((5, true)));
            Assert.That(grid.Select(lot => lot.Bays.Count), Has.All.GreaterThanOrEqualTo(6));

            // Every corner and the middle of every bay, against everything it must keep clear of.
            var wrong = bays.SelectMany(bay => new[] { (0f, 0f), (-1, -1), (-1, 1), (1, -1), (1, 1) }.Select(corner =>
                    bay.At + Quaternion.Euler(0, bay.Heading, 0) * new Vector3(corner.Item1 * Bay.Width / 2, 0, corner.Item2 * Bay.Length / 2)))
                .Where(point => !layout.IsPaved(point) || Water.Depth(point) > 0 || layout.Homes.Any(home => home.Contains(point))
                    || Vector3.Distance(layout.Roads.NearestRoad(point).point, point) < RoadGraph.NarrowHalf
                    || Physics.CheckSphere(point + Vector3.up * 1.2f, 0.05f, ~(1 << Build.ActorLayer)))
                .ToList();
            Assert.That(wrong, Is.Empty);
            var overlapping = Enumerable.Range(0, bays.Count).Count(i => bays.Skip(i + 1).Any(other => Parking.Overlap(bays[i], other)));
            Assert.That(overlapping, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AbandonedCarsStandInBaysCanBeDrivenOffAndAreReplaced()
        {
            var player = game.Players[0];
            var before = game.Vehicles.ToList();
            Assert.That(before.Select(v => v.Kind).Except(new[] { VehicleKind.Bicycle, VehicleKind.Rowboat }), Is.Empty, "a deserted town has none");
            game.ParkAbandoned();
            var cars = game.Vehicles.Except(before).ToList();
            var bays = game.Layout.Parking.SelectMany(lot => lot.Bays).ToList();
            var stood = cars.Select(car => bays.FindIndex(bay => Vector3.Distance(bay.At, car.transform.position) < 0.1f)).ToList();
            yield return new WaitForSeconds(1);
            Assert.That((cars.Count >= game.Layout.Parking.Count, cars.Count < bays.Count / 3, stood.Contains(-1), stood.Distinct().Count()),
                Is.EqualTo((true, true, false, cars.Count)));
            Assert.That(cars.Select(car => car.Kind).Distinct(), Is.SubsetOf(LeftKinds));
            Assert.That(cars.Select((car, i) => Vector3.Distance(car.transform.position, bays[stood[i]].At)), Has.All.LessThan(0.3f), "none was pushed out of its bay");
            Assert.That(cars.Select(car => car.Health / car.MaxHealth), Has.All.EqualTo(1));

            // Out of the grid's first lot and along its aisle.
            var lot = game.Layout.Parking.First(place => place.Center.x == 137);
            var taken = cars.First(car => lot.Bays.Any(bay => Vector3.Distance(bay.At, car.transform.position) < 0.5f));
            taken.Place(lot.Center + Vector3.back * 10, 0);
            yield return Board(taken);
            yield return Hold(keys.wKey, 1.5f);
            Assert.That(taken.transform.position.z - lot.Center.z, Is.GreaterThan(-5));

            var gone = cars.First(car => car != taken);
            var from = game.Layout.Parking.First(place => place.Bays.Any(bay => Vector3.Distance(bay.At, gone.transform.position) < 0.5f));
            int InLot() => game.Vehicles.Count(car => from.Bays.Any(bay => Vector3.Distance(bay.At, car.transform.position) < 0.5f));
            var stocked = InLot();
            game.Explode(gone);
            yield return null;
            yield return null;
            Assert.That(InLot(), Is.EqualTo(stocked));
        }

        [Test]
        public void NoPoleStandsInARoadway()
        {
            var roads = game.Layout.Roads;
            var posts = game.GetComponentsInChildren<CapsuleCollider>().Where(post => post.name.EndsWith(" post")).Select(post => (post.name, at: post.transform.position))
                .Concat(game.Layout.Signals.Masts.Select(at => ("Signal mast", at))).ToList();
            var inRoad = posts.Where(post => roads.OnRoad(post.at, 0.2f)).Select(post => $"{post.Item1} at {post.at.x:0},{post.at.z:0}").ToList();
            Assert.That(posts.Count, Is.GreaterThan(1000));
            Assert.That(inRoad, Is.Empty);
        }
    }
}
