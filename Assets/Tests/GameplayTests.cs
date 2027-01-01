using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;

namespace OpenTown.Tests
{
    public partial class GameplayTests : InputTestFixture
    {
        /// What a car or bicycle starts with; trucks and motorcycles differ.
        const float StandardHealth = 100;

        Game game;
        Keyboard keys;

        static readonly HashSet<string> Brisk = new()
        {
            nameof(TheDemoWalksToACarDrivesItAndStartsAgain),
            nameof(CarsCrossEveryBridgeAtSpeedBothWays), nameof(BridgesCarryTheRoadsOverTheRiver), nameof(TheSportModelsOutrunTheRegularOnes),
            nameof(TrafficWaitsAtRedLights), nameof(TrafficKeepsToTheRoads), nameof(PedestriansCrossOnlyOnAWalkSign),
            nameof(AShiftPaysForOrdersServedAtTheDinerTheGroceryAndTheCafe), nameof(BoatsKeepToTheWaterAndAreBoardedFromDocks),
            nameof(TrafficGoesRoundThePlazaNotAcrossIt), nameof(FlyingAHelicopterAndBailingOutMidAir), nameof(ElevatorsGoToTheChosenFloorAndCanBeCalled),
            nameof(TownspeopleRestOnBenchesThenMoveOn), nameof(ToysFromTheToyShopKnockPeopleAbout), nameof(OldTownsHallsCanBeWalkedInto),
            nameof(HomesHaveStairsAndAMattressAndBoughtFridgeThatHeal), nameof(KnockedOutPlayersWakeAtHomeAndPayAHospitalFee),
            nameof(LaddersClimbToTheRoofAndBackDown), nameof(BailingOutAtSpeedTumblesThePlayerAndLetsTheCarRollOn),
        };

        public override void Setup()
        {
            base.Setup();
            keys = InputSystem.AddDevice<Keyboard>();
            // A port of the tests' own, so they never meet a real game running on this machine.
            Session.Port = Session.DefaultPort + 50;
            // No world servers are remembered between tests, and none are written to the real list.
            (Game.Server, Worlds.File, GameCenter.Fake, Game.Signed) = (null, null, null, null);
            Worlds.Reset();
            // Saving is off unless a test asks for it, so nothing here touches real characters.
            Saves.Folder = null;
            foreach (var old in Object.FindObjectsByType<Game>()) Object.DestroyImmediate(old.gameObject);
            Game.Deserted = true;
            // Tests that only wait on the simulation (driving, traffic, a shift) run it faster than life.
            Time.timeScale = Brisk.Contains(TestContext.CurrentContext.Test.MethodName) ? 4 : 1;
            game = new GameObject("Game").AddComponent<Game>();
            // Most tests want empty streets; the ones about townspeople add their own.
            game.Populate(0, 0);
            // Tests drive wherever is clear, so grass is as good as road unless a test says otherwise.
            game.RoughGround = false;
            // Uncapped, as the timings in these tests were tuned.
            Application.targetFrameRate = -1;
            parked.Clear();
        }

        public override void TearDown()
        {
            foreach (var other in Object.FindObjectsByType<Game>()) Object.DestroyImmediate(other.gameObject);
            if (Saves.Folder != null && System.IO.Directory.Exists(Saves.Folder)) System.IO.Directory.Delete(Saves.Folder, true);
            (Saves.Folder, Game.Server, GameCenter.Fake, Waker.Ask, Waker.Patience) = (null, null, null, asked, 300);
            (Game.Deserted, Time.timeScale) = (false, 1);
            base.TearDown();
        }

