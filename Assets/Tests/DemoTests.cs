using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpenTown.Tests
{
    public partial class GameplayTests
    {
        [UnityTest, Category("Slow")]
        public IEnumerator TheDemoWalksToACarDrivesItAndStartsAgain()
        {
            Demo.Reset();
            Demo.On = true;
            try
            {
                var player = game.Players[0];
                yield return new WaitForSeconds(12);
                var from = player.transform.position;
                Assert.That((player.Riding, Demo.Done), Is.EqualTo((true, 1)), "it walks to the car and gets in");
                yield return new WaitForSeconds(20);
                Assert.That(Vector3.Distance(from, player.transform.position), Is.GreaterThan(80), "and drives it off across town");
                yield return new WaitForSeconds(Demo.Lap - 32 + 12);
                // The second lap has its own car in another part of town; the first is cleared away.
                Assert.That((player.Riding, Demo.Done, game.Vehicles.Count(vehicle => vehicle.Kind == VehicleKind.Car)), Is.EqualTo((true, 2, 1)));
            }
            finally
            {
                (Demo.On, Time.timeScale) = (false, 1);
                Demo.Reset();
            }
        }
    }
}
