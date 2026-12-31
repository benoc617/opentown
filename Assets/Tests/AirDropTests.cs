using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        /// Takes on Air mail, flies to the roof and collects the parcels, leaving the helicopter there.
        IEnumerator CollectsTheParcels()
        {
            var player = game.Players[0];
            player.Finished.AddRange(game.Missions.All.Select(mission => mission.Id));
            yield return null;
            game.Missions.Take(player, Named("airmail"));
            var chopper = game.Vehicles.First(vehicle => vehicle.Kind == VehicleKind.Helicopter);
            yield return Board(chopper);
            yield return Moment();
            var tower = game.Layout.Towers.First(place => place.Center == player.Destination);
            chopper.Place(tower.Center + Vector3.up * (tower.RoofHeight + 0.1f), 0);
            yield return Moment();
        }

        Vector3[] Circles() => game.Layout.Moving.GetComponentsInChildren<Scenery>().Where(piece => piece.Kind == SceneryKind.Zone).Select(piece => piece.transform.position).ToArray();

        IEnumerator HoversOver(Vector3 place)
        {
            game.Players[0].Vehicle.Place(place + Vector3.up * 20, 0);
            yield return Moment();
        }

        // A parcel is two seconds falling from 20 m.
        IEnumerator DropsFrom(Vector3 place)
        {
            yield return HoversOver(place);
            yield return Tap(keys.qKey);
            yield return new WaitForSeconds(2.6f);
        }

        [UnityTest, Category("Slow")]
        public IEnumerator AirMailPaysForFiveParcelsDroppedInTheirCircles()
        {
            Time.timeScale = 4;
            var player = game.Players[0];
            var cash = player.Cash;
            yield return CollectsTheParcels();
            var given = player.Pack.Count(Item.Parcel);

            var places = new Vector3[5];
            for (var drop = 0; drop < 5; drop++)
            {
                Assert.That(Circles().Length, Is.EqualTo(1), $"before drop {drop + 1}: {player.Message}");
                places[drop] = Circles()[0];
                Assert.That(Vector3.ProjectOnPlane(player.Destination.Value - places[drop], Vector3.up).magnitude, Is.LessThan(0.1f));
                // Open ground all over the circle: nothing to catch a parcel above the kerbs.
                foreach (var reach in new[] { 0f, Missions.DropRadius * 0.5f, Missions.DropRadius - 0.5f })
                    for (var turn = 0; turn < 360; turn += 30)
                    {
                        var above = places[drop] + Quaternion.Euler(0, turn, 0) * Vector3.forward * reach + Vector3.up * 60;
                        Assert.That(Physics.Raycast(above, Vector3.down, out var hit, 100, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore) && hit.point.y < 0.45f && Water.Depth(hit.point) <= 0,
                            $"drop {drop + 1} at {places[drop]}: {(hit.collider ? $"{hit.collider.name} at {hit.point}" : "nothing under it")}");
                    }
                yield return DropsFrom(places[drop] + Vector3.right * 6);
            }
            yield return null;
            Assert.That((given, places.Distinct().Count(), player.Cash - cash, game.Missions.Current(player), player.Pack.Count(Item.Parcel), game.Layout.Moving.GetComponentsInChildren<Scenery>().Length),
                Is.EqualTo((7, 5, 1200, (Mission)null, 0, 0)));
        }

        [UnityTest]
        public IEnumerator AirMailLosesParcelsDroppedWideAndFailsWhenTheyRunOut()
        {
            var player = game.Players[0];
            var cash = player.Cash;
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return CollectsTheParcels();
            var chopper = player.Vehicle;
            var first = Circles()[0];

            // Dropped wide: gone, and the same circle still waits.
            yield return DropsFrom(first + Vector3.right * 14);
            Assert.That((player.Pack.Count(Item.Parcel), Circles().SequenceEqual(new[] { first }), player.Message), Is.EqualTo((6, true, "Missed! 6 parcels left")));

            // A pad's trigger drops without flying the helicopter on.
            yield return HoversOver(first);
            Press(pad.rightTrigger, queueEventOnly: true);
            yield return new WaitForSeconds(0.5f);
            var (held, still) = (player.Pack.Count(Item.Parcel), Mathf.Abs(chopper.Speed) < 0.1f);
            Release(pad.rightTrigger, queueEventOnly: true);
            yield return new WaitForSeconds(2);
            Assert.That((held, still, Circles().Length == 1 && Circles()[0] != first), Is.EqualTo((5, true, true)));

            // Let go on the move, a parcel carries the helicopter's speed.
            chopper.Place(openRoad + new Vector3(0, 40, -60), 0);
            Press(keys.wKey, queueEventOnly: true);
            yield return new WaitForSeconds(2);
            Press(keys.qKey, queueEventOnly: true);
            yield return null;
            yield return null;
            var (from, speed) = (chopper.transform.position, chopper.Speed);
            var parcel = game.Layout.Moving.GetComponentsInChildren<Scenery>().Single(piece => piece.Kind == SceneryKind.Parcel && piece.transform.position.y > 5).transform;
            var left = parcel.position;
            Release(keys.wKey, queueEventOnly: true);
            yield return null;
            Release(keys.qKey, queueEventOnly: true);
            yield return new WaitForSeconds(1);
            Assert.That((speed > 20, parcel.position.z - left.z > speed * 0.8f, parcel.position.y < from.y - 3), Is.EqualTo((true, true, true)), $"{left} to {parcel.position} at {speed}");
            yield return new WaitForSeconds(3);

            var second = Circles()[0];
            // Two to spare: with five gone and four circles still owed, the last parcels run out.
            for (var wide = 0; wide < 4; wide++) yield return DropsFrom(second + Vector3.right * 14);
            yield return null;
            Assert.That((game.Missions.Current(player), player.Message, player.Cash - cash, player.Pack.Count(Item.Parcel), Circles().Length),
                Is.EqualTo(((Mission)null, "Mission failed: out of parcels with drops still to make", 0, 0, 0)));
        }
    }
}
