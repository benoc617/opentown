using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    /// Panels and what they edit: the player's clothes, and which saved character they are.
    public partial class Player
    {
        public const int NameLength = 14;

        public Panel Panel { get; private set; }
        /// Every piece of clothing the player owns; Worn is the part of it they have on.
        public List<Garment> Closet { get; private set; }
        /// Which save file this player is, or null before they have chosen or started one.
        public string SaveId { get; set; }
        /// True while keys are spelling the character's name.
        public bool Typing { get; private set; }

        Vector2Int lastPush;

        /// Shows a panel, or with null goes back to the game wearing what the player really has on.
        public void Open(Panel panel)
        {
            StopTyping();
            Panel = panel;
            Refresh();
            if (panel != null && !Riding) FaceRoom();
        }

        public void Refresh() => Show(Look, Worn);

        /// Becomes a saved character: looks, clothes, cash and what they carry.
        public void Become(CharacterSave save)
        {
            SaveId = save.Id;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(save.Look), Look);
            Closet.Clear();
            Closet.AddRange(save.Closet);
            Worn.Clear();
            Worn.AddRange(save.Worn);
            Cash = save.Cash;
            Pack.Restore(Held(save.Left), Held(save.Right), save.Pack);
            Refresh();
        }

        static Item? Held(int number) => number < 0 ? null : (Item)number;

        /// Turns to whichever way has the most open space, so the camera in front has room to see.
        void FaceRoom()
        {
            var (best, room) = (model.forward, 0f);
            for (var turn = 0; turn < 8; turn++)
            {
                var way = Quaternion.Euler(0, turn * 45, 0) * model.forward;
                var clear = Physics.SphereCast(transform.position + Vector3.up * 1.1f, 0.25f, way, out var hit, PanelView, ~(1 << Build.ActorLayer), QueryTriggerInteraction.Ignore) ? hit.distance : PanelView;
                if (clear > room + 0.01f) (best, room) = (way, clear);
            }
            model.rotation = Quaternion.LookRotation(best);
        }

        /// Up and down pick a row, left and right change it, Interact selects it.
        void RunPanel(Controls controls)
        {
            Prompt = Tip = null;
            Menu = null;
            if (!Riding) body.Move(Vector3.up * Fall() * Time.deltaTime);
            ShowHands();
            if (Typing)
            {
                if (Keyboard.current.backspaceKey.wasPressedThisFrame && Look.Name.Length > 0) Look.Name = Look.Name[..^1];
                if (Keyboard.current.enterKey.wasPressedThisFrame) StopTyping();
                return;
            }

            // The button that opened the inventory also shuts it.
            if (InventoryOpen && controls.Inventory)
            {
                Open(null);
                return;
            }

            // On a touchscreen a row is worked by tapping it: either end of one that changes, anywhere on one that selects.
            if (Index == 0 && TouchPad.Tap is { } tap)
            {
                var view = View.pixelRect;
                var point = new Vector2(tap.x - view.x, view.yMax - tap.y);
                var listed = Panel.Rows();
                for (var index = 0; index < listed.Count; index++)
                {
                    var box = PanelRow(index, view.width);
                    if (!box.Contains(point)) continue;
                    Panel.Choice = index;
                    Sound.Play(Sfx.Click);
                    if (listed[index].Change != null) listed[index].Change(point.x < box.center.x ? -1 : 1);
                    else listed[index].Pick?.Invoke();
                    return;
                }
            }

            // A held direction counts once, when it is first pushed.
            var push = new Vector2Int(Mathf.RoundToInt(controls.Move.x), Mathf.RoundToInt(controls.Move.y));
            var (across, up) = (push.x != lastPush.x ? push.x : 0, push.y != lastPush.y ? push.y : 0);
            lastPush = push;
            var rows = Panel.Rows();
            var chosen = Panel.Choice;
            Panel.Choice = Mathf.Clamp(Panel.Choice + (controls.Next ? 1 : 0) - (controls.Previous ? 1 : 0) - up, 0, rows.Count - 1);
            var row = rows[Panel.Choice];
            if (Panel.Choice != chosen || (across != 0 && row.Change != null) || (controls.Interact && row.Pick != null)) Sound.Play(Sfx.Click);
            if (across != 0) row.Change?.Invoke(across);
            if (controls.Interact) row.Pick?.Invoke();
        }

        /// Where a panel's row is drawn, in the player's own view with Y down. Taps are tested against the same box.
        static Rect PanelRow(int index, float viewWidth)
        {
            var unit = HudUnit;
            var width = Mathf.Min(unit * 18, viewWidth - unit * 2);
            return new Rect(viewWidth - width - unit, unit * (5 + index * 1.7f), width, unit * 1.5f);
        }

        /// Typing needs a keyboard, which only the first player has.
        public void StartTyping()
        {
            if (Index != 0 || Keyboard.current == null || Typing) return;
            Typing = true;
            Keyboard.current.onTextInput += Type;
        }

        void StopTyping()
        {
            if (!Typing) return;
            Typing = false;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= Type;
            if (Look.Name.Trim().Length == 0) Look.Name = "Newcomer";
        }

        void Type(char letter)
        {
            if (!char.IsControl(letter) && Look.Name.Length < NameLength) Look.Name += letter;
        }
    }
}
