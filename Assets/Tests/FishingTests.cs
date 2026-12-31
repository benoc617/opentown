using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        /// Casts into the sea from the beach, with the pole in the right hand, and waits for the bite.
        IEnumerator AwaitBite(float prize = 0)
        {
            (game.BiteWait, game.RareCatch) = (Vector2.one * 0.3f, prize);
            var player = game.Players[0];
            if (!player.Pack.Holding(Item.FishingPole)) player.Pack.Give(Item.FishingPole);
            player.Teleport(new Vector3(Town.Shore, 0, 0), 90);
            yield return null;
            yield return Tap(keys.rKey);
            yield return new WaitForSeconds(0.5f);
        }

        /// Taps the pole's key as often as given until the fish is off the line, one way or the other.
        IEnumerator ReelIn(float each = 0.15f, float limit = 30)
        {
            var player = game.Players[0];
            for (var stop = Time.time + limit; player.Fishing && Time.time < stop;)
            {
                yield return Tap(keys.rKey);
                yield return new WaitForSeconds(each);
            }
        }

        /// The fish left in the sea patch in front of the beach.
        int Stocked => game.Layout.Sea.AreaAt(new Vector3(Town.Shore, 0, 0) + Vector3.right * Player.CastDistance).Stock;

        [UnityTest]
        public IEnumerator TappingWindsAHookedFishInAndHoldingDoesNot()
        {
            var player = game.Players[0];
            yield return AwaitBite();
            yield return Tap(keys.rKey);
            var hooked = (player.Reeling, player.BigOne, player.Prompt, player.Tip, Stocked, player.Pack.Count(Item.Fish));
            var before = player.Reel.Value;
            yield return Hold(keys.rKey, 1);
            var slipped = player.Reel < before;
            yield return ReelIn();
            Assert.That((hooked, slipped, player.Fishing, player.Message, player.Pack.Count(Item.Fish), Stocked),
                Is.EqualTo(((true, false, "Let it go", "Tap R again and again to wind it in", FishingArea.FullStock, 0), true, false, "Caught a fish", 1, FishingArea.FullStock - 1)));
        }

        // About three turns a second is plenty for an ordinary fish and never enough for a prize; six lands one.
        [UnityTest, Category("Slow")]
        public IEnumerator APrizeNeedsSteadierWindingThanAnOrdinaryFish()
        {
            var player = game.Players[0];
            yield return AwaitBite();
            yield return Tap(keys.rKey);
            yield return ReelIn(0.33f);
            var ordinary = player.Message;
            yield return AwaitBite(prize: 1);
            yield return Tap(keys.rKey);
            var big = player.BigOne;
            yield return ReelIn(0.33f, 40);
            var (slow, back) = (player.Message, Stocked);
            yield return AwaitBite(prize: 1);
            yield return Tap(keys.rKey);
            var (started, on) = (Time.time, player.Reeling);
            Assert.That(on, Is.True, $"third bite: {player.Message} / {player.Tip}");
            yield return ReelIn(0.16f);
            Debug.Log($"Prize landed or lost after {Time.time - started:0.0} s");
            Assert.That((ordinary, big, slow, back, player.Message, player.Pack.Count(Item.Tuna), Time.time - started > 5),
                Is.EqualTo(("Caught a fish", true, "It got away", FishingArea.FullStock - 1, "Caught a tuna", 1, true)));
        }

        [UnityTest]
        public IEnumerator AHookedFishGetsAwayWhenNotWoundOrDropped()
        {
            var player = game.Players[0];
            IEnumerator Hooked()
            {
                yield return AwaitBite();
                yield return Tap(keys.rKey);
                Assert.That(player.Reeling, Is.True);
            }
            (bool, string, int) Now() => (player.Fishing || player.Reeling, player.Message, Stocked);
            var lost = (false, "It got away", FishingArea.FullStock);
            var dropped = (false, "You let it go", FishingArea.FullStock);

            yield return Hooked();
            yield return new WaitForSeconds(8);
            var idle = Now();
            yield return Hooked();
            yield return Hold(keys.wKey, 0.6f);
            var walked = Now();
            yield return Hooked();
            yield return Tap(keys.enterKey);
            var released = Now();
            yield return Hooked();
            yield return Tap(keys.mKey);
            var mapped = Now();
            yield return Tap(keys.mKey);
            yield return Hooked();
            yield return Tap(keys.iKey);
            yield return null;
            var bagged = Now();
            yield return Tap(keys.iKey);
            yield return Hooked();
            player.Hit(1000, Vector3.forward);
            yield return null;
            yield return null;
            Assert.That((idle, walked, released, mapped, bagged, Now()), Is.EqualTo((lost, lost, dropped, dropped, dropped, lost)));
        }

        [UnityTest]
        public IEnumerator ACircledFingerWindsAndAStraightSwipeBarelyDoes()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            var player = game.Players[0];
            yield return AwaitBite();
            yield return Tap(keys.rKey);
            var heading = player.View.transform.eulerAngles.y;
            var (middle, radius) = (new Vector2(Screen.width * 0.6f, Screen.height * 0.55f), Screen.height * 0.08f);

            var before = player.Reel.Value;
            BeginTouch(1, middle - Vector2.right * radius * 3, queueEventOnly: true);
            yield return null;
            for (var i = 0; i <= 40; i++)
            {
                MoveTouch(1, middle + Vector2.right * radius * (Mathf.PingPong(i, 20) * 0.3f - 3), queueEventOnly: true);
                yield return new WaitForSeconds(0.02f);
            }
            EndTouch(1, middle, queueEventOnly: true);
            yield return null;
            var swiped = (player.Reel < before, Mathf.Abs(Mathf.DeltaAngle(heading, player.View.transform.eulerAngles.y)) < 1, player.Uses);

            var at = 0f;
            BeginTouch(2, middle + Vector2.right * radius, queueEventOnly: true);
            for (var stop = Time.time + 20; player.Fishing && Time.time < stop; )
            {
                yield return new WaitForSeconds(0.02f);
                at -= Mathf.PI / 8;
                MoveTouch(2, middle + new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * radius, queueEventOnly: true);
            }
            var landed = player.View.transform.eulerAngles.y;
            for (var i = 0; i < 6; i++)
            {
                at -= Mathf.PI / 8;
                MoveTouch(2, middle + new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * radius, queueEventOnly: true);
                yield return null;
            }
            var still = Mathf.Abs(Mathf.DeltaAngle(landed, player.View.transform.eulerAngles.y)) < 1;
            EndTouch(2, middle, queueEventOnly: true);
            yield return null;
            Assert.That((swiped, still, player.Message, player.Pack.Count(Item.Fish)), Is.EqualTo(((true, true, Device.Touch), true, "Caught a fish", 1)));
        }

        [UnityTest]
        public IEnumerator ACircledStickWindsWithoutWalkingOrLooking()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            var player = game.Players[0];
            yield return AwaitBite();
            yield return Tap(keys.rKey);
            foreach (var stick in new[] { pad.leftStick, pad.rightStick })
            {
                var (stood, heading) = (player.transform.position, player.View.transform.eulerAngles.y);
                var before = player.Reel;
                var at = 0f;
                for (var i = 0; player.Fishing && i < (stick == pad.leftStick ? 16 : 600); i++)
                {
                    at += Mathf.PI / 8;
                    Set(stick, new Vector2(Mathf.Cos(at), Mathf.Sin(at)), queueEventOnly: true);
                    yield return new WaitForSeconds(0.02f);
                }
                Assert.That((!player.Fishing || player.Reel > before, Vector3.Distance(stood, player.transform.position) < 0.1f,
                    Mathf.Abs(Mathf.DeltaAngle(heading, player.View.transform.eulerAngles.y)) < 1, player.Uses), Is.EqualTo((true, true, true, Device.Pad)));
                Set(stick, Vector2.zero, queueEventOnly: true);
                yield return null;
            }
            var start = player.transform.position;
            Set(pad.leftStick, Vector2.down, queueEventOnly: true);
            yield return new WaitForSeconds(0.5f);
            Set(pad.leftStick, Vector2.zero, queueEventOnly: true);
            Assert.That((player.Message, Vector3.Distance(start, player.transform.position) > 1), Is.EqualTo(("Caught a fish", true)));
        }
    }
}
