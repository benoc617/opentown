using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    public class Player : Character
    {
        public const float MinPitch = -25, MaxPitch = 70;
        public const int StartingCash = 50, HospitalFee = 25;

        public int Index { get; private set; }
        public Gamepad Pad { get; set; }
        public Camera View { get; private set; }
        public int Cash { get; private set; } = StartingCash;
        public string Prompt { get; private set; }
        public string Tip { get; private set; }
        public bool AvatarVisible => model.gameObject.activeSelf;

        const float WalkSpeed = 6, ReachDistance = 2.5f, BailSpeed = 5, BailDamage = 0.8f;
        const float VehicleBarRange = 40, CharacterBarRange = 30;
        static readonly Color[] colors = { new(0.2f, 0.45f, 0.9f), new(0.9f, 0.3f, 0.3f), new(0.3f, 0.75f, 0.4f), new(0.65f, 0.4f, 0.85f) };

        Game game;
        float yaw, pitch = 20;

        public static Vector3 SpawnPoint(int index) => Town.ParkCenter + new Vector3(index * 2 - 3, 0, -6);

        public static Player Spawn(Game game, int index)
        {
            var player = Build.Group(game.transform, $"Player {index + 1}", Build.ActorLayer).gameObject.AddComponent<Player>();
            player.game = game;
            player.Index = index;
            player.CreateBody(colors[index % colors.Length]);
            Build.Part(player.model, PrimitiveType.Cube, new Vector3(0, 1.72f, 0.2f), new Vector3(0.5f, 0.1f, 0.35f), colors[index % colors.Length]);

            player.View = new GameObject($"Camera {index + 1}").AddComponent<Camera>();
            player.View.transform.SetParent(game.transform, false);
            player.View.farClipPlane = 600;
            if (index == 0) player.View.gameObject.AddComponent<AudioListener>();
            player.Teleport(SpawnPoint(index), 0);
            return player;
        }

        public override void Teleport(Vector3 position, float facing)
        {
            base.Teleport(position, facing);
            yaw = facing;
        }

        /// Wakes up back at the park, minus the hospital's fee.
        protected override void Recover()
        {
            Cash = Mathf.Max(0, Cash - HospitalFee);
            Teleport(SpawnPoint(Index), 0);
        }

        void Update()
        {
            var controls = Controls.Read(Pad, Index == 0);
            yaw += controls.Look.x * 120 * Time.deltaTime;
            pitch = Mathf.Clamp(pitch - controls.Look.y * 90 * Time.deltaTime, MinPitch, MaxPitch);
            if (Riding) Ride(controls);
            else Walk(controls);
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
            body.Move((direction * WalkSpeed + Vector3.up * Fall(controls.Jump)) * Time.deltaTime);
            Cash += game.CollectCash(transform.position);

            var nearby = game.FreeVehicleNear(transform.position, ReachDistance);
            if (nearby == null) return;
            Prompt = $"Drive {nearby.Kind}";
            if (controls.Interact) Board(nearby);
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
        }

        void OnDestroy()
        {
            if (Riding) Vehicle.Driver = null;
            if (View != null) Destroy(View.gameObject);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            var area = View.pixelRect;
            var unit = Mathf.Max(14f, Screen.height / 36f);
            var text = new GUIStyle(GUI.skin.box) { fontSize = (int)unit, alignment = TextAnchor.MiddleCenter };
            // GUI space runs top-down; camera rects run bottom-up.
            GUI.BeginGroup(new Rect(area.x, Screen.height - area.yMax, area.width, area.height));

            foreach (var vehicle in game.Vehicles)
                WorldBar(vehicle.transform.position + Vector3.up * (vehicle.Height + 0.8f), vehicle.Health / Vehicle.MaxHealth, VehicleBarRange, unit);
            // Townspeople show their health by flashing instead.
            foreach (var character in game.Players)
                if (character != this && !character.Riding && character.Health < MaxHealth)
                    WorldBar(character.transform.position + Vector3.up * 2.3f, character.Health / MaxHealth, CharacterBarRange, unit);

            Bar(new Rect(unit, unit, unit * 8, unit * 0.8f), Health / MaxHealth);
            GUI.Box(new Rect(unit * 9.5f, unit * 0.6f, unit * 4.5f, unit * 1.6f), $"${Cash}", text);
            if (Prompt != null) Caption($"{(Pad != null ? "Y" : "E")}   {Prompt}", area.height - unit * 3.5f, area.width, text);
            if (Tip != null) Caption(Tip, area.height - unit * 5.8f, area.width, text);
            GUI.EndGroup();
        }

        void WorldBar(Vector3 point, float fraction, float range, float unit)
        {
            var screen = View.WorldToScreenPoint(point);
            if (screen.z < 0.5f || screen.z > range) return;
            var area = View.pixelRect;
            var width = unit * 4 * Mathf.Clamp(12 / screen.z, 0.4f, 1.4f);
            Bar(new Rect(screen.x - area.x - width / 2, area.yMax - screen.y, width, unit * 0.35f), fraction);
        }

        static void Bar(Rect rect, float fraction)
        {
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.Lerp(Color.red, Color.green, fraction);
            GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * fraction, rect.height - 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        static void Caption(string caption, float top, float width, GUIStyle text)
        {
            var size = text.CalcSize(new GUIContent($"  {caption}  "));
            GUI.Box(new Rect(width / 2 - size.x / 2, top, size.x, size.y * 1.4f), caption, text);
        }
    }
}
