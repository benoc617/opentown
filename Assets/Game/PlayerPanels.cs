using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpenTown
{
    /// Panels and what they edit: the player's clothes, and which saved character they are.
    public partial class Player
    {
        public const int NameLength = 14, MaxOutfits = 5;

        /// Sets of clothes saved at the wardrobe.
        public List<Outfit> Outfits { get; } = new();
        /// The ids of the missions this character has finished.
        public List<string> Finished { get; } = new();

        public Panel Panel { get; private set; }
        /// Every piece of clothing the player owns; Worn is the part of it they have on.
        public List<Garment> Closet { get; private set; }
        /// Which save file this player is, or null before they have chosen or started one.
        public string SaveId { get; set; }
        /// True while keys are spelling the character's name.
        public bool Typing { get; private set; }
        /// True while text is being written by any means: keys, or the device's own keyboard on a touchscreen.
        public bool Writing => Typing || screenKeys != null;

        Vector2Int lastPush;
        System.Func<string> reading;
        System.Action<string> writing;
        int typeLimit;
        TouchScreenKeyboard screenKeys;

        /// Shows a panel, or with null goes back to the game wearing what the player really has on.
        public void Open(Panel panel)
        {
            StopTyping();
            Panel = panel;
            Refresh();
            Local = Puppet && panel != null;
            if (panel != null && !Riding && !Puppet) FaceRoom();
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
            Outfits.Clear();
            Outfits.AddRange(save.Outfits);
            Finished.Clear();
            Finished.AddRange((save.Missions ?? new List<string>()).Where(id => id != null && id.Length < 40).Take(100));
            Cash = save.Cash;
            Pack.Restore(Held(save.Left), Held(save.Right), save.Pack);
            Refresh();
        }

        /// Back to a newcomer with nothing but the starting clothes and cash.
        public void Renew()
        {
            SaveId = null;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Appearance { Name = $"Player {Index + 1}" }), Look);
            Closet.Clear();
            Closet.AddRange(Looks.Starter(ShirtColors[Index]));
            Worn.Clear();
            Worn.AddRange(Closet);
            Outfits.Clear();
            Finished.Clear();
            Cash = StartingCash;
            Pack.Restore(null, null, new List<Item>());
            Refresh();
        }

        /// Lets the player change a piece of text: by typing with a keyboard, with the device's own keyboard on a
        /// touchscreen, and otherwise a letter at a time from a panel.
        public void Edit(string title, System.Func<string> read, System.Action<string> write, int limit)
        {
            if (Uses == Device.Keys && Remote == null) StartTyping(read, write, limit);
            else if (Uses == Device.Touch && Remote == null && TouchScreenKeyboard.isSupported) (screenKeys, writing, typeLimit) = (TouchScreenKeyboard.Open(read()), write, limit);
            else Open(Panels.Letters(this, title, read, write, limit, Panel));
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
        public void RunPanel(Controls controls)
        {
            Prompt = Tip = null;
            Menu = null;
            if (screenKeys != null)
            {
                // The device's keyboard is up: take what it holds until it is put away.
                var typed = screenKeys.text ?? "";
                writing(typed.Length > typeLimit ? typed[..typeLimit] : typed);
                if (screenKeys.status != TouchScreenKeyboard.Status.Visible) screenKeys = null;
                return;
            }
            if (!Riding && !Puppet) body.Move(Vector3.up * Fall() * Time.deltaTime);
            ShowHands();
            if (Typing)
            {
                if (Keyboard.current.backspaceKey.wasPressedThisFrame && reading().Length > 0) writing(reading()[..^1]);
                if (Keyboard.current.enterKey.wasPressedThisFrame) StopTyping();
                return;
            }

            // The button that opened the inventory also shuts it.
            if (InventoryOpen && controls.Inventory)
            {
                Open(null);
                return;
            }

            // Rows can come and go (someone asks to join, an answer arrives): the choice stays on the row it was on.
            var listed = Panel.Rows();
            if (Panel.Held != null && (Panel.Choice >= listed.Count || listed[Panel.Choice].Label != Panel.Held) && listed.FindIndex(entry => entry.Label == Panel.Held) is var moved and >= 0) Panel.Choice = moved;

            // On a touchscreen a row is worked by tapping it: either end of one that changes, anywhere on one that selects.
            if ((controls.RowTap ?? (this == game.Mine ? TapRow(TouchPad.Tap ?? (controls.Click ? controls.Pointer : (Vector2?)null)) : null)) is { } tapped && tapped.row >= 0 && tapped.row < Panel.Rows().Count)
            {
                var touched = Panel.Rows()[tapped.row];
                (Panel.Choice, Panel.Held) = (tapped.row, touched.Label);
                Hear(Sfx.Click);
                // A row's own button sits at its right-hand end.
                if (touched.Button != null && tapped.side > 0) touched.Press?.Invoke();
                else if (touched.Change != null && (tapped.side != 0 || touched.Pick == null)) touched.Change(tapped.side == 0 ? 1 : tapped.side);
                else touched.Pick?.Invoke();
                return;
            }

            // A held direction counts once, when it is first pushed.
            var push = new Vector2Int(Mathf.RoundToInt(controls.Move.x), Mathf.RoundToInt(controls.Move.y));
            var (across, up) = (push.x != lastPush.x ? push.x : 0, push.y != lastPush.y ? push.y : 0);
            lastPush = push;
            var rows = Panel.Rows();
            var chosen = Panel.Choice;
            Panel.Choice = Mathf.Clamp(Panel.Choice + (controls.Next ? 1 : 0) - (controls.Previous ? 1 : 0) - up, 0, rows.Count - 1);
            var row = rows[Panel.Choice];
            if (Panel.Choice != chosen || (across != 0 && row.Change != null) || (across > 0 && row.Button != null) || (controls.Interact && row.Pick != null)) Hear(Sfx.Click);
            Panel.Held = row.Label;
            var open = Panel;
            if (across != 0) row.Change?.Invoke(across);
            if (across > 0 && row.Button != null) row.Press?.Invoke();
            if (controls.Interact) row.Pick?.Invoke();
            // Whatever that did, the row may now read differently; the choice is still that row.
            if (Panel == open && Panel.Choice < Panel.Rows().Count) Panel.Held = Panel.Rows()[Panel.Choice].Label;
        }

        /// Which row of the open panel a tap landed on, and which end of it.
        public (int row, int side)? TapRow(Vector2? tap)
        {
            if (tap is not { } at || Panel == null) return null;
            var view = View.pixelRect;
            var point = new Vector2(at.x - view.x, view.yMax - at.y);
            var slots = Slots(Panel.Rows().Count, view.height);
            for (var slot = slots.Count - 1; slot >= 0; slot--)
            {
                var box = PanelRow(slot, view.width);
                if (!box.Contains(point)) continue;
                // An arrow at either end of a long list moves through it a screenful at a time.
                if (slots[slot] < 0)
                {
                    var inner = slots.Count - 2;
                    Panel.Choice = Mathf.Clamp(slots[slot] == Up ? slots[1] - 1 : slots[^2] + 1, 0, Panel.Rows().Count - 1);
                    Panel.Held = null;
                    return null;
                }
                // Either end of a row nudges it one way or the other; the middle third selects it.
                var across = (point.x - box.x) / box.width;
                return (slots[slot], across < 0.33f ? -1 : across > 0.67f ? 1 : 0);
            }
            return null;
        }

        public const int Up = -1, Down = -2;

        /// Which rows of the open panel are on screen, in order, when there are more than fit: the chosen row
        /// and those round it, between an arrow up and an arrow down (`Up`, `Down`). All of them when they fit.
        public List<int> Slots(int rows, float viewHeight)
        {
            var room = Mathf.Max(5, Mathf.FloorToInt((viewHeight / HudUnit - 11) / 1.7f));
            if (rows <= room) return Enumerable.Range(0, rows).ToList();
            var inner = room - 2;
            var first = Mathf.Clamp(Panel.Choice - inner / 2, 0, rows - inner);
            return new[] { Up }.Concat(Enumerable.Range(first, inner)).Append(Down).ToList();
        }

        static Rect PanelRow(int index, float viewWidth)
        {
            var (unit, width) = (HudUnit, PanelWidth(viewWidth));
            return new Rect(viewWidth - width - unit, unit * (5 + index * 1.7f), width, unit * 1.5f);
        }

        static float PanelWidth(float viewWidth) => Mathf.Min(HudUnit * 18, viewWidth - HudUnit * 2);

        /// The middle of a panel row when one player has the whole screen, in screen coordinates.
        public static Vector2 RowOnScreen(int index)
        {
            var box = PanelRow(index, Screen.width);
            return new Vector2(box.center.x, Screen.height - box.center.y);
        }

        public void StartTyping() => StartTyping(() => Look.Name, name => Look.Name = name, NameLength);

        /// Typing needs a keyboard, which only whoever is playing at this device has.
        public void StartTyping(System.Func<string> read, System.Action<string> write, int limit)
        {
            if (this != game.Mine || Remote != null || Keyboard.current == null || Typing) return;
            (Typing, reading, writing, typeLimit) = (true, read, write, limit);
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
            if (!char.IsControl(letter) && reading().Length < typeLimit) writing(reading() + letter);
        }
    }
}
