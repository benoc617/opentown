using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// The parts of a player that cross the network: what the host tells a device about its own player,
    /// and how a device's copy of a player is driven by that.
    public partial class Player
    {
        /// On the host, the device whose controls drive this player; null for someone playing here.
        public Peer Remote { get; set; }
        /// True while a panel of this device's own is open on a player the host otherwise controls.
        public bool Local { get; private set; }
        /// What this player is playing with. Whoever is at this device is taken to be using whichever they last
        /// touched: the screen, a gamepad or the keys. A phone or tablet starts out on its screen.
        public Device Uses => Remote != null ? Remote.Device : this != game.Mine ? (Pad != null ? Device.Pad : Device.Keys) : used ?? Settled;

        Device Settled => Application.isMobilePlatform && Touchscreen.current != null ? Device.Touch : Pad != null ? Device.Pad : Device.Keys;
        Device? used;

        /// The middle of the prompt at the bottom of this player's view, in screen coordinates.
        public Vector2 PromptOnScreen => new(View.pixelRect.center.x, View.pixelRect.yMin + HudUnit * 2.7f);

        /// True if this click or tap landed on the prompt, which then does what its button would.
        public bool TapsPrompt(Controls controls)
        {
            // Only at the device whose screen the prompt is on: a host can't tell where a visitor's is drawn.
            if (Remote != null || Prompt == null || !PromptActs || !controls.Click || Panel != null || MapOpen) return false;
            var off = controls.Pointer - PromptOnScreen;
            return Mathf.Abs(off.y) < HudUnit * 1.2f && Mathf.Abs(off.x) < HudUnit * Mathf.Max(5, 1.5f + Prompt.Length * 0.33f);
        }

        /// Notes which control was just used, so hints and buttons follow it.
        public void Notice()
        {
            if (this != game.Mine) return;
            var keys = Keyboard.current;
            var busy = Pad != null && (Pad.leftStick.ReadValue().magnitude > 0.3f || Pad.rightStick.ReadValue().magnitude > 0.3f || Pad.leftTrigger.ReadValue() > 0.3f || Pad.rightTrigger.ReadValue() > 0.3f
                || Pad.allControls.Any(control => control is UnityEngine.InputSystem.Controls.ButtonControl { wasPressedThisFrame: true }));
            if (TouchPad.Touching) used = Device.Touch;
            else if (busy) used = Device.Pad;
            else if (keys != null && keys.anyKey.wasPressedThisFrame) used = Device.Keys;
            // A control that has gone away can't be the one in use.
            if ((used == Device.Pad && Pad == null) || (used == Device.Touch && Touchscreen.current == null)) used = null;
        }
        public bool OnShift => Puppet ? shift : Job != null;

        bool shift;
        Vector3 viewPlace, viewFrom;
        Quaternion viewTurn = Quaternion.identity, viewTurnFrom = Quaternion.identity;

        /// The wording for whatever this player is playing with.
        public string Says(string keys, string pad, string touch) => Uses == Device.Pad ? pad : Uses == Device.Touch ? touch : keys;

        public Vector3? MapPoint(Vector2 screen) => map.WorldAt(screen);

        /// Turns this player's cameras on or off. Only whoever is playing on this device needs them.
        public void Appear(bool shown)
        {
            View.enabled = shown;
            map.Enable(shown);
            // The ears may still be on a game that is on its way out, as when leaving one town for another.
            if (shown && (Sound.Ear == null || !Sound.Ear.IsChildOf(game.transform))) Listen();
        }

        /// Makes this player's camera the one pair of ears on this device.
        public void Listen()
        {
            foreach (var other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (other.gameObject != View.gameObject) DestroyImmediate(other);
            if (View.GetComponent<AudioListener>() == null) View.gameObject.AddComponent<AudioListener>();
            Sound.Ear = View.transform;
        }

        /// On the device of someone who helps run a world server: who is at its door, and how to answer them.
        public string Asking => this == game.Net.Mine && game.Net.Requests.Count > 0
            ? $"{game.Net.Requests[0].name} wants to join your world{(game.Net.Requests.Count > 1 ? $" (and {game.Net.Requests.Count - 1} more)" : "")}.  {Says("Tab", "Start", "Tap here")} to answer"
            : null;

        /// Where this player is playing, for the foot of the map: a world server's name, someone's town on this
        /// network, or their own. A world may not call itself "Local world" (the server refuses the name).
        public string Where => game.Net.In is { name: { Length: > 0 } } world ? world.name : game.IsClient ? "A town nearby" : "Local world";

        /// A sound for this player alone.
        public void Hear(Sfx sound)
        {
            if (Remote != null) Remote.Hear(sound);
            else Sound.Play(sound);
        }

        /// Footsteps are heard only by whoever is walking.
        public void Step()
        {
            if (Remote != null) Remote.Hear(Sfx.Step);
            else Sound.Play(Sfx.Step, transform.position, 0.5f, 15, share: false);
        }

        public override void Describe(BinaryWriter writer)
        {
            base.Describe(writer);
            writer.Write((sbyte)(Pack.Left is { } left ? (int)left : -1));
            writer.Write((sbyte)(Pack.Right is { } right ? (int)right : -1));
            writer.Write(Fishing);
            writer.Put(Fishing ? bobber.position : default);
        }

        public override void Mirror(BinaryReader reader, System.Func<int, Vehicle> vehicles)
        {
            base.Mirror(reader, vehicles);
            Pack.Hold(Held(reader.ReadSByte()), Held(reader.ReadSByte()));
            // A float on the water wherever this player's line is out.
            var (fishing, float_) = (reader.ReadBoolean(), reader.Point());
            if (fishing && bobber == null) bobber = Build.Part(game.Layout.Moving, PrimitiveType.Sphere, float_, Vector3.one * 0.3f, Color.red).transform;
            if (fishing) bobber.position = float_;
            else StopFishing();
        }

        /// Everything the on-screen display and the map show for this player.
        // Read back by the matching Mirror in exactly this order. Change both together and raise Session.Version.
        public void DescribeHud(BinaryWriter writer)
        {
            writer.Write(Cash);
            writer.Text(Prompt);
            writer.Write(PromptActs);
            writer.Text(Tip);
            writer.Text(Status);
            writer.Text(Message);
            writer.Text(Brief);
            writer.Write(Dash?.speed ?? -1);
            writer.Write(Dash?.soundness ?? -1);
            writer.Write(Reel ?? -1);
            writer.Write(BigOne);
            writer.Write((short)(Menu?.Length ?? -1));
            foreach (var line in Menu ?? new string[0]) writer.Write(line);
            writer.Write((byte)MenuChoice);
            writer.Write((short)(Lift != null ? game.Layout.Elevators.IndexOf(Lift) : -1));
            writer.Write((byte)LiftChoice);
            writer.Write(MapOpen);
            writer.Put(MapCursor);
            writer.Write(Destination != null);
            writer.Put(Destination ?? default);
            writer.Write((short)(Route?.Count ?? -1));
            foreach (var point in Route ?? new List<Vector3>()) writer.Put(point);
            writer.Write(yaw);
            writer.Put(View.transform.position);
            writer.Put(View.transform.rotation);
            writer.Write(Job != null);
            var carried = Pack.Contents.ToList();
            writer.Write((byte)carried.Count);
            foreach (var (item, count) in carried)
            {
                writer.Write((byte)item);
                writer.Write((byte)count);
            }

            writer.Write(Panel != null);
            if (Panel == null) return;
            var rows = Panel.Rows();
            writer.Write(Panel.Title);
            writer.Text(Panel.Note);
            writer.Write((byte)Panel.Choice);
            writer.Write((byte)rows.Count);
            foreach (var row in rows)
            {
                writer.Write(row.Label);
                writer.Text(row.Value);
                writer.Text(row.Hint);
                writer.Write(row.Change != null);
            }
        }

        public void MirrorHud(BinaryReader reader, Game town)
        {
            Cash = reader.ReadInt32();
            Prompt = reader.Text();
            PromptActs = reader.ReadBoolean();
            Tip = reader.Text();
            statusSeen = reader.Text();
            (message, messageUntil) = (reader.Text(), Time.time + 1);
            briefSeen = reader.Text();
            var (speed, soundness) = (reader.ReadSingle(), reader.ReadSingle());
            dashSeen = speed < 0 ? null : (speed, soundness);
            var reel = reader.ReadSingle();
            (reelSeen, bigSeen) = (reel < 0 ? null : reel, reader.ReadBoolean());
            var lines = reader.ReadInt16();
            Menu = lines < 0 ? null : Enumerable.Range(0, lines).Select(_ => reader.ReadString()).ToArray();
            MenuChoice = reader.ReadByte();
            var lift = reader.ReadInt16();
            Lift = lift < 0 ? null : town.Layout.Elevators[lift];
            LiftChoice = reader.ReadByte();
            MapOpen = reader.ReadBoolean();
            MapCursor = reader.Point();
            var going = reader.ReadBoolean();
            var goal = reader.Point();
            Destination = going ? goal : null;
            var legs = reader.ReadInt16();
            Route = legs < 0 ? null : Enumerable.Range(0, legs).Select(_ => reader.Point()).ToList();
            yaw = reader.ReadSingle();
            // From where the camera is now to where the host says it should be, at the pace everything else moves.
            (viewFrom, viewTurnFrom) = (View.transform.position, View.transform.rotation);
            (viewPlace, viewTurn) = (reader.Point(), reader.Turn());
            shift = reader.ReadBoolean();
            var carried = new List<Item>();
            for (var kinds = reader.ReadByte(); kinds > 0; kinds--)
            {
                var item = (Item)reader.ReadByte();
                carried.AddRange(Enumerable.Repeat(item, reader.ReadByte()));
            }
            Pack.Restore(Pack.Left, Pack.Right, carried);

            Panel shown = null;
            if (reader.ReadBoolean())
            {
                shown = new Panel { Title = reader.ReadString(), Note = reader.Text(), Choice = reader.ReadByte() };
                var rows = new List<Row>();
                for (var count = reader.ReadByte(); count > 0; count--)
                {
                    var row = new Row { Label = reader.ReadString(), Value = reader.Text(), Hint = reader.Text() };
                    // The row only needs to look changeable here; the host does the changing.
                    if (reader.ReadBoolean()) row.Change = _ => { };
                    rows.Add(row);
                }
                shown.Rows = () => rows;
            }
            if (!Local) Panel = shown;
        }

        /// A copy of a player on a device that isn't running the town: it goes where the host says.
        void Shadow()
        {
            Glide();
            ShowHands();
            Animate();
        }

        void ShadowView()
        {
            if (this != game.Mine) return;
            var along = Session.Pace.Along;
            // A cut to somewhere else (waking at home, the subway) is a cut, not a swoop across the town.
            if (Vector3.Distance(viewFrom, viewPlace) > 30) along = 1;
            View.transform.SetPositionAndRotation(Vector3.Lerp(viewFrom, viewPlace, along), Quaternion.Slerp(viewTurnFrom, viewTurn, along));
            ZoomMap();
            map.Refresh();
        }
    }
}
