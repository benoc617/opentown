using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public partial class Player : Character
    {
        public const float MinPitch = -25, MaxPitch = 70, ArrivalDistance = 8;
        public const int StartingCash = 50, HospitalFee = 25;
        public static readonly Color[] Colors = { new(0.2f, 0.45f, 0.9f), new(0.9f, 0.3f, 0.3f), new(0.3f, 0.75f, 0.4f), new(0.65f, 0.4f, 0.85f) };
        /// The cloth colour nearest each player's own, for the T-shirt they start in.
        static readonly int[] ShirtColors = { 1, 0, 2, 7 };

        public int Index => Home.Index;
        public Home Home { get; private set; }
        public Gamepad Pad { get; set; }
        public Camera View { get; private set; }
        public int Cash { get; private set; } = StartingCash;
        public string Prompt { get; private set; }
        /// Whether the prompt is something Interact will do, or just information.
        public bool PromptActs { get; private set; }
        public string Tip { get; private set; }
        public bool AvatarVisible => model.gameObject.activeSelf;
        public Inventory Pack { get; } = new();
        /// The line at the top for the work in hand: its name, how it stands and its clock.
        public string Status => work != null ? work.Line : statusSeen;
        /// The latest passing message, while it is still on screen.
        public string Message => Time.time < messageUntil ? message : null;
        public bool Fishing => bobber != null;
        /// The elevator the player is standing in, and the floor they have highlighted.
        public Elevator Lift { get; private set; }
        public int LiftChoice { get; private set; }
        /// The list offered by the spot the player is at, such as the home computer, and the highlighted row.
        public string[] Menu { get; private set; }
        public int MenuChoice { get; private set; }
        public bool InventoryOpen => Panel != null && Panel == inventory;
        /// The shift the player is working, if any.
        public ServiceJob Job { get; set; }

        /// Where the player has asked to be guided, and the road route there.
        public Vector3? Destination { get; private set; }
        public List<Vector3> Route { get; private set; }
        public bool MapOpen { get; private set; }
        public Vector3 MapCursor { get; private set; }
        public float Yaw => yaw;

        /// Where a point in the town appears on this player's map, in screen pixels.
        public Vector2 MapScreenPoint(Vector3 world) => map.ScreenAt(world);
        /// Where this player's map draws another player's arrow.
        /// How far the open map is zoomed in, and how far its middle has been slid from the town's. These belong to
        /// the device showing the map, not to the host: a pinch is never sent anywhere.
        /// What a mission in hand needs this player to keep: the fish market won't buy these.
        public readonly HashSet<Item> Reserved = new();
        public float MapZoom { get; private set; } = 1;
        public Vector3 MapPan { get; private set; }
        const float MostZoom = 6;

        /// Pinching or the mouse wheel zooms the open map; one finger sliding moves it.
        void ZoomMap()
        {
            if (!MapOpen)
            {
                (MapZoom, MapPan) = (1, default);
                return;
            }
            var wheel = Uses == Device.Touch || UnityEngine.InputSystem.Mouse.current == null ? 0 : UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            MapZoom = Mathf.Clamp(MapZoom * TouchPad.Pinch * (1 + 0.15f * System.Math.Sign(wheel)), 1, MostZoom);
            var span = Town.MapSpan / MapZoom;
            var slid = Quaternion.Euler(0, Yaw, 0) * new Vector3(-TouchPad.Drag.x, 0, -TouchPad.Drag.y) * (span / Mathf.Max(1, MapFrame.height));
            // The map never slides further than leaves the town's middle at its edge.
            var room = (Town.MapSpan - span) / 2;
            MapPan = Vector3.ClampMagnitude(MapPan + slid, room);
        }

        public Vector3 MapMark(Player other) => map.Mark(other);
        public Vector3 MapMark(Vector3 point) => map.Mark(point);

        /// The vehicles this player owns and has left somewhere other than home, which their map marks.
        public List<Vehicle> Left => game.Vehicles.FindAll(vehicle => vehicle.Owner == this && vehicle.Driver == null && Vector3.Distance(vehicle.transform.position, Home.Center) > HomeReach);
        const float HomeReach = 22;

        /// Where the map sits on screen, in pixels from the bottom left: a corner inset, or large when open.
        public Rect MapFrame
        {
            get
            {
                var area = View.pixelRect;
                var unit = HudUnit;
                if (!MapOpen) return new Rect(area.x + unit, area.y + unit, unit * 9, unit * 9);
                var size = Mathf.Min(area.width, area.height) - unit * 7.2f;
                return new Rect(area.x + (area.width - size) / 2, area.yMax - unit * 3.7f - size, size, size);
            }
        }

        public static float HudUnit => Mathf.Max(14f, Screen.height / 36f);

        const float PanelView = 3.4f;
        const float WalkSpeed = 6, ClimbSpeed = 4, ReachDistance = 2.5f, SpotReach = 1.8f, BailSpeed = 5, BailDamage = 0.8f;
        public const float CursorSpeed = 150, RouteInterval = 0.5f, CastDistance = 6, BiteWindow = 2, MessageTime = 3;

        MapView map;
        bool biteHeard;
        Panel inventory;
        Spot menuSpot;
        FishingArea fishingIn;
        Transform bobber;
        readonly Dictionary<Item, Transform>[] hands = { new(), new() };
        Vector3 castFrom;
        Vector2 lastPointer;
        Vector3? lastAim;
        string message;
        float yaw, pitch = 20, routeAge, biteAt, messageUntil;
        int landmark;

        public static Player Spawn(Game game, Home home)
        {
            var player = Build.Group(game.transform, $"Player {home.Index + 1}", Build.ActorLayer).gameObject.AddComponent<Player>();
            player.game = game;
            player.Home = home;
            player.Closet = Looks.Starter(ShirtColors[home.Index]);
            player.CreateBody(new Appearance { Name = $"Player {home.Index + 1}" }, new List<Garment>(player.Closet));
            // One hidden model of every item at each hand; ShowHands reveals whichever is held.
            for (var hand = 0; hand < 2; hand++)
                foreach (Item item in System.Enum.GetValues(typeof(Item)))
                {
                    player.hands[hand][item] = Items.Model(hand == 0 ? player.figure.LeftHand : player.figure.RightHand, item);
                }
            player.ShowHands();

            player.View = new GameObject($"Camera {home.Index + 1}").AddComponent<Camera>();
            player.View.transform.SetParent(game.transform, false);
            player.View.farClipPlane = 600;
            // Nothing here uses automatic layout, and without it IMGUI skips a pass over every OnGUI.
            player.useGUILayout = false;
            player.View.cullingMask = ~MapView.AllLayers;
            player.map = new MapView(game, player);
            // One pair of ears: in split screen everyone hears from the first player's camera.
            // On a joining device nobody is shown until the host says which player is this one.
            player.Appear(home.Index == 0 && !game.IsClient);
            player.Teleport(home.Spawn, home.Yaw);
            return player;
        }

        public override void Teleport(Vector3 position, float facing)
        {
            base.Teleport(position, facing);
            yaw = facing;
        }

        public void Earn(int amount)
        {
            Cash += amount;
            if (amount > 0) Sound.Play(Sfx.Coins, transform.position);
        }

        public void Say(string text) => (message, messageUntil) = (text, Time.time + MessageTime);

        /// Something the player must not miss, such as why they are back in their own town: shown in a box
        /// of its own for a good while, not for the moment a passing message gets.
        public void Warn(string text) => (notice, noticeUntil) = (text, Time.unscaledTime + 20);

        public string Warning => notice != null && Time.unscaledTime < noticeUntil ? notice : null;
        string notice;
        float noticeUntil;

        void ShowHands()
        {
            foreach (var (item, held) in hands[0]) held.gameObject.SetActive(Pack.Left == item);
            foreach (var (item, held) in hands[1]) held.gameObject.SetActive(Pack.Right == item);
        }

        /// Runs a cast that is in the water: the wait, the bite, the fish getting away, and the fight once
        /// it is hooked.
        void WatchLine(Controls controls)
        {
            if (!Fishing) return;
            var biting = Time.time >= biteAt;
            var key = PoleRight ? Says("Press R", "Press RT", "Tap Right") : Says("Press Q", "Press LT", "Tap Left");
            if (!Pack.Holding(Item.FishingPole) || Vector3.Distance(transform.position, castFrom) > 1) StopFishing(Reeling ? "It got away" : null);
            else if (Reeling) Fight(controls.Wind);
            else if (biting && Time.time > biteAt + BiteWindow) StopFishing("It got away");
            else if (fishingIn.Stock == 0) StopFishing("The fish here are gone");
            else Tip = biting ? $"Bite! {key}" : "Waiting for a bite...";
            if (Fishing && !Reeling && biting && !biteHeard) Sound.Play(Sfx.Bite, transform.position);
            biteHeard = Fishing && biting;
        }

        /// Using the fishing pole: casts, hooks a biting fish, or brings in a line with nothing on it.
        void UsePole()
        {
            if (Fishing)
            {
                // With a fish on, the pole's key winds (see Winder) and pressing it does nothing else.
                if (Reeling) return;
                if (Time.time >= biteAt) Hook();
                else StopFishing();
                return;
            }
            var target = transform.position + Vector3.ProjectOnPlane(Facing, Vector3.up).normalized * CastDistance;
            if (Water.Depth(target) <= 0)
            {
                Say("Cast into the water to fish");
                return;
            }
            fishingIn = game.Layout.Sea.AreaAt(target);
            if (fishingIn == null)
            {
                Say("No fish here. Cast into a bright patch");
                return;
            }
            castFrom = transform.position;
            castTo = new Vector3(target.x, Town.WaterLevel, target.z);
            biteAt = Time.time + Random.Range(game.BiteWait.x, game.BiteWait.y);
            Sound.Play(Sfx.Cast, transform.position);
            Sound.Play(Sfx.Splash, target, 0.6f);
            bobber = Build.Part(game.Layout.Moving, PrimitiveType.Sphere, castTo, Vector3.one * 0.3f, Color.red).transform;
        }

        /// The action for one hand: hand what it holds to whoever is here to take it, or else use it.
        void UseHand(bool right, Spot spot)
        {
            if ((right ? Pack.Right : Pack.Left) is not { } held) return;
            if (spot?.Receive != null && spot.Receive(this, held)) Pack.Release(right);
            else if (held == Item.FishingPole) UsePole();
            else if (held == Item.FoamBat) Swing(right);
            else if (held == Item.Zapper) Zap(right);
            else if (held == Item.Balloon) Throw(right);
        }

        /// The inventory as a list: a row for each hand, then one for each kind of thing in the backpack.
        public (string row, string offer)[] Carried()
        {
            var rows = new List<(string, string)>();
            foreach (var (name, held) in new[] { ("Left hand", Pack.Left), ("Right hand", Pack.Right) })
            {
                var offer = held is not { } item ? "Empty" : !Items.Stows(item) ? $"{Items.Name(item)} can't be packed"
                    : Pack.Packed >= Inventory.Capacity ? "Backpack full" : $"Put {Items.Name(item)} in backpack";
                rows.Add(($"{name}: {(held is { } shown ? Items.Name(shown) : "empty")}", offer));
            }
            foreach (var (item, count) in Pack.Contents)
                rows.Add(($"{Items.Name(item)} x{count}", Pack.HandFree ? $"Take {Items.Name(item)}" : "Hands full"));
            return rows.ToArray();
        }

        /// Acts on an inventory row: a hand's contents go into the backpack, a backpack item comes out to a free hand.
        public void Rearrange(int row)
        {
            if (row < 2) Pack.Stow(right: row == 1);
            else Pack.Take(System.Linq.Enumerable.ElementAt(Pack.Contents, row - 2).item);
        }

        void StopFishing(string outcome = null)
        {
            if (outcome != null) Say(outcome);
            // Heard only when there is something to say: a town being torn down is silent.
            if (outcome != null && fish != null) Hear(Sfx.Lost);
            LetGo();
            if (bobber != null) Destroy(bobber.gameObject);
            bobber = null;
        }

        public bool Spend(int amount)
        {
            if (Cash < amount) return false;
            Cash -= amount;
            if (amount > 0) Sound.Play(Sfx.Coins, transform.position);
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
            if (Puppet)
            {
                Shadow();
                return;
            }
            // While a panel is open the touch buttons stand down, so a tap on a row isn't taken for one of them.
            if (this == game.Mine) (TouchPad.Modal, TouchPad.Mapping, TouchPad.Reeling, TouchPad.Driving, TouchPad.Mini) = (Panel != null, MapOpen, Reeling, Riding, MapOpen ? default : MapFrame);
            var controls = Remote != null ? Remote.Take() : Demo.On && this == game.Mine ? Demo.Play(game, this) : Controls.Read(Pad, this == game.Mine, Winding);
            Notice();
            if (TapsPrompt(controls)) controls.Interact = true;
            if (this == game.Mine && !game.MouseHeld) controls = Pressing(controls);
            // The bar's buttons do what they say whatever is on top: the menu's opens the menu or puts away what is
            // open, and the map's puts it away too, then opens or closes the map below.
            var free = Panel is not { Stays: true } && !Typing;
            if (controls.Menu && free && (Panel != null || Remote == null)) Open(Panel == null ? Panels.Network(game, this) : null);
            else if (controls.Map && free && Panel != null) Open(null);
            Soak();
            if (Panel != null || MapOpen || controls.Map) Interrupt();
            if (Panel != null)
            {
                // In a vehicle the panel is the auto shop's: hold the brakes while it is open. For an aircraft
                // that button climbs, so it is left to hover.
                if (Riding)
                {
                    Vehicle.Input = new Controls { Jump = !Vehicle.Flies };
                    RideAlong();
                }
                RunPanel(controls);
                Animate();
                return;
            }
            if (controls.Map) (MapOpen, MapCursor) = (!MapOpen, transform.position);
            if (MapOpen)
            {
                Browse(controls);
                // While the map is up the same buttons steer the cursor, so the character stands still.
                controls = default;
            }

            HoldSticks(ref controls);
            if (!game.MouseHeld || Remote != null) controls.MouseLook = default;
            yaw += controls.Look.x * 120 * Time.deltaTime + controls.MouseLook.x + controls.Swipe.x;
            pitch = Mathf.Clamp(pitch - controls.Look.y * 90 * Time.deltaTime - controls.MouseLook.y - controls.Swipe.y, MinPitch, MaxPitch);
            if (Riding) Ride(controls);
            else Walk(controls);
            Navigate();
            Animate();
        }

        /// Map controls: move the cursor, step through landmarks, set or clear the destination.
        void Browse(Controls controls)
        {
            // The map is turned to the player's view, so the stick moves the cursor relative to that. On a
            // touchscreen the map is only ever touched: a thumb resting on it must not drag the cursor off.
            var steer = Uses == Device.Touch ? Vector2.zero : controls.Move;
            var cursor = MapCursor + Quaternion.Euler(0, yaw, 0) * new Vector3(steer.x, 0, steer.y) * (CursorSpeed * Time.unscaledDeltaTime);
            if (controls.Next)
            {
                // Home first, then the town's landmarks in turn.
                var places = game.Layout.Landmarks;
                cursor = landmark % (places.Count + 1) == 0 ? Home.Spawn : places[landmark % (places.Count + 1) - 1];
                landmark++;
            }
            // Moving the mouse over the map takes the cursor with it; a click there counts as choosing.
            // Someone on another device can't be pointing at this one's screen; they say where they mean.
            var pointed = Remote != null ? controls.Aim : map.WorldAt(controls.Pointer);
            // From another device only the place arrives, never the pointer, so that is what is watched for a move.
            var moved = Remote != null ? pointed != lastAim : controls.Pointer != lastPointer;
            if (pointed is { } under && (moved || controls.Click)) cursor = under;
            (lastPointer, lastAim) = (controls.Pointer, pointed);
            MapCursor = new Vector3(Mathf.Clamp(cursor.x, Town.WestEdge, Town.East), 0, Mathf.Clamp(cursor.z, Town.South, Town.North));

            if (controls.Descend || controls.AltClick) (Destination, Route) = (null, null);
            if (!controls.Interact && !(controls.Click && pointed != null)) return;
            // The map stays up to show the route; the button that opened it puts it away.
            Destination = MapCursor;
            routeAge = RouteInterval;
        }

        /// Marks somewhere on this player's map as where to go, as choosing it on the map would.
        public void Guide(Vector3 point) => (Destination, routeAge) = (point, RouteInterval);

        /// The box at the side for the work in hand: its name, what to do and how to stop.
        public string Brief => work != null ? work.Box : briefSeen;

        /// What the dashboard shows while driving: speed in metres a second and how sound the vehicle is from 0
        /// to 1, or below zero for one that can't be damaged. Null on foot.
        public (float speed, float soundness)? Dash =>
            Puppet ? dashSeen : Vehicle == null ? null : (Mathf.Abs(Vehicle.Speed), Vehicle.Destructible ? Vehicle.Health / Vehicle.MaxHealth : -1);

        (float, float)? dashSeen;
        Briefing work;
        // What the host described, on a joined device.
        string statusSeen, briefSeen;

        /// Shows what a job, fare or mission wants, the same way for all of them. Work that yields stays out of
        /// sight while other work is being shown.
        public void Instruct(object by, string title, string task, string quit, string progress, float until = 0, bool yields = false)
        {
            if (yields && work != null && work.By != by) return;
            work = new Briefing { By = by, Title = title, Task = task, Quit = quit, Progress = progress, Until = until };
        }

        public void Dismiss(object by)
        {
            if (work?.By == by) work = null;
        }

        /// True while this player is on a delivery round.
        public bool OnRound { get; set; }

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
            Route = Routing.Route(game.Layout.Roads, transform.position, destination);
        }

        void Walk(Controls controls)
        {
            Prompt = Tip = null;
            Menu = null;
            PromptActs = true;
            if (Incapacitated())
            {
                StopFishing(Reeling ? "It got away" : null);
                return;
            }

            if (Sitting != null)
            {
                Sat(controls);
                return;
            }

            // The backpack opens on its own button, and stays shut for the length of a shift.
            if (controls.Inventory && Job == null)
            {
                Open(inventory = Panels.Inventory(this));
                return;
            }

            // Elevators and menus borrow the jump and descend buttons to step through their choices.
            var lift = game.Layout.ElevatorAt(transform.position);
            var spot = lift == null ? game.Layout.SpotNear(this, SpotReach) : null;
            var step = (controls.Next ? 1 : 0) - (controls.Previous ? 1 : 0);
            if (lift != Lift) (Lift, LiftChoice) = (lift, lift != null ? lift.Floor : 0);
            if (spot != menuSpot) (menuSpot, MenuChoice) = (spot, 0);
            var choosing = lift != null || spot?.Options != null;

            var direction = Quaternion.Euler(0, yaw, 0) * new Vector3(controls.Move.x, 0, controls.Move.y);
            if (direction.sqrMagnitude > 0.01f)
            {
                Face(direction);
                // Only forward motion pulls the camera round, so running toward it doesn't spin the view.
                yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(direction).eulerAngles.y, Mathf.Max(0, controls.Move.y) * 1.5f * Time.deltaTime);
            }
            if (!ClimbLadder(controls, direction))
                body.Move((direction * WalkSpeed + Vector3.up * Fall(controls.Jump && !choosing)) * Time.deltaTime);
            Cash += game.CollectCash(transform.position);

            if (controls.UseLeft) UseHand(right: false, spot);
            if (controls.UseRight) UseHand(right: true, spot);
            ShowHands();
            WatchLine(controls);
            // With a fish on, nothing else is offered: Interact gives it up.
            if (Reeling)
            {
                Prompt = "Let it go";
                if (controls.Interact) StopFishing("You let it go");
                return;
            }

            var hint = Says("Space / Shift: choose", "A / B: choose", "▲ / ▼: choose");
            if (lift != null)
            {
                LiftChoice = Mathf.Clamp(LiftChoice + step, 0, lift.Floors - 1);
                (Tip, Prompt) = (hint, $"Go to floor {Elevator.Name(LiftChoice)}");
                if (controls.Interact) lift.Call(LiftChoice);
                return;
            }

            var nearby = game.FreeVehicleNear(transform.position, ReachDistance);
            if (nearby != null)
            {
                Prompt = $"{(nearby.ShowsRider ? "Ride" : "Drive")} {Called(nearby)}";
                if (!controls.Interact) return;
                StopFishing();
                Board(nearby);
            }
            else if (spot?.Options != null)
            {
                // Space moves down the list, as it reads on screen.
                var options = spot.Options(this);
                MenuChoice = Mathf.Clamp(MenuChoice + step, 0, options.Length - 1);
                Menu = System.Array.ConvertAll(options, option => option.row);
                (Tip, Prompt) = (hint, options[MenuChoice].offer);
                if (controls.Interact) spot.Choose(this, MenuChoice);
            }
            else if (spot != null)
            {
                Prompt = spot.Label(this) is { Length: > 0 } label ? label : null;
                PromptActs = spot.Use != null;
                if (controls.Interact) spot.Use?.Invoke(this);
            }
        }

        /// Seated: Interact stands up, unless the seat is at something with a list, which then ends in "Stand up".
        void Sat(Controls controls)
        {
            var desk = Sitting.Desk?.Label(this) != null ? Sitting.Desk : null;
            if (desk != menuSpot) (menuSpot, MenuChoice) = (desk, 0);
            var options = desk?.Options(this) ?? new (string row, string offer)[0];
            MenuChoice = Mathf.Clamp(MenuChoice + (controls.Next ? 1 : 0) - (controls.Previous ? 1 : 0), 0, options.Length);
            var rising = MenuChoice == options.Length;
            Prompt = rising ? "Stand up" : options[MenuChoice].offer;
            if (desk != null)
            {
                Menu = options.Select(option => option.row).Append("Stand up").ToArray();
                Tip = Says("Space / Shift: choose", "A / B: choose", "▲ / ▼: choose");
            }
            if (!controls.Interact) return;
            if (rising) Stand();
            else desk.Choose(this, MenuChoice);
        }

        /// On a ladder, forward is up and back is down whichever way the camera faces. False when not climbing.
        bool ClimbLadder(Controls controls, Vector3 direction)
        {
            var ladder = game.Layout.LadderAt(transform.position);
            if (ladder == null) return false;
            var height = transform.position.y - ladder.Foot.y;
            var push = controls.Move.y;
            // At the foot you only start climbing by walking at the wall; pulling back there just walks away.
            if (height < 0.3f && (push < 0.1f || Vector3.Dot(direction, ladder.Outward) > -0.5f)) return false;

            Tip = Says("W up   S down", "Stick: up / down", "Stick: up / down");
            climbing = true;
            var overTop = height > ladder.Height + 0.1f;
            Vector3 sideways;
            if (overTop && push > 0.1f) sideways = -ladder.Outward * 3;
            else sideways = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(ladder.Rail - transform.position, Vector3.up) * 8, 4);
            var rise = Mathf.Abs(push) < 0.1f || (overTop && push > 0) ? 0 : Mathf.Sign(push) * ClimbSpeed;
            body.Move((sideways + Vector3.up * Climb(rise)) * Time.deltaTime);
            return true;
        }

        /// A vehicle's name as this player would say it: their own is "your Car".
        string Called(Vehicle vehicle) => vehicle.Owner == this ? $"your {vehicle.Name}" : vehicle.Name;

        const float BailConfirm = 1.5f;
        float bailBy;

        void Ride(Controls controls)
        {
            // While there is something to let go, a pad's triggers drop it and stop being the throttle.
            if (game.Missions.Release(this) is { } release)
            {
                if (controls.UseLeft || controls.UseRight) release();
                // A touchscreen's throttle is its stick, which drops nothing.
                if (Uses != Device.Touch) controls.Throttle = 0;
            }
            Vehicle.Input = controls;
            PromptActs = true;
            RideAlong();
            yaw = Mathf.LerpAngle(yaw, Vehicle.transform.eulerAngles.y, 3 * Time.deltaTime);
            var bailing = Vehicle.Airborne || Vehicle.Velocity.magnitude > BailSpeed;
            Prompt = bailing ? "Bail out" : $"Exit {Called(Vehicle)}";
            Tip = !Vehicle.Flies ? null : Says("Space up   Shift down", "A up   B down", "▲: up   ▼: down");
            // Stopped in the auto shop in a vehicle of their own, the inventory button opens its menu.
            var inShop = game.Layout.AutoShops.Any(shop => shop.Zone.Contains(Vehicle.transform.position));
            if (inShop && Vehicle.Owner != this) Tip = "The auto shop only works on vehicles you own";
            else if (inShop && Vehicle.Operable && !Vehicle.Airborne && Mathf.Abs(Vehicle.Speed) < 1)
            {
                Tip = Says("I: Auto shop", "D-pad up: Auto shop", "Bag: Auto shop");
                if (controls.Inventory)
                {
                    Open(Panels.AutoShop(this, Vehicle));
                    return;
                }
            }
            if (!controls.Interact) return;
            // On a touchscreen the button sits by the brake: at speed it takes a second tap to jump out.
            if (bailing && Uses == Device.Touch && Time.time > bailBy)
            {
                bailBy = Time.time + BailConfirm;
                Say("Tap again to bail out");
                return;
            }

            var velocity = Leave().Velocity;
            if (bailing) Hit(Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude * BailDamage, velocity);
        }

        void LateUpdate()
        {
            if (Puppet)
            {
                ShadowView();
                return;
            }
            // A panel turns the camera round to look at the character from the front.
            var target = transform.position + Vector3.up * (Panel != null ? 1.05f : 1.6f);
            var front = Riding ? Vehicle.transform.forward + Vehicle.transform.right * 0.9f + Vector3.up * 0.4f : model.forward + Vector3.up * 0.12f;
            var back = Panel != null ? front.normalized : Quaternion.Euler(pitch, yaw, 0) * Vector3.back;
            var distance = Panel != null && !Riding ? PanelView : !Riding ? 7f : Panel != null ? 8.5f : Vehicle.Flies ? 15f : 11f;
            if (Physics.SphereCast(target, 0.3f, back, out var hit, distance, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore))
                distance = hit.distance;
            View.transform.position = target + back * distance;
            View.transform.LookAt(target);
            if (this == game.Mine) ZoomMap();
            if (Remote == null) map.Refresh();
        }

        void OnDestroy()
        {
            StopTyping();
            Vacate();
            if (Riding) Vehicle.Driver = null;
            if (View != null) Destroy(View.gameObject);
            StopFishing();
            map?.Destroy();
        }
    }

    /// What a player is told about the work in hand. Every job, fare and mission fills one in.
    public class Briefing
    {
        public object By;
        public string Title, Task, Quit, Progress;
        /// When the clock runs out, or zero for no clock.
        public float Until;

        string Clock => Until > 0 ? $"   {(int)Left / 60}:{(int)Left % 60:00}" : "";
        float Left => Mathf.Max(0, Until - Time.time);
        public string Line => $"{Title}: {Progress}{Clock}";
        public string Box => $"{Title.ToUpperInvariant()}\n{Task}\n{Quit}";
    }
}
