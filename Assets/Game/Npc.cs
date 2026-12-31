using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// A townsperson who walks the sidewalks, or drives the roads while they have a working vehicle.
    public class Npc : Character
    {
        public const float HurtBelow = MaxHealth, BadlyHurtBelow = MaxHealth * 0.4f;
        public const int GridSlots = 10;
        /// How long a townsperson takes to heal from the brink to full health.
        public const float HealTime = 300;

        /// The colour a hurt townsperson flashes: yellow, then red when badly hurt. Null when fine or down.
        public Color? Warning => KnockedOut || Health >= HurtBelow ? null : Health < BadlyHurtBelow ? Color.red : Color.yellow;

        protected override float DownTime => game.VanishAfter;

        const float SeatRange = 45, SeatPatience = 40;
        const float CruiseSpeed = 10, CornerSpeed = 5, LookAhead = 8, Patience = 4, StopLine = 9.5f;

        static readonly VehicleKind[] rides = { VehicleKind.Car, VehicleKind.Truck, VehicleKind.Car, VehicleKind.Motorcycle, VehicleKind.Car, VehicleKind.SportsCar, VehicleKind.SportBike, VehicleKind.Pickup, VehicleKind.Van, VehicleKind.Bus, VehicleKind.Scooter, VehicleKind.Taxi, VehicleKind.Suv, VehicleKind.Taxi };

        /// The place being headed for and the one just left: sidewalk points on foot, junctions when driving.
        int node, previous;
        float pace, waited;
        List<(Renderer part, int slot, Color paint)> paintwork;
        bool tinted, wasRiding;
        /// A bench being walked to, already kept for this townsperson.
        Seat goal;
        float restUntil, goalBy;

        /// Standing where they are until told otherwise, as someone waiting for a taxi does.
        public bool Waiting { get; set; }

        /// Sets how fast this person goes along the sidewalk, in metres a second: a stroll is under two.
        public void Run(float speed) => pace = speed;

        RoadGraph Roads => game.Layout.Roads;

        static int WalkStart(Game game, int index) => index * 7 % game.Layout.Roads.Walk.Count;

        public static Vector3 WalkerSpot(Game game, int index) => game.Layout.Roads.Walk[WalkStart(game, index)].At;

        /// The stretch of road a driver starts on. The first slots are spread over the grid; later ones anywhere.
        static (int from, int to) DriverRoad(Game game, int slot)
        {
            var size = Town.RoadLines.Length;
            if (slot >= GridSlots) return game.Layout.Roads.Edges[slot * 5 % game.Layout.Roads.Edges.Count];
            var (x, z) = (slot % 4, (slot / 4 * 2 + slot) % size);
            return (x * size + z, (x + 1) * size + z);
        }

        public static Vector3 DriverStart(Game game, int slot)
        {
            var (from, to) = DriverRoad(game, slot);
            Vector3 a = game.Layout.Roads.Nodes[from], b = game.Layout.Roads.Nodes[to];
            return (a + b) / 2 + Vector3.Cross(Vector3.up, (b - a).normalized) * game.Layout.Roads.LaneOn(from, to);
        }

        public static Npc SpawnWalker(Game game, int index)
        {
            var npc = Create(game, index);
            npc.node = npc.previous = WalkStart(game, index);
            npc.Teleport(WalkerSpot(game, index) + new Vector3(index % 3 - 1, 0, index % 2) * 0.5f, 0);
            return npc;
        }

        /// Starts mid-block in the right-hand lane, so no two drivers share a stretch of road.
        public static Npc SpawnDriver(Game game, int slot)
        {
            var npc = Create(game, slot + 3);
            (npc.previous, npc.node) = DriverRoad(game, slot);
            var along = game.Layout.Roads.Nodes[npc.node] - game.Layout.Roads.Nodes[npc.previous];
            var tint = Color.HSVToRGB(slot * 0.37f % 1, 0.55f, 0.85f);
            npc.Board(Vehicle.Spawn(game, rides[slot % rides.Length], DriverStart(game, slot), Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg, tint));
            return npc;
        }

        /// A townsperson at a particular sidewalk point, walking on from there or waiting at it.
        public static Npc SpawnAt(Game game, int walk, int seed, bool waiting)
        {
            var npc = Create(game, seed);
            npc.node = npc.previous = walk;
            npc.Waiting = waiting;
            npc.Teleport(game.Layout.Roads.Walk[walk].At, 0);
            return npc;
        }

        /// A driver half-way along the road from one junction to the next, for setting up a particular journey.
        public static Npc SpawnDriverOn(Game game, int from, int to, VehicleKind kind)
        {
            var npc = Create(game, from + to);
            (npc.previous, npc.node) = (from, to);
            Vector3 a = game.Layout.Roads.Nodes[from], b = game.Layout.Roads.Nodes[to];
            var start = (a + b) / 2 + Vector3.Cross(Vector3.up, (b - a).normalized) * game.Layout.Roads.LaneOn(from, to);
            npc.Board(Vehicle.Spawn(game, kind, start, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg));
            return npc;
        }

        /// A copy of a townsperson on a device that is playing in someone else's game.
        public static Npc SpawnGhost(Game game)
        {
            var npc = Create(game, 0);
            npc.Ghost();
            return npc;
        }

        static Npc Create(Game game, int index)
        {
            var npc = Build.Group(game.transform, "Townsperson", Build.ActorLayer).gameObject.AddComponent<Npc>();
            npc.game = game;
            npc.pace = 1.6f + index % 4 * 0.25f;
            // Every townsperson gets their own body and outfit, the same each time for the same number.
            npc.CreateBody(Looks.RandomLook(index + 1), Looks.RandomOutfit(index + 1));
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
            if (Puppet)
            {
                Glide();
                Animate();
                return;
            }
            Soak();
            Recuperate();

            // Off a vehicle for any reason, a townsperson carries on along the nearest sidewalk.
            if (wasRiding && !Riding) node = previous = Roads.NearestWalk(transform.position);
            wasRiding = Riding;
            if (Riding) Drive();
            else Walk();
            Animate();
        }

        float mending, lastHealth = MaxHealth;

        /// Health comes back a whole point at a time, the first a full interval after the latest hurt.
        void Recuperate()
        {
            mending = Health < lastHealth || Health >= MaxHealth ? 0 : mending + Time.deltaTime;
            if (mending >= HealTime / MaxHealth)
            {
                mending -= HealTime / MaxHealth;
                Mend(1);
            }
            lastHealth = Health;
        }

        /// Sets off for a free seat and keeps it until they get there or give up.
        public void HeadFor(Seat seat)
        {
            if (!seat.Free) return;
            (goal, seat.Sitter, goalBy) = (seat, this, Time.time + SeatPatience);
        }

        void Release()
        {
            if (goal?.Sitter == this) goal.Sitter = null;
            goal = null;
        }

        void OnDestroy()
        {
            Release();
            Vacate();
        }

        /// Benches are only walked to within the same block, so nobody cuts across a road to reach one.
        static bool SameBlock(Vector3 a, Vector3 b)
        {
            int Cell(float along) => Mathf.FloorToInt((along - Town.RoadLines[0]) / (Town.RoadLines[1] - Town.RoadLines[0]));
            return Cell(a.x) == Cell(b.x) && Cell(a.z) == Cell(b.z) && Vector3.Distance(a, b) < SeatRange;
        }

        void Walk()
        {
            if (Sitting != null)
            {
                if (Time.time < restUntil) return;
                Stand();
                node = previous = Roads.NearestWalk(transform.position);
            }
            if (Incapacitated())
            {
                Release();
                return;
            }
            if (Waiting) return;
            var bound = goal?.StandAt ?? Roads.Walk[node].At;
            var ahead = Vector3.ProjectOnPlane(bound - transform.position, Vector3.up);
            if (goal != null && (ahead.magnitude < 0.5f || Time.time > goalBy))
            {
                var seat = goal;
                goal = null;
                if (ahead.magnitude < 0.5f) Sit(seat);
                else seat.Sitter = null;
                restUntil = Time.time + Random.Range(game.RestTime.x, game.RestTime.y);
                node = previous = Roads.NearestWalk(transform.position);
                return;
            }
            if (goal == null && ahead.magnitude < 1)
            {
                var here = transform.position;
                var bench = Random.value < game.RestChance
                    ? game.Layout.Seats.Where(seat => seat.Public && seat.Free && SameBlock(seat.Position, here)).OrderBy(seat => Vector3.Distance(seat.Position, here)).FirstOrDefault()
                    : null;
                if (bench != null) HeadFor(bench);
                else Choose();
                return;
            }
            Face(ahead);
            body.Move((ahead.normalized * pace + Vector3.up * Fall()) * Time.deltaTime);
        }

        /// Picks the next stretch of sidewalk. A crossing is only started on a walk sign, so a townsperson
        /// with nowhere else to go stands at the corner until it changes.
        void Choose()
        {
            var ways = Roads.Walk[node].Links;
            var open = ways.Where(way => way.To != previous && (!way.Signalled || game.Layout.Signals.Walk(way.CrossesMain))).ToList();
            if (open.Count == 0 && ways.All(way => way.To == previous)) open = ways;
            if (open.Count > 0) (previous, node) = (node, open[Random.Range(0, open.Count)].To);
        }

        void Drive()
        {
            if (!Vehicle.Operable)
            {
                Leave();
                return;
            }

            RideAlong();
            Vector3 from = Roads.Nodes[previous], to = Roads.Nodes[node];
            var length = Vector3.Distance(from, to);
            var along = (to - from) / length;
            var position = Vehicle.transform.position;
            var travelled = Vector3.Dot(position - from, along);
            if (travelled > length - 6)
            {
                (previous, node) = (node, NextJunction());
                return;
            }

            var aim = from + Vector3.Cross(Vector3.up, along) * Roads.LaneOn(previous, node) + along * Mathf.Min(travelled + LookAhead, length);
            var angle = Vector3.SignedAngle(Vehicle.transform.forward, aim - position, Vector3.up);
            var cornering = Mathf.Abs(angle) > 20 || (Roads.Busy[previous] && travelled < 12) || (Roads.Busy[node] && travelled > length - 18);
            var limit = cornering ? CornerSpeed : CruiseSpeed;

            // A red or yellow light holds the car with its nose short of the crosswalk, unless it is already over the line.
            var toLine = length - StopLine - Vehicle.HalfLength - travelled;
            var onMain = Roads.Main(node, along);
            var held = Roads.Signal[node] && !game.Layout.Signals.CarsGo(onMain) && toLine > -1.5f && toLine < 4 + Vehicle.Speed * 1.2f;

            // Slowing with the distance left brings it to rest at the line, not wherever it first braked.
            if (held) limit = Mathf.Min(limit, Mathf.Max(0, toLine) * 1.2f);

            // After waiting a while behind something, edge forward so two cars yielding to each other don't sit forever.
            waited = Obstructed() ? waited + Time.deltaTime : 0;
            var stopped = (held && toLine < 0.7f) || (waited > 0 && waited % (Patience * 1.5f) < Patience);
            Vehicle.Input = new Controls
            {
                Move = new Vector2(Mathf.Clamp(angle / 30, -1, 1), !stopped && Vehicle.Speed < limit ? 0.7f : 0),
                Jump = stopped || Vehicle.Speed > limit + 2,
            };
        }

        bool Obstructed()
        {
            var reach = Vehicle.HalfLength + 5 + Vehicle.Speed * 0.8f;
            var here = Vehicle.transform.position;
            bool Ahead(Vector3 point)
            {
                // Most of the town is nowhere near; only what is close is worth turning into the car's own frame.
                if ((point - here).sqrMagnitude > (reach + 3) * (reach + 3)) return false;
                var local = Vehicle.transform.InverseTransformPoint(point);
                return local.z > 1 && local.z < reach && Mathf.Abs(local.x) < Vehicle.HalfWidth + 1;
            }

            foreach (var character in game.Characters)
                if (!character.Riding && Ahead(character.transform.position)) return true;
            foreach (var other in game.Vehicles)
                if (other != Vehicle && Ahead(other.transform.position)) return true;
            return false;
        }

        /// A random road out of the junction ahead, avoiding a U-turn where there is a choice.
        int NextJunction()
        {
            var ways = Roads.Links[node].Where(way => way != previous).ToList();
            return ways.Count == 0 ? previous : ways[Random.Range(0, ways.Count)];
        }
    }
}
