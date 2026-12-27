using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;

namespace OpenTown.Tests
{
    public class GameplayTests : InputTestFixture
    {
        Game game;
        Keyboard keys;

        public override void Setup()
        {
            base.Setup();
            keys = InputSystem.AddDevice<Keyboard>();
            foreach (var old in Object.FindObjectsByType<Game>()) Object.DestroyImmediate(old.gameObject);
            game = new GameObject("Game").AddComponent<Game>();
            // Most tests want empty streets; the ones about townspeople add their own.
            game.Populate(0, 0);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(game.gameObject);
            base.TearDown();
        }

        // Queued events land in the next frame's input update, so wasPressedThisFrame is seen by Update.
        IEnumerator Tap(UnityEngine.InputSystem.Controls.KeyControl key) => Hold(key, 0);

        // Each queued event must land in its own frame: two in one frame overwrite each other's key state.
        IEnumerator Hold(UnityEngine.InputSystem.Controls.KeyControl key, float seconds)
        {
            Press(key, queueEventOnly: true);
            yield return seconds > 0 ? new WaitForSeconds(seconds) : null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkingStopsAtBuildings()
        {
            var player = game.Players[0];
            player.Teleport(new Vector3(18, 0, 0), 0);
            Press(keys.wKey, queueEventOnly: true);
            yield return new WaitForSeconds(2.5f);

            // Nearest building face is at z = 9; the character's radius is 0.4.
            var position = player.transform.position;
            Assert.That(new Vector2(position.x, position.z), Is.EqualTo(new Vector2(18, 8.6f)).Using(new Vector2EqualityComparer(0.15f)));
        }

        [UnityTest]
        public IEnumerator LookingTurnsAndTiltsTheCameraWithinLimits()
        {
            var view = game.Players[0].View.transform;
            float Tilt() => Mathf.DeltaAngle(0, view.eulerAngles.x);
            yield return null;
            var heading = view.eulerAngles.y;

            yield return Hold(keys.rightArrowKey, 0.5f);
            Assert.That(Mathf.DeltaAngle(heading, view.eulerAngles.y), Is.EqualTo(60).Within(8));
            yield return Hold(keys.upArrowKey, 1);
            Assert.That(Tilt(), Is.EqualTo(Player.MinPitch).Within(1));
            yield return Hold(keys.downArrowKey, 2);
            Assert.That(Tilt(), Is.EqualTo(Player.MaxPitch).Within(1));
        }

        [UnityTest]
        public IEnumerator DrivingACarFromEntryToExit()
        {
            var player = game.Players[0];
            var car = game.Vehicles.First(v => v.Kind == VehicleKind.Car);
            var start = car.transform.position;
            player.Teleport(start + car.transform.right * 2.5f, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Drive Car"));

            yield return Tap(keys.eKey);
            Assert.That((player.Vehicle, car.Driver), Is.EqualTo((car, (Character)player)));

            yield return Hold(keys.wKey, 2);
            var driven = Vector3.Dot(car.transform.position - start, car.transform.forward);
            Assert.That(driven, Is.GreaterThan(15));
            // The run ends against a building, which costs the car some health but doesn't wreck it.
            Assert.That(car.Health, Is.InRange(1, Vehicle.MaxHealth - 10));
            Assert.That(player.transform.position, Is.EqualTo(car.transform.position).Using(new Vector3EqualityComparer(0.5f)));

            yield return Hold(keys.spaceKey, 1.5f);
            yield return Tap(keys.eKey);
            Assert.That((player.Vehicle, car.Driver, player.Tumbling), Is.EqualTo(((Vehicle)null, (Character)null, false)));
            Assert.That(Vector3.Distance(player.transform.position, car.transform.position), Is.InRange(1.5f, 3f));
        }

        IEnumerator Board(VehicleKind kind)
        {
            var vehicle = game.Vehicles.First(v => v.Kind == kind);
            game.Players[0].Teleport(vehicle.transform.position + vehicle.transform.right * (vehicle.HalfWidth + 1.5f), 0);
            yield return null;
            yield return Tap(keys.eKey);
            Assert.That(game.Players[0].Vehicle, Is.EqualTo(vehicle));
        }

        [UnityTest]
        public IEnumerator BailingOutAtSpeedTumblesThePlayerAndLetsTheCarRollOn()
        {
            var player = game.Players[0];
            var car = game.Vehicles.First(v => v.Kind == VehicleKind.Car);
            yield return Board(VehicleKind.Car);
            yield return Hold(keys.wKey, 1.2f);
            Assert.That(player.Prompt, Is.EqualTo("Bail out"));

            yield return Tap(keys.eKey);
            var landing = player.transform.position;
            Assert.That((player.Vehicle, car.Driver, player.Tumbling), Is.EqualTo(((Vehicle)null, (Character)null, true)));
            Assert.That(player.Health, Is.InRange(70, 95));

            yield return new WaitForSeconds(0.4f);
            Assert.That(car.Speed, Is.GreaterThan(8));
            Assert.That(Vector3.Dot(player.transform.position - landing, car.transform.forward), Is.GreaterThan(1.5f));

            yield return new WaitForSeconds(4);
            Assert.That((player.Tumbling, Mathf.Abs(car.Speed) < 0.5f), Is.EqualTo((false, true)));
        }

        [UnityTest]
        public IEnumerator OnlyTheMotorcycleShowsItsRider()
        {
            var player = game.Players[0];
            yield return Board(VehicleKind.Motorcycle);
            Assert.That(player.AvatarVisible, Is.True);
            Assert.That(player.GetComponentInChildren<Renderer>().bounds.center.y, Is.InRange(0.8f, 1.6f));

            yield return Tap(keys.eKey);
            yield return Board(VehicleKind.Truck);
            Assert.That(player.AvatarVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator FlyingAHelicopterAndBailingOutMidAir()
        {
            var player = game.Players[0];
            var helicopter = game.Vehicles.First(v => v.Kind == VehicleKind.Helicopter);
            var pad = helicopter.transform.position;
            yield return Board(VehicleKind.Helicopter);

            yield return Hold(keys.spaceKey, 2);
            yield return Hold(keys.wKey, 1.5f);
            var flown = helicopter.transform.position - pad;
            Assert.That((flown.y > 12, flown.z > 10, helicopter.Airborne), Is.EqualTo((true, true, true)));

            // Hovering: with no input it neither climbs nor sinks.
            var height = helicopter.transform.position.y;
            yield return new WaitForSeconds(0.5f);
            Assert.That(helicopter.transform.position.y, Is.EqualTo(height).Within(0.2f));

            yield return Tap(keys.eKey);
            Assert.That((player.Vehicle, player.Tumbling), Is.EqualTo(((Vehicle)null, true)));
            yield return new WaitForSeconds(5);
            Assert.That((player.Tumbling, player.transform.position.y < 0.3f, helicopter.Airborne, helicopter.transform.position.y < 0.5f),
                Is.EqualTo((false, true, false, true)));
            Assert.That(player.Health, Is.InRange(30, 80), "the fall hurts without knocking the player out");
        }

        [UnityTest]
        public IEnumerator TownspeopleWalkTheSidewalks()
        {
            game.Populate(20, 0);
            var before = game.Townspeople.Select(n => n.transform.position).ToArray();
            yield return new WaitForSeconds(3);
            var strolled = game.Townspeople.Select((n, i) => Vector3.Distance(n.transform.position, before[i])).ToArray();
            Assert.That(strolled, Has.All.GreaterThan(2));
            Assert.That(game.Townspeople.Select(n => n.transform.position.y), Has.All.InRange(-0.1f, 0.3f));
        }

        [UnityTest]
        public IEnumerator TrafficKeepsToTheRoads()
        {
            game.Populate(0, 6);
            var cars = game.Townspeople.Select(n => n.Vehicle).ToArray();
            var before = cars.Select(c => c.transform.position).ToArray();
            yield return new WaitForSeconds(8);

            float OffRoad(Vector3 p) => Town.RoadLines.Min(line => Mathf.Min(Mathf.Abs(p.x - line), Mathf.Abs(p.z - line)));
            Assert.That(cars.Select((c, i) => Vector3.Distance(c.transform.position, before[i])), Has.All.GreaterThan(25));
            Assert.That(cars.Select(c => OffRoad(c.transform.position)), Has.All.LessThan(Town.RoadWidth / 2));
            Assert.That(cars.Select(c => c.Health), Has.All.EqualTo(Vehicle.MaxHealth));
        }

        [UnityTest]
        public IEnumerator BeingRunOverHurtsAndThrowsTheVictim()
        {
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Gamepad>();
            yield return null;
            var bystander = game.Players[1];
            var car = game.Vehicles.First(v => v.Kind == VehicleKind.Car);
            var spot = car.transform.position + car.transform.forward * 12;
            bystander.Teleport(spot, 0);
            yield return Board(VehicleKind.Car);

            yield return Hold(keys.wKey, 1.6f);
            Assert.That(bystander.Health, Is.InRange(20, 80));
            Assert.That(Vector3.Dot(bystander.transform.position - spot, car.transform.forward), Is.GreaterThan(3));
            Assert.That(Vector3.Dot(car.transform.position - spot, car.transform.forward), Is.GreaterThan(0), "the car carries on past");
        }

        [UnityTest]
        public IEnumerator KnockedOutPlayersWakeAtTheParkAndPayAHospitalFee()
        {
            var player = game.Players[0];
            player.Teleport(new Vector3(100, 0, 100), 0);
            player.Hit(Character.MaxHealth, Vector3.zero);
            yield return null;
            Assert.That(player.KnockedOut, Is.True);

            yield return new WaitForSeconds(Character.RecoveryTime + 2);
            Assert.That((player.Health, player.Cash), Is.EqualTo((Character.MaxHealth, Player.StartingCash - Player.HospitalFee)));
            Assert.That(player.transform.position, Is.EqualTo(Player.SpawnPoint(0)).Using(new Vector3EqualityComparer(0.5f)));
        }

        [UnityTest]
        public IEnumerator HurtTownspeopleFlashThenFallThenVanishAndAreReplaced()
        {
            game.VanishAfter = 1;
            game.Populate(3, 0);
            var victim = game.Townspeople[0];
            var warnings = new List<Color?> { victim.Warning };
            foreach (var damage in new[] { 30, 40, 40 })
            {
                victim.Hit(damage, Vector3.zero);
                warnings.Add(victim.Warning);
            }
            Assert.That(warnings, Is.EqualTo(new Color?[] { null, Color.yellow, Color.red, null }));
            Assert.That(victim.KnockedOut, Is.True);

            yield return new WaitForSeconds(4);
            Assert.That(victim == null, Is.True, "the knocked-out townsperson is gone");
            Assert.That(game.Townspeople.Select(n => n.Health), Is.EqualTo(new[] { Character.MaxHealth, Character.MaxHealth, Character.MaxHealth }));
        }

        [UnityTest]
        public IEnumerator WrecksExplodeHurtingWhatIsNearbyAndParkedVehiclesReturn()
        {
            game.FuseTime = 1;
            game.RespawnDelay = 1;
            var player = game.Players[0];
            var car = game.Vehicles.First(v => v.Kind == VehicleKind.Car);
            var bay = car.transform.position;
            var near = Vehicle.Spawn(game, VehicleKind.Car, bay + Vector3.left * 5, 0);
            var far = game.Vehicles.First(v => v.Kind == VehicleKind.Truck);
            player.Teleport(bay + Vector3.back * 5, 0);
            yield return null;

            car.Damage(Vehicle.MaxHealth);
            yield return new WaitForSeconds(1.5f);
            Assert.That(car == null, Is.True, "the wreck is gone");
            // Five metres from a ten-metre blast is half its damage; the truck is out of range.
            Assert.That(new[] { player.Health, near.Health }, Has.All.EqualTo(40).Within(15));
            Assert.That(far.Health, Is.EqualTo(Vehicle.MaxHealth));
            Assert.That(Vector3.Distance(player.transform.position, bay), Is.GreaterThan(6), "the blast throws the player back");

            yield return new WaitForSeconds(2);
            var replacement = game.Vehicles.Single(v => v.Kind == VehicleKind.Car && v != near);
            Assert.That(replacement.transform.position, Is.EqualTo(bay).Using(new Vector3EqualityComparer(0.5f)));
        }

        [UnityTest]
        public IEnumerator ShopsCanBeWalkedIntoAndHoldCash()
        {
            var player = game.Players[0];
            var shop = game.Layout.Shops[0];
            var coins = game.Cash.Count;
            player.Teleport(shop + Vector3.right * 14, 270);
            yield return Hold(keys.wKey, 2.2f);

            var inside = player.transform.position - shop;
            Assert.That((Mathf.Abs(inside.x) < Town.ShopHalf, Mathf.Abs(inside.z) < Town.DoorWidth / 2), Is.EqualTo((true, true)));

            player.Teleport(game.Cash.OrderBy(c => Vector3.Distance(c.position, shop)).First().position + Vector3.down, 0);
            yield return null;
            yield return null;
            Assert.That((player.Cash, game.Cash.Count), Is.EqualTo((Player.StartingCash + Game.CashValue, coins - 1)));
        }

        [UnityTest]
        public IEnumerator WreckedVehiclesStopAndCannotBeDriven()
        {
            var player = game.Players[0];
            var car = game.Vehicles.First(v => v.Kind == VehicleKind.Car);
            yield return Board(VehicleKind.Car);
            car.Damage(Vehicle.MaxHealth);
            var parked = car.transform.position;

            yield return Hold(keys.wKey, 1);
            Assert.That((car.Operable, Vector3.Distance(car.transform.position, parked) < 0.5f), Is.EqualTo((false, true)));

            yield return Tap(keys.eKey);
            yield return null;
            Assert.That((player.Vehicle, player.Prompt), Is.EqualTo(((Vehicle)null, (string)null)));
        }

        [UnityTest]
        public IEnumerator EachGamepadAddsASplitScreenPlayer()
        {
            InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            yield return null;
            Assert.That(game.Players.Select(p => p.View.rect), Is.EqualTo(new[] { new Rect(0, 0, 0.5f, 1), new Rect(0.5f, 0, 0.5f, 1) }));

            var before = game.Players.Select(p => p.transform.position).ToArray();
            Set(second.leftStick, Vector2.up, queueEventOnly: true);
            yield return new WaitForSeconds(1);
            var moved = game.Players.Select((p, i) => Vector3.Distance(p.transform.position, before[i]) > 3).ToArray();
            Assert.That(moved, Is.EqualTo(new[] { false, true }));

            InputSystem.AddDevice<Gamepad>();
            yield return null;
            Assert.That(game.Players.Select(p => p.View.rect), Is.EqualTo(new[]
                { new Rect(0, 0.5f, 0.5f, 0.5f), new Rect(0.5f, 0.5f, 0.5f, 0.5f), new Rect(0, 0, 0.5f, 0.5f) }));
        }
    }
}
