using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    /// "-demo", or OPENTOWN_DEMO=1 where arguments don't reach the game (iOS): the first player plays by
    /// themselves, a minute at a time. They walk to a car, drive it flat out across town through the traffic,
    /// get out and jump about, and start again somewhere else. It is for measuring: the same busy minute on
    /// any device, with nobody holding it. Nothing is saved.
    [AutoStaticsCleanup]
    public static partial class Demo
    {
        public static bool On;

        /// A lap's length, and when in it the driver gets out to finish on foot.
        public const float Lap = 60, OnFoot = 50;

        /// Where each lap starts, and where it drives to: the grid, the avenue, Lafayette Square, the north shore.
        static readonly (Vector3 from, Vector3 to)[] Laps =
        {
            (new(0, 0, -45), new(-120, 0, -330)), (new(-120, 0, -300), new(-95, 0, -670)),
            (new(-60, 0, -640), new(60, 0, 60)), (new(60, 0, 100), new(-120, 0, 120)),
        };

        public static int Done { get; private set; }
        static float started = -1, slowFor, backUntil;
        static Vehicle ride;
        static List<Vector3> way;
        static int leg;

        /// This frame's controls for the player, in place of anyone's hands.
        public static Controls Play(Game game, Player player)
        {
            var controls = new Controls();
            if (player.Panel != null || player.KnockedOut) return controls;
            if (started < 0 || Time.time - started > Lap) Begin(game, player);
            var since = Time.time - started;

            if (!player.Riding)
            {
                // Late in the lap, or with nothing left to drive: on foot, turning and jumping.
                if (since > OnFoot || ride == null || !ride.Operable)
                {
                    (controls.Move, controls.Look, controls.Jump) = (Vector2.up, new Vector2(0.5f, 0), since % 2 < 0.1f);
                    return controls;
                }
                var to = ride.transform.position - player.transform.position;
                controls.Look = new Vector2(Mathf.Clamp(Vector3.SignedAngle(player.View.transform.forward, to, Vector3.up) / 40, -1, 1), 0);
                controls.Move = Vector2.up;
                controls.Interact = to.magnitude < 4 && since % 0.5f < 0.05f;
                return controls;
            }
            if (since > OnFoot)
            {
                controls.Interact = since % 0.5f < 0.05f;
                return controls;
            }

            var car = player.Vehicle.transform;
            while (leg < way.Count - 1 && Vector3.Distance(car.position, way[leg]) < 10) leg++;
            var steer = Mathf.Clamp(Vector3.SignedAngle(car.forward, way[leg] - car.position, Vector3.up) / 30, -1, 1);
            // Held against something: back off it for a moment, wheel the other way.
            slowFor = player.Vehicle.Speed < 1.5f ? slowFor + Time.deltaTime : 0;
            if (slowFor > 2) (backUntil, slowFor) = (Time.time + 1.6f, 0);
            controls.Move = Time.time < backUntil ? new Vector2(-steer, -1) : new Vector2(steer, 1);
            return controls;
        }

        /// Back to the first lap, with nothing carried over from a town that is gone.
        public static void Reset() => (started, Done, ride, way) = (-1, 0, null, null);

        static void Begin(Game game, Player player)
        {
            if (player.Riding) player.Dismount();
            if (ride != null && game.Vehicles.Contains(ride)) game.Remove(ride);
            var (from, to) = Laps[Done++ % Laps.Length];
            way = Routing.Route(game.Layout.Roads, from, to);
            var heading = way.Count > 1 ? Quaternion.LookRotation(way[1] - way[0]).eulerAngles.y : 0;
            ride = Vehicle.Spawn(game, VehicleKind.Car, from, heading);
            player.Teleport(from + Quaternion.Euler(0, heading, 0) * new Vector3(-6, 0, -6), heading + 45);
            (started, leg, slowFor, backUntil) = (Time.time, 1, 0, 0);
        }
    }
}
