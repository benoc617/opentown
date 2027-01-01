using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        Mission Named(string id) => game.Missions.All.First(mission => mission.Id == id);

        static WaitForSeconds Moment() => new(0.2f);

        int Count(VehicleKind kind) => game.Vehicles.Count(vehicle => vehicle.Kind == kind);

        // Drives off from where it was left, to show nothing is in its way.
        IEnumerator PullsAway(Vehicle vehicle)
        {
            var start = vehicle.transform.position;
            yield return Hold(keys.wKey, 1.5f);
            Assert.That((Vector3.Dot(vehicle.transform.position - start, vehicle.transform.forward) > 5, vehicle.Crashes), Is.EqualTo((true, 0)), vehicle.LastCrash);
        }

        [UnityTest]
        public IEnumerator TheBigCatchAndTheFireDrillPayOutWhenFinished()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            var market = game.Layout.FishMarket.SellSpot;
            player.Finished.AddRange(missions.All.Select(mission => mission.Id));
            yield return null;

            // The big catch: a pole is lent, the fish come in any order, and the market won't buy a prize meanwhile.
            var cash = player.Cash;
            missions.Take(player, Named("bigcatch"));
            yield return Moment();
            var pole = player.Pack.Has(Item.FishingPole);
            foreach (var prize in new[] { Item.Catfish, Item.Tuna })
            {
                player.Pack.Add(prize);
                yield return Moment();
            }
            // With two of the three and a plain fish, only the plain fish can be sold, and going there finishes nothing.
            player.Pack.Add(Item.Fish);
            player.Teleport(market, 0);
            yield return Moment();
            var (offered, stillOn) = (FishMarket.Haul(player), missions.Current(player)?.Id);
            yield return Tap(keys.enterKey);
            yield return Moment();
            var kept = (player.Pack.Has(Item.Tuna), player.Pack.Has(Item.Catfish), player.Pack.Has(Item.Fish), player.Cash - cash);
            // The marker goes to the river, the one water still owing its prize; with the pike, the market pays out.
            yield return new WaitForSeconds(2.2f);
            var toRiver = game.Layout.Sea.Areas.Any(area => area.Water == 1 && area.Center == player.Destination);
            player.Pack.Add(Item.Pike);
            yield return Moment();
            Assert.That((pole, offered, stillOn, kept, toRiver, missions.Current(player), player.Cash - cash, player.Reserved.Count, player.Pack.Has(Item.Tuna) || player.Pack.Has(Item.Pike) || player.Pack.Has(Item.Catfish)),
                Is.EqualTo((true, (1, 20), "bigcatch", (true, true, false, 20), true, (Mission)null, 1020, 0, false)));

            // Fire drill: nine balloons and a red engine in the near lane outside the station, all taken back if given up.
            missions.Take(player, Named("firedrill"));
            yield return Moment();
            missions.Abandon(player);
            yield return null;
            Assert.That((Count(VehicleKind.Truck), game.Layout.Moving.GetComponentsInChildren<Blaze>().Length), Is.EqualTo((0, 0)));
            player.Pack.RemoveAll(Item.Balloon);
            player.Pack.Hold(null, null);

            cash = player.Cash;
            missions.Take(player, Named("firedrill"));
            var engine = game.Vehicles.First(vehicle => vehicle.Kind == VehicleKind.Truck);
            yield return Moment();
            var station = game.Layout.District.Map.buildings.First(building => building.name != null && building.name.Contains("Fire Station"));
            Assert.That((player.Pack.Count(Item.Balloon) + (player.Pack.Holding(Item.Balloon) ? 1 : 0), Mathf.Round(engine.transform.eulerAngles.y), engine.Crashes),
                Is.EqualTo((9, 180f, 0)), engine.LastCrash);
            Assert.That(new Vector2(engine.transform.position.x, engine.transform.position.z), Is.EqualTo(new Vector2(-122.5f, station.z)).Using(new UnityEngine.TestTools.Utils.Vector2EqualityComparer(0.3f)));
            yield return Board(engine);
            yield return PullsAway(engine);

            // A balloon on the fire counts for nothing until the engine is within 30 m.
            Blaze Fire() => game.Layout.Moving.GetComponentInChildren<Blaze>();
            var lit = Fire();
            var first = lit.transform.position;
            missions.Splash(first);
            yield return Moment();
            var road = game.Layout.Roads.NearestRoad(first).point;
            // Parked a little up the road, out of the thrower's way.
            var toRoad = Vector3.ProjectOnPlane(road - first, Vector3.up).normalized;
            engine.Place(road + Vector3.Cross(toRoad, Vector3.up) * 12, 0);
            yield return Moment();
            Assert.That(Fire(), Is.EqualTo(lit));

            // Thrown by hand from a few metres off, the balloon bursts on the fire rather than sailing over it.
            yield return Tap(keys.enterKey);
            var from = first + toRoad * 6;
            player.Teleport(from, Quaternion.LookRotation(first - from).eulerAngles.y);
            yield return Moment();
            yield return Tap(player.Pack.Left == Item.Balloon ? keys.qKey : keys.rKey);
            yield return new WaitForSeconds(1.2f);
            Assert.That(Fire(), Is.Not.EqualTo(lit), $"thrown from {player.transform.position} at {first}");

            for (var fire = 1; fire < 3; fire++)
            {
                Assert.That(missions.Current(player)?.Id, Is.EqualTo("firedrill"), $"before fire {fire + 1}");
                var at = Fire().transform.position;
                engine.Place(game.Layout.Roads.NearestRoad(at).point, 0);
                yield return Moment();
                missions.Splash(at);
                yield return Moment();
            }
            // Finished on foot, so the engine goes back to the station.
            Assert.That((missions.Current(player), player.Cash - cash, Count(VehicleKind.Truck)), Is.EqualTo(((Mission)null, 800, 0)));
        }

        [UnityTest]
        public IEnumerator RoofToRoofAndRushHourPayOutWhenFinished()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            player.Finished.AddRange(missions.All.Select(mission => mission.Id));
            yield return null;

            // Roof to roof: the lent helicopter is flown down onto the first roof, then set on the others and the park.
            var cash = player.Cash;
            missions.Take(player, Named("rooftops"));
            var chopper = game.Vehicles.First(vehicle => vehicle.Kind == VehicleKind.Helicopter);
            var pad = chopper.transform.position;
            yield return Board(chopper);
            yield return Moment();
            for (var roof = 0; roof < 3; roof++)
            {
                var tower = game.Layout.Towers.First(place => place.Center == player.Destination);
                chopper.Place(tower.Center + Vector3.up * (tower.RoofHeight + (roof == 0 ? 3 : 0.1f)), 0);
                yield return roof == 0 ? Hold(keys.leftShiftKey, 1) : (object)Moment();
                yield return Moment();
            }
            Assert.That((missions.Current(player)?.Id, player.Destination, chopper.Crashes), Is.EqualTo(("rooftops", (Vector3?)new Vector3(pad.x, 0, pad.z), 0)), chopper.LastCrash);
            chopper.Place(pad, 0);
            yield return Moment();
            // Still aboard at the end, so it is left with the player.
            Assert.That((missions.Current(player), player.Cash - cash, game.Vehicles.Contains(chopper)), Is.EqualTo(((Mission)null, 900, true)));
            yield return Tap(keys.enterKey);

            // Rush hour: a black car in Massachusetts Avenue's northbound lane; only knocks on the way come off the pay.
            cash = player.Cash;
            var cars = Count(VehicleKind.Car);
            missions.Take(player, Named("rushhour"));
            var car = game.Vehicles.Last(vehicle => vehicle.Kind == VehicleKind.Car);
            yield return Moment();
            var hall = game.Layout.District.Map.buildings.First(building => building.kind == "cityhall");
            Assert.That((Count(VehicleKind.Car) - cars, Mathf.Round(car.transform.eulerAngles.y), car.Crashes), Is.EqualTo((1, 0f, 0)), car.LastCrash);
            Assert.That(new Vector2(car.transform.position.x, car.transform.position.z), Is.EqualTo(new Vector2(-117.5f, hall.z)).Using(new UnityEngine.TestTools.Utils.Vector2EqualityComparer(0.3f)));
            car.Crash(1, "while it waited");
            yield return Board(car);
            yield return Moment();
            var start = car.transform.position;
            yield return Hold(keys.wKey, 1.5f);
            Assert.That((car.transform.position.z - start.z > 5, car.Crashes), Is.EqualTo((true, 1)), car.LastCrash);
            car.Crash(1, "test");
            car.Crash(1, "test");
            car.Place(Town.InmanSquare + Vector3.back * 20, 0);
            yield return Moment();
            Assert.That((missions.Current(player), player.Cash - cash, game.Vehicles.Contains(car)), Is.EqualTo(((Mission)null, 600, true)));

            // A wrecked car loses the job.
            yield return Tap(keys.enterKey);
            missions.Take(player, Named("rushhour"));
            car = game.Vehicles.Last(vehicle => vehicle.Kind == VehicleKind.Car);
            yield return Board(car);
            yield return Moment();
            car.Crash(40, "test");
            yield return Moment();
            Assert.That((missions.Current(player), player.Message), Is.EqualTo(((Mission)null, "Mission failed: the councillor's car is wrecked")));
        }
    }
}
