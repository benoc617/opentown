using System.Collections;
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
            Assert.That((player.Vehicle, car.Driver), Is.EqualTo((car, player)));

            yield return Hold(keys.wKey, 2);
            var driven = Vector3.Dot(car.transform.position - start, car.transform.forward);
            Assert.That(driven, Is.GreaterThan(15));
            Assert.That(player.transform.position, Is.EqualTo(car.transform.position).Using(new Vector3EqualityComparer(0.5f)));

            yield return Hold(keys.spaceKey, 1.5f);
            yield return Tap(keys.eKey);
            Assert.That((player.Vehicle, car.Driver, player.Tumbling), Is.EqualTo(((Vehicle)null, (Player)null, false)));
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
            Assert.That((player.Vehicle, car.Driver, player.Tumbling), Is.EqualTo(((Vehicle)null, (Player)null, true)));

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