        // A click is three events, each in its own frame: the pointer arrives, the button goes down, it comes up.
        IEnumerator Click(Mouse mouse, Vector2 at)
        {
            Set(mouse.position, at, queueEventOnly: true);
            yield return null;
            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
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

        [UnityTest, Category("Slow")]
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
        public IEnumerator TheMouseTurnsAndTiltsTheView()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var view = game.Players[0].View.transform;
            yield return null;
            var before = view.eulerAngles;

            // 200 pixels right and 100 up, at 0.15 degrees a pixel.
            Set(mouse.delta, new Vector2(200, 100), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(Mathf.DeltaAngle(before.y, view.eulerAngles.y), Is.EqualTo(30).Within(2));
            Assert.That(Mathf.DeltaAngle(before.x, view.eulerAngles.x), Is.EqualTo(-15).Within(2));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator DrivingACarFromEntryToExit()
        {
            var player = game.Players[0];
            var car = Parked(VehicleKind.Car);
            var start = car.transform.position;
            player.Teleport(start + car.transform.right * 2.5f, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Drive Car"));

            yield return Tap(keys.enterKey);
            Assert.That((player.Vehicle, car.Driver), Is.EqualTo((car, (Character)player)));

            yield return Hold(keys.wKey, 2);
            var driven = Vector3.Dot(car.transform.position - start, car.transform.forward);
            Assert.That(driven, Is.GreaterThan(15));
            // The run ends against a building, which costs the car some health but doesn't wreck it.
            Assert.That(car.Health, Is.InRange(1, StandardHealth - 10));
            Assert.That(player.transform.position, Is.EqualTo(car.transform.position).Using(new Vector3EqualityComparer(0.5f)));

            yield return Hold(keys.spaceKey, 1.5f);
            yield return Tap(keys.enterKey);
            Assert.That((player.Vehicle, car.Driver, player.Tumbling), Is.EqualTo(((Vehicle)null, (Character)null, false)));
            Assert.That(Vector3.Distance(player.transform.position, car.transform.position), Is.InRange(1.5f, 3f));
        }

        static readonly Vector3 openRoad = new(60, 0, 30);
        readonly Dictionary<VehicleKind, Vehicle> parked = new();

        /// A vehicle of this kind on the grass by the park, created the first time it is asked for.
        Vehicle Parked(VehicleKind kind)
        {
            // The first five kinds are 12 m apart along the park's edge; later ones go in the gaps and inside the park.
            var extra = new[] { new Vector3(-36, 0, -12), new Vector3(-24, 0, -12), new Vector3(-12, 0, -12), new Vector3(0, 0, -12), new Vector3(-46, 0, -20), new Vector3(-14, 0, -20),
                new Vector3(-40, 0, -24), new Vector3(-20, 0, -24), new Vector3(-40, 0, -36), new Vector3(-20, 0, -36), new Vector3(-44, 0, -42), new Vector3(-16, 0, -42) };
            var bay = (int)kind >= 5 ? extra[(int)kind - 5] : new Vector3(-42 + 12 * (int)kind, 0, kind == VehicleKind.Helicopter ? -40 : -12);
            if (!parked.ContainsKey(kind)) parked[kind] = Vehicle.Spawn(game, kind, bay, 0);
            return parked[kind];
        }

        IEnumerator Board(VehicleKind kind) => Board(Parked(kind));

        IEnumerator Board(Vehicle vehicle)
        {
            game.Players[0].Teleport(vehicle.transform.position + vehicle.transform.right * (vehicle.HalfWidth + 1.5f), 0);
            yield return null;
            yield return Tap(keys.enterKey);
            Assert.That(game.Players[0].Vehicle, Is.EqualTo(vehicle));
        }

        [UnityTest]
        public IEnumerator BailingOutAtSpeedTumblesThePlayerAndLetsTheCarRollOn()
        {
            var player = game.Players[0];
            var car = Parked(VehicleKind.Car);
            yield return Board(VehicleKind.Car);
            yield return Hold(keys.wKey, 1.2f);
            Assert.That(player.Prompt, Is.EqualTo("Bail out"));

            yield return Tap(keys.enterKey);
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
        public IEnumerator ARiderShowsOnAMotorcycleAndIsHiddenInsideATruck()
        {
            var player = game.Players[0];
            yield return Board(VehicleKind.Motorcycle);
            Assert.That(player.AvatarVisible, Is.True);
            Assert.That(player.GetComponentInChildren<Renderer>().bounds.center.y, Is.InRange(0.8f, 1.6f));

            yield return Tap(keys.enterKey);
            yield return Board(VehicleKind.Truck);
            Assert.That(player.AvatarVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator FlyingAHelicopterAndBailingOutMidAir()
        {
            var player = game.Players[0];
            var helicopter = Parked(VehicleKind.Helicopter);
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

            yield return Tap(keys.enterKey);
            Assert.That((player.Vehicle, player.Tumbling), Is.EqualTo(((Vehicle)null, true)));
            yield return new WaitForSeconds(5);
            Assert.That((player.Tumbling, player.transform.position.y < 0.3f, helicopter.Airborne, helicopter.transform.position.y < 0.5f),
                Is.EqualTo((false, true, false, true)), $"helicopter at {helicopter.transform.position:0.0}, moving {helicopter.Velocity:0.0}, last hit {helicopter.LastCrash}");
            Assert.That(player.Health, Is.InRange(30, 80), "the fall hurts without knocking the player out");
        }

        [UnityTest]
        public IEnumerator TownspeopleWalkTheSidewalks()
        {
            game.Populate(20, 0);
            var before = game.Townspeople.Select(n => n.transform.position).ToArray();
            yield return new WaitForSeconds(3);
            var strolled = game.Townspeople.Select((n, i) => Vector3.Distance(n.transform.position, before[i])).ToArray();
            // A few may be standing at a corner waiting for a walk sign.
            Assert.That(strolled.Count(distance => distance > 2), Is.GreaterThan(14));
            Assert.That(game.Townspeople.Select(n => n.transform.position.y), Has.All.InRange(-0.1f, 0.3f));
        }

        [UnityTest]
        public IEnumerator TrafficKeepsToTheRoads()
        {
            // These six all start heading east, so give east-west traffic the green.
            game.Layout.Signals.Clock = Signals.Green + Signals.Yellow + Signals.AllRed;
            game.Populate(0, 6);
            var cars = game.Townspeople.Select(n => n.Vehicle).ToArray();
            var before = cars.Select(c => c.transform.position).ToArray();
            yield return new WaitForSeconds(8);

            float OffRoad(Vector3 p) => Town.RoadLines.Min(line => Mathf.Min(Mathf.Abs(p.x - line), Mathf.Abs(p.z - line)));
            Assert.That(cars.Select((c, i) => Vector3.Distance(c.transform.position, before[i])), Has.All.GreaterThan(25));
            Assert.That(cars.Select(c => OffRoad(c.transform.position)), Has.All.LessThan(Town.RoadWidth / 2));
            Assert.That(cars.Select(c => c.Health / c.MaxHealth), Has.All.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TrafficWaitsAtRedLights()
        {
            var signals = game.Layout.Signals;
            (signals.Rate, signals.Clock) = (0, 0);
            game.Populate(0, 6);
            var cars = game.Townspeople.Select(n => n.Vehicle).ToArray();
            yield return new WaitForSeconds(6);

            // North-south has the green, so the eastbound cars are held short of the next crossing.
            float ToCrossing(Vehicle car) => Town.RoadLines.Where(line => line > car.transform.position.x).Min() - car.transform.position.x;
            Assert.That(cars.Select(c => Mathf.Abs(c.Speed)), Has.All.LessThan(0.5f));
            Assert.That(cars.Select(ToCrossing), Has.All.InRange(8, 17));

            var held = cars.Select(c => c.transform.position).ToArray();
            signals.Clock = Signals.Green + Signals.Yellow + Signals.AllRed;
            yield return new WaitForSeconds(4);
            Assert.That(cars.Select((c, i) => Vector3.Distance(c.transform.position, held[i])), Has.All.GreaterThan(10));
        }

        [Test]
        public void TheSignalCycleKeepsEveryCrossingProtected()
        {
            var signals = game.Layout.Signals;
            signals.Rate = 0;
            var slowestCrossing = 2 * RoadGraph.WalkOffset / 1.6f;
            var faults = new List<string>();
            var walkTime = 0f;
            const float step = 0.25f;
            for (var time = 0f; time < Signals.Cycle; time += step)
            {
                Lamp At(float clock, bool alongZ)
                {
                    signals.Clock = clock;
                    return signals.Light(alongZ);
                }

                signals.Clock = time;
                if (signals.CarsGo(true) && signals.CarsGo(false)) faults.Add($"{time}: both directions have a green");
                foreach (var crossesMain in new[] { true, false })
                {
                    signals.Clock = time;
                    var sign = signals.Sign(crossesMain);
                    // The street being crossed carries the traffic that runs along it.
                    if (sign != Crossing.Wait && At(time, crossesMain) != Lamp.Red) faults.Add($"{time}: {sign} while that street's traffic isn't stopped");
                    if (sign != Crossing.Walk) continue;
                    if (crossesMain) walkTime += step;
                    if (At(time + slowestCrossing, crossesMain) != Lamp.Red) faults.Add($"{time}: too late for the slowest walker to finish");
                }
            }

            Assert.That(faults, Is.Empty);
            Assert.That(walkTime, Is.EqualTo(Signals.WalkTime).Within(step), "time to start across, once a cycle");
            Assert.That(Signals.WalkTime, Is.GreaterThan(Signals.Green * 0.7f), "walk shows for most of the green");
        }

        [UnityTest]
        public IEnumerator PedestriansCrossOnlyOnAWalkSign()
        {
            var signals = game.Layout.Signals;
            (signals.Rate, signals.Clock) = (0, 0);
            // Enough walkers that some are in the grid, which is now a third of the town's streets.
            game.Populate(150, 0);
            // On a crosswalk over one of the grid's north-south roads.
            bool Crossing(Npc walker)
            {
                var at = walker.transform.position;
                return Mathf.Abs(at.z) < 128 && Town.RoadLines.Any(line => Mathf.Abs(at.x - line) < 4);
            }

            // Held on north-south green, the sign to cross those roads never shows.
            for (var sample = 0; sample < 40; sample++)
            {
                yield return new WaitForSeconds(0.25f);
                Assert.That(game.Townspeople.Count(Crossing), Is.EqualTo(0));
            }

            signals.Clock = Signals.Green + Signals.Yellow + Signals.AllRed;
            var crossed = false;
            for (var sample = 0; sample < 80 && !crossed; sample++)
            {
                yield return new WaitForSeconds(0.25f);
                crossed = game.Townspeople.Any(Crossing);
            }
            Assert.That(crossed, Is.True, "with the walk sign showing, someone crosses");
        }

        [Test]
        public void OldTownHasCurvedAndDiagonalStreetsOnTheNetwork()
        {
            var roads = game.Layout.Roads;
            Assert.That(Enumerable.Range(0, roads.Nodes.Count).Select(node => roads.Links[node].Concat(Enumerable.Range(0, roads.Nodes.Count).Where(other => roads.Links[other].Contains(node))).Distinct().Count()),
                Has.All.GreaterThan(1), "no dead ends for traffic to get stuck in");

            var route = Routing.Route(roads, Town.ParkCenter, OldTown.Plaza);
            var legs = route.Zip(route.Skip(1), (a, b) => b - a).ToList();
            Assert.That(route[^1], Is.EqualTo(OldTown.Plaza));
            Assert.That(legs.Any(leg => Mathf.Abs(leg.x) > 5 && Mathf.Abs(leg.z) > 5), Is.True, "the way in runs along a diagonal");

            // The plaza is a roundabout: each of its four junctions lets traffic on round, never back the way it came.
            var circle = Enumerable.Range(0, roads.Nodes.Count).Where(n => Mathf.Abs(Vector3.Distance(roads.Nodes[n], OldTown.Plaza) - OldTown.Roundabout) < 0.1f).ToList();
            var onward = circle.Select(n => roads.Links[n].Single(circle.Contains)).ToList();
            Assert.That((circle.Count, onward.Distinct().Count(), circle.Count(n => roads.Links[roads.Links[n].Single(circle.Contains)].Contains(n))), Is.EqualTo((4, 4, 0)));
            Assert.That(game.Layout.Cafe.Stations.Length, Is.EqualTo(3), "and one of the buildings on it is a café to work in");

            // Where an avenue or a street from the grid meets the ring there are lights, and the two streets take turns.
            var lit = Enumerable.Range(0, roads.Nodes.Count).Where(n => roads.Signal[n] && Mathf.Abs(Vector3.Distance(roads.Nodes[n], OldTown.Plaza) - OldTown.Ring) < 0.1f).ToList();
            var shared = lit.Count(n => roads.Links[n].Select(to => roads.Main(n, roads.Nodes[to] - roads.Nodes[n])).Distinct().Count() < 2);
            Assert.That((lit.Count, shared), Is.EqualTo((OldTown.Lit.Length, 0)));

            // On foot the plaza can be walked round: from the end of one avenue's sidewalk to the next without leaving it.
            var foot = roads.NearestWalk(OldTown.Plaza + Quaternion.Euler(0, 77, 0) * Vector3.forward * OldTown.Circle);
            var reached = new HashSet<int> { foot };
            var frontier = new Queue<int>(reached);
            while (frontier.Count > 0)
                foreach (var link in roads.Walk[frontier.Dequeue()].Links)
                    if (Vector3.Distance(roads.Walk[link.To].At, OldTown.Plaza) < 30 && reached.Add(link.To)) frontier.Enqueue(link.To);
            var corners = Enumerable.Range(0, 4).Count(quarter => reached.Any(n => Vector3.Dot(roads.Walk[n].At - OldTown.Plaza, Quaternion.Euler(0, quarter * 90, 0) * Vector3.forward) > 20));
            Assert.That(corners, Is.EqualTo(4));

            // The ring is a twelve-sided curve of gentle bends that cars take without slowing.
            var ring = Enumerable.Range(0, roads.Nodes.Count).Where(n => Mathf.Abs(Vector3.Distance(roads.Nodes[n], OldTown.Plaza) - OldTown.Ring) < 0.1f).ToList();
            Assert.That(ring.Count, Is.EqualTo(12));
            Assert.That(ring.Count(n => roads.Links[n].Count == 2 && !roads.Busy[n]), Is.GreaterThan(4));
        }

        [UnityTest]
        public IEnumerator BeingRunOverHurtsAndThrowsTheVictim()
        {
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Gamepad>();
            yield return null;
            var bystander = game.Players[1];
            var car = Parked(VehicleKind.Car);
            var spot = car.transform.position + car.transform.forward * 12;
            bystander.Teleport(spot, 0);
            yield return Board(VehicleKind.Car);

            yield return Hold(keys.wKey, 1.6f);
            Assert.That(bystander.Health, Is.InRange(20, 80));
            Assert.That(Vector3.Dot(bystander.transform.position - spot, car.transform.forward), Is.GreaterThan(3));
            Assert.That(Vector3.Dot(car.transform.position - spot, car.transform.forward), Is.GreaterThan(0), "the car carries on past");
        }

        [UnityTest]
        public IEnumerator KnockedOutPlayersWakeAtHomeAndPayAHospitalFee()
        {
            var player = game.Players[0];
            player.Teleport(openRoad, 0);
            player.Hit(Character.MaxHealth, Vector3.zero);
            yield return null;
            Assert.That(player.KnockedOut, Is.True);

            yield return new WaitForSeconds(Character.RecoveryTime + 2);
            Assert.That((player.Health, player.Cash), Is.EqualTo((Character.MaxHealth, Player.StartingCash - Player.HospitalFee)));
            Assert.That(player.transform.position, Is.EqualTo(player.Home.Spawn).Using(new Vector3EqualityComparer(0.5f)));
        }

        [UnityTest, Category("Slow")]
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
        public IEnumerator WrecksExplodeHurtingWhatIsNearby()
        {
            game.FuseTime = 1;
            var player = game.Players[0];
            var car = Parked(VehicleKind.Car);
            var bay = car.transform.position;
            var near = Vehicle.Spawn(game, VehicleKind.Car, bay + Vector3.left * 5, 0);
            var far = Parked(VehicleKind.Truck);
            player.Teleport(bay + Vector3.back * 5, 0);
            yield return null;

            car.Damage(StandardHealth);
            yield return new WaitForSeconds(1.5f);
            Assert.That(car == null, Is.True, "the wreck is gone");
            // Five metres from a ten-metre blast is half its damage; the truck is out of range.
            Assert.That(new[] { player.Health, near.Health }, Has.All.EqualTo(40).Within(15));
            Assert.That(far.Health, Is.EqualTo(far.MaxHealth));
            Assert.That(Vector3.Distance(player.transform.position, bay), Is.GreaterThan(6), "the blast throws the player back");
        }

        [UnityTest]
        public IEnumerator HomesHaveStairsAndAMattressAndBoughtFridgeThatHeal()
        {
            var player = game.Players[0];
            var home = player.Home;
            player.Teleport(home.StairFoot, home.Yaw + 180);
            yield return Hold(keys.wKey, 2.5f);
            Assert.That(player.transform.position.y, Is.EqualTo(Home.StoreyHeight).Within(0.3f));

            player.Teleport(home.Fridge, 0);
            yield return null;
            Assert.That(player.Prompt, Is.Null, "a new home has no refrigerator");
            home.Install(Upgrade.Refrigerator);

            foreach (var (place, label) in new[] { (home.Bed, "Sleep"), (home.Fridge, "Eat") })
            {
                player.Teleport(openRoad, 0);
                player.Hit(40, Vector3.zero);
                player.Teleport(place, 0);
                yield return new WaitForSeconds(1.8f);
                Assert.That((player.Health, player.Prompt), Is.EqualTo((60f, label)));
                yield return Tap(keys.enterKey);
                Assert.That(player.Health, Is.EqualTo(Character.MaxHealth));
            }
        }

        [UnityTest]
        public IEnumerator TheHomeComputerSellsFurnishings()
        {
            var player = game.Players[0];
            var home = player.Home;
            player.Teleport(home.Desk, 0);
            yield return null;
            Assert.That(player.Menu, Is.EqualTo(new[] { "Refrigerator   $20", "Couch   $15", "TV   $25", "Second garage spot   $40" }));
            Assert.That(player.Prompt, Is.EqualTo("Buy Refrigerator $20"));

            yield return Tap(keys.enterKey);
            yield return Tap(keys.spaceKey);
            yield return Tap(keys.enterKey);
            yield return Tap(keys.spaceKey);
            yield return null;
            // $50 buys the refrigerator and the couch; the TV is then out of reach.
            Assert.That((home.Owns(Upgrade.Refrigerator), home.Owns(Upgrade.Couch), home.Owns(Upgrade.TV), player.Cash, player.Prompt),
                Is.EqualTo((true, true, false, Player.StartingCash - 35, "Not enough cash")));
            Assert.That(player.Menu[0], Is.EqualTo("Refrigerator   owned"));
            Assert.That(player.transform.position.y, Is.EqualTo(Home.StoreyHeight).Within(0.2f), "choosing with Space doesn't jump");
        }

        [UnityTest]
        public IEnumerator ASecondGarageSpotHoldsASecondVehicle()
        {
            var player = game.Players[0];
            var home = player.Home;
            player.Earn(20000);
            game.Buy(player, VehicleKind.Car);
            Assert.That(game.Refusal(player, VehicleKind.Truck), Is.EqualTo("Garage full"));

            home.Install(Upgrade.GarageSpot);
            game.Buy(player, VehicleKind.Truck);
            yield return new WaitForSeconds(0.5f);
            var parked = game.Vehicles.Where(v => v.Owner == player && v.Kind != VehicleKind.Bicycle).ToList();
            Assert.That(parked.Select(v => v.Kind), Is.EquivalentTo(new[] { VehicleKind.Car, VehicleKind.Truck }));
            Assert.That(parked.Select(v => home.InGarage(v.transform.position)), Has.All.True);
            Assert.That(Vector3.Distance(parked[0].transform.position, parked[1].transform.position), Is.GreaterThan(1.8f));
            Assert.That(game.Refusal(player, VehicleKind.Motorcycle), Is.EqualTo("Garage full"));
        }

        [UnityTest]
        public IEnumerator NothingTakesDamageAtHome()
        {
            var player = game.Players[0];
            var car = Vehicle.Spawn(game, VehicleKind.Car, player.Home.Driveway, 0);
            player.Hit(60, Vector3.forward * 5);
            car.Damage(60);
            yield return null;
            Assert.That((player.Health, player.Tumbling, car.Health), Is.EqualTo((Character.MaxHealth, false, StandardHealth)));
        }

        [UnityTest]
        public IEnumerator PlayersStartWithAnIndestructibleBicycleAtTheirStand()
        {
            var player = game.Players[0];
            var bicycle = game.Vehicles.Single(v => !v.Floats);
            var stand = player.Home.BikeStand;
            Assert.That((bicycle.Kind, bicycle.Owner), Is.EqualTo((VehicleKind.Bicycle, player)));
            Assert.That(bicycle.transform.position, Is.EqualTo(stand).Using(new Vector3EqualityComparer(1)));

            yield return Board(bicycle);
            yield return Hold(keys.wKey, 1.5f);
            Assert.That((player.AvatarVisible, Vector3.Distance(bicycle.transform.position, stand) > 5), Is.EqualTo((true, true)));

            bicycle.Place(openRoad, 0);
            bicycle.Damage(StandardHealth * 5);
            Assert.That(bicycle.Operable, Is.True);
        }

        [UnityTest]
        public IEnumerator CrashingABicycleThrowsItsRider()
        {
            var player = game.Players[0];
            // Pointed at a building 21 metres away, which a bicycle reaches at full speed.
            var bicycle = Vehicle.Spawn(game, VehicleKind.Bicycle, new Vector3(-18, 0, -12), 0);
            yield return Board(bicycle);
            yield return Hold(keys.wKey, 3);

            Assert.That((player.Vehicle, bicycle.Driver, bicycle.Health), Is.EqualTo(((Vehicle)null, (Character)null, StandardHealth)));
            Assert.That(player.Health, Is.InRange(60, 90), "thrown and hurt, the bicycle unharmed");
        }

        [UnityTest, Category("Slow")]
        public IEnumerator GaragesClaimRepairAndReturnOneVehicle()
        {
            game.FuseTime = game.RespawnDelay = 0.5f;
            var player = game.Players[0];
            var home = player.Home;
            var car = Vehicle.Spawn(game, VehicleKind.Car, openRoad, 0);
            car.Damage(60);
            car.Place(home.Garage, home.Yaw);
            yield return new WaitForSeconds(0.5f);
            Assert.That((car.Owner, car.Health), Is.EqualTo((player, StandardHealth)));

            car.Place(openRoad, 0);
            yield return null;
            car.Damage(StandardHealth);
            yield return new WaitForSeconds(2.5f);
            var returned = game.Vehicles.Single(v => v.Kind == VehicleKind.Car);
            Assert.That((car == null, returned.Owner), Is.EqualTo((true, player)));
            Assert.That(returned.transform.position, Is.EqualTo(home.Garage).Using(new Vector3EqualityComparer(1)));

            // Parking something else in the garage swaps which vehicle is the player's.
            returned.Place(openRoad, 0);
            var truck = Vehicle.Spawn(game, VehicleKind.Truck, home.Garage, home.Yaw);
            yield return new WaitForSeconds(0.5f);
            Assert.That((returned.Owner, truck.Owner), Is.EqualTo(((Player)null, player)));
        }

        [UnityTest]
        public IEnumerator BoughtVehiclesAreDeliveredHomeWhileThereIsRoomAndCash()
        {
            var player = game.Players[0];
            var home = player.Home;
            IEnumerator Shop(VehicleKind kind, string offer)
            {
                player.Teleport(game.Layout.Displays.First(d => d.kind == kind).position + Vector3.forward * 3.5f, 180);
                yield return null;
                Assert.That(player.Prompt, Is.EqualTo(offer));
                yield return Tap(keys.enterKey);
            }

            player.Spend(player.Cash);
            Assert.That(game.PriceTags.Select(tag => tag.text), Is.EqualTo(new[]
                {
                    "Bicycle  $100", "Motorcycle  $1,000", "Sport bike  $4,000", "Car  $3,000", "Sports car  $8,000", "Truck  $5,000", "Helicopter  $10,000",
                    "Scooter  $600", "Pickup  $4,000", "Van  $4,500", "Bus  $9,000", "Go-kart  $800", "Quad bike  $1,500", "Taxi  $3,500", "SUV  $5,500",
                    "Limousine  $12,000", "Rowboat  $500", "Speedboat  $6,000", "Jet ski  $2,500",
                }));
            yield return Shop(VehicleKind.Car, "Not enough cash");
            Assert.That(game.Vehicles.Where(v => !v.Floats).Select(v => v.Kind), Is.EqualTo(new[] { VehicleKind.Bicycle }));

            player.Earn(Game.Price(VehicleKind.Car) + Game.Price(VehicleKind.Helicopter));
            yield return Shop(VehicleKind.Car, "Buy Car $3000");
            yield return Shop(VehicleKind.Helicopter, "Buy Helicopter $10000");
            yield return Shop(VehicleKind.Truck, "Garage full");
            yield return Shop(VehicleKind.Helicopter, "Roof pad full");
            yield return Shop(VehicleKind.Bicycle, "Bicycle stand full");

            var owned = game.Vehicles.Where(v => v.Owner == player).ToDictionary(v => v.Kind, v => v.transform.position);
            Assert.That(owned.Keys, Is.EquivalentTo(new[] { VehicleKind.Bicycle, VehicleKind.Car, VehicleKind.Helicopter }));
            Assert.That(new[] { owned[VehicleKind.Car], owned[VehicleKind.Helicopter] },
                Is.EqualTo(new[] { home.Garage, home.Roof }).Using(new Vector3EqualityComparer(1)));
            Assert.That(player.Cash, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator DeepWaterHurtsPeopleAndFloodsVehicles()
        {
            float Bed(float x) => -(x - Town.Shore) * Town.SeaDepth / (Town.HalfSize - Town.Shore);
            var player = game.Players[0];
            player.Teleport(new Vector3(186, Bed(186) + 0.1f, 0), 0);
            var sunk = Vehicle.Spawn(game, VehicleKind.Car, new Vector3(180, Bed(180) + 0.1f, 20), 0);
            var paddling = Vehicle.Spawn(game, VehicleKind.Car, new Vector3(163, Bed(163) + 0.1f, -20), 0);
            yield return new WaitForSeconds(1);

            // A second under: 15 health for a person over their neck, 25 for a vehicle over its wheels.
            Assert.That(player.Health, Is.EqualTo(85).Within(5));
            Assert.That(sunk.Health, Is.EqualTo(75).Within(8));
            Assert.That((paddling.Health, player.Tumbling), Is.EqualTo((StandardHealth, false)));
        }

        [UnityTest]
        public IEnumerator PointingAndClickingOnTheMapSetsTheDestination()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            var player = game.Players[0];
            var store = game.Layout.Store;
            yield return Tap(keys.mKey);
            yield return null;

            Set(mouse.position, player.MapScreenPoint(store), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(player.MapCursor, Is.EqualTo(store).Using(new Vector3EqualityComparer(3)));

            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.That(player.MapOpen, Is.True);
            Assert.That(player.Destination.Value, Is.EqualTo(store).Using(new Vector3EqualityComparer(3)));
        }

        [UnityTest]
        public IEnumerator OnATouchscreenTheMapIsOnlyTouched()
        {
            InputSystem.AddDevice<Touchscreen>();
            var player = game.Players[0];
            IEnumerator Touch(int finger, Vector2 at, Vector2? to = null)
            {
                BeginTouch(finger, at, queueEventOnly: true);
                yield return null;
                if (to is { } slid) MoveTouch(finger, slid, queueEventOnly: true);
                yield return new WaitForSeconds(to == null ? 0 : 0.3f);
                EndTouch(finger, to ?? at, queueEventOnly: true);
                yield return null;
                yield return null;
            }
            yield return Touch(1, TouchPad.Area(TouchPad.Button.Map).center);
            yield return null;
            // A touch on the map chooses that place and leaves the map up; a second touch chooses again.
            var (store, market) = (game.Layout.Store, game.Layout.FishMarket.SellSpot);
            yield return Touch(2, player.MapScreenPoint(store));
            var first = (player.MapOpen, Vector3.Distance(player.Destination ?? default, store) < 4);
            yield return Touch(3, player.MapScreenPoint(market));
            var second = (player.MapOpen, Vector3.Distance(player.Destination ?? default, market) < 4);

            // Two fingers spreading zoom in, and choose nothing; one finger sliding then moves the map, and chooses nothing.
            var middle = new Vector2(Screen.width * 0.5f, Screen.height * 0.45f);
            var apart = Vector2.right * Screen.height * 0.08f;
            BeginTouch(4, middle - apart, queueEventOnly: true);
            yield return null;
            BeginTouch(5, middle + apart, queueEventOnly: true);
            yield return null;
            MoveTouch(5, middle + apart * 3, queueEventOnly: true);
            yield return null;
            EndTouch(5, middle + apart * 3, queueEventOnly: true);
            yield return null;
            EndTouch(4, middle - apart, queueEventOnly: true);
            yield return null;
            yield return null;
            var zoomed = (player.MapZoom > 1.5f, player.MapPan == Vector3.zero);
            yield return Touch(6, middle, middle + Vector2.up * Screen.height * 0.1f);
            var slid = (player.MapPan.magnitude > 5, Vector3.Distance(player.Destination ?? default, market) < 4);
            // Zoomed and slid, a touch still chooses the place under the finger; the Map button puts the map away, as it was.
            yield return Touch(7, player.MapScreenPoint(store));
            var third = Vector3.Distance(player.Destination ?? default, store) < 4;
            yield return Touch(8, TouchPad.Area(TouchPad.Button.Map).center);
            var shut = (player.MapOpen, player.MapZoom);
            Assert.That((first, second, zoomed, slid, third, shut), Is.EqualTo(((true, true), (true, true), (true, true), (true, true), true, (false, 1f))));
        }

        [UnityTest]
        public IEnumerator TheMapMarksOtherPlayersAndPointsToThoseBeyondIt()
        {
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Gamepad>();
            yield return null;
            var (me, friend) = (game.Players[0], game.Players[1]);
            me.Teleport(openRoad, 0);
            friend.Teleport(openRoad + new Vector3(30, 0, 40), 0);
            yield return null;
            var near = me.MapMark(friend);
            // Far off the small map, the friend's arrow waits on its rim in their direction.
            friend.Teleport(openRoad + new Vector3(150, 0, 300), 0);
            yield return null;
            var (rim, toFriend) = (me.MapMark(friend) - Vector3.ProjectOnPlane(me.transform.position, Vector3.up), Vector3.ProjectOnPlane(friend.transform.position - me.transform.position, Vector3.up));
            Assert.That((Vector3.Distance(near, openRoad + new Vector3(30, 0, 40)) < 1, Mathf.Round(Mathf.Max(Mathf.Abs(rim.x), Mathf.Abs(rim.z))), Vector3.Angle(rim, toFriend) < 1), Is.EqualTo((true, 76f, true)));
        }

        [UnityTest]
        public IEnumerator StreetFurnitureStopsACarAndKerbsDoNot()
        {
            // A lamp on a street of the grid that runs north, well clear of its junctions.
            var posts = Object.FindObjectsByType<CapsuleCollider>().Where(post => post.name.EndsWith(" post")).ToList();
            var lamp = posts.First(post => post.name.StartsWith("StreetLamp") && Mathf.Abs(post.transform.position.x) < 12 && post.transform.position.z is > 20 and < 30);
            var car = Parked(VehicleKind.Car);
            car.Place(lamp.transform.position - Vector3.forward * 14, 0);
            yield return Board(car);
            yield return Hold(keys.wKey, 2.5f);
            var (stopped, hit) = (car.transform.position.z < lamp.transform.position.z, car.LastCrash);
            yield return Tap(keys.enterKey);

            // Off open ground and over a street's kerb at speed: a bump, never a crash.
            var other = Parked(VehicleKind.SportsCar);
            other.Place(openRoad + new Vector3(35, 0, 0), 90);
            yield return Board(other);
            yield return Hold(keys.wKey, 2);
            Assert.That((stopped, hit?.Split(' ')[0], other.transform.position.x > 116, other.LastCrash, other.Health == other.MaxHealth, string.Join(",", posts.Select(post => post.name.Split(' ')[0]).Distinct().OrderBy(name => name))),
                Is.EqualTo((true, "StreetLamp", true, (string)null, true, "Bin,Hydrant,StreetLamp")));
        }

        [UnityTest]
        public IEnumerator ATownStartedInPlaceOfAnotherKeepsItsOwnWater()
        {
            // As a join does it: the old town is told to go, and the new one is built before it has gone.
            Object.Destroy(game.gameObject);
            game = new GameObject("Game").AddComponent<Game>();
            yield return null;
            yield return null;
            // A renderer left holding a destroyed material is drawn magenta.
            var bare = Object.FindObjectsByType<Renderer>().Where(part => part.sharedMaterials.Any(material => material == null)).Select(part => part.name).Distinct();
            Assert.That(string.Join(",", bare), Is.EqualTo(""));
        }

        [UnityTest]
        public IEnumerator ACarTurnsLessSharplyTheFasterItGoes()
        {
            var car = Parked(VehicleKind.Car);
            var rates = new List<float>();
            foreach (var seconds in new[] { 0.6f, 2.2f })
            {
                // Up the middle of a street, with room ahead to be still on it when the wheel goes over.
                car.Place(new Vector3(60, 0, -55), 0);
                yield return Board(car);
                yield return Hold(keys.wKey, seconds);
                // Full lock for a moment, coasting.
                var (before, speed) = (car.transform.eulerAngles.y, car.Speed);
                Press(keys.dKey, queueEventOnly: true);
                // Once the wheel has come right over.
                yield return new WaitForSeconds(0.4f);
                (before, speed) = (car.transform.eulerAngles.y, car.Speed);
                yield return new WaitForSeconds(0.25f);
                rates.Add(Mathf.DeltaAngle(before, car.transform.eulerAngles.y) / 0.25f * Mathf.Deg2Rad * speed);
                Release(keys.dKey, queueEventOnly: true);
                yield return null;
                yield return Hold(keys.spaceKey, 2.5f);
                yield return Tap(keys.enterKey);
                yield return null;
            }
            // Slow, it turns as fast as its steering goes; flat out, only as hard as its tyres can throw it sideways.
            var spec = VehicleSpecs.Of(VehicleKind.Car);
            Assert.That((rates[0] > 3 && rates[0] < Vehicle.Cornering * 1.15f, rates[1] < Vehicle.Cornering * 1.15f, rates[1] > Vehicle.Cornering * 0.7f, spec.Turning * Mathf.Deg2Rad * spec.TopSpeed > Vehicle.Cornering * 1.5f),
                Is.EqualTo((true, true, true, true)), $"sideways pull slow {rates[0]:0.0}, fast {rates[1]:0.0} m/s2");
        }

        [UnityTest]
        public IEnumerator AGarageSetsItsVehicleSquareWhenTheDoorComesDown()
        {
            var player = game.Players[0];
            var home = player.Home;
            var car = Parked(VehicleKind.Car);
            // Left askew and off its mark, nose inward, with the owner standing in the doorway.
            player.Teleport(home.Driveway, 0);
            car.Place(home.Garage + Quaternion.Euler(0, home.Yaw, 0) * new Vector3(0.9f, 0, -0.6f), home.Yaw + 180 - 25);
            yield return new WaitForSeconds(0.6f);
            var (open, askew) = (home.GarageDoor.Open, Vector3.Distance(car.transform.position, home.Garage) > 0.8f);
            player.Teleport(openRoad, 0);
            yield return new WaitForSeconds(1);
            var off = Vector3.ProjectOnPlane(car.transform.position - home.Garage, Vector3.up).magnitude;
            Assert.That((open, askew, home.GarageDoor.Shut, off < 0.15f, Mathf.Round(Mathf.Abs(Mathf.DeltaAngle(car.transform.eulerAngles.y, home.Yaw))), car.Owner),
                Is.EqualTo((true, true, true, true, 180f, player)));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator ReplacingTheTownLeavesNothingBehind()
        {
            static (int meshes, long megabytes) Held()
            {
                var meshes = Resources.FindObjectsOfTypeAll<Mesh>();
                return (meshes.Length, meshes.Sum(mesh => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh)) >> 20);
            }
            var held = new List<(int meshes, long megabytes)>();
            for (var town = 0; town < 3; town++)
            {
                // As a join does it: the old town is told to go, and the new one is built before it has gone.
                Object.Destroy(game.gameObject);
                game = new GameObject("Game").AddComponent<Game>();
                for (var frame = 0; frame < 600 && !game.Tidied; frame++) yield return null;
                yield return null;
                held.Add(Held());
            }
            // The third town holds no more than the first did: the meshes a town is built from are freed, as is the town before.
            Assert.That((game.Tidied, held[2].meshes <= held[0].meshes + 20, held[2].megabytes <= held[0].megabytes + 10, held[0].megabytes < 450), Is.EqualTo((true, true, true, true)),
                string.Join("  ", held.Select(one => $"{one.meshes} meshes, {one.megabytes} MB")));
        }

        [UnityTest]
        public IEnumerator AToyInHandIsAimedAndABoltRunsOutToWhatItHits()
        {
            var player = game.Players[0];
            player.Teleport(openRoad, 0);
            var target = game.Summon(game.Layout.Roads.NearestWalk(openRoad), 5, waiting: true);
            target.Teleport(openRoad + Vector3.forward * 12, 180);
            yield return null;
            // Empty-handed nothing is aimed. A zapper is aimed at the first thing in its way; a balloon at where it would land.
            var bare = player.Aims().Count;
            player.Pack.Hold(Item.Zapper, Item.Balloon);
            yield return null;
            var aims = player.Aims();
            var onScreen = aims.Select(aim => player.View.WorldToViewportPoint(aim)).All(seen => seen.z > 0 && Mathf.Abs(seen.x - 0.5f) < 0.1f && seen.y is > 0.2f and < 0.8f);
            var (atTarget, landing) = (Vector3.Distance(aims[0], target.transform.position + Vector3.up * 1.2f) < 1.5f, Vector3.Distance(aims[1], openRoad + Vector3.forward * 18));

            // Fired, the bolt starts at the player and runs out to the target, hurts them, and is gone.
            yield return Tap(keys.qKey);
            var bolt = Object.FindAnyObjectByType<Bolt>();
            var leaving = Vector3.Distance(bolt.Tip, player.transform.position);
            yield return new WaitForSeconds(0.2f);
            var (arrived, hurt) = (Vector3.Distance(bolt.Tip, target.transform.position + Vector3.up * 1.2f) < 1.5f, target.Health < Character.MaxHealth);
            yield return new WaitForSeconds(0.4f);
            // In a vehicle, or with a panel up, nothing is aimed.
            player.Open(game.Missions.Notices(player));
            Assert.That((bare, aims.Count, onScreen, atTarget, landing < 1.5f, leaving < 3, arrived, hurt, bolt == null, player.Aims().Count, game.FuseTime),
                Is.EqualTo((0, 2, true, true, true, true, true, true, true, 0, 20f)));
        }

        [UnityTest]
        public IEnumerator AnExplosionThrowsWreckageClearAndLeavesNothingBehind()
        {
            var blast = Blast.Spawn(game.transform, openRoad);
            yield return new WaitForSeconds(0.35f);
            var (flying, thrown, parts) = (blast.Flying, blast.Thrown, blast.transform.childCount);
            yield return new WaitForSeconds(2.5f);
            var (landed, far) = (blast.Flying, blast.Thrown);
            yield return new WaitForSeconds(2.2f);
            // Most of the pieces are in the air at first and well clear once nearly all are down; then it is all gone.
            Assert.That((flying > Blast.Chunks / 2, thrown > 1.5f, parts > 25, landed <= 2, far > 4, blast == null), Is.EqualTo((true, true, true, true, true, true)), $"flying {flying}, thrown {thrown:0.0} then {far:0.0}, parts {parts}");
        }

        [UnityTest]
        public IEnumerator TheAboutPageSaysHowTheGameIsDoingOnThisDevice()
        {
            var player = game.Players[0];
            yield return new WaitForSeconds(1.2f);
            player.Open(Panels.Credits(game, player));
            yield return null;
            var rows = player.Panel.Rows().ToDictionary(row => row.Label, row => row.Value ?? "");
            // Real figures, not placeholders: memory in megabytes, and a frame rate once a second has been measured.
            Assert.That((System.Text.RegularExpressions.Regex.IsMatch(rows["Memory"], @"^[1-9]\d+ MB used"), System.Text.RegularExpressions.Regex.IsMatch(rows["Frame rate"], @"^[1-9]\d* a second, slowest \d+$"),
                rows["This device"].Contains("GB"), Vitals.Used > 50, Vitals.Rate.worst <= Vitals.Rate.usual + 1, rows.ContainsKey("Work")), Is.EqualTo((true, true, true, true, true, true)), string.Join(" | ", rows.Select(row => row.Key + ": " + row.Value)));
        }

        [UnityTest]
        public IEnumerator ABalloonBurstsOnAVehicleInItsWay()
        {
            var player = game.Players[0];
            player.Teleport(openRoad, 0);
            var car = Parked(VehicleKind.Car);
            car.Place(openRoad + Vector3.forward * 5, 90);
            yield return null;
            // Thrown as a player throws it, it would come down about 17 m on: well past a car this close.
            var since = Time.time;
            Effect.Lob(game, player, player.transform.position + Vector3.up * 1.4f + Vector3.forward * 0.5f, Vector3.forward * 14 + Vector3.up * 5);
            yield return new WaitForSeconds(1);
            Assert.That((game.Missions.Soaked(car.transform.position, since), game.Missions.Soaked(openRoad + Vector3.forward * 17, since)), Is.EqualTo((true, false)));
        }

        [UnityTest]
        public IEnumerator TheMapMarksAnOwnedVehicleWhereItWasLeft()
        {
            var player = game.Players[0];
            var (car, other) = (Parked(VehicleKind.Car), Parked(VehicleKind.Van));
            car.Owner = player;
            car.Place(openRoad, 90);
            other.Place(openRoad + new Vector3(0, 0, 12), 90);
            player.Teleport(car.transform.position + car.transform.right * (car.HalfWidth + 1.5f), 0);
            yield return null;
            // Their own bicycle is at home and the van isn't theirs, so only the car is marked; not while they drive it.
            var seen = new List<string> { string.Join(",", player.Left.Select(vehicle => vehicle.Kind)) };
            yield return Board(car);
            seen.Add(string.Join(",", player.Left.Select(vehicle => vehicle.Kind)));
            yield return Tap(keys.enterKey);
            yield return new WaitForSeconds(0.3f);
            seen.Add(string.Join(",", player.Left.Select(vehicle => vehicle.Kind)));
            // From far away the mark waits on the small map's rim, toward the car.
            player.Teleport(openRoad + new Vector3(-150, 0, -300), 0);
            yield return null;
            var rim = player.MapMark(car.transform.position) - Vector3.ProjectOnPlane(player.transform.position, Vector3.up);
            Assert.That((string.Join(" | ", seen), Mathf.Round(Mathf.Max(Mathf.Abs(rim.x), Mathf.Abs(rim.z))), Vector3.Angle(rim, Vector3.ProjectOnPlane(car.transform.position - player.transform.position, Vector3.up)) < 1),
                Is.EqualTo(("Car |  | Car", 76f, true)));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator HomeDoorsOpenOnlyForTheirOwner()
        {
            InputSystem.AddDevice<Gamepad>();
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return null;
            var (owner, visitor) = (game.Players[0], game.Players[1]);
            var home = owner.Home;
            var step = home.At(-0.4f, 0, 6);
            float Depth(Player player) => Vector3.Dot(player.transform.position - home.At(0, 0, 0), home.At(0, 0, 1) - home.At(0, 0, 0));

            owner.Teleport(openRoad, 0);
            visitor.Teleport(step, home.Yaw + 180);
            Set(pad.leftStick, Vector2.up, queueEventOnly: true);
            yield return new WaitForSeconds(1.5f);
            Set(pad.leftStick, Vector2.zero, queueEventOnly: true);
            Assert.That((home.FrontDoor.Open, Depth(visitor) > 4), Is.EqualTo((false, true)), "a visitor is kept out");

            visitor.Teleport(home.Driveway, home.Yaw);
            yield return new WaitForSeconds(0.7f);
            Assert.That(home.GarageDoor.Open, Is.False);

            visitor.Teleport(openRoad, 0);
            owner.Teleport(home.Driveway, home.Yaw);
            yield return new WaitForSeconds(0.7f);
            Assert.That(home.GarageDoor.Open, Is.True);

            owner.Teleport(step, home.Yaw + 180);
            yield return Hold(keys.wKey, 1.5f);
            Assert.That(Depth(owner), Is.LessThan(3), "the owner walks straight in");
        }

        [UnityTest]
        public IEnumerator TowerStairsClimbToADoorOntoTheRoof()
        {
            var player = game.Players[0];
            var tower = game.Layout.Towers[0];
            player.Teleport(tower.StairFoot, 0);
            yield return Hold(keys.wKey, 1.6f);
            Assert.That(player.transform.position.y, Is.EqualTo(Tower.Storey).Within(0.3f));

            player.Teleport(tower.RoofLanding, 90);
            yield return Hold(keys.wKey, 1.2f);
            var outside = player.transform.position - tower.Center;
            // Being out on the roof past the hut wall means the door let the player through.
            Assert.That(outside.x, Is.GreaterThan(-5));
            Assert.That(outside.y, Is.EqualTo(tower.RoofHeight).Within(0.3f));
        }

        [UnityTest]
        public IEnumerator ElevatorsGoToTheChosenFloorAndCanBeCalled()
        {
            var player = game.Players[0];
            var lift = game.Layout.Towers[0].Lift;
            var shaft = lift.transform.position;
            WaitForSeconds Ride(int floors) => new(floors * Tower.Storey / Elevator.Speed + 0.5f);

            player.Teleport(shaft, 0);
            yield return null;
            yield return Tap(keys.spaceKey);
            yield return Tap(keys.spaceKey);
            Assert.That((player.LiftChoice, player.Prompt), Is.EqualTo((2, "Go to floor 2")));
            yield return Tap(keys.enterKey);
            yield return Ride(2);
            Assert.That((lift.Floor, player.Health), Is.EqualTo((2, Character.MaxHealth)));
            Assert.That(player.transform.position.y, Is.EqualTo(2 * Tower.Storey).Within(0.3f));

            yield return Tap(keys.leftShiftKey);
            yield return Tap(keys.leftShiftKey);
            Assert.That(player.Prompt, Is.EqualTo("Go to floor G"));
            yield return Tap(keys.enterKey);
            yield return Ride(2);
            Assert.That(lift.Floor, Is.EqualTo(0));
            Assert.That(player.transform.position.y, Is.EqualTo(0).Within(0.3f));

            player.Teleport(shaft + new Vector3(0, Tower.Storey, 2.1f), 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Call elevator"));
            yield return Tap(keys.enterKey);
            yield return Ride(1);
            Assert.That(lift.Floor, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TheInventoryMovesThingsBetweenHandsAndBackpack()
        {
            var player = game.Players[0];
            var pack = player.Pack;
            pack.Add(Item.FishingPole);
            pack.Add(Item.Fish, 2);
            Assert.That(pack.Add(Item.Burger), Is.False, "shop goods can't be packed");

            yield return Tap(keys.iKey);
            string Offer() => player.Panel.Rows()[player.Panel.Choice].Hint;
            Assert.That(player.Panel.Rows().Select(row => row.Label), Is.EqualTo(new[] { "Left hand: empty", "Right hand: empty", "Fishing pole x1", "Fish x2", "Backpack: 3 of 20 used", "Close" }));

            // Take the pole, then a fish: each goes to a free hand, right first.
            yield return Tap(keys.spaceKey);
            yield return Tap(keys.spaceKey);
            Assert.That(Offer(), Is.EqualTo("Take Fishing pole"));
            yield return Tap(keys.enterKey);
            yield return Tap(keys.enterKey);
            Assert.That((pack.Left, pack.Right, pack.Packed), Is.EqualTo(((Item?)Item.Fish, (Item?)Item.FishingPole, 1)));

            // Put the pole back from the right hand.
            yield return Tap(keys.leftShiftKey);
            Assert.That(Offer(), Is.EqualTo("Put Fishing pole in backpack"));
            yield return Tap(keys.enterKey);
            Assert.That((pack.Left, pack.Right, pack.Packed), Is.EqualTo(((Item?)Item.Fish, (Item?)null, 2)));

            // The dialog holds the player still until its Close row, or the inventory button again, shuts it.
            var stood = player.transform.position;
            yield return Hold(keys.dKey, 0.4f);
            for (var i = 0; i < 4; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That((player.Panel, Vector3.Distance(player.transform.position, stood) < 0.1f), Is.EqualTo(((Panel)null, true)));
            yield return Tap(keys.iKey);
            yield return Tap(keys.iKey);
            Assert.That(player.Panel, Is.Null);
        }

        [UnityTest, Category("Slow")]
        public IEnumerator FishingFromTheShoreCatchesFish()
        {
            game.BiteWait = Vector2.one * 0.4f;
            game.FishRestock = 1;
            game.RareCatch = 0;
            var player = game.Players[0];
            IEnumerator Catch()
            {
                yield return Tap(keys.rKey);
                yield return new WaitForSeconds(0.6f);
                yield return Tap(keys.rKey);
                yield return ReelIn();
            }

            player.Pack.Give(Item.FishingPole);

            player.Teleport(openRoad, 90);
            yield return Tap(keys.rKey);
            Assert.That((player.Fishing, player.Message), Is.EqualTo((false, "Cast into the water to fish")));

            player.Teleport(new Vector3(Town.Shore, 0, 0), 90);
            yield return Tap(keys.rKey);
            Assert.That((player.Fishing, player.Tip), Is.EqualTo((true, "Waiting for a bite...")));
            yield return new WaitForSeconds(0.6f);
            Assert.That(player.Tip, Is.EqualTo("Bite! Press R"));
            yield return Tap(keys.rKey);
            yield return ReelIn();
            Assert.That((player.Fishing, player.Message, player.Pack.Count(Item.Fish)), Is.EqualTo((false, "Caught a fish", 1)));

            // Fishing the patch out empties it until it restocks.
            for (var caught = 1; caught < FishingArea.FullStock; caught++) yield return Catch();
            yield return Tap(keys.rKey);
            Assert.That((player.Pack.Count(Item.Fish), player.Fishing, player.Message),
                Is.EqualTo((FishingArea.FullStock, false, "No fish here. Cast into a bright patch")));
            yield return new WaitForSeconds(1.5f);
            yield return Tap(keys.rKey);
            Assert.That(player.Fishing, Is.True);
        }

        [UnityTest]
        public IEnumerator TheFishMarketSellsAPoleAndBuysFish()
        {
            var player = game.Players[0];
            var market = game.Layout.FishMarket;
            player.Teleport(market.PoleSpot, 180);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Buy fishing pole $1"));
            yield return Tap(keys.enterKey);
            yield return null;
            Assert.That((player.Cash, player.Pack.Right, player.Prompt),
                Is.EqualTo((Player.StartingCash - 1, (Item?)Item.FishingPole, "You have a fishing pole")), "it goes straight to a free hand");

            player.Pack.Add(Item.Fish, 3);
            player.Hit(50, Vector3.zero);
            player.Teleport(market.SellSpot, 180);
            yield return null;
            Assert.That((player.Prompt, player.Health), Is.EqualTo(("Sell 3 fish for $60", Character.MaxHealth)), "and it is damage-free inside");
            yield return Tap(keys.enterKey);
            Assert.That((player.Cash, player.Pack.Count(Item.Fish)), Is.EqualTo((Player.StartingCash - FishMarket.PolePrice + 3 * FishMarket.FishPrice, 0)));
        }

        /// At a spot: checks the prompt, then presses a key.
        IEnumerator At(Vector3 spot, string prompt, UnityEngine.InputSystem.Controls.KeyControl key)
        {
            game.Players[0].Teleport(spot, 0);
            yield return null;
            Assert.That(game.Players[0].Prompt, Is.EqualTo(prompt));
            yield return Tap(key);
        }

        [UnityTest, Category("Slow")]
        public IEnumerator AShiftPaysForOrdersServedAtTheDinerTheGroceryAndTheCafe()
        {
            game.ShiftLength = 6;
            var player = game.Players[0];
            foreach (var (job, first, second) in new[] { (game.Layout.Diner, "Burger", "Fries"), (game.Layout.Grocery, "Apple", "Bread"), (game.Layout.Cafe, "Coffee", "Cake") })
            {
                var paid = player.Cash;
                player.Pack.Give(Item.FishingPole);
                yield return At(job.StartSpot, "Start shift", keys.enterKey);
                yield return Tap(keys.iKey);
                Assert.That((player.Pack.Right, player.Pack.Has(Item.FishingPole), player.InventoryOpen),
                    Is.EqualTo(((Item?)null, true, false)), "hands are emptied into a backpack that stays shut");
                yield return new WaitForSeconds(1.8f);
                Assert.That(player.Status + "|" + player.Brief, Does.Match(@"^Shift: 0 orders   0:0\d\|SHIFT\n(.|\n)*Walk out of the building"));

                // The first customer wants the first thing on the list. Once the order is taken there is no prompt,
                // only the item over their head: fetch it and hand it over with the hand holding it.
                yield return At(job.Counter[0], "Take order", keys.enterKey);
                yield return At(job.Stations[0], $"Pick up {first}", keys.enterKey);
                yield return At(job.Counter[0], null, keys.rKey);
                Assert.That((job.Served, player.Pack.Right), Is.EqualTo((1, (Item?)null)));

                // Something picked up by mistake goes in the bin.
                yield return At(job.Stations[1], $"Pick up {second}", keys.enterKey);
                yield return At(job.Bin, "Bin", keys.rKey);
                Assert.That((player.Pack.Right, job.Failed), Is.EqualTo(((Item?)null, 0)));

                yield return new WaitForSeconds(5);
                Assert.That((job.Worker, player.Status, player.Cash, player.Message),
                    Is.EqualTo(((Player)null, (string)null, paid + ServiceJob.Pay, "Shift over: 1 orders, $15")));
                player.Pack.RemoveAll(Item.FishingPole);
            }
        }

        [UnityTest, Category("Slow")]
        public IEnumerator TheIceCreamShopIsARoomInItsBuildingThatSellsAConeAndPaysForScoopsServed()
        {
            game.ShiftLength = 9;
            var (player, layout) = (game.Players[0], game.Layout);
            var job = layout.IceCream;
            var hotel = layout.District.Map.buildings.First(building => building.name == IceCream.Building);
            Vector2 first = new(hotel.outline[0], hotel.outline[1]), along = (new Vector2(hotel.outline[2], hotel.outline[3]) - first).normalized, inward = new(along.y, -along.x);
            Vector3 Point(float s, float t) => new(hotel.x + first.x + along.x * s + inward.x * t, 0, hotel.z + first.y + along.y * s + inward.y * t);
            float Depth() => Vector2.Dot(new Vector2(player.transform.position.x - hotel.x, player.transform.position.z - hotel.z) - first, inward);
            var yaw = Mathf.Atan2(inward.x, inward.y) * Mathf.Rad2Deg;

            // The doorway is the only way in from the street: a walk at the window beside it stops at the glass.
            foreach (var (s, inside) in new[] { (3f, true), (6f, false) })
            {
                player.Teleport(Point(s, -1.5f), yaw);
                yield return Hold(keys.wKey, 0.7f);
                Assert.That(Depth() > 0.3f, Is.EqualTo(inside), $"walking at the front {s} m along");
            }
            player.Hit(60, Vector3.zero);
            foreach (var spot in job.Stations.Concat(job.Counter).Append(job.StartSpot).Append(job.Bin).Append(layout.IceCreamTill))
                Assert.That(Vector3.Distance(spot, Point(4.75f, 4.5f)), Is.LessThan(5.5f), "everything is in the room behind the building's own front");

            var paid = player.Cash;
            yield return new WaitForSeconds(1.8f);
            yield return At(layout.IceCreamTill, "Buy an ice cream $5", keys.enterKey);
            Assert.That((player.Health, player.Cash), Is.EqualTo((Character.MaxHealth, paid - IceCream.Price)));

            paid = player.Cash;
            yield return At(job.StartSpot, "Start shift", keys.enterKey);
            yield return new WaitForSeconds(1.8f);
            // The first customer wants one scoop of vanilla, the second two of chocolate: a scoop at a time, at its own tub.
            yield return At(job.Counter[0], "Take order", keys.enterKey);
            yield return At(job.Stations[0], "Scoop vanilla", keys.enterKey);
            yield return At(job.Counter[0], null, keys.rKey);
            yield return At(job.Counter[1], "Take order", keys.enterKey);
            yield return At(job.Stations[1], "Scoop chocolate", keys.enterKey);
            yield return At(job.Stations[1], "Add a scoop of chocolate", keys.enterKey);
            Assert.That(player.Pack.Right, Is.EqualTo((Item?)Item.Chocolate2));
            yield return At(job.Counter[1], null, keys.rKey);
            Assert.That((job.Served, job.Failed, player.Pack.Right), Is.EqualTo((2, 0, (Item?)null)));

            // One scoop where three were asked for is the wrong order.
            yield return new WaitForSeconds(1.8f);
            yield return At(job.Counter[0], "Take order", keys.enterKey);
            yield return At(job.Stations[2], "Scoop strawberry", keys.enterKey);
            yield return At(job.Counter[0], null, keys.rKey);
            Assert.That((job.Failed, player.Message), Is.EqualTo((1, "Wrong order! Shift cut short")));

            yield return new WaitForSeconds(5);
            Assert.That((job.Worker, player.Cash, player.Message), Is.EqualTo(((Player)null, paid + 2 * ServiceJob.Pay, "Shift over: 2 orders, $30")));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator LettingCustomersDownHalvesTheShift()
        {
            game.ShiftLength = 40;
            game.CustomerPatience = 3;
            var player = game.Players[0];
            var diner = game.Layout.Diner;

            yield return At(diner.StartSpot, "Start shift", keys.enterKey);
            yield return new WaitForSeconds(1.8f);
            yield return At(diner.Counter[0], "Take order", keys.enterKey);
            yield return At(diner.Stations[1], "Pick up Fries", keys.enterKey);
            yield return At(diner.Stations[0], "Pick up Burger", keys.enterKey);
            Assert.That((player.Pack.Right, player.Pack.Left, player.Tip), Is.EqualTo(((Item?)Item.Fries, (Item?)Item.Burger, (string)null)));

            // The burger they want is in the left hand; the right hand gives them fries.
            yield return At(diner.Counter[0], null, keys.rKey);
            Assert.That((diner.Failed, diner.Served, player.Pack.Right, player.Pack.Left, player.Message),
                Is.EqualTo((1, 0, (Item?)null, (Item?)Item.Burger, "Wrong order! Shift cut short")));
            Assert.That(diner.Remaining, Is.InRange(15, 20), "about half of the 37 seconds that were left");

            // The other customer was never attended to, and runs out of patience.
            yield return new WaitForSeconds(3);
            Assert.That((diner.Failed, player.Message), Is.EqualTo((2, "Too slow! Shift cut short")));
            Assert.That(diner.Remaining, Is.InRange(4, 10));
        }

        [UnityTest]
        public IEnumerator LaddersClimbToTheRoofAndBackDown()
        {
            var player = game.Players[0];
            var home = player.Home;
            player.Teleport(home.At(-5.6f, 0, -2.5f), home.Yaw + 90);
            yield return Hold(keys.wKey, 2.6f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(player.transform.position.y, Is.EqualTo(Home.RoofHeight).Within(0.3f));
            Assert.That(Vector3.Distance(player.transform.position, home.Roof), Is.LessThan(5.5f));

            // Back down: stand at the top of the ladder and pull back. Arriving unhurt means it was a climb, not a fall.
            player.Teleport(home.At(-4.6f, Home.RoofHeight, -2.5f), home.Yaw + 90);
            yield return Hold(keys.sKey, 2.6f);
            Assert.That(player.transform.position.y, Is.LessThan(0.3f));
            Assert.That((player.Health, player.Tumbling), Is.EqualTo((Character.MaxHealth, false)));
        }

        [Test]
        public void RoutesFollowTheRoadGrid()
        {
            Vector3 from = new(-88, 0, -20), to = new(40, 0, 95);
            var route = Routing.Route(game.Layout.Roads, from, to);
            var legs = route.Zip(route.Skip(1), (a, b) => b - a).ToList();
            bool OnRoad(Vector3 point) => Town.RoadLines.Contains(point.x) || Town.RoadLines.Contains(point.z);

            Assert.That((route[0], route[^1]), Is.EqualTo((from, to)));
            Assert.That(legs.Select(leg => leg.x == 0 || leg.z == 0), Has.All.True, "every leg runs along one axis");
            Assert.That(route.Skip(1).SkipLast(1).Select(OnRoad), Has.All.True, "everything between the ends is on a road");
            var manhattan = Mathf.Abs(to.x - from.x) + Mathf.Abs(to.z - from.z);
            Assert.That(legs.Sum(leg => leg.magnitude), Is.InRange(manhattan, manhattan + 60));
        }

        [UnityTest]
        public IEnumerator ChoosingADestinationOnTheMapPlotsARouteUntilArrival()
        {
            var player = game.Players[0];
            var store = game.Layout.Store;
            yield return Tap(keys.mKey);
            Assert.That(player.MapOpen, Is.True);

            // Space steps through landmarks: home first, then the store.
            yield return Tap(keys.spaceKey);
            yield return Tap(keys.spaceKey);
            yield return Tap(keys.enterKey);
            // The map stays up to show the route until the key that opened it is pressed again.
            Assert.That((player.MapOpen, player.Destination), Is.EqualTo((true, (Vector3?)store)));
            yield return Tap(keys.mKey);
            Assert.That(player.MapOpen, Is.False);
            Assert.That((player.Route[^1], player.Route.Count > 3), Is.EqualTo((store, true)));

            player.Teleport(store + Vector3.right * 3, 0);
            yield return null;
            yield return null;
            Assert.That((player.Destination, player.Route), Is.EqualTo(((Vector3?)null, (List<Vector3>)null)));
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
            var car = Parked(VehicleKind.Car);
            yield return Board(VehicleKind.Car);
            car.Damage(StandardHealth);
            var parked = car.transform.position;

            yield return Hold(keys.wKey, 1);
            Assert.That((car.Operable, Vector3.Distance(car.transform.position, parked) < 0.5f), Is.EqualTo((false, true)));

            yield return Tap(keys.enterKey);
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

        [UnityTest]
        public IEnumerator TownspeopleGetTheirOwnLooksAndOutfits()
        {
            game.Populate(30, 0);
            yield return null;
            var people = game.Townspeople;
            var dressed = people.All(p => p.Worn.Any(g => g.Slot == Slot.Top) && p.Worn.Any(g => g.Style == Style.Dress || g.Slot == Slot.Bottom));
            var different = people.Select(p => string.Join(",", p.Worn.Select(g => g.Name)) + p.Look.Skin + p.Look.Hair + p.Look.Height).Distinct().Count();
            Assert.That((dressed, different), Is.EqualTo((true, people.Count)));
        }

        [UnityTest]
        public IEnumerator TheMirrorChangesAppearanceAndName()
        {
            var player = game.Players[0];
            player.Teleport(player.Home.Mirror, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Mirror"));
            yield return Tap(keys.enterKey);
            var stood = player.transform.position;

            // Name row: D picks the first ready-made name, Enter starts typing and ends it.
            yield return Tap(keys.dKey);
            yield return Tap(keys.enterKey);
            InputSystem.QueueTextEvent(keys, 'x');
            yield return null;
            yield return Tap(keys.enterKey);
            // Height stops at the tallest; skin colours wrap round.
            yield return Tap(keys.sKey);
            for (var i = 0; i < 3; i++) yield return Tap(keys.dKey);
            yield return Tap(keys.sKey);
            yield return Tap(keys.sKey);
            yield return Tap(keys.aKey);
            Assert.That((player.Look.Name, player.Look.Height, player.Look.Skin), Is.EqualTo(("Alexx", 4, Looks.Skins.Length - 1)));
            Assert.That(player.transform.Find("Model").localScale.y, Is.EqualTo(Looks.Heights[4]).Within(0.001f));
            Assert.That(Vector3.ProjectOnPlane(player.transform.position - stood, Vector3.up).magnitude, Is.LessThan(0.05f), "the keys work the panel, not the legs");

            for (var i = 0; i < 4; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That(player.Panel, Is.Null);
        }

        [UnityTest]
        public IEnumerator ClothesAreBoughtWornAndChangedAtTheWardrobe()
        {
            var player = game.Players[0];
            var beanie = new Garment(Style.Beanie, 1);
            player.Teleport(game.Layout.ClothesCounter, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Browse clothes"));
            // Kind to beanie, colour to blue, buy, leave.
            foreach (var key in new[] { keys.enterKey, keys.dKey, keys.sKey, keys.dKey, keys.sKey, keys.enterKey, keys.sKey, keys.enterKey }) yield return Tap(key);
            Assert.That((player.Cash, player.Closet.Contains(beanie), player.Worn.Contains(beanie), player.Panel),
                Is.EqualTo((Player.StartingCash - beanie.Price, true, true, (Panel)null)));

            player.Closet.Add(new Garment(Style.Dress, 0));
            player.Teleport(player.Home.Wardrobe, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Wardrobe"));
            // Hat off; then the dress, which takes the place of top and bottom.
            foreach (var key in new[] { keys.enterKey, keys.dKey, keys.sKey, keys.dKey }) yield return Tap(key);
            Assert.That(player.Worn.Select(g => g.Style), Is.EquivalentTo(new[] { Style.Dress, Style.Sneakers }));
            Assert.That(player.Closet, Does.Contain(beanie));
            // Choosing a bottom changes out of the dress and brings a top back with it.
            yield return Tap(keys.sKey);
            yield return Tap(keys.dKey);
            Assert.That(player.Worn.Select(g => g.Style), Is.EquivalentTo(new[] { Style.Pants, Style.TShirt, Style.Sneakers }));
        }

        Player Restart()
        {
            if (Saves.Folder == null) Saves.Folder = System.IO.Path.Combine(Application.temporaryCachePath, "Saves-" + System.Guid.NewGuid().ToString("N"));
            Object.DestroyImmediate(game.gameObject);
            game = new GameObject("Game").AddComponent<Game>();
            game.Populate(0, 0);
            return game.Players[0];
        }

        [UnityTest]
        public IEnumerator ACharacterIsSavedAndLoadedOnJoining()
        {
            var player = Restart();
            Assert.That(player.Panel.Title, Is.EqualTo("New character"));
            for (var i = 0; i < 7; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That((player.Panel, Saves.All().Count), Is.EqualTo(((Panel)null, 1)));

            var hat = new Garment(Style.SunHat, 3);
            (player.Look.Name, player.Look.Hair) = ("Robin", 3);
            player.Closet.Add(hat);
            player.Worn.Add(hat);
            player.Earn(2000);
            player.Pack.Add(Item.Fish, 2);
            player.Pack.Give(Item.FishingPole);
            player.Home.Install(Upgrade.Couch);
            game.Buy(player, VehicleKind.Motorcycle);
            var bike = game.Vehicles.First(v => v.Kind == VehicleKind.Motorcycle);
            bike.Repaint(6);
            bike.Tuning[(int)Tune.Engine] = 2;
            game.SaveAll();

            player = Restart();
            yield return null;
            Assert.That((player.Panel.Title, player.Home.Owns(Upgrade.Couch)), Is.EqualTo(("Choose a character", false)));
            yield return Tap(keys.enterKey);
            Assert.That((player.Panel, player.Look.Name, player.Look.Hair, player.Cash, player.Worn.Contains(hat), player.Closet.Count),
                Is.EqualTo(((Panel)null, "Robin", 3, Player.StartingCash + 1000, true, 4)));
            Assert.That((player.Pack.Count(Item.Fish), player.Pack.Holding(Item.FishingPole), player.Home.Owns(Upgrade.Couch)), Is.EqualTo((2, true, true)));
            Assert.That(game.Vehicles.Where(v => v.Owner == player).Select(v => (v.Kind, v.PaintIndex, v.Tuning[(int)Tune.Engine])),
                Is.EquivalentTo(new[] { (VehicleKind.Bicycle, -1, 0), (VehicleKind.Motorcycle, 6, 2) }));
        }

        [UnityTest]
        public IEnumerator ASavedCharacterIsDeletedOnlyAfterAWarning()
        {
            Restart();
            Saves.Write(new CharacterSave { Id = "robin", Look = new Appearance { Name = "Robin" }, Closet = Looks.Starter(0), Worn = Looks.Starter(0) });
            var player = Restart();
            // Down to "Delete a character...", then choose Robin.
            foreach (var key in new[] { keys.sKey, keys.sKey, keys.enterKey, keys.enterKey }) yield return Tap(key);
            Assert.That((player.Panel.Title, player.Panel.Rows()[player.Panel.Choice].Label, Saves.All().Count), Is.EqualTo(("Delete Robin?", "Keep Robin", 1)));

            yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That(Saves.All(), Is.Empty);
            Assert.That(player.Panel.Rows().Select(row => row.Label), Is.EqualTo(new[] { "New character" }));
        }

        [UnityTest]
        public IEnumerator PlayersSitOnBenchesAndAtTheComputer()
        {
            var player = game.Players[0];
            var bench = game.Layout.Seats.First(seat => seat.Public);
            player.Teleport(bench.StandAt, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Sit"));
            yield return Tap(keys.enterKey);
            yield return Hold(keys.wKey, 0.5f);
            Assert.That((player.Sitting, bench.Sitter, player.Prompt, Vector3.Distance(player.transform.position, bench.Position) < 0.01f),
                Is.EqualTo((bench, (Character)player, "Stand up", true)));
            yield return Tap(keys.enterKey);
            Assert.That((player.Sitting, bench.Sitter, Vector3.Distance(player.transform.position, bench.StandAt) < 0.3f), Is.EqualTo(((Seat)null, (Character)null, true)));

            // From the desk chair the computer's list is in reach, with a way to get up at the end of it.
            player.Sit(player.Home.Chair);
            yield return null;
            Assert.That(player.Menu, Is.EqualTo(new[] { "Refrigerator   $20", "Couch   $15", "TV   $25", "Second garage spot   $40", "Stand up" }));
            yield return Tap(keys.enterKey);
            for (var i = 0; i < 4; i++) yield return Tap(keys.spaceKey);
            yield return Tap(keys.enterKey);
            Assert.That((player.Home.Owns(Upgrade.Refrigerator), player.Sitting), Is.EqualTo((true, (Seat)null)));
        }

        [UnityTest]
        public IEnumerator TownspeopleRestOnBenchesThenMoveOn()
        {
            game.RestTime = new Vector2(1.5f, 1.5f);
            game.RestChance = 0;
            game.Populate(1, 0);
            var walker = game.Townspeople[0];
            var bench = game.Layout.Seats.First(seat => seat.Public);
            walker.Teleport(bench.StandAt + bench.Facing * 4, 0);
            walker.HeadFor(bench);
            Assert.That(bench.Free, Is.False, "the bench is kept for whoever is walking to it");

            yield return new WaitForSeconds(3);
            Assert.That(walker.Sitting, Is.EqualTo(bench));
            yield return new WaitForSeconds(2);
            Assert.That((walker.Sitting, bench.Free), Is.EqualTo(((Seat)null, true)));
            yield return new WaitForSeconds(2);
            Assert.That(Vector3.Distance(walker.transform.position, bench.StandAt), Is.GreaterThan(1.5f), "they walk on afterwards");
        }

        [UnityTest, Category("Slow")]
        public IEnumerator TheSportModelsOutrunTheRegularOnes()
        {
            var reached = new Dictionary<VehicleKind, float>();
            foreach (var kind in new[] { VehicleKind.Car, VehicleKind.SportsCar, VehicleKind.Motorcycle, VehicleKind.SportBike })
            {
                var vehicle = Parked(kind);
                vehicle.Place(openRoad, 90);
                yield return Board(vehicle);
                yield return Hold(keys.wKey, 2.5f);
                reached[kind] = vehicle.Speed;
                // Stop before getting out, or it counts as bailing out at speed.
                yield return Hold(keys.spaceKey, 2);
                yield return Tap(keys.enterKey);
                vehicle.Place(new Vector3(0, 0, -150), 0);
                yield return new WaitForSeconds(1);
            }
            // Each reaches its own model's top speed, and the sport models' is well above the plain ones'.
            Assert.That(reached.Select(entry => entry.Value / VehicleSpecs.Of(entry.Key).TopSpeed), Has.All.EqualTo(1).Within(0.05f));
            Assert.That((reached[VehicleKind.SportsCar] > reached[VehicleKind.Car] * 1.3f, reached[VehicleKind.SportBike] > reached[VehicleKind.Motorcycle] * 1.3f),
                Is.EqualTo((true, true)));
        }

        [UnityTest]
        public IEnumerator TheAutoShopRepairsRepaintsAndTunesAnOwnedVehicle()
        {
            var player = game.Players[0];
            var car = Parked(VehicleKind.Car);
            car.Damage(40);
            car.Place(game.Layout.AutoShop.Bay, 90);
            yield return Board(car);
            yield return null;
            Assert.That((car.Health, player.Tip, player.Prompt), Is.EqualTo((60f, "The auto shop only works on vehicles you own", "Exit Car")));

            car.Owner = player;
            player.Earn(1000);
            yield return new WaitForSeconds(0.5f);
            Assert.That((car.Health, player.Tip, player.Prompt), Is.EqualTo((car.MaxHealth, "I: Auto shop", "Exit your Car")));

            // Paint one step on, then two engine levels: $300, then $600.
            foreach (var key in new[] { keys.iKey, keys.dKey, keys.sKey, keys.enterKey, keys.enterKey }) yield return Tap(key);
            Assert.That((player.Panel.Title, car.PaintIndex, car.Tuning[(int)Tune.Engine], player.Cash, car.TopSpeed),
                Is.EqualTo(("Auto shop: Car", 0, 2, Player.StartingCash + 100, car.Spec.TopSpeed * 1.16f)));
            for (var i = 0; i < 4; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That((player.Panel, player.Vehicle), Is.EqualTo(((Panel)null, car)));
        }

        [UnityTest]
        public IEnumerator EventsMakeTheirSounds()
        {
            var player = game.Players[0];
            Sound.Heard.Clear();
            player.Teleport(game.Layout.CashSpots[0] + Vector3.left * 3, 90);
            yield return Hold(keys.wKey, 1);
            Assert.That(Sound.Heard, Is.SupersetOf(new[] { Sfx.Step, Sfx.Cash }));

            var car = Parked(VehicleKind.Car);
            car.Place(openRoad, 90);
            yield return Board(car);
            var idle = car.EnginePitch;
            yield return Hold(keys.wKey, 1.5f);
            Assert.That(car.EnginePitch, Is.GreaterThan(idle + 0.5f), "the engine note climbs with speed");

            game.Explode(car);
            yield return null;
            Assert.That(Sound.Heard, Is.SupersetOf(new[] { Sfx.Explosion, Sfx.Thump }));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator BridgesCarryTheRoadsOverTheRiver()
        {
            var player = game.Players[0];
            var route = Routing.Route(game.Layout.Roads, new Vector3(-100, 0, 4), new Vector3(-330, 0, 4));
            bool Passes(float x) => route.Any(point => Vector3.Distance(point, new Vector3(x, 0, 0)) < 1);
            Assert.That((Passes(Town.RoadLines[0]), Passes(West.Columns[0])), Is.EqualTo((true, true)), "the way west is over the middle bridge");

            // On the bridge's sidewalk it is a dry walk; off it, the river is over a person's head.
            player.Teleport(new Vector3(West.RiverEast + 45, 0, 7), 270);
            yield return Hold(keys.wKey, 8);
            Assert.That(player.transform.position.y, Is.EqualTo(West.DeckHeight).Within(0.3f), "by now they are up on the deck");
            yield return Hold(keys.wKey, 8);
            Assert.That((player.transform.position.x < West.RiverWest, player.Health), Is.EqualTo((true, Character.MaxHealth)));

            // Riding over is as uneventful: nobody is thrown where the road meets the deck.
            var bicycle = game.Vehicles.First(v => v.Kind == VehicleKind.Bicycle);
            bicycle.Place(new Vector3(West.RiverEast + 45, 0, -2.5f), 270);
            yield return Board(bicycle);
            yield return Hold(keys.wKey, 9);
            Assert.That((player.Vehicle, bicycle.transform.position.x < West.RiverWest, player.Health), Is.EqualTo((bicycle, true, Character.MaxHealth)));
            yield return Tap(keys.enterKey);

            player.Teleport(new Vector3(-220, 0, 60), 0);
            yield return new WaitForSeconds(2.5f);
            Assert.That((player.transform.position.y < -1.5f, player.Health < Character.MaxHealth), Is.EqualTo((true, true)));
        }

        [UnityTest, Category("Slow")]
        public IEnumerator TrafficGoesRoundThePlazaNotAcrossIt()
        {
            var roads = game.Layout.Roads;
            var entry = Enumerable.Range(0, roads.Nodes.Count).First(n => Mathf.Abs(Vector3.Distance(roads.Nodes[n], OldTown.Plaza) - OldTown.Roundabout) < 0.1f);
            var avenue = roads.Links[entry].First(n => Vector3.Distance(roads.Nodes[n], OldTown.Plaza) > OldTown.Circle);
            var driver = Npc.SpawnDriverOn(game, avenue, entry, VehicleKind.Car);
            game.Townspeople.Add(driver);
            game.Characters.Add(driver);

            var car = driver.Vehicle;
            float Out() => Vector3.Distance(car.transform.position, OldTown.Plaza);
            var nearest = Out();
            for (var tick = 0; tick < 36; tick++)
            {
                yield return new WaitForSeconds(0.5f);
                nearest = Mathf.Min(nearest, Out());
            }
            // It comes onto the carriageway, keeps off the island, and hits nothing on the way.
            Assert.That(nearest, Is.InRange(OldTown.Island + 1.5f, OldTown.Circle));
            Assert.That(car.Health, Is.EqualTo(car.MaxHealth));
        }

        [UnityTest]
        public IEnumerator AtAWheelATouchscreensStickSteersAndDrivesSeparately()
        {
            InputSystem.AddDevice<Touchscreen>();
            var player = game.Players[0];
            var car = Parked(VehicleKind.Car);
            yield return Board(car);
            var (thumb, radius) = (new Vector2(Screen.width * 0.15f, Screen.height * 0.3f), TouchPad.StickRadius);
            IEnumerator Push(Vector2 stick, float time)
            {
                MoveTouch(1, thumb + stick * radius, queueEventOnly: true);
                yield return new WaitForSeconds(time);
            }

            // A thumb resting on the stick does nothing; pushed into a corner it is full lock and full throttle at once.
            BeginTouch(1, thumb, queueEventOnly: true);
            yield return null;
            yield return Push(new Vector2(0.08f, -0.08f), 0.2f);
            Assert.That((car.Input.Move, car.Input.Throttle, car.Speed), Is.EqualTo((Vector2.zero, 0f, 0f)));
            yield return Push(new Vector2(1, 1), 0.2f);
            Assert.That((car.Input.Move, car.Input.Throttle), Is.EqualTo((Vector2.right, 1f)));

            // Pulled back while rolling forward it brakes, harder than the engine alone could slow it.
            yield return Push(Vector2.up, 1);
            var rolling = car.Speed;
            yield return Push(Vector2.down, 0.3f);
            Assert.That((rolling > 8, rolling - car.Speed > car.Acceleration * 0.3f * 1.3f, car.Speed >= 0), Is.EqualTo((true, true, true)));

            // At speed the Use button asks before throwing the driver out.
            yield return Push(Vector2.up, 0.5f);
            Assert.That((player.Riding, player.Prompt, player.Uses), Is.EqualTo((true, "Bail out", Device.Touch)));
            var use = TouchPad.Area(TouchPad.Button.Use).center;
            foreach (var (finger, aboard, said) in new[] { (2, true, "Tap again to bail out"), (3, false, "Tap again to bail out") })
            {
                BeginTouch(finger, use, queueEventOnly: true);
                yield return null;
                EndTouch(finger, use, queueEventOnly: true);
                yield return null;
                Assert.That((player.Riding, player.Message), Is.EqualTo((aboard, said)));
            }
            EndTouch(1, thumb, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ATouchscreenWalksLooksAndPressesButtons()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            var player = game.Players[0];
            player.Teleport(openRoad, 0);
            yield return null;
            var (start, heading) = (player.transform.position, player.View.transform.eulerAngles.y);

            // A thumb on the left pushes the stick forward; a drag on the right turns the view.
            var thumb = new Vector2(Screen.width * 0.15f, Screen.height * 0.3f);
            BeginTouch(1, thumb, queueEventOnly: true);
            yield return null;
            MoveTouch(1, thumb + Vector2.up * TouchPad.StickRadius, queueEventOnly: true);
            yield return new WaitForSeconds(1);
            EndTouch(1, thumb, queueEventOnly: true);
            yield return null;
            var finger = new Vector2(Screen.width * 0.6f, Screen.height * 0.6f);
            BeginTouch(2, finger, queueEventOnly: true);
            yield return null;
            MoveTouch(2, finger + Vector2.right * Screen.height * 0.25f, queueEventOnly: true);
            yield return null;
            EndTouch(2, finger, queueEventOnly: true);
            yield return null;
            Assert.That((player.transform.position.z - start.z > 4, Mathf.DeltaAngle(heading, player.View.transform.eulerAngles.y) > 30), Is.EqualTo((true, true)));

            // Up sits over down, the hands side by side, and the bag, map and menu in the bar along the top.
            Rect At(TouchPad.Button button) => TouchPad.Area(button);
            var buttons = System.Enum.GetValues(typeof(TouchPad.Button)).Cast<TouchPad.Button>().ToList();
            var bar = Screen.height - Player.HudUnit * Player.BarHeight;
            Assert.That((At(TouchPad.Button.Jump).center.x == At(TouchPad.Button.Down).center.x, At(TouchPad.Button.Jump).yMin > At(TouchPad.Button.Down).yMax, At(TouchPad.Button.Left).center.y == At(TouchPad.Button.Right).center.y,
                At(TouchPad.Button.Left).xMax < At(TouchPad.Button.Right).xMin, string.Join(" ", buttons.Where(button => At(button).yMin > bar)), buttons.Count(a => buttons.Any(b => a != b && At(a).Overlaps(At(b))))),
                Is.EqualTo((true, true, true, true, "Bag Map Menu", 0)));

            // The Bag button opens the inventory; tapping its Close row shuts it.
            BeginTouch(3, TouchPad.Area(TouchPad.Button.Bag).center, queueEventOnly: true);
            yield return null;
            EndTouch(3, TouchPad.Area(TouchPad.Button.Bag).center, queueEventOnly: true);
            yield return null;
            Assert.That(player.InventoryOpen, Is.True);
            var rows = player.Panel.Rows().Count;
            var close = Player.RowOnScreen(rows - 1);
            BeginTouch(4, close, queueEventOnly: true);
            yield return null;
            EndTouch(4, close, queueEventOnly: true);
            yield return null;
            Assert.That(player.Panel, Is.Null);

            // A tap on the prompt itself does what the Use button would: here, getting on the bicycle.
            var bicycle = game.Vehicles.First(vehicle => vehicle.Kind == VehicleKind.Bicycle);
            player.Teleport(bicycle.transform.position + bicycle.transform.right * (bicycle.HalfWidth + 1.5f), 0);
            yield return null;
            Assert.That(player.Prompt, Does.Contain("Bicycle"));
            BeginTouch(5, player.PromptOnScreen, queueEventOnly: true);
            yield return null;
            EndTouch(5, player.PromptOnScreen, queueEventOnly: true);
            yield return null;
            Assert.That(player.Vehicle, Is.EqualTo(bicycle));

            // Hints follow whichever control was used last: the screen just now, then the keyboard.
            Assert.That(player.Uses, Is.EqualTo(Device.Touch));
            yield return Tap(keys.wKey);
            Assert.That((player.Uses, player.Says("keys", "pad", "touch")), Is.EqualTo((Device.Keys, "keys")));
        }

        [UnityTest, Category("Slow"), Category("Network")]
        public IEnumerator AnotherDeviceJoinsAndPlaysInTheSameTown()
        {
            var car = Parked(VehicleKind.Car);
            game.Net.Host(true);
            var character = new CharacterSave { Id = "guest", Look = new Appearance { Name = "Guest", Hair = 4 }, Closet = Looks.Starter(2), Worn = Looks.Starter(2), Cash = 321 };
            Game.Joining = ("127.0.0.1", JsonUtility.ToJson(character));
            var device = new GameObject("Device").AddComponent<Game>();
            yield return new WaitForSeconds(1);

            // The host gives the newcomer the second home; the device shows the host's town, with its own player picked out.
            var guest = game.Players[1];
            Assert.That((game.Players.Count, guest.Look.Name, guest.Look.Hair, guest.Cash, guest.Index), Is.EqualTo((2, "Guest", 4, 321, 1)));
            var mine = device.Mine;
            Assert.That((device.IsClient, device.Players.Count, mine.Index, mine.Look.Name, mine.Cash, device.Townspeople.Count), Is.EqualTo((true, 2, 1, "Guest", 321, 0)));
            // Road vehicles all show up; the rowboats moored far off are only sent once someone is near them.
            Assert.That(device.Vehicles.Where(v => !v.Floats).Select(v => v.Kind), Is.EquivalentTo(game.Vehicles.Where(v => !v.Floats).Select(v => v.Kind)));
            Assert.That(device.Vehicles.Any(v => v.Kind == VehicleKind.Car && Vector3.Distance(v.transform.position, car.transform.position) < 0.5f));
            // A zap is only heard by the device, which draws the bolt itself.
            Sound.Play(Sfx.Zap, game.Players[0].transform.position);
            yield return new WaitForSeconds(0.15f);
            Assert.That(device.Layout.Moving.GetComponentsInChildren<Bolt>().Length, Is.EqualTo(1));

            // A mission's fire, drop zone and falling parcel on the host show on the device too, and go when they go.
            var fire = game.Missions.Light(openRoad + new Vector3(8, 0, 8));
            var zone = game.Missions.Zone(openRoad + new Vector3(-8, 0, 8), 8);
            var parcel = game.Missions.Parcel(openRoad + new Vector3(0, 30, 8), Vector3.zero, _ => { });
            yield return new WaitForSeconds(0.3f);
            Scenery[] Seen() => device.Layout.Moving.GetComponentsInChildren<Scenery>();
            var lit = device.Layout.Moving.GetComponentsInChildren<Blaze>().Length;
            var marked = Seen().Where(piece => piece.Kind == SceneryKind.Zone).Select(piece => (piece.Size, piece.transform.position)).Single();
            var falling = Seen().Single(piece => piece.Kind == SceneryKind.Parcel).transform.position.y;
            Object.Destroy(fire);
            Object.Destroy(zone);
            Object.Destroy(parcel);
            yield return new WaitForSeconds(0.3f);
            Assert.That((lit, marked, falling > 10 && falling < 30, device.Layout.Moving.GetComponentsInChildren<Blaze>().Length, Seen().Length),
                Is.EqualTo((1, (8f, openRoad + new Vector3(-8, 0, 8)), true, 0, 0)));

            // Its keys walk its player in the host's town, and its copy follows.
            var start = guest.transform.position;
            yield return Hold(keys.wKey, 1.5f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Vector3.Distance(guest.transform.position, start), Is.GreaterThan(4));
            Assert.That(Vector3.Distance(mine.transform.position, guest.transform.position), Is.LessThan(1));

            // A fish hooked on the host is wound in by the device's taps, and the device is told how far in it is.
            (game.BiteWait, game.RareCatch) = (Vector2.one * 0.3f, 0);
            guest.Pack.Give(Item.FishingPole);
            guest.Teleport(new Vector3(Town.Shore, 0, 0), 90);
            yield return new WaitForSeconds(0.3f);
            // The same key reaches the host's own player, who has no pole.
            yield return Tap(keys.rKey);
            yield return new WaitForSeconds(0.6f);
            yield return Tap(keys.rKey);
            yield return new WaitForSeconds(0.3f);
            var hooked = guest.Reel ?? 0;
            for (var tap = 0; tap < 6; tap++)
            {
                yield return Tap(keys.rKey);
                yield return new WaitForSeconds(0.05f);
            }
            var wound = guest.Reel ?? 0;
            yield return new WaitForSeconds(0.2f);
            Assert.That((wound > hooked + 0.1f, mine.Reeling, Mathf.Abs((mine.Reel ?? 0) - (guest.Reel ?? 1)) < 0.1f), Is.EqualTo((true, true, true)), $"{hooked} to {wound}, device {mine.Reel}");

            // What the host's menus say reaches the device, and a row chosen there is acted on by the host.
            car.Owner = guest;
            guest.Teleport(guest.Home.Mirror, 0);
            yield return new WaitForSeconds(0.3f);
            Assert.That((mine.Prompt, string.Join(",", mine.Left.Select(vehicle => vehicle.Kind))), Is.EqualTo(("Mirror", "Car")), "the device's own map marks the car its player left out");

            // When the host stops hosting, the visitor's character goes and their device returns to its own town.
            game.Net.Host(false);
            yield return new WaitForSeconds(0.5f);
            Assert.That((game.Players.Count, Object.FindObjectsByType<Game>().Count(town => town.IsClient)), Is.EqualTo((1, 0)));
        }

        [DefaultExecutionOrder(20000)]
        class Probe : MonoBehaviour
        {
            public System.Action Each;

            void LateUpdate() => Each?.Invoke();
        }

        [UnityTest, Category("Slow"), Category("Network")]
        public IEnumerator AJoinedDriversCameraMovesAsOneWithTheirCar()
        {
            var car = Parked(VehicleKind.Car);
            car.Place(openRoad, 90);
            game.Net.Host(true);
            Game.Joining = ("127.0.0.1", JsonUtility.ToJson(new CharacterSave { Id = "guest", Look = new Appearance { Name = "Guest" }, Closet = Looks.Starter(2), Worn = Looks.Starter(2) }));
            var device = new GameObject("Device").AddComponent<Game>();
            yield return new WaitForSeconds(1);
            // The host's own player is kept out of the way: the same keys reach both.
            var guest = game.Players[1];
            game.Players[0].Teleport(openRoad + new Vector3(0, 0, 60), 0);
            guest.Teleport(car.transform.position + car.transform.right * (car.HalfWidth + 1.5f), 0);
            yield return new WaitForSeconds(0.3f);
            yield return Tap(keys.enterKey);
            yield return new WaitForSeconds(0.5f);
            Assert.That(guest.Vehicle, Is.EqualTo(car));

            // On the joined device the car's copy must only go forward, with the camera steady behind it.
            Press(keys.wKey, queueEventOnly: true);
            // At a device's frame rate: the fault depends on how frames fall against physics steps.
            Application.targetFrameRate = 60;
            yield return new WaitForSeconds(1.5f);
            var copy = device.Vehicles.OrderBy(vehicle => Vector3.Distance(vehicle.transform.position, car.transform.position)).First();
            var view = device.Mine.View.transform;
            float Behind() => Vector3.Dot(view.position - copy.transform.position, copy.transform.forward);
            float HostBehind() => Vector3.Dot(guest.View.transform.position - car.transform.position, car.transform.forward);
            var (first, last, wandered) = (Behind(), Behind(), 0f);
            var (hostLast, hostWandered, copyBack, viewBack, frames) = (HostBehind(), 0f, 0f, 0f, 0);
            var (copyAt, viewAt) = (copy.transform.position.x, view.position.x);
            var probe = new GameObject("Probe").AddComponent<Probe>();
            probe.Each = () =>
            {
                (wandered, last) = (wandered + Mathf.Abs(Behind() - last), Behind());
                (hostWandered, hostLast) = (hostWandered + Mathf.Abs(HostBehind() - hostLast), HostBehind());
                var (c, v) = (copy.transform.position.x, view.position.x);
                (copyBack, viewBack, copyAt, viewAt, frames) = (copyBack + Mathf.Max(0, copyAt - c), viewBack + Mathf.Max(0, viewAt - v), c, v, frames + 1);
            };
            first = last;
            yield return new WaitForSeconds(1.5f);
            Object.Destroy(probe.gameObject);
            Release(keys.wKey, queueEventOnly: true);
            yield return null;
            Application.targetFrameRate = -1;
            var said = $"{frames} frames: camera to and fro {wandered - Mathf.Abs(last - first):0.00} m (the host's own {hostWandered:0.00}), copy backwards {copyBack:0.00} m, camera backwards {viewBack:0.00} m";
            Assert.That((car.Speed > 8, wandered - Mathf.Abs(last - first) < 0.5f, copyBack < 0.05f, viewBack < 0.05f), Is.EqualTo((true, true, true, true)), said);
        }

        [UnityTest, Category("Slow")]
        public IEnumerator CarsCrossEveryBridgeAtSpeedBothWays()
        {
            var car = Parked(VehicleKind.SportsCar);
            var trips = new List<string>();
            foreach (var z in West.Bridges)
            foreach (var westward in new[] { true, false })
            {
                car.Repair();
                // The right-hand lane, starting far enough back to be at full speed on the deck.
                car.Place(new Vector3(westward ? West.RiverEast + 60 : West.RiverWest - 45, 0, z + (westward ? 2.5f : -2.5f)), westward ? 270 : 90);
                yield return Board(car);
                yield return Hold(keys.wKey, 4.5f);
                var across = westward ? car.transform.position.x < West.RiverWest - 10 : car.transform.position.x > West.RiverEast + 10;
                if (!across || car.Health < car.MaxHealth || car.Speed < 25) trips.Add($"z={z} {(westward ? "west" : "east")}: x={car.transform.position.x:0} hp={car.Health:0} v={car.Speed:0} {car.LastCrash}");
                yield return Hold(keys.spaceKey, 2.5f);
                yield return Tap(keys.enterKey);
            }
            Assert.That(trips, Is.Empty);
        }

        [UnityTest]
        public IEnumerator ComingHomeFromAnotherTownCarriesOnAsTheSameCharacter()
        {
            Restart();
            Saves.Write(new CharacterSave { Id = "robin", Look = new Appearance { Name = "Robin" }, Closet = Looks.Starter(0), Worn = Looks.Starter(0), Cash = 77 });
            (Game.Resume, Game.Notice) = ("robin", "The game you were in has ended");
            var player = Restart();
            yield return null;
            Assert.That((player.Panel, player.Look.Name, player.Cash, player.Message), Is.EqualTo(((Panel)null, "Robin", 77, "The game you were in has ended")));
        }

        [UnityTest, Category("Network")]
        public IEnumerator TheGraphicsRowTurnsTheEffectsDownAndUp()
        {
            var kept = Picture.Chosen;
            var player = game.Players[0];
            Picture.Chosen = Detail.High;
            yield return null;
            (int, float) Drawing() => ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline) is var pipeline ? (pipeline.msaaSampleCount, pipeline.shadowDistance) : default;
            var high = Picture.Levels[(int)Detail.High];
            Assert.That((game.Quality, Drawing()), Is.EqualTo((Detail.High, (high.Smoothing, high.ShadowDistance))));

            yield return Tap(keys.tabKey);
            var row = player.Panel.Rows().FindIndex(entry => entry.Label == "Graphics");
            for (var down = 0; down < row; down++) yield return Tap(keys.sKey);
            yield return Tap(keys.aKey);
            var medium = Picture.Levels[(int)Detail.Medium];
            Assert.That((game.Quality, Drawing(), Picture.For(2)), Is.EqualTo((Detail.Medium, (medium.Smoothing, medium.ShadowDistance), Detail.Medium)));
            Picture.Chosen = kept;
        }

        [UnityTest]
        public IEnumerator LandmarksWearTheirOwnModelsOverTheSameBlocks()
        {
            yield return new WaitForFixedUpdate();
            var shown = new[] { "CityHall", "FireStation", "SaintMary", "SaintPaul", "MainStreetHotel", "PostOffice", "CentralSquareBuilding", "FullerHouse", "MarketCentral", "CentralPlaza", "AvenueSeniorCenter", "AvenueInmanCorner", "AvenueEast729", "AvenueGasLight", "AvenueSidingPair", "AvenueWest704", "AvenueWest698", "AvenueStonePiers", "AvenueSavingsBank", "AvenueWest684", "AvenueProspectCorner", "AvenueEast625", "AvenueEssexCorner", "AvenueBarron", "AvenueOddFellows", "AvenueEast515", "AvenueStoneFront", "AvenueCharcoalStore", "AvenueRedFront", "AvenueGlassRoof", "AvenueArchedBlock", "AvenueEast599", "AvenueEast589", "AvenueBlueBlock", "AvenueEast581", "AvenueYellowBlock", "AvenuePearlCorner", "AvenueEast541", "NamedKennedy", "NamedCorpsHall", "NamedLabBlock", "NamedUnionBaptist", "NamedRushMemorial", "NamedZionPentecostal", "NamedPentecostal", "NamedSquirrel", "NamedAletheia", "NamedCandyWorks", "NamedSaintPeter", "NamedLombardi", "NamedMontague", "NamedYwca", "NamedTemplePlace", "NamedSaintMaryOrthodox", "NamedChristTheKing", "NamedCityHallAnnex", "NamedCoffin", "NamedHarvardTowers", "NamedTrustTower", "NamedHampshireBlock", "NamedBroadwayOffices", "NamedClapboardHouse", "NamedGlassLab", "NamedAmenitiesBlock", "NamedJacksonBuilding", "NamedRandomHall", "NamedReactorLab", "NamedLimestoneOffices", "NamedJfkApartments", "NamedClintonApartments", "NamedPropectApartments", "NamedBaldwinHouse", "NamedIslamicSociety", "NamedTempleBethShalom", "NamedFireStation", "NamedReformedChurch", "NamedBaptistChurch", "NamedGrocery", "NamedCentralSquareChurch", "NamedManningTower", "NamedCornerApartments", "NamedGreenStreetOffices", "NamedGreenStreetGarage", "NamedBiscuitWorks", "NamedGreenTileLofts", "CornerBrickApartments", "CornerClapboardHouse", "CornerPatternedBrick", "CornerArchedBrick", "CornerWalkUpApartments", "CornerBrickOffices", "CornerFillingStation", "CornerClapboardFlatsHampshire", "CornerRoundedBrickHampshire", "CornerBrickShopsCambridge", "CornerBowedFlatsBroadway", "CornerClapboardShopColumbia", "CornerTurretApartmentsHarvard", "CornerMansardHouseInman" }.Select(name => game.GetComponentsInChildren<LODGroup>().Count(model => model.name == name));
            Assert.That(shown, Is.All.EqualTo(1));
            // The map's blocks are still what is run into: City Hall's face east of the avenue, the station's west.
            float Wall(Vector3 from, Vector3 toward) => Physics.Raycast(from, toward, out var hit, 40, ~(1 << Build.ActorLayer)) ? hit.point.x : float.NaN;
            Assert.That(Wall(new Vector3(-112, 2, -240), Vector3.right), Is.EqualTo(-99.5f).Within(0.3f));
            Assert.That(Wall(new Vector3(-122, 2, -665), Vector3.left), Is.EqualTo(-129.6f).Within(0.3f));
        }

        [UnityTest, Category("Network")]
        public IEnumerator TheGameMenuOpensFromItsButtonAndItsKey()
        {
            var player = game.Players[0];
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Tap(keys.tabKey);
            Assert.That((player.Panel?.Title, game.MouseHeld), Is.EqualTo(("Play together", false)), "a panel frees the pointer");
            // The display row makes the HUD more see-through; the last row closes the menu.
            var rows = player.Panel.Rows().Select(row => row.Label).ToList();
            var solid = game.HudOpacity;
            for (var row = 0; row < rows.IndexOf("Display"); row++) yield return Tap(keys.sKey);
            yield return Tap(keys.aKey);
            Assert.That(game.HudOpacity, Is.EqualTo(solid - 0.1f).Within(0.001f));
            game.HudOpacity = solid;
            for (var row = rows.IndexOf("Display"); row < rows.Count - 1; row++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That(player.Panel, Is.Null);

            // Escape frees the pointer; a click on a top-bar button then does what its key does.
            yield return Tap(keys.escapeKey);
            Vector2 On(TouchPad.Button button)
            {
                var box = Player.BarBox(button, Screen.width, true);
                return new Vector2(box.center.x, Screen.height - box.center.y);
            }
            yield return Click(mouse, On(TouchPad.Button.Menu));
            Assert.That(player.Panel?.Title, Is.EqualTo("Play together"));
            yield return Click(mouse, Player.RowOnScreen(rows.Count - 1));
            Assert.That(player.Panel, Is.Null);
            var opened = new List<(bool, bool)>();
            foreach (var button in new[] { TouchPad.Button.Map, TouchPad.Button.Map, TouchPad.Button.Bag, TouchPad.Button.Bag })
            {
                yield return Click(mouse, On(button));
                opened.Add((player.MapOpen, player.InventoryOpen));
            }
            Assert.That(string.Join(" ", opened), Is.EqualTo("(True, False) (False, False) (False, True) (False, False)"), "each button opens its own thing and shuts it again");

            // Save and quit is the row above Close.
            yield return Tap(keys.tabKey);
            Assert.That((rows[^2], game.Closing), Is.EqualTo(("Save and quit", false)));
            player.Panel.Rows()[^2].Pick();
            Assert.That(game.Closing);
        }

        [UnityTest, Category("Slow")]
        public IEnumerator BoatsKeepToTheWaterAndAreBoardedFromDocks()
        {
            var player = game.Players[0];
            // A rowboat waits at the first river dock. Boarded from the deck, it rows out and stays afloat.
            var boat = game.Vehicles.First(v => v.Kind == VehicleKind.Rowboat);
            var dock = game.Layout.Docks.OrderBy(d => Vector3.Distance(d.End, boat.transform.position)).First();
            player.Teleport(dock.Nearest(boat.transform.position), 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Ride Rowboat"));
            yield return Tap(keys.enterKey);
            yield return Hold(keys.wKey, 4);
            Assert.That(boat.transform.position.z - dock.End.z, Is.GreaterThan(8), "it rows up the river");
            Assert.That(boat.transform.position.y, Is.EqualTo(Town.WaterLevel - Water.Draught).Within(0.15f));

            // Turned at the bank, it stops in the shallows instead of climbing out.
            yield return Hold(keys.spaceKey, 2);
            boat.Place(boat.transform.position, 90);
            yield return Hold(keys.wKey, 6);
            Assert.That((boat.transform.position.x < West.RiverEast, boat.Health, Water.Depth(boat.transform.position) > 0), Is.EqualTo((true, boat.MaxHealth, true)));

            // Getting out beside dry land puts the rower ashore, not in the water.
            yield return Tap(keys.enterKey);
            yield return new WaitForSeconds(0.5f);
            Assert.That((player.Riding, Water.Depth(player.transform.position), player.Health), Is.EqualTo((false, 0f, Character.MaxHealth)));

            // A speedboat runs the length of the river: the bridges stand clear of the water.
            var fast = Vehicle.Spawn(game, VehicleKind.Speedboat, new Vector3(West.RiverWest + 14, Town.WaterLevel - Water.Draught, -175), 0);
            yield return Board(fast);
            yield return Hold(keys.wKey, 5);
            Assert.That((fast.transform.position.z > West.Bridges[0] + 15, fast.Health), Is.EqualTo((true, fast.MaxHealth)), fast.LastCrash);
            yield return Hold(keys.spaceKey, 2.5f);
            yield return Tap(keys.enterKey);
            game.Vehicles.Remove(fast);
            Object.Destroy(fast.gameObject);

            // A bought boat is delivered to the buyer's own slip at the marina.
            player.Earn(6000);
            game.Buy(player, VehicleKind.Speedboat);
            var mine = game.Vehicles.First(v => v.Kind == VehicleKind.Speedboat);
            Assert.That((mine.Owner, Vector3.Distance(mine.transform.position, game.Layout.Slips[0]) < 0.5f), Is.EqualTo((player, true)));
        }

        [UnityTest]
        public IEnumerator OldTownsHallsCanBeWalkedInto()
        {
            var player = game.Players[0];
            Assert.That(game.Layout.Halls.Count, Is.EqualTo(5));
            foreach (var (center, outside, inward) in game.Layout.Halls)
            {
                player.Teleport(outside, Quaternion.LookRotation(inward).eulerAngles.y);
                yield return Hold(keys.wKey, 1.3f);
                var from = Vector3.ProjectOnPlane(player.transform.position - center, Vector3.up).magnitude;
                Assert.That((from < 7.5f, Mathf.Abs(player.transform.position.y) < 0.2f), Is.EqualTo((true, true)), $"hall at {center}");
            }
        }

        [UnityTest]
        public IEnumerator HairstylesOutfitsAndLetterByLetterNames()
        {
            var player = game.Players[0];
            // The mirror's sixth row is the hairstyle; a push along it changes which pieces of hair show.
            player.Open(Panels.Appearance(player, "Mirror", "Done", () => player.Open(null)));
            for (var i = 0; i < 5; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.dKey);
            yield return Tap(keys.dKey);
            Assert.That((player.Panel.Rows()[5].Label, Looks.Cuts[player.Look.Cut]), Is.EqualTo(("Hairstyle", "Long")));

            // Without a keyboard a name is written a letter at a time: B, then (now on small letters) a.
            player.Look.Name = "";
            player.Open(Panels.Letters(player, "Name", () => player.Look.Name, name => player.Look.Name = name, Player.NameLength, null));
            foreach (var key in new[] { keys.sKey, keys.sKey, keys.dKey, keys.sKey, keys.enterKey, keys.enterKey, keys.sKey, keys.sKey, keys.enterKey }) yield return Tap(key);
            Assert.That((player.Look.Name, player.Panel), Is.EqualTo(("Ba", (Panel)null)));

            // The wardrobe remembers an outfit and puts it back on after something has been changed.
            var hat = new Garment(Style.SunHat, 3);
            player.Closet.Add(hat);
            player.Worn.Add(hat);
            player.Open(Panels.Wardrobe(player));
            for (var i = 0; i < 4; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            player.Worn.Remove(hat);
            yield return Tap(keys.enterKey);
            Assert.That((player.Outfits.Count, player.Worn.Contains(hat), player.Panel.Rows()[4].Label), Is.EqualTo((1, true, "Outfit 1")));
        }

        [UnityTest]
        public IEnumerator TheMenuSwitchesToAnotherCharacter()
        {
            var player = Restart();
            for (var i = 0; i < 7; i++) yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            player.Earn(100);
            player.Home.Install(Upgrade.TV);

            // Switching saves who they were and leaves a newcomer choosing; picking the old character brings it all back.
            game.Switch(player);
            Assert.That((player.Cash, player.Home.Owns(Upgrade.TV), player.Panel.Title, Saves.All().Single().Cash), Is.EqualTo((Player.StartingCash, false, "Choose a character", Player.StartingCash + 100)));
            yield return Tap(keys.enterKey);
            Assert.That((player.Cash, player.Home.Owns(Upgrade.TV), player.Panel), Is.EqualTo((Player.StartingCash + 100, true, (Panel)null)));
        }

        static readonly System.Func<string, string, System.Func<(int status, string body)?>> asked = Waker.Ask;

        [UnityTest, Category("Network")]
        public IEnumerator ASleepingWorldIsWokenAndThenJoinedWhereItSaysItIs()
        {
            var door = Session.Port + 11;
            var gate = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, door);
            gate.Start();
            // The wake address says "starting" once, then where the world came up.
            var answers = new Queue<(int, string)>(new[] { (200, "{\"v\": 1, \"state\": \"starting\", \"retry\": 1, \"new\": true}"), (200, $"{{\"v\": 1, \"state\": \"ready\", \"host\": \"127.0.0.1\", \"port\": {door}}}") });
            var sent = new List<(string, string)>();
            Waker.Ask = (url, key) =>
            {
                sent.Add((url, key));
                var answer = answers.Dequeue();
                return () => answer;
            };
            var player = game.Players[0];
            game.JoinWorld(Worlds.Link("sleepy.example.com:47600", "ABCDE-FGHJK", tls: false, wake: "https://wake.example.com/w?x=1", key: "k-123"));
            yield return null;
            yield return null;
            Assert.That((game.Waking?.State, player.Panel?.Title, player.Panel?.Rows()[0].Label.StartsWith("Waking the world"), player.Panel?.Rows().Last().Label), Is.EqualTo(("starting", "Waking the world", (bool?)true, "Cancel")));

            yield return new WaitForSeconds(1.3f);
            var device = Object.FindObjectsByType<Game>(FindObjectsSortMode.None).Single(found => found.IsClient);
            System.Net.Sockets.TcpClient outside = null;
            yield return Arrive(gate, arrived => outside = arrived);
            try
            {
                var enter = new System.IO.BinaryReader(outside.GetStream());
                Assert.That((enter.ReadInt32() > 0, enter.ReadByte(), string.Join(" ", sent)), Is.EqualTo((true, Session.Enter, "(https://wake.example.com/w?x=1, k-123) (https://wake.example.com/w?x=1, k-123)")));
                outside.GetStream().Write(Frame(Session.Credential, writer =>
                {
                    foreach (var word in new[] { "w1", "Sleepy", "p1", "member", "tok-9", "world" }) writer.Write(word);
                }));
                for (var frame = 0; frame < 5; frame++) yield return null;
                // The world is remembered by its own name, with how to wake it next time; not by where it happened to be.
                var world = Worlds.All.Single();
                Assert.That((world.address, world.name, world.token, world.wake, world.key), Is.EqualTo(("sleepy.example.com:47600", "Sleepy", "tok-9", "https://wake.example.com/w?x=1", "k-123")));
            }
            finally
            {
                outside.Close();
                gate.Stop();
            }
        }

        [UnityTest, Category("Network")]
        public IEnumerator AWorldThatWillNotWakeSaysWhyAndOffersAnotherTry()
        {
            var link = Worlds.Link("sleepy.example.com:47600", tls: false, wake: "https://wake.example.com/", key: "wrong");
            var player = game.Players[0];
            (string state, string problem, string rows) Seen() => (game.Waking?.State, game.Waking?.Problem, string.Join(", ", player.Panel.Rows().Select(row => row.Label)));

            // A key the wake address won't take; then one that says why in its own words; then silence.
            Waker.Ask = (_, _) => () => (401, "");
            game.JoinWorld(link);
            yield return null;
            yield return null;
            Assert.That(Seen(), Is.EqualTo(("failed", "The link's key was not accepted", "It didn't wake, Try again, Cancel")));

            Waker.Ask = (_, _) => () => (503, "{\"v\": 1, \"state\": \"failed\", \"message\": \"The world stopped while starting\"}");
            player.Panel.Rows()[1].Pick();
            yield return null;
            yield return null;
            Assert.That((Seen().state, Seen().problem), Is.EqualTo(("failed", "The world stopped while starting")));

            // A wake address that names more than a plain host is not believed.
            Waker.Ask = (_, _) => () => (200, "{\"v\": 1, \"state\": \"ready\", \"host\": \"elsewhere.example.com:1&invite=X\", \"port\": 47600}");
            player.Panel.Rows()[1].Pick();
            yield return null;
            yield return null;
            Assert.That((Seen().state, Seen().problem, game.IsClient), Is.EqualTo(("failed", "The wake address gave a place that makes no sense", false)));

            (Waker.Ask, Waker.Patience) = ((_, _) => () => null, 0.3f);
            player.Panel.Rows()[1].Pick();
            yield return new WaitForSeconds(0.6f);
            Assert.That((Seen().state, Seen().problem), Is.EqualTo(("failed", "It didn't wake in time")));

            player.Panel.Rows().Last().Pick();
            Assert.That((game.Waking, game.IsClient), Is.EqualTo(((Waker)null, false)));
        }

        static byte[] Frame(byte kind, System.Action<System.IO.BinaryWriter> fields)
        {
            using var memory = new System.IO.MemoryStream();
            using var writer = new System.IO.BinaryWriter(memory);
            writer.Write(0);
            writer.Write(kind);
            fields(writer);
            var bytes = memory.ToArray();
            System.BitConverter.GetBytes(bytes.Length - 4).CopyTo(bytes, 0);
            return bytes;
        }

        /// A device that joins this town speaking the protocol by hand, as an ill-meaning one could.
        System.Net.Sockets.TcpClient Dial(bool joins = true)
        {
            var device = new System.Net.Sockets.TcpClient("127.0.0.1", Session.Port) { ReceiveTimeout = 5000 };
            if (joins)
                device.GetStream().Write(Frame(Session.Hello, writer =>
                {
                    writer.Write(Session.Version);
                    writer.Write("");
                }));
            return device;
        }

        /// Waits for a device to connect and say something, but not for ever: a join that never comes must
        /// fail its test, not hang the run. Reads from it then give up after five seconds for the same reason.
        static IEnumerator Arrive(System.Net.Sockets.TcpListener gate, System.Action<System.Net.Sockets.TcpClient> got)
        {
            var until = Time.realtimeSinceStartup + 15;
            while (!gate.Pending())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(until), "nothing connected");
                yield return null;
            }
            var device = gate.AcceptTcpClient();
            device.ReceiveTimeout = 5000;
            got(device);
            while (device.Available == 0)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(until), "the device connected and said nothing");
                yield return null;
            }
        }

        static bool Gone(System.Net.Sockets.TcpClient device)
        {
            try
            {
                // What was sent before the door shut is read past first.
                while (device.Client.Poll(0, System.Net.Sockets.SelectMode.SelectRead))
                    if (device.Client.Receive(new byte[1 << 16]) == 0) return true;
                return false;
            }
            catch (System.Net.Sockets.SocketException)
            {
                return true;
            }
        }

        [UnityTest, Category("Network")]
        public IEnumerator ADeviceThatSendsNonsenseIsDroppedAndTheTownCarriesOn()
        {
            game.Net.Host(true);
            byte[] Input(float throttle, sbyte side) => Frame(Session.Input, writer =>
            {
                for (var value = 0; value < 8; value++) writer.Write(0f);
                writer.Write(throttle);
                writer.Write(0f);
                writer.Write((ushort)(1 << 12));
                writer.Write((sbyte)3);
                writer.Write(side);
                writer.Write((byte)0);
            });
            var (honest, poisoner, flooder) = (Dial(), Dial(), Dial(false));
            yield return new WaitForSeconds(0.3f);
            // More devices at the door than may wait there (eight, one of them already): the rest are shut out.
            var crowd = Enumerable.Range(0, 12).Select(_ => Dial(false)).ToList();
            yield return new WaitForSeconds(0.5f);
            Assert.That((game.Players.Count, crowd.Count(Gone)), Is.EqualTo((3, 5)));

            // A dial turned by more than a step, a number that isn't one, and a message far too long.
            honest.GetStream().Write(Input(0.5f, -128));
            poisoner.GetStream().Write(Input(float.NaN, 1));
            flooder.GetStream().Write(System.BitConverter.GetBytes(1 << 30));
            yield return new WaitForSeconds(0.5f);
            Assert.That((game.Players.Count, Gone(honest), Gone(poisoner), Gone(flooder)), Is.EqualTo((2, false, true, true)));
            yield return new WaitForSeconds(0.2f);
            Assert.That(honest.Available, Is.GreaterThan(0), "the town is still being described to the device that behaved");
            foreach (var device in crowd.Append(honest).Append(poisoner).Append(flooder)) device.Close();
        }

        [UnityTest, Category("Network")]
        public IEnumerator APassengerIsSetDownWhenTheVehiclesOwnerLeaves()
        {
            game.Net.Host(true);
            var owner = Dial();
            yield return new WaitForSeconds(0.3f);
            var bicycle = game.Vehicles.Single(vehicle => vehicle.Owner == game.Players[1]);
            yield return Board(bicycle);
            owner.Close();
            yield return new WaitForSeconds(0.5f);
            var rider = game.Players[0];
            Assert.That((game.Players.Count, rider.Riding, rider.GetComponent<CharacterController>().enabled), Is.EqualTo((1, false, true)));
        }

        [UnityTest]
        public IEnumerator ALongMenuScrollsAndTheChoiceStaysOnItsRowWhenOthersArrive()
        {
            var player = game.Players[0];
            var names = Enumerable.Range(0, 40).Select(number => $"Row {number}").ToList();
            player.Open(new Panel { Title = "Many", Rows = () => names.Select(name => new Row { Label = name, Pick = () => { } }).ToList() });
            // More rows than fit: the chosen one and its neighbours show, between an arrow up and an arrow down.
            var top = player.Slots(names.Count, 720);
            player.Panel.Choice = 39;
            var bottom = player.Slots(names.Count, 720);
            Assert.That((top.Count < 40, top[0], top[1], top[^1], bottom[^2], bottom.Count == top.Count), Is.EqualTo((true, Player.Up, 0, Player.Down, 39, true)));

            // A row arriving above the chosen one doesn't move the choice onto a different row.
            player.Panel.Choice = 5;
            yield return Tap(keys.sKey);
            names.Insert(0, "Someone wants to join");
            yield return null;
            yield return null;
            Assert.That(player.Panel.Rows()[player.Panel.Choice].Label, Is.EqualTo("Row 6"));
        }

        [UnityTest, Category("Network")]
        public IEnumerator AWorldIsForgottenByItsRowsOwnButtonPressedTwice()
        {
            var player = game.Players[0];
            Worlds.Remember(new World { address = "play.example.com:47600", name = "Sleepy", token = "t", fingerprint = "aa" });
            (game.ServerAddress, game.InviteCode) = ("play.example.com", "ABCDE-FGHJK");
            player.Open(Panels.Network(game, player));
            Row Row(string label) => player.Panel.Rows().Single(row => row.Label == label);
            (string, string, string) Buttons() => (Row("Play in Sleepy").Button, Row("World server").Button, Row("Invite code").Button);
            Assert.That(Buttons(), Is.EqualTo(("Forget", "Clear", "Clear")));

            // Selecting the row would join; its button, to the right, is what forgets, and only when pressed again.
            player.Panel.Choice = player.Panel.Rows().FindIndex(row => row.Label == "Play in Sleepy");
            yield return Tap(keys.dKey);
            Assert.That((Row("Play in Sleepy").Button, Worlds.All.Count, game.IsClient), Is.EqualTo(("Sure?", 1, false)));
            yield return Tap(keys.dKey);
            Assert.That((Worlds.All.Count, player.Panel.Rows().Any(row => row.Label == "Play in Sleepy")), Is.EqualTo((0, false)));

            Row("World server").Press();
            Assert.That((game.ServerAddress, game.InviteCode, Row("World server").Button), Is.EqualTo(("", "", (string)null)));
            game.ServerAddress = "";
        }

        [Test]
        public void ACopyNeverRunsBackwardsWhenItsUpdatesArriveUnevenly()
        {
            // Something moving steadily at 10 m/s, told of twenty times a second, over a connection that
            // delivers late, early and two at a time, as the internet does.
            var delays = new[] { 0f, 0.04f, 0f, 0.09f, 0.01f, 0.09f, 0.05f, 0f, 0.12f, 0.02f };
            var arrivals = Enumerable.Range(1, 200).Select(tick => (when: tick * 0.05f + delays[tick % delays.Length], where: tick * 0.5f)).OrderBy(arrival => arrival.when).ToList();
            var (beat, from, to, shown, next) = (new Beat(), 0f, 0f, 0f, 0);
            var (backwards, behind) = (0f, 0f);
            for (var now = 0f; now < 10; now += 1f / 120)
            {
                for (; next < arrivals.Count && arrivals[next].when <= now; next++)
                {
                    (from, to) = (shown, Mathf.Max(to, arrivals[next].where));
                    beat.Mark(now);
                }
                var drawn = Mathf.Lerp(from, to, beat.Reach(now));
                (backwards, behind, shown) = (Mathf.Max(backwards, shown - drawn), now > 1 ? Mathf.Max(behind, now * 10 - drawn) : behind, drawn);
            }
            Assert.That((backwards, behind < 3), Is.EqualTo((0f, true)), $"never a step back, and never far behind the truth (worst {behind:0.0} m at 10 m/s)");
        }

        [Test]
        public void AKnownWorldsCertificateIsNeverReplacedByALinkOrAWakeAddress()
        {
            var known = new World { address = "play.example.com:47600", fingerprint = "aa", token = "t" };
            (string pin, bool allowed, bool safe) Approach(World world, string link, string wakePin = "", string dialled = null) =>
                Session.Approach(world, Worlds.Parse(link).Value, wakePin, dialled ?? Worlds.Parse(link).Value.host);
            Assert.That(new[]
            {
                // Whatever a link or the wake address says, a world met before must show the certificate it showed then.
                Approach(known, "play.example.com"),
                Approach(known, "opentown://play.example.com/?invite=ABCDE-FGHJK"),
                Approach(known, "opentown://play.example.com/?fp=bb"),
                Approach(known, "opentown://play.example.com/?fp=bb&invite=ABCDE-FGHJK"),
                Approach(known, "opentown://play.example.com/?invite=ABCDE-FGHJK", wakePin: "cc"),
                // A world never met takes the link's word, then the wake address's, then whatever it shows.
                Approach(null, "opentown://play.example.com/?fp=bb", wakePin: "cc"),
                Approach(null, "play.example.com", wakePin: "cc"),
                Approach(null, "play.example.com"),
                // Encryption can't be talked off for a server known with it, and secrets stay home without it:
                // judged by where the connection really goes, not by the name on the link.
                Approach(known, "opentown://play.example.com/?tls=off"),
                Approach(null, "opentown://play.example.com/?tls=off"),
                Approach(null, "opentown://127.0.0.1/?tls=off"),
                Approach(null, "opentown://127.0.0.1/?tls=off", dialled: "elsewhere.example.com"),
            }, Is.EqualTo(new[]
            {
                ("aa", true, true), ("aa", true, true), ("aa", true, true), ("aa", true, true), ("aa", true, true),
                ("bb", true, true), ("cc", true, true), ("", true, true),
                ("aa", false, false), ("", true, false), ("", true, true), ("", true, false),
            }));
            // Nothing in a link says where to connect but its own name: an address slipped in beside it is not read.
            Assert.That(Worlds.Extras("opentown://play.example.com/?wake=https%3A%2F%2Fw.example.com%2F&key=k&at=elsewhere.example.com:1"), Is.EqualTo(("https://w.example.com/", "k")));
            // A short link names the world by its web address; the same address wakes it, with the code as the key.
            Assert.That(new[]
            {
                Worlds.Expand("https://Play.Example.com/j/ABCD-EFGH-JKLM"), Worlds.Expand("opentown://play.example.com/j/ABCD-EFGH-JKLM#QRSTU-VWXYZ"),
                Worlds.Expand("https://play.example.com/other/ABCD"), Worlds.Expand("https://play.example.com/j/AB<CD"), Worlds.Expand("opentown://play.example.com/?fp=bb"),
            }, Is.EqualTo(new[]
            {
                "opentown://play.example.com:47600/?wake=https%3A%2F%2Fplay.example.com%2Fw&key=ABCD-EFGH-JKLM",
                "opentown://play.example.com:47600/?invite=QRSTU-VWXYZ&wake=https%3A%2F%2Fplay.example.com%2Fw&key=ABCD-EFGH-JKLM",
                "https://play.example.com/other/ABCD", "https://play.example.com/j/AB<CD", "opentown://play.example.com/?fp=bb",
            }));
            // Taking a spent invite out of a link leaves where the world is, its certificate and how to wake it.
            Assert.That(Worlds.Uninvited("opentown://play.example.com:47600/?fp=bb&invite=ABCDE-FGHJK&wake=https%3A%2F%2Fwake.example.com%2F&key=k1"),
                Is.EqualTo("opentown://play.example.com:47600/?fp=bb&wake=https%3A%2F%2Fwake.example.com%2F&key=k1"));
        }

        [UnityTest, Category("Network")]
        public IEnumerator GameCenterSaysWhoIsJoiningAndAnOwnerAnswersThoseWhoAsk()
        {
            var door = Session.Port + 9;
            var gate = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, door);
            gate.Start();
            // Game Center takes a moment to answer, as the real one does.
            var asked = 0;
            GameCenter.Fake = () => ++asked < 3 ? null : "ok\nT:abc\nSam G\nhttps://static.gc.apple.com/key.cer\n1700000000000\nc2FsdA==\nc2lnbg==";
            game.JoinWorld(Worlds.Link($"127.0.0.1:{door}", tls: false));
            for (var frame = 0; frame < 6; frame++) yield return null;
            var device = Object.FindObjectsByType<Game>(FindObjectsSortMode.None).Single(found => found.IsClient);
            System.Net.Sockets.TcpClient outside = null;
            yield return Arrive(gate, arrived => outside = arrived);
            try
            {
                var sent = new System.IO.BinaryReader(outside.GetStream());
                Assert.That((sent.ReadInt32() > 0, sent.ReadByte(), sent.ReadInt32(), sent.ReadString(), sent.ReadByte(), sent.ReadString(), sent.ReadString(), sent.ReadString()),
                    Is.EqualTo((true, Session.Enter, Session.Version, "", (byte)3, "T:abc", "https://static.gc.apple.com/key.cer\n1700000000000\nc2FsdA==\nc2lnbg==", "Sam G")));
                sent.ReadString();

                // The world says this player owns it, and that someone is asking to come in.
                void Send(byte kind, System.Action<System.IO.BinaryWriter> fields)
                {
                    using var memory = new System.IO.MemoryStream();
                    using var writer = new System.IO.BinaryWriter(memory);
                    writer.Write(0);
                    writer.Write(kind);
                    fields(writer);
                    var bytes = memory.ToArray();
                    System.BitConverter.GetBytes(bytes.Length - 4).CopyTo(bytes, 0);
                    outside.GetStream().Write(bytes, 0, bytes.Length);
                }
                // Held at the door first: the device learns the world's name and says who it is waiting on.
                Send(Session.Wait, writer =>
                {
                    writer.Write("Test world");
                    writer.Write("Waiting for Ana to let you in");
                });
                for (var frame = 0; frame < 3; frame++) yield return null;
                Assert.That((device.Net.Held, device.Net.Joining, Worlds.At($"127.0.0.1:{door}")?.name), Is.EqualTo(("Waiting for Ana to let you in", "Test world", "Test world")));

                Send(Session.Credential, writer =>
                {
                    foreach (var word in new[] { "w1", "Test world", "p1", "owner", "", "world" }) writer.Write(word);
                });
                Send(Session.Pending, writer =>
                {
                    writer.Write(1);
                    writer.Write("r1");
                    writer.Write("Robin");
                });
                for (var frame = 0; frame < 5; frame++) yield return null;
                var world = Worlds.At($"127.0.0.1:{door}");
                Assert.That((device.Net.Standing, device.Net.Requests.Single(), world?.name, world?.token), Is.EqualTo(("owner", ("r1", "Robin"), "Test world", "")));
                Assert.That(Panels.Network(device, null).Choice, Is.EqualTo(1), "the menu opens on the answer");

                device.Net.Answer("r1", true);
                yield return null;
                Assert.That((device.Net.Requests.Count, sent.ReadInt32() > 0, sent.ReadByte(), sent.ReadString(), sent.ReadBoolean()), Is.EqualTo((0, true, Session.Decide, "r1", true)));

                // The world describes itself to its owner, who changes a member's home from the menu and is told how it went.
                Send(Session.RosterMessage, writer => writer.Write("{\"world\": \"Test world\", \"access\": \"invite\", \"characters\": \"world\", \"max_players\": 4, \"walkers\": 60, \"drivers\": 14, \"restart_needed\": false, \"link\": \"https://play.example.com/j/ABCD-EFGH-JKLM\", \"members\": [{\"id\": \"m2\", \"name\": \"Robin\", \"role\": \"member\", \"home\": 0, \"online\": true, \"banned\": false, \"you\": false}], \"requests\": []}"));
                for (var frame = 0; frame < 3; frame++) yield return null;
                Assert.That(device.Net.Board.link, Is.EqualTo("https://play.example.com/j/ABCD-EFGH-JKLM"));

                // A renamed world says who the player is again under its new name, and the device takes it up at once.
                Send(Session.Credential, writer =>
                {
                    foreach (var word in new[] { "w1", "Maple Street", "p1", "owner", "", "world" }) writer.Write(word);
                });
                for (var frame = 0; frame < 3; frame++) yield return null;
                Assert.That((device.Net.Joining, Worlds.At($"127.0.0.1:{door}")?.name), Is.EqualTo(("Maple Street", "Maple Street")));
                var panel = Panels.Member(device, device.Mine, "m2");
                // Turning the dial only chooses; selecting the row is what sends it.
                panel.Rows().Single(row => row.Label == "Home").Change(1);
                panel.Rows().Single(row => row.Label == "Home").Pick();
                Send(Session.Told, writer =>
                {
                    writer.Write(true);
                    writer.Write("Robin has home 1");
                });
                for (var frame = 0; frame < 3; frame++) yield return null;
                Assert.That((sent.ReadInt32() > 0, sent.ReadByte(), sent.ReadString(), sent.ReadString(), sent.ReadString(), panel.Rows().Select(row => (row.Label, row.Value)).First()),
                    Is.EqualTo((true, Session.Manage, "home", "m2", "1", ("Robin", "Robin has home 1"))));
            }
            finally
            {
                outside.Close();
                gate.Stop();
            }
        }

        [UnityTest, Category("Slow"), Category("Network")]
        public IEnumerator AWorldServersTownAdmitsWhoTheServerSendsIn()
        {
            Assert.That(new[] { Worlds.Parse("Play.Example.com"), Worlds.Parse("opentown://play.example.com:4000/?fp=AB12&invite=ABCDE-FGHJK&tls=off"), Worlds.Parse("not a host!") },
                Is.EqualTo(new (string, int, string, string, bool)?[] { ("play.example.com", Session.DefaultPort, "", "", true), ("play.example.com", 4000, "ab12", "ABCDE-FGHJK", false), null }));

            // The town a world server runs: nobody at this machine, heard only by the server beside it, and a heartbeat on disk.
            var status = System.IO.Path.Combine(Application.temporaryCachePath, "vworld-status.json");
            System.IO.File.Delete(status);
            Object.DestroyImmediate(game.gameObject);
            Game.Server = new ServerConfig { port = Session.Port, bind = "127.0.0.1", status = status, frameRate = 60 };
            var town = new GameObject("Town").AddComponent<Game>();
            yield return new WaitForSeconds(1.2f);
            Assert.That((town.Dedicated, town.Players.Count, town.Net.Role, System.IO.File.ReadAllText(status)),
                Is.EqualTo((true, 0, NetRole.Host, $"{{\"version\": {Session.Version}, \"map\": \"default\", \"mapHash\": \"\", \"players\": 0}}")));

            // A device comes to the server's door with an invite. The gateway here does what the real one does:
            // reads its Enter, tells the town to admit it to the third home, tells the device who it is, then passes bytes along.
            var door = Session.Port + 7;
            var gate = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, door);
            gate.Start();
            var character = new CharacterSave { Id = "visitor", Look = new Appearance { Name = "Visitor" }, Closet = Looks.Starter(1), Worn = Looks.Starter(1), Cash = 44 };
            Game.Joining = (Worlds.Link($"127.0.0.1:{door}", "ABCDE-FGHJK", tls: false), JsonUtility.ToJson(character));
            var folder = Saves.Folder = System.IO.Path.Combine(Application.temporaryCachePath, "Saves-" + System.Guid.NewGuid().ToString("N"));
            var device = new GameObject("Device").AddComponent<Game>();
            yield return null;
            System.Net.Sockets.TcpClient outside = null;
            yield return Arrive(gate, arrived => outside = arrived);
            var inside = new System.Net.Sockets.TcpClient("127.0.0.1", Session.Port) { ReceiveTimeout = 5000 };
            try
            {
                byte[] Frame(byte kind, System.Action<System.IO.BinaryWriter> fields)
                {
                    using var memory = new System.IO.MemoryStream();
                    using var writer = new System.IO.BinaryWriter(memory);
                    writer.Write(0);
                    writer.Write(kind);
                    fields(writer);
                    var bytes = memory.ToArray();
                    System.BitConverter.GetBytes(bytes.Length - 4).CopyTo(bytes, 0);
                    return bytes;
                }
                void Pass(System.Net.Sockets.TcpClient from, System.Net.Sockets.TcpClient to)
                {
                    if (from.Available == 0) return;
                    var bytes = new byte[from.Available];
                    to.GetStream().Write(bytes, 0, from.GetStream().Read(bytes, 0, bytes.Length));
                }

                var asked = new System.IO.BinaryReader(outside.GetStream());
                var (length, kind, version, map, credential, id, secret, name, save) = (asked.ReadInt32(), asked.ReadByte(), asked.ReadInt32(), asked.ReadString(), asked.ReadByte(), asked.ReadString(), asked.ReadString(), asked.ReadString(), asked.ReadString());
                Assert.That((kind, version, credential, id, secret, name), Is.EqualTo((Session.Enter, Session.Version, (byte)2, "", "ABCDE-FGHJK", "Visitor")));
                inside.GetStream().Write(Frame(Session.Admit, writer =>
                {
                    writer.Write(version);
                    writer.Write((sbyte)2);
                    writer.Write(save);
                }));
                outside.GetStream().Write(Frame(Session.Credential, writer =>
                {
                    foreach (var word in new[] { "w1", "Test world", "p1", "member", "tok-123", "world" }) writer.Write(word);
                }));
                for (var waited = 0f; waited < 3; waited += Time.unscaledDeltaTime)
                {
                    Pass(inside, outside);
                    Pass(outside, inside);
                    yield return null;
                }

                var guest = town.Players.Single();
                Assert.That((guest.Index, guest.Look.Name, guest.Cash, device.IsClient, device.Mine?.Index), Is.EqualTo((2, "Visitor", 44, true, (int?)2)));
                var world = Worlds.At($"127.0.0.1:{door}");
                Assert.That((world?.name, world?.playerId, world?.token), Is.EqualTo(("Test world", "p1", "tok-123")), "the device remembers who it is there, for next time");
                Assert.That(System.IO.File.ReadAllText(status), Does.Contain("\"players\": 1"));
                Assert.That(System.IO.Directory.Exists(folder) ? System.IO.Directory.GetFiles(folder).Length : 0, Is.EqualTo(0), "a world that keeps characters never writes this device's own");
            }
            finally
            {
                outside.Close();
                inside.Close();
                gate.Stop();
            }
        }

        [UnityTest]
        public IEnumerator ATaxiFindsFaresAndIsPaidByTheDistance()
        {
            var player = game.Players[0];
            var cab = Parked(VehicleKind.Taxi);
            cab.Place(openRoad, 90);
            yield return Board(cab);
            yield return null;
            var fare = game.Taxis.FareOf(player).Value;
            Assert.That((fare.aboard, game.Townspeople.Count(n => n.Waiting), player.Destination), Is.EqualTo((false, 1, (Vector3?)fare.pickup)));
            Assert.That(player.Status, Does.Match("^Taxi: pick up your fare   \\d:\\d\\d$"));
            Assert.That(player.Brief, Does.Contain("Get out of the cab at any time"));

            // Stopping beside the fare takes them aboard and marks where they want to go.
            cab.Place(fare.pickup + Vector3.right * 3, 90);
            yield return new WaitForSeconds(0.3f);
            fare = game.Taxis.FareOf(player).Value;
            Assert.That((fare.aboard, game.Townspeople.Count(n => n.Waiting), player.Destination), Is.EqualTo((true, 0, (Vector3?)fare.dropoff)));

            // Stopping at the destination pays the flag fall plus the distance, lets them out, and finds the next fare.
            var owed = TaxiService.Flag + Mathf.RoundToInt(Vector3.Distance(fare.pickup, fare.dropoff) * TaxiService.Rate);
            // The clock allows the length of the road at a brisk pace: here, well over ten seconds, so arriving at once earns a tip.
            cab.Place(fare.dropoff + Vector3.right * 3, 90);
            yield return new WaitForSeconds(0.3f);
            Assert.That(player.Cash - Player.StartingCash - owed, Is.GreaterThan(10));
            Assert.That((game.Taxis.FareOf(player)?.aboard, game.Townspeople.Count), Is.EqualTo(((bool?)false, 2)));

            // A fare who isn't reached in time takes another cab, and getting out ends the work.
            var paid = player.Cash;
            var missed = game.Taxis.FareOf(player).Value.pickup;
            (game.Taxis.Pace, game.Taxis.Grace) = (10000, 1);
            game.Taxis.Rush(player);
            yield return new WaitForSeconds(1.5f);
            Assert.That((player.Message, player.Cash), Is.EqualTo(("Too slow: your fare took another cab", paid)));
            yield return Tap(keys.enterKey);
            yield return null;
            Assert.That((game.Taxis.FareOf(player), player.Brief, player.Status), Is.EqualTo((((Vector3, Vector3, bool)?)null, (string)null, (string)null)));
        }

        [UnityTest]
        public IEnumerator ADeliveryRoundPaysForEachDoorAndABonusForSpeed()
        {
            var player = game.Players[0];
            var post = game.Layout.Deliveries.First(job => Vector3.Distance(job.Start, Town.PostSite) < 10);
            player.Teleport(post.Start, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Start a parcel round: 4 to deliver"));
            yield return Tap(keys.enterKey);
            Assert.That((player.Pack.Count(Item.Parcel), player.Destination), Is.EqualTo((DeliveryJob.Stops, post.NextStop(player))));

            for (var stop = 0; stop < DeliveryJob.Stops; stop++)
            {
                player.Teleport(post.NextStop(player).Value, 0);
                yield return null;
                Assert.That(player.Prompt, Is.EqualTo("Deliver the parcel"));
                yield return Tap(keys.enterKey);
            }
            // Thirty a door, and with nearly all the time left, close to the largest bonus.
            Assert.That((player.Pack.Count(Item.Parcel), post.NextStop(player), player.Status), Is.EqualTo((0, (Vector3?)null, (string)null)));
            Assert.That(player.Cash - Player.StartingCash, Is.InRange(DeliveryJob.Stops * DeliveryJob.Pay + DeliveryJob.Allowed / 4 - 10, DeliveryJob.Stops * DeliveryJob.Pay + DeliveryJob.Allowed / 4));
            // A pizza round from the diner is the same work; run out of time and what is left is taken back unpaid.
            var pizzas = game.Layout.Deliveries.First(job => job != post);
            var paid = player.Cash;
            pizzas.Limit = 0.5f;
            player.Teleport(pizzas.Start, 0);
            yield return null;
            yield return Tap(keys.enterKey);
            var first = pizzas.NextStop(player).Value;
            Assert.That((player.Pack.Count(Item.Pizza), Vector3.Distance(first, pizzas.Start) > DeliveryJob.Apart), Is.EqualTo((DeliveryJob.Stops, true)));
            yield return new WaitForSeconds(0.8f);
            Assert.That((player.Pack.Count(Item.Pizza), pizzas.NextStop(player), player.Message, player.Cash), Is.EqualTo((0, (Vector3?)null, "Out of time: 0 delivered", paid)));
        }

        [UnityTest]
        public IEnumerator ToysFromTheToyShopKnockPeopleAbout()
        {
            var player = game.Players[0];
            player.Teleport(game.Layout.ToyCounter, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Buy foam bat $30"));
            yield return Tap(keys.enterKey);
            Assert.That((player.Pack.Right, player.Cash), Is.EqualTo(((Item?)Item.FoamBat, Player.StartingCash - 30)));

            // Out on the street with someone standing ahead: the bat reaches arm's length, the zapper a long way,
            // and a balloon bursts where it lands.
            var target = game.Summon(0, 5, waiting: true);
            IEnumerator Use(Item toy, float ahead, float wait)
            {
                player.Teleport(openRoad, 90);
                target.Teleport(openRoad + Vector3.right * ahead, 270);
                player.Pack.Hold(null, toy);
                yield return new WaitForSeconds(1.5f);
                yield return Tap(keys.rKey);
                yield return new WaitForSeconds(wait);
            }
            yield return Use(Item.FoamBat, 1.5f, 0.1f);
            Assert.That((target.Health, target.Tumbling), Is.EqualTo((Character.MaxHealth - Player.BatDamage, true)));
            yield return Use(Item.Zapper, 14, 0.1f);
            Assert.That(target.Health, Is.EqualTo(Character.MaxHealth - Player.BatDamage - Player.ZapDamage));
            yield return Use(Item.Balloon, 17, 1.8f);
            Assert.That((target.Health, player.Pack.Right, player.Health), Is.EqualTo((Character.MaxHealth - Player.BatDamage - Player.ZapDamage - Player.SplashDamage, (Item?)null, Character.MaxHealth)));
        }

        [UnityTest]
        public IEnumerator MissionsAreTakenFromTheBoardAndUnlockInTurn()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            player.Teleport(missions.Board, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Notice board"));
            yield return Tap(keys.enterKey);
            Assert.That(player.Panel.Rows().Select(row => row.Value).Take(3), Is.EqualTo(new[] { "$100", "locked", "locked" }));
            yield return Tap(keys.enterKey);
            Assert.That((player.Panel, missions.Current(player)?.Id, player.Destination), Is.EqualTo(((Panel)null, "bearings", (Vector3?)game.Layout.Store)));
            Assert.That((player.Status, player.Brief.Split('\n')[0], player.Brief.Split('\n')[2]),
                Is.EqualTo(("Walking around: tutorial: step 1 of 5", "WALKING AROUND: TUTORIAL", "To quit this mission, go back to a notice board.")));

            // Each place visited moves it on to the next; the last pays out and opens every other mission on the board.
            foreach (var place in new[] { game.Layout.Store, game.Layout.ToyCounter, game.Layout.AutoShop.Bay, game.Layout.FishMarket.SellSpot, missions.Board })
            {
                Assert.That(player.Destination, Is.EqualTo((Vector3?)place));
                player.Teleport(place, 0);
                yield return null;
                yield return null;
            }
            Assert.That((missions.Current(player), player.Cash, player.Brief, missions.All.Count(mission => mission.Giver == "board"), missions.All.Count(mission => mission.Giver == "board" && missions.Unlocked(player, mission))),
                Is.EqualTo(((Mission)null, Player.StartingCash + 100, (string)null, 15, 15)));
            Assert.That(JsonUtility.FromJson<CharacterSave>(game.Record(player)).Missions, Is.EqualTo(new[] { "bearings" }));

            // The water fight brings its own challengers and balloons, and is won by soaking all three.
            player.Finished.AddRange(new[] { "fishing", "pilot" });
            missions.Take(player, missions.All[3]);
            yield return null;
            var rivals = game.Townspeople.Where(n => n.Waiting).ToList();
            Assert.That((rivals.Count, player.Pack.Count(Item.Balloon) + (player.Pack.Holding(Item.Balloon) ? 1 : 0)), Is.EqualTo((3, 6)));
            foreach (var rival in rivals) rival.Hit(Player.SplashDamage, Vector3.up);
            yield return null;
            yield return null;
            Assert.That((missions.Current(player), player.Cash, rivals.Count(n => n.Waiting)), Is.EqualTo(((Mission)null, Player.StartingCash + 400, 0)));
        }

        [UnityTest]
        public IEnumerator CentralSquareIsBuiltFromTheMapSouthOfTheGrid()
        {
            var roads = game.Layout.Roads;
            var district = game.Layout.District;
            yield return null;
            // Every junction can be reached and left, so traffic never meets a dead end.
            var stuck = district.Node.Where(node => roads.Links[node].Count == 0 || !roads.Links.Any(links => links.Contains(node)));
            Assert.That((stuck.Count(), district.Map.buildings.Length, district.Map.credit), Is.EqualTo((0, 1163, "Map data \u00a9 OpenStreetMap contributors, available under the Open Database License")));

            // Western Avenue runs out to the river and River Street runs back: the way between them goes round by
            // Franklin Street, not against the flow.
            Vector3 fork = roads.Nodes[district.Node[9]], bank = roads.Nodes[district.Node[10]], back = new Vector3(-224, 0, -372);
            var way = Routing.Route(roads, (fork + bank) / 2, fork);
            Assert.That(way.Any(point => Vector3.Distance(point, back) < 1), "the way from halfway along Western Avenue back to the square goes on to Franklin Street and in by River Street");
            Assert.That((roads.Links[district.Node[10]].Count, roads.Links[district.Node[10]].Contains(district.Node[9])), Is.EqualTo((1, false)));

            // Harvard Street and Broadway run on north into the grid, so the district is joined to it at three places.
            int Grid(int column) => column * Town.RoadLines.Length;
            Assert.That(new[] { 0, 3, 4 }.Select(column => roads.Links[Grid(column)].Count(node => roads.Nodes[node].z < -125)), Is.EqualTo(new[] { 1, 1, 1 }));
            // Only landmarks and the meetings of main streets are named on screen; side streets and shops are not.
            Assert.That(game.Layout.Names.Select(name => name.text).Intersect(new[] { "Massachusetts Avenue & Essex Street", "Dunkin'", "Columbia Street & Broadway" }), Is.EqualTo(new[] { "Columbia Street & Broadway" }));

            // Lafayette Square's plaza lies in the fork of the avenue and Columbia Street, with places to sit.
            var plaza = game.Layout.Names.Single(name => name.text == "Lafayette Square").Item1;
            Assert.That(game.Layout.Spots.Count(spot => spot.Label(game.Players[0]) == "Sit" && Vector3.Distance(spot.Position, plaza) < 40), Is.AtLeast(10));
            Assert.That(Physics.CheckBox(CastleStand.Middle + Vector3.up * 2, Vector3.one * 0.2f), "the white castle stands beside the Central Square Building");

            // A one-way residential street is narrow: one lane down the middle, and sidewalks closer in.
            var essex = Enumerable.Range(0, roads.Edges.Count).First(edge => roads.NarrowEdges.Contains(edge) && roads.OneWayEdges.Contains(edge));
            var (from, to) = roads.Edges[essex];
            Assert.That((roads.Width(essex).half, roads.LaneOn(from, to), roads.LaneOn(0, 1)), Is.EqualTo((RoadGraph.NarrowHalf, 0f, RoadGraph.Lane)));
            var beside = (roads.Nodes[from] + roads.Nodes[to]) / 2 + Vector3.Cross(Vector3.up, (roads.Nodes[to] - roads.Nodes[from]).normalized) * RoadGraph.NarrowWalk;
            Assert.That(Vector3.Distance(roads.Walk[roads.NearestWalk(beside)].At, beside), Is.LessThan(Vector3.Distance(roads.Nodes[from], roads.Nodes[to]) / 2));

            // City Hall stands beside the avenue with a notice board on its lawn, and the alley is a way through on foot.
            var hall = district.Map.buildings.Single(building => building.kind == "cityhall");
            Assert.That(Physics.Raycast(new Vector3(hall.x, 40, hall.z), Vector3.down, out var roof, 60) ? roof.point.y : 0, Is.GreaterThan(10));
            var player = game.Players[0];
            player.Teleport(game.Layout.Boards[0], 0);
            yield return null;
            Assert.That((player.Prompt, game.Layout.Names.Any(name => name.text == "Cambridge City Hall"), game.Layout.Names.Any(name => name.text == "Massachusetts Avenue & Prospect Street")),
                Is.EqualTo(("Notice board", true, true)));
            Vector3 alley = (roads.Nodes[district.Node[3]] + roads.Nodes[district.Node[7]]) / 2;
            Assert.That(Vector3.Distance(roads.Walk[roads.NearestWalk(alley)].At, alley), Is.LessThan(32));
            Assert.That(Physics.CheckSphere(alley + Vector3.up * 1.5f, 1), Is.False, "nothing stands in the alley");
        }

        [UnityTest, Category("Slow")]
        public IEnumerator WheelsOffThePavementSlowAVehicleInProportion()
        {
            game.RoughGround = true;
            var player = game.Players[0];
            // A quad bike is built for rough ground.
            var quad = Parked(VehicleKind.Quad);
            yield return Board(quad);
            quad.Place(new Vector3(30, 0, 150), 0);
            yield return new WaitForSeconds(0.3f);
            Assert.That(quad.Grip, Is.EqualTo(1));
            yield return Tap(keys.enterKey);
            yield return null;

            var car = Parked(VehicleKind.Car);
            yield return Board(car);
            // North of the grid a road runs on with a sidewalk either side and open grass beyond.
            var grips = new List<float>();
            foreach (var across in new[] { 0, RoadGraph.Kerb, 30 })
            {
                car.Place(new Vector3(across, 0, 140), 0);
                yield return new WaitForSeconds(0.3f);
                grips.Add(car.Grip);
            }
            Assert.That(grips, Is.EqualTo(new[] { 1, 0.5f, 0 }), "on the road, astride the sidewalk's edge, on the grass");

            // On grass it tops out at half speed, and the dashboard shows what it is doing.
            car.Place(new Vector3(46, 0, 146), 270);
            yield return Hold(keys.wKey, 2.6f);
            Assert.That(car.Speed, Is.InRange(car.TopSpeed * Vehicle.RoughSpeed - 2.5f, car.TopSpeed * Vehicle.RoughSpeed + 0.5f));
            Assert.That((player.Dash?.speed, player.Dash?.soundness), Is.EqualTo(((float?)Mathf.Abs(car.Speed), (float?)1)).Within(0.5f));
            yield return Tap(keys.enterKey);
            yield return null;
            Assert.That(player.Dash, Is.Null);
        }

        [UnityTest]
        public IEnumerator AMissionCanBeRefusedGivenUpOrRunOutOfTime()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            player.Finished.AddRange(missions.All.Select(mission => mission.Id));
            yield return null;

            // With no room for the balloons the water fight doesn't start.
            player.Pack.Add(Item.Balloon, Inventory.Capacity - 2);
            missions.Take(player, missions.All[3]);
            Assert.That((missions.Current(player), player.Message), Is.EqualTo(((Mission)null, "Make room in your backpack for six balloons first")));
            player.Pack.RemoveAll(Item.Balloon);

            missions.Take(player, missions.All[0]);
            missions.Abandon(player);
            Assert.That((missions.Current(player), player.Brief, player.Message), Is.EqualTo(((Mission)null, (string)null, "Mission abandoned")));

            // The bus route has a clock; when it runs out the mission ends and the bus it lent is taken back.
            missions.All[4].Limit = 0.5f;
            missions.Take(player, missions.All[4]);
            yield return null;
            Assert.That(game.Vehicles.Count(vehicle => vehicle.Kind == VehicleKind.Bus), Is.EqualTo(1));
            yield return new WaitForSeconds(0.8f);
            Assert.That((missions.Current(player), player.Message, game.Vehicles.Count(vehicle => vehicle.Kind == VehicleKind.Bus)),
                Is.EqualTo(((Mission)null, "Out of time: mission failed", 0)));
        }

        [UnityTest]
        public IEnumerator ASaveKeepsEveryVehicleAHomeCanHoldAndRefusesAStrayFileName()
        {
            var save = new CharacterSave { Garage = Enumerable.Range(0, 9).Select(_ => new VehicleSave { Kind = VehicleKind.Car, Tuning = new int[4] }).ToList() };
            Assert.That(save.Checked().Garage.Count, Is.EqualTo(CharacterSave.MaxVehicles));

            // A save from before vehicles kept their paint and tuning only lists their kinds; they still come home.
            yield return null;
            var player = game.Players[0];
            game.Load(player, new CharacterSave { Id = "early", Look = new Appearance { Name = "Early" }, Closet = Looks.Starter(0), Worn = Looks.Starter(0), Vehicles = { VehicleKind.Car } });
            yield return null;
            Assert.That(game.Vehicles.Count(vehicle => vehicle.Owner == player && vehicle.Kind == VehicleKind.Car), Is.EqualTo(1));

            Saves.Folder = System.IO.Path.Combine(Application.temporaryCachePath, "save-names");
            Assert.That(() => Saves.Write(new CharacterSave { Id = "../elsewhere" }), Throws.ArgumentException);
            Assert.That(System.IO.File.Exists(System.IO.Path.Combine(Application.temporaryCachePath, "elsewhere.json")), Is.False);
        }

        [UnityTest]
        public IEnumerator TheFishingRiverAndBusMissionsPayOutWhenFinished()
        {
            var player = game.Players[0];
            var missions = game.Missions;
            player.Finished.AddRange(missions.All.Select(mission => mission.Id));
            IEnumerator Settle()
            {
                yield return null;
                yield return null;
            }

            // Gone fishing: a pole is lent, three fish are caught, and selling them at the market finishes it.
            var cash = player.Cash;
            missions.Take(player, missions.All[1]);
            yield return Settle();
            Assert.That(player.Pack.Has(Item.FishingPole));
            player.Pack.Add(Item.Fish, 3);
            yield return Settle();
            var market = game.Layout.FishMarket.SellSpot;
            var worth = FishMarket.Haul(player).worth;
            Assert.That(player.Destination, Is.EqualTo((Vector3?)market));
            player.Teleport(market, 0);
            yield return null;
            yield return Tap(keys.enterKey);
            yield return Settle();
            Assert.That((missions.Current(player), player.Cash - cash), Is.EqualTo(((Mission)null, 150 + worth)));

            // River pilot: board at the southern dock, pass the last bridge, step ashore at the north dock.
            cash = player.Cash;
            missions.Take(player, missions.All[2]);
            yield return Settle();
            var boat = game.Vehicles.Where(vehicle => vehicle.Kind == VehicleKind.Rowboat).OrderBy(vehicle => Vector3.Distance(vehicle.transform.position, player.Destination.Value)).First();
            var dock = game.Layout.Docks.OrderBy(pier => Vector3.Distance(pier.End, boat.transform.position)).First();
            player.Teleport(dock.Nearest(boat.transform.position), 0);
            yield return null;
            yield return Tap(keys.enterKey);
            yield return Settle();
            Assert.That((player.Vehicle, missions.Current(player)?.Id), Is.EqualTo((boat, "pilot")));
            boat.Place(new Vector3(boat.transform.position.x, boat.transform.position.y, West.Bridges[^1] + 25), 0);
            yield return new WaitForSeconds(0.3f);
            yield return Tap(keys.enterKey);
            yield return null;
            player.Teleport(player.Destination.Value, 0);
            yield return Settle();
            Assert.That((missions.Current(player), player.Cash - cash), Is.EqualTo(((Mission)null, 250)));

            // The number 9: board the bus it lends and stop at each of the four stops in turn.
            cash = player.Cash;
            missions.Take(player, missions.All[4]);
            yield return Settle();
            var bus = game.Vehicles.First(vehicle => vehicle.Kind == VehicleKind.Bus);
            yield return Board(bus);
            yield return Settle();
            for (var stop = 0; stop < 4; stop++)
            {
                Assert.That(missions.Current(player)?.Id, Is.EqualTo("busroute"), $"still on the route before stop {stop + 1}");
                bus.Place(player.Destination.Value, 0);
                yield return new WaitForSeconds(0.3f);
            }
            Assert.That((missions.Current(player), player.Cash - cash, game.Vehicles.Contains(bus)), Is.EqualTo(((Mission)null, 400, true)));
        }

        [UnityTest]
        public IEnumerator TheRiverAndTheLakeHaveTheirOwnFishAndPrizeCatches()
        {
            (game.BiteWait, game.FishRestock) = (Vector2.one * 0.3f, 1);
            var player = game.Players[0];
            player.Pack.Give(Item.FishingPole);
            foreach (var (water, everyday, prize) in new[] { (1, Item.Trout, Item.Pike), (2, Item.Bass, Item.Catfish), (0, Item.Fish, Item.Tuna) })
            {
                // Stand where a cast lands in one of this water's patches: on the bank, or on a dock where the bank is too far.
                bool InReach(Vector3 from, Vector3 center) => Mathf.Abs(Vector3.Distance(new Vector3(from.x, 0, from.z), new Vector3(center.x, 0, center.z)) - Player.CastDistance) < FishingArea.Radius - 0.5f;
                var (patch, stand) = (from area in game.Layout.Sea.Areas where area.Water == water
                                      from spot in Enumerable.Range(0, 80).Select(step => area.Center + Quaternion.Euler(0, step % 16 * 22.5f, 0) * Vector3.forward * (Player.CastDistance + step / 16))
                                          .Where(spot => OpenTown.Water.Depth(spot) <= 0).Select(spot => new Vector3(spot.x, 0, spot.z))
                                          .Concat(game.Layout.Docks.Select(dock => dock.Nearest(area.Center)))
                                      where InReach(spot, area.Center) select (area.Center, spot)).First();
                var toward = Vector3.ProjectOnPlane(patch - stand, Vector3.up);
                foreach (var (chance, expected) in new[] { (0f, everyday), (1f, prize) })
                {
                    game.RareCatch = chance;
                    player.Teleport(stand, Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg);
                    yield return Tap(keys.rKey);
                    Assert.That(player.Fishing, Is.True, $"cast into water {water} from {stand}");
                    yield return new WaitForSeconds(0.5f);
                    yield return Tap(keys.rKey);
                    yield return ReelIn(0.1f);
                    Assert.That(player.Pack.Count(expected), Is.EqualTo(1), $"{expected} from water {water}");
                }
            }
        }

        [UnityTest, Category("Network")]
        public IEnumerator AFullTownTurnsANewcomerAway()
        {
            // Four gamepads fill the four homes.
            for (var pad = 0; pad < Game.MaxPlayers; pad++) InputSystem.AddDevice<Gamepad>();
            yield return null;
            yield return null;
            Assert.That(game.Players.Count, Is.EqualTo(Game.MaxPlayers));
            game.Net.Host(true);
            Game.Joining = ("127.0.0.1", JsonUtility.ToJson(new CharacterSave { Id = "late", Look = new Appearance { Name = "Late" }, Closet = Looks.Starter(0), Worn = Looks.Starter(0) }));
            new GameObject("Device").AddComponent<Game>();
            yield return new WaitForSeconds(1.5f);
            var towns = Object.FindObjectsByType<Game>();
            var told = towns.SelectMany(town => town.Players).Select(player => player.Message).Append(Game.Notice);
            Assert.That((game.Players.Count, towns.Count(town => town.IsClient)), Is.EqualTo((Game.MaxPlayers, 0)));
            Assert.That(told, Has.Member("That game is full"));
        }

        [UnityTest]
        public IEnumerator TheSubwayCarriesARiderBetweenItsFourStations()
        {
            var player = game.Players[0];
            var subway = game.Layout.Subway;
            Assert.That(subway.Stations.Select(station => station.name), Is.EqualTo(new[] { "Central", "Old Town", "Park", "West Bank" }));
            Assert.That(Vector3.Distance(subway.Stations[2].at, Town.ParkCenter), Is.LessThan(25), "the park's is on its grass");
            player.Teleport(subway.Stations[0].at, 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Subway"));
            yield return Tap(keys.enterKey);
            Assert.That(player.Panel.Rows().Select(row => row.Label), Is.EqualTo(new[] { "Ride to Old Town", "Ride to Park", "Ride to West Bank", "Close" }));
            yield return Tap(keys.enterKey);
            yield return null;
            Assert.That((player.Panel, player.Cash, Vector3.Distance(player.transform.position, subway.Stations[1].at) < 4, player.Message),
                Is.EqualTo(((Panel)null, Player.StartingCash - Subway.Fare, true, "Old Town station")));

            // Without the fare there is no ride.
            player.Spend(player.Cash);
            yield return Tap(keys.enterKey);
            yield return Tap(keys.enterKey);
            Assert.That((Vector3.Distance(player.transform.position, subway.Stations[1].at) < 4, player.Message), Is.EqualTo((true, "The fare is $2")));
        }

        [UnityTest]
        public IEnumerator ThePortHasItsParkAndTexturedBuildings()
        {
            var player = game.Players[0];
            var parks = game.Layout.District.Map.parks;
            var park = parks[0];
            yield return null;
            Assert.That(parks.Select(green => green.name), Is.EqualTo(new[] { "Clement G. Morgan Park", "Sennott Park" }));
            Assert.That(game.Layout.Names.Any(name => name.text == "Lafayette Square Fire Station"));
            // The Port stands on a headland east of the old shore: dry there, and sea to the north of it.
            Assert.That((OpenTown.Water.Depth(new Vector3(300, 0, -400)), OpenTown.Water.Depth(new Vector3(300, 0, 60)) > 3), Is.EqualTo((0f, true)));
            player.Teleport(new Vector3(park.x, 0, park.z - park.depth / 6), 0);
            yield return null;
            Assert.That(player.Prompt, Is.EqualTo("Shoot a basket"));
            yield return Tap(keys.enterKey);
            Assert.That(new[] { "Swish!", "Off the rim" }, Has.Member(player.Message));

            // A parking lot is paved, not grass: wheels grip in the middle of one.
            var lot = game.Layout.Lots.OrderByDescending(outline => outline.Length).First();
            var middle = new Vector2(lot.Average(corner => corner.x), lot.Average(corner => corner.y));
            Assert.That((game.Layout.District.Map.lots.Length > 50, game.Layout.IsPaved(new Vector3(lot[0].x * 0.02f + middle.x * 0.98f, 0, lot[0].y * 0.02f + middle.y * 0.98f))), Is.EqualTo((true, true)));

            // A wall's material is shared by every building of that colour and make, and carries its picture.
            var wall = Walls.Of(Color.red, Walls.Style.Brick);
            Assert.That((wall.mainTexture != null, Walls.Of(Color.red, Walls.Style.Brick), Walls.Of(Color.red, Walls.Style.Siding) == wall), Is.EqualTo((true, wall, false)));
        }

        [UnityTest]
        public IEnumerator TheSpyHeistRunsFromTheManholeToTheDiamond()
        {
            var player = game.Players[0];
            var (missions, heist) = (game.Missions, game.Layout.Heist);
            IEnumerator Use(Vector3 at, string prompt)
            {
                player.Teleport(at, 0);
                yield return null;
                Assert.That(player.Prompt, Is.EqualTo(prompt));
                yield return Tap(keys.enterKey);
                yield return null;
                yield return null;
            }
            var desk = heist.Desk + Vector3.forward * 1.2f;

            // To someone the notice board hasn't sent, the manhole is only a cover in the sidewalk.
            player.Teleport(heist.Manhole, 0);
            yield return null;
            yield return Tap(keys.enterKey);
            Assert.That((player.Prompt, heist.InDen(player.transform.position)), Is.EqualTo(((string)null, false)));

            // The board's lead goes down the manhole to the den, where the Chief has two jobs, one locked behind the other.
            player.Finished.Add("bearings");
            missions.Take(player, missions.All.Single(mission => mission.Id == "manhole"));
            yield return Use(heist.Manhole, "Open the manhole and climb down");
            Assert.That((heist.InDen(player.transform.position), game.Townspeople.Count(person => person.Waiting)), Is.EqualTo((true, 1)));
            yield return Use(desk, "Talk to The Chief");
            Assert.That((player.Panel.Title, player.Finished.Contains("manhole")), Is.EqualTo(("The Chief", true)));
            Assert.That(player.Panel.Rows().Select(row => (row.Label, row.Value)), Is.EqualTo(new[] { ("The right tool", "$300"), ("The diamond", "locked"), ("Close", null) }));
            yield return Tap(keys.enterKey);
            Assert.That((missions.Current(player)?.Id, player.Destination), Is.EqualTo(("screwdriver", (Vector3?)heist.Annex)));

            // The maze's vent won't open without the screwdriver that lies beside it.
            yield return Use(heist.Annex + Vector3.right * 3.2f, "Go down into the records annex");
            Assert.That(heist.InMaze(player.transform.position));
            var vent = heist.MazeEnd + new Vector3(-0.3f, 0, 0.9f);
            yield return Use(vent, "A vent, screwed shut");
            Assert.That((heist.InMaze(player.transform.position), player.Message), Is.EqualTo((true, "The vent is screwed shut. A screwdriver would do it")));
            yield return Use(heist.MazeEnd + new Vector3(0.5f, 0, 0.5f), "Take the screwdriver");
            yield return Use(vent, "Unscrew the vent and climb through");
            Assert.That((heist.InMaze(player.transform.position), player.transform.position.y > -1, player.Pack.Has(Item.Screwdriver)), Is.EqualTo((false, true, true)));
            player.Teleport(desk, 0);
            yield return null;
            yield return null;
            Assert.That((missions.Current(player), player.Cash), Is.EqualTo(((Mission)null, Player.StartingCash + 350)));

            // The diamond can be seen through the glass but not reached, except down through the roof vent.
            yield return Tap(keys.enterKey);
            yield return Tap(keys.sKey);
            yield return Tap(keys.enterKey);
            Assert.That(missions.Current(player)?.Id, Is.EqualTo("diamond"));
            var gem = heist.Museum + new Vector3(0, 1.4f, -0.9f);
            Assert.That(Physics.Linecast(gem + Vector3.right * 5, gem + Vector3.right * 0.5f), "glass stands between the gallery and the diamond");
            player.Teleport(heist.Museum + Vector3.right * 9, 0);
            yield return null;
            yield return null;
            yield return Use(heist.Roof, "Unscrew the vent and climb through");
            Assert.That(heist.InChamber(player.transform.position));
            yield return Use(heist.Museum + new Vector3(0, 0, -0.1f), "Take the diamond");
            Assert.That(player.Pack.Has(Item.Diamond));
            player.Teleport(desk, 0);
            yield return null;
            yield return null;
            Assert.That((missions.Current(player), player.Pack.Has(Item.Diamond), player.Cash, player.Health),
                Is.EqualTo(((Mission)null, false, Player.StartingCash + 1850, Character.MaxHealth)), "and being underground is not drowning");
        }
    }
}
