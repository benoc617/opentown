using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public partial class Player : Character
    {
        public const float MinPitch = -25, MaxPitch = 70, ArrivalDistance = 8;
        public const int StartingCash = 50, HospitalFee = 25;
        public static readonly Color[] Colors = { new(0.2f, 0.45f, 0.9f), new(0.9f, 0.3f, 0.3f), new(0.3f, 0.75f, 0.4f), new(0.65f, 0.4f, 0.85f) };

        public int Index => Home.Index;
        public Home Home { get; private set; }
        public Gamepad Pad { get; set; }
        public Camera View { get; private set; }
        public int Cash { get; private set; } = StartingCash;
        public string Prompt { get; private set; }
        public string Tip { get; private set; }
        public bool AvatarVisible => model.gameObject.activeSelf;

        /// Where the player has asked to be guided, and the road route there.
        public Vector3? Destination { get; private set; }
        public List<Vector3> Route { get; private set; }
        public bool MapOpen { get; private set; }
        public Vector3 MapCursor { get; private set; }
        public float Yaw => yaw;

        /// Where the map sits on screen, in pixels from the bottom left: a corner inset, or large when open.
        public Rect MapFrame
        {
            get
            {
                var area = View.pixelRect;
                var unit = HudUnit;
                if (!MapOpen) return new Rect(area.x + unit, area.y + unit, unit * 9, unit * 9);
                var size = Mathf.Min(area.width, area.height) - unit * 5;
                return new Rect(area.x + (area.width - size) / 2, area.yMax - unit * 1.5f - size, size, size);
            }
        }

        static float HudUnit => Mathf.Max(14f, Screen.height / 36f);

        const float WalkSpeed = 6, ClimbSpeed = 4, ReachDistance = 2.5f, SpotReach = 1.8f, BailSpeed = 5, BailDamage = 0.8f;
        const float CursorSpeed = 150, RouteInterval = 0.5f;

        MapView map;
        float yaw, pitch = 20, routeAge;
        int landmark;

        public static Player Spawn(Game game, Home home)
        {
            var player = Build.Group(game.transform, $"Player {home.Index + 1}", Build.ActorLayer).gameObject.AddComponent<Player>();
            player.game = game;
            player.Home = home;
            player.CreateBody(Colors[home.Index]);
            Build.Part(player.model, PrimitiveType.Cube, new Vector3(0, 1.72f, 0.2f), new Vector3(0.5f, 0.1f, 0.35f), Colors[home.Index]);

            player.View = new GameObject($"Camera {home.Index + 1}").AddComponent<Camera>();
            player.View.transform.SetParent(game.transform, false);
            player.View.farClipPlane = 600;
            player.View.cullingMask = ~MapView.AllLayers;
            player.map = new MapView(game, player);
            if (home.Index == 0) player.View.gameObject.AddComponent<AudioListener>();
            player.Teleport(home.Spawn, home.Yaw);
            return player;
        }

        public override void Teleport(Vector3 position, float facing)
        {
            base.Teleport(position, facing);
            yaw = facing;
        }

        public bool Spend(int amount)
        {
            if (Cash < amount) return false;
            Cash -= amount;
            return true;
        }

        /// Wakes up back at home, minus the hospital's fee.
        protected override void Recover()
        {
            Cash = Mathf.Max(0, Cash - HospitalFee);
            Teleport(Home.Spawn, Home.Yaw);
        }

        void Update()
        {
            var controls = Controls.Read(Pad, Index == 0);
            Soak();
            if (controls.Map) (MapOpen, MapCursor) = (!MapOpen, transform.position);
            if (MapOpen)
            {
                Browse(controls);
                // While the map is up the same buttons steer the cursor, so the character stands still.
                controls = default;
            }

            yaw += controls.Look.x * 120 * Time.deltaTime;
            pitch = Mathf.Clamp(pitch - controls.Look.y * 90 * Time.deltaTime, MinPitch, MaxPitch);
            if (Riding) Ride(controls);
            else Walk(controls);
            Navigate();
        }

        /// Map controls: move the cursor, step through landmarks, set or clear the destination.
        void Browse(Controls controls)
        {
            var reach = Town.HalfSize;
            // The map is turned to the player's view, so the stick moves the cursor relative to that.
            var cursor = MapCursor + Quaternion.Euler(0, yaw, 0) * new Vector3(controls.Move.x, 0, controls.Move.y) * (CursorSpeed * Time.unscaledDeltaTime);
            if (controls.Next)
            {
                var landmarks = new[] { Home.Spawn, game.Layout.Store, Town.ParkCenter };
                cursor = landmarks[landmark++ % landmarks.Length];
            }
            MapCursor = new Vector3(Mathf.Clamp(cursor.x, -reach, reach), 0, Mathf.Clamp(cursor.z, -reach, reach));

            if (controls.Descend) (Destination, Route) = (null, null);
            if (!controls.Interact) return;
            Destination = MapCursor;
            routeAge = RouteInterval;
            MapOpen = false;
        }

        void Navigate()
        {
            if (Destination is not { } destination) return;
            if (Vector3.ProjectOnPlane(destination - transform.position, Vector3.up).magnitude < ArrivalDistance)
            {
                (Destination, Route) = (null, null);
                return;
            }
            if ((routeAge += Time.deltaTime) < RouteInterval) return;
            routeAge = 0;
            Route = Routing.Route(transform.position, destination);
        }

        void Walk(Controls controls)
        {
            Prompt = Tip = null;
            if (Incapacitated()) return;

            var direction = Quaternion.Euler(0, yaw, 0) * new Vector3(controls.Move.x, 0, controls.Move.y);
            if (direction.sqrMagnitude > 0.01f)
            {
                Face(direction);
                // Only forward motion pulls the camera round, so running toward it doesn't spin the view.
                yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(direction).eulerAngles.y, Mathf.Max(0, controls.Move.y) * 1.5f * Time.deltaTime);
            }

            // In an elevator the jump and descend buttons call the next floor up or down.
            var lift = game.Layout.ElevatorAt(transform.position);
            if (lift != null)
            {
                Tip = Pad != null ? "A up   B down" : "Space up   Shift down";
                if (controls.Next) lift.Go(1);
                else if (controls.Descend) lift.Go(-1);
            }

            // On a ladder, forward and back mean up and down.
            var climbing = game.Layout.OnLadder(transform.position);
            var rise = climbing ? Climb(Mathf.Abs(controls.Move.y) > 0.1f ? Mathf.Sign(controls.Move.y) * ClimbSpeed : 0) : Fall(controls.Jump && lift == null);
            body.Move((direction * (climbing ? WalkSpeed * 0.4f : WalkSpeed) + Vector3.up * rise) * Time.deltaTime);
            Cash += game.CollectCash(transform.position);

            var nearby = game.FreeVehicleNear(transform.position, ReachDistance);
            if (nearby != null)
            {
                Prompt = $"{(nearby.ShowsRider ? "Ride" : "Drive")} {nearby.Kind}";
                if (controls.Interact) Board(nearby);
            }
            else if (game.Layout.SpotNear(transform.position, SpotReach) is { } spot)
            {
                Prompt = spot.Label(this);
                if (controls.Interact) spot.Use(this);
            }
        }

        void Ride(Controls controls)
        {
            Vehicle.Input = controls;
            RideAlong();
            yaw = Mathf.LerpAngle(yaw, Vehicle.transform.eulerAngles.y, 3 * Time.deltaTime);
            var bailing = Vehicle.Airborne || Vehicle.Velocity.magnitude > BailSpeed;
            Prompt = bailing ? "Bail out" : $"Exit {Vehicle.Kind}";
            Tip = !Vehicle.Flies ? null : Pad != null ? "A up   B down" : "Space up   Shift down";
            if (!controls.Interact) return;

            var velocity = Leave().Velocity;
            if (bailing) Hit(Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude * BailDamage, velocity);
        }

        void LateUpdate()
        {
            var target = transform.position + Vector3.up * 1.6f;
            var back = Quaternion.Euler(pitch, yaw, 0) * Vector3.back;
            var distance = !Riding ? 7f : Vehicle.Flies ? 15f : 11f;
            if (Physics.SphereCast(target, 0.3f, back, out var hit, distance, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore))
                distance = hit.distance;
            View.transform.position = target + back * distance;
            View.transform.LookAt(target);
            map.Refresh();
        }

        void OnDestroy()
        {
            if (Riding) Vehicle.Driver = null;
            if (View != null) Destroy(View.gameObject);
            map?.Destroy();
        }
    }
}
