using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        public int Index { get; private set; }
        public Gamepad Pad { get; set; }
        public Camera View { get; private set; }
        public Vehicle Vehicle { get; private set; }
        public string Prompt { get; private set; }
        public string Tip { get; private set; }
        public bool Tumbling => tumble > 0;
        public bool AvatarVisible => model.gameObject.activeSelf;

        const float WalkSpeed = 6, JumpSpeed = 7, Gravity = 20, ReachDistance = 2.5f;
        public const float MinPitch = -25, MaxPitch = 70;
        const float BailSpeed = 5, TumbleTime = 1.2f, TumbleFriction = 25;
        static readonly Color[] colors = { new(0.2f, 0.45f, 0.9f), new(0.9f, 0.3f, 0.3f), new(0.3f, 0.75f, 0.4f), new(0.65f, 0.4f, 0.85f) };

        Game game;
        CharacterController body;
        Transform model;
        float yaw, pitch = 20, fallSpeed, tumble;
        Vector3 momentum, rollDirection;

        public static Player Spawn(Game game, int index)
        {
            var player = Build.Group(game.transform, $"Player {index + 1}", Build.ActorLayer).gameObject.AddComponent<Player>();
            player.game = game;
            player.Index = index;
            player.body = player.GetComponent<CharacterController>();
            player.body.height = 1.9f;
            player.body.radius = 0.4f;
            player.body.center = Vector3.up * 0.95f;
            // The default threshold drops per-frame steps at very high frame rates.
            player.body.minMoveDistance = 0;

            player.model = Build.Group(player.transform, "Model", Build.ActorLayer);
            Build.Part(player.model, PrimitiveType.Capsule, Vector3.up * 0.7f, new Vector3(0.7f, 0.7f, 0.7f), colors[index % colors.Length]);
            Build.Part(player.model, PrimitiveType.Sphere, Vector3.up * 1.6f, Vector3.one * 0.6f, new Color(0.96f, 0.8f, 0.65f));
            Build.Part(player.model, PrimitiveType.Cube, new Vector3(0, 1.72f, 0.2f), new Vector3(0.5f, 0.1f, 0.35f), colors[index % colors.Length]);

            player.View = new GameObject($"Camera {index + 1}").AddComponent<Camera>();
            player.View.transform.SetParent(game.transform, false);
            player.View.farClipPlane = 600;
            if (index == 0) player.View.gameObject.AddComponent<AudioListener>();
            player.Teleport(Town.ParkCenter + new Vector3(index * 2 - 3, 0, -6), 0);
            return player;
        }

        public void Teleport(Vector3 position, float facing)
        {
            // A CharacterController overrides transform moves unless it is disabled first.
            body.enabled = false;
            transform.position = position;
            model.localRotation = Quaternion.Euler(0, facing, 0);
            yaw = facing;
            fallSpeed = 0;
            body.enabled = Vehicle == null;
        }

        void Update()
        {
            var controls = Controls.Read(Pad, Index == 0);
            yaw += controls.Look.x * 120 * Time.deltaTime;
            pitch = Mathf.Clamp(pitch - controls.Look.y * 90 * Time.deltaTime, MinPitch, MaxPitch);
            if (Vehicle != null) Ride(controls);
            else Walk(controls);
        }

        void Walk(Controls controls)
        {
            if (Tumbling)
            {
                Tumble();
                return;
            }

            var direction = Quaternion.Euler(0, yaw, 0) * new Vector3(controls.Move.x, 0, controls.Move.y);
            if (direction.sqrMagnitude > 0.01f)
            {
                var facing = Quaternion.LookRotation(direction);
                model.localRotation = Quaternion.Slerp(model.localRotation, facing, 12 * Time.deltaTime);
                // Only forward motion pulls the camera round, so running toward it doesn't spin the view.
                yaw = Mathf.LerpAngle(yaw, facing.eulerAngles.y, Mathf.Max(0, controls.Move.y) * 1.5f * Time.deltaTime);
            }

            if (body.isGrounded) fallSpeed = controls.Jump ? JumpSpeed : -1;
            else fallSpeed -= Gravity * Time.deltaTime;
            body.Move((direction * WalkSpeed + Vector3.up * fallSpeed) * Time.deltaTime);

            var nearby = game.FreeVehicleNear(transform.position, ReachDistance);
            Prompt = nearby != null ? $"Drive {nearby.Kind}" : null;
            if (nearby != null && controls.Interact) Enter(nearby);
        }

        /// Thrown clear of a moving vehicle: slide and roll with its momentum until it runs out.
        void Tumble()
        {
            if (body.isGrounded)
            {
                fallSpeed = -1;
                tumble -= Time.deltaTime;
                momentum = Vector3.MoveTowards(momentum, Vector3.zero, TumbleFriction * Time.deltaTime);
            }
            else fallSpeed -= Gravity * Time.deltaTime;
            body.Move((momentum + Vector3.up * fallSpeed) * Time.deltaTime);

            Prompt = null;
            model.RotateAround(transform.position + Vector3.up * 0.9f, Vector3.Cross(Vector3.up, rollDirection), 540 * Time.deltaTime);
            if (!Tumbling) model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.LookRotation(rollDirection));
        }

        void Ride(Controls controls)
        {
            Vehicle.Input = controls;
            transform.position = Vehicle.transform.position;
            if (Vehicle.ShowsRider) model.SetPositionAndRotation(Vehicle.Seat, Vehicle.transform.rotation * Quaternion.Euler(15, 0, 0));
            yaw = Mathf.LerpAngle(yaw, Vehicle.transform.eulerAngles.y, 3 * Time.deltaTime);
            Prompt = Bailing ? "Bail out" : $"Exit {Vehicle.Kind}";
            Tip = !Vehicle.Flies ? null : Pad != null ? "A up   B down" : "Space up   Shift down";
            if (controls.Interact) Exit();
        }

        bool Bailing => Vehicle.Airborne || Vehicle.Velocity.magnitude > BailSpeed;

        void Enter(Vehicle vehicle)
        {
            Vehicle = vehicle;
            vehicle.Driver = this;
            body.enabled = false;
            model.gameObject.SetActive(vehicle.ShowsRider);
        }

        void Exit()
        {
            var vehicle = Vehicle;
            var thrown = Bailing;
            vehicle.Driver = null;
            Vehicle = null;
            Tip = null;
            model.gameObject.SetActive(true);
            model.localPosition = Vector3.zero;
            Teleport(vehicle.ExitPoint(), vehicle.transform.eulerAngles.y);
            if (!thrown) return;

            momentum = Vector3.ProjectOnPlane(vehicle.Velocity, Vector3.up);
            fallSpeed = vehicle.Velocity.y;
            rollDirection = momentum.sqrMagnitude > 1 ? momentum.normalized : vehicle.transform.forward;
            tumble = TumbleTime;
        }

        void LateUpdate()
        {
            var target = transform.position + Vector3.up * 1.6f;
            var back = Quaternion.Euler(pitch, yaw, 0) * Vector3.back;
            var distance = Vehicle == null ? 7f : Vehicle.Flies ? 15f : 11f;
            if (Physics.SphereCast(target, 0.3f, back, out var hit, distance, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore))
                distance = hit.distance;
            View.transform.position = target + back * distance;
            View.transform.LookAt(target);
        }

        void OnDestroy()
        {
            if (Vehicle != null) Vehicle.Driver = null;
            if (View != null) Destroy(View.gameObject);
        }

        void OnGUI()
        {
            if (Prompt == null) return;
            var area = View.pixelRect;
            var style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(14, Screen.height / 36), alignment = TextAnchor.MiddleCenter };
            var key = Pad != null ? "Y" : "E";
            var size = style.CalcSize(new GUIContent($"  {key}   {Prompt}  "));
            // GUI space runs top-down; camera rects run bottom-up.
            GUI.Box(new Rect(area.center.x - size.x / 2, Screen.height - area.yMin - size.y * 2.5f, size.x, size.y * 1.4f), $"{key}   {Prompt}", style);
            if (Tip == null) return;
            var tipSize = style.CalcSize(new GUIContent($"  {Tip}  "));
            GUI.Box(new Rect(area.center.x - tipSize.x / 2, Screen.height - area.yMin - size.y * 4.2f, tipSize.x, size.y * 1.4f), Tip, style);
        }
    }
}
