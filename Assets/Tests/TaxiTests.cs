using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        [UnityTest]
        public IEnumerator CrashesComeOffATaxiFareUntilThePassengerBailsOut()
        {
            var player = game.Players[0];
            var cab = Parked(VehicleKind.Taxi);
            cab.Place(openRoad, 90);
            yield return Board(cab);
            yield return null;
            void Bump() => cab.Crash(0.5f, "test");
            int Owed(Vector3 pickup, Vector3 dropoff) => TaxiService.Flag + Mathf.RoundToInt(Vector3.Distance(pickup, dropoff) * TaxiService.Rate);
            IEnumerator PickUp()
            {
                cab.Place(game.Taxis.FareOf(player).Value.pickup + Vector3.right * 3, 90);
                yield return new WaitForSeconds(0.3f);
                Assert.That(game.Taxis.FareOf(player).Value.aboard, Is.True);
            }

            // A bump on the way to the pickup costs nothing; one with the fare aboard takes the dock off.
            Bump();
            yield return PickUp();
            var fare = game.Taxis.FareOf(player).Value;
            var owed = Owed(fare.pickup, fare.dropoff);
            Assert.That(player.Status, Does.Contain($"${owed} fare"));
            Bump();
            yield return null;
            yield return null;
            Assert.That(player.Message, Is.EqualTo($"Careful! ${TaxiService.Dock} off the fare"));
            Assert.That(player.Status, Does.Contain($"${owed - TaxiService.Dock} fare"));
            var cash = player.Cash;
            cab.Place(fare.dropoff + Vector3.right * 3, 90);
            yield return new WaitForSeconds(0.3f);
            Assert.That(player.Message, Does.StartWith($"Fare paid: ${owed - TaxiService.Dock} and a $"));
            var tip = int.Parse(player.Message.Split('$')[2].Split(' ')[0]);
            Assert.That(player.Cash - cash, Is.EqualTo(owed - TaxiService.Dock + tip));

            // At the last crash they can stand, they get out where the cab is without paying, and another fare turns up.
            yield return PickUp();
            cash = player.Cash;
            var walkers = game.Townspeople.ToList();
            for (var crash = 0; crash < TaxiService.Patience; crash++) Bump();
            yield return null;
            Assert.That((player.Message, player.Cash), Is.EqualTo(("That's enough! Your fare got out without paying", cash)));
            var passenger = game.Townspeople.Except(walkers).Single();
            Assert.That(passenger.Waiting, Is.False);
            Assert.That(game.Layout.Roads.Walk.Min(kerb => Vector3.Distance(kerb.At, passenger.transform.position)), Is.LessThan(1));
            yield return null;
            Assert.That(game.Taxis.FareOf(player)?.aboard, Is.False);
        }
    }
}
