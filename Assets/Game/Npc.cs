using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// A townsperson who walks the sidewalks, or drives the roads while they have a working vehicle.
    public class Npc : Character
    {
        public const float HurtBelow = MaxHealth, BadlyHurtBelow = MaxHealth * 0.4f;

        /// The colour a hurt townsperson flashes: yellow, then red when badly hurt. Null when fine or down.
        public Color? Warning => KnockedOut || Health >= HurtBelow ? null : Health < BadlyHurtBelow ? Color.red : Color.yellow;

        protected override float DownTime => game.VanishAfter;

        const float CruiseSpeed = 10, CornerSpeed = 5, LaneOffset = 2.5f, LookAhead = 8, Patience = 4;

        static readonly Color[] shirts =
        {
            new(0.85f, 0.55f, 0.2f), new(0.3f, 0.6f, 0.6f), new(0.75f, 0.75f, 0.3f), new(0.55f, 0.35f, 0.6f),
            new(0.9f, 0.9f, 0.9f), new(0.35f, 0.35f, 0.4f), new(0.8f, 0.4f, 0.55f),
        };

        static readonly VehicleKind[] rides = { VehicleKind.Car, VehicleKind.Truck, VehicleKind.Car, VehicleKind.Motorcycle, VehicleKind.Car };

        Vector2Int node, previous;
        float pace, waited;
        List<(Renderer part, Color paint)> paintwork;
        bool tinted;

        public static Vector2Int WalkerNode(int index) =>
            new(index % Town.RoadLines.Length, index / Town.RoadLines.Length % Town.RoadLines.Length);

        public static Vector3 DriverStart(int index)
        {
            var from = DriverNode(index);
            return (Town.Crossing(from) + Town.Crossing(from + Vector2Int.right)) / 2 + Vector3.back * LaneOffset;
        }

        static Vector2Int DriverNode(int index) => new(index % 4, (index / 4 * 2 + index) % Town.RoadLines.Length);

        public static Npc SpawnWalker(Game game, int index)
        {
            var npc = Create(game, index);
            npc.node = npc.previous = WalkerNode(index);
            npc.Teleport(Town.Corner(npc.node) + new Vector3(index % 3 - 1, 0, index % 2), 0);
            npc.node = npc.NextNode();
            return npc;
        }

        /// Starts mid-block in the right-hand lane, so no two drivers share a stretch of road.
        public static Npc SpawnDriver(Game game, int index)
        {
            var npc = Create(game, index + 3);
            npc.previous = DriverNode(index);
            npc.node = npc.previous + Vector2Int.right;
            var start = DriverStart(index);
            var tint = Color.HSVToRGB(index * 0.37f % 1, 0.55f, 0.85f);
            npc.Board(Vehicle.Spawn(game, rides[index % rides.Length], start, 90, tint));
            return npc;
        }

        static Npc Create(Game game, int index)
        {
            var npc = Build.Group(game.transform, "Townsperson", Build.ActorLayer).gameObject.AddComponent<Npc>();
            npc.game = game;
            npc.pace = 1.6f + index % 4 * 0.25f;
            npc.CreateBody(shirts[index % shirts.Length]);
            npc.paintwork = Build.Paintwork(npc.model);
            return npc;
        }

        /// A knocked-out townsperson never gets up: they vanish and the town sends someone new.
        protected override void Recover() => game.Retire(this);

        void Update()
        {
            if (Warning is { } warning) Build.Tint(paintwork, warning, Mathf.PingPong(Time.time * 3, 1) * 0.8f);
            else if (tinted) Build.Tint(paintwork, Color.clear, 0);
            tinted = Warning != null;
            Soak();

            if (Riding) Drive();
            else Walk();
        }

        void Walk()
        {
            if (Incapacitated()) return;
            var toCorner = Vector3.ProjectOnPlane(Town.Corner(node) - transform.position, Vector3.up);
            if (toCorner.magnitude < 1)
            {
                (previous, node) = (node, NextNode());
                return;
            }
            Face(toCorner);
            body.Move((toCorner.normalized * pace + Vector3.up * Fall()) * Time.deltaTime);
        }

        void Drive()
        {
            if (!Vehicle.Operable)
            {
                Leave();
                previous = node;
                return;
            }

            RideAlong();
            Vector3 from = Town.Crossing(previous), to = Town.Crossing(node);
            var length = Vector3.Distance(from, to);
            var along = (to - from) / length;
            var position = Vehicle.transform.position;
            var travelled = Vector3.Dot(position - from, along);
            if (travelled > length - 6)
            {
                (previous, node) = (node, NextNode());
                return;
            }

            var aim = from + Vector3.Cross(Vector3.up, along) * LaneOffset + along * Mathf.Min(travelled + LookAhead, length);
            var angle = Vector3.SignedAngle(Vehicle.transform.forward, aim - position, Vector3.up);
            var cornering = Mathf.Abs(angle) > 20 || travelled < 12 || travelled > length - 18;
            var limit = cornering ? CornerSpeed : CruiseSpeed;

            // After waiting a while, edge forward so two cars yielding to each other don't sit forever.
            waited = Obstructed() ? waited + Time.deltaTime : 0;
            var stopped = waited > 0 && waited % (Patience * 1.5f) < Patience;
            Vehicle.Input = new Controls
            {
                Move = new Vector2(Mathf.Clamp(angle / 30, -1, 1), !stopped && Vehicle.Speed < limit ? 0.7f : 0),
                Jump = stopped || Vehicle.Speed > limit + 2,
            };
        }

        bool Obstructed()
        {
            var reach = Vehicle.HalfLength + 5 + Vehicle.Speed * 0.8f;
            bool Ahead(Vector3 point)
            {
                var local = Vehicle.transform.InverseTransformPoint(point);
                return local.z > 1 && local.z < reach && Mathf.Abs(local.x) < Vehicle.HalfWidth + 1;
            }

            foreach (var character in game.Characters)
                if (!character.Riding && Ahead(character.transform.position)) return true;
            foreach (var other in game.Vehicles)
                if (other != Vehicle && Ahead(other.transform.position)) return true;
            return false;
        }

        /// A random neighbouring grid node, avoiding an immediate U-turn where there is a choice.
        Vector2Int NextNode()
        {
            var last = Town.RoadLines.Length - 1;
            var options = new List<Vector2Int>();
            foreach (var step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var next = node + step;
                if (next.x >= 0 && next.y >= 0 && next.x <= last && next.y <= last && next != previous) options.Add(next);
            }
            return options[Random.Range(0, options.Count)];
        }
    }
}
