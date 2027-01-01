using System.Collections.Generic;
using UnityEngine;

namespace OpenTown
{
    /// The player's on-screen display: health, cash, prompts, health bars, minimap and full map.
    public partial class Player
    {
        const float CharacterBarRange = 30, PriceTagRange = 45;

        void OnGUI()
        {
            // Nothing is drawn here for someone playing on another device.
            if (Event.current.type != EventType.Repaint || Remote != null || (Puppet && this != game.Mine)) return;
            var area = View.pixelRect;
            var unit = HudUnit;
            // Names and messages can come from other people: they are drawn as written, never as markup.
            GUI.skin.label.richText = GUI.skin.box.richText = GUI.skin.button.richText = false;
            // A panel is read, not glanced at, so it is always drawn solid.
            fade = Panel != null ? 1 : game.HudOpacity;
            GUI.skin.box.normal.background = Build.Backing;
            GUI.skin.box.normal.textColor = Color.white;
            GUI.color = Faded(Color.white);
            var text = Style(true, (int)unit, TextAnchor.MiddleCenter);
            // GUI space runs top-down; camera rects run bottom-up.
            GUI.BeginGroup(new Rect(area.x, Screen.height - area.yMax, area.width, area.height));

            // Townspeople show their health by flashing instead.
            foreach (var other in game.Players)
                if (other != this && !other.Riding && other.Health < MaxHealth)
                    WorldBar(other.transform.position + Vector3.up * 2.3f, other.Health / MaxHealth, CharacterBarRange, unit);

            foreach (var (at, tag) in game.PriceTags) WorldLabel(at, tag, PriceTagRange, unit);
            foreach (var (at, name) in game.Layout.Names) WorldLabel(at, name, 24, unit);

            var key = !PromptActs ? "" : Says("Enter   ", "Y   ", "Use:   ");
            if (Prompt != null) Caption(key + Prompt, area.height - unit * 3.5f, area.width, text);
            if (Tip != null) Caption(Tip, area.height - unit * 5.8f, area.width, text);

            if (Dash is var (speed, soundness) && Panel == null && !MapOpen)
            {
                var dial = new Rect(area.width / 2 - unit * 5.5f, area.height - unit * 8.2f, unit * 4.5f, unit * 1.6f);
                GUI.Box(dial, $"{Mathf.RoundToInt(speed * MilesAnHour)} mph", text);
                if (soundness >= 0) Bar(new Rect(dial.xMax + unit * 0.5f, dial.y + unit * 0.4f, unit * 6, unit * 0.8f), soundness);
            }
            if (Reel is { } reeled && Panel == null && !MapOpen)
            {
                // How far in the fish is: the bar is full when it is landed and empty when it is gone.
                var meter = new Rect(area.width / 2 - unit * 6, area.height - unit * 7.7f, unit * 12, unit * 1.1f);
                Caption(BigOne ? "A big one!  Line in" : "Line in", meter.y - unit * 2.3f, area.width, text);
                Bar(meter, reeled);
            }
            if (Asking is { } wanting && Panel == null && !MapOpen)
            {
                // Someone at the door of the world this player runs: kept in plain sight until they are answered.
                GUI.color = Faded(new Color(1, 0.85f, 0.2f));
                var loud = Style(true, (int)(unit * 1.1f), TextAnchor.MiddleCenter);
                var size = loud.CalcSize(new GUIContent($"  {wanting}  "));
                // Where it was drawn is kept, since a tap on it is looked for where input is read, not here.
                askingBox = new Rect(area.width / 2 - size.x / 2, unit * 5.2f, size.x, size.y * 1.4f);
                GUI.Box(askingBox, wanting, loud);
                GUI.color = Faded(Color.white);
            }
            else askingBox = default;
            if (Warning != null && Panel == null)
            {
                // Why a join ended, or the like: kept up, and wrapped, until the player has had time to read it.
                var words = new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 0.9f), wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset((int)unit, (int)unit, (int)(unit * 0.5f), (int)(unit * 0.5f)) };
                var wide = Mathf.Min(unit * 26, area.width - unit * 4);
                var note = new Rect(area.width / 2 - wide / 2, unit * 7.5f, wide, words.CalcHeight(new GUIContent(Warning), wide));
                GUI.color = Faded(Color.white);
                GUI.DrawTexture(note, Build.Backing);
                GUI.Label(note, Warning, words);
            }
            if (Brief != null && Panel == null && !MapOpen)
            {
                var note = new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 0.72f), wordWrap = true, padding = new RectOffset((int)(unit * 0.5f), (int)(unit * 0.5f), (int)(unit * 0.4f), (int)(unit * 0.4f)) };
                var box = new Rect(unit, unit * 3.2f, unit * 15, 0);
                box.height = note.CalcHeight(new GUIContent(Brief), box.width);
                GUI.color = Faded(new Color(0, 0, 0, 0.6f));
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Faded(Color.white);
                GUI.Label(box, Brief, note);
            }
            if (Message != null) Caption(Message, unit * 3, area.width, text);
            if (Uses == Device.Touch) DrawTouchPad(unit);
            if (Panel != null) DrawPanel(area, unit);
            if (game.Invited && this == game.Mine)
            {
                // Stays up beside the character screens, clear of them, for as long as the invitation is waiting.
                var words = new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 0.85f), wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset((int)(unit * 0.6f), (int)(unit * 0.6f), (int)(unit * 0.4f), (int)(unit * 0.4f)) };
                var room = Panel != null ? area.width - PanelWidth(area.width) - unit * 3 : area.width - unit * 2;
                var note = new Rect(unit, unit * 3.2f, Mathf.Clamp(room, unit * 8, unit * 16), 0);
                const string invited = "You've been invited to a world. Choose or finish a character and you'll go straight there.";
                note.height = words.CalcHeight(new GUIContent(invited), note.width);
                GUI.color = Faded(Color.white);
                GUI.DrawTexture(note, Build.Backing);
                GUI.color = Faded(new Color(1, 0.85f, 0.2f));
                GUI.Label(note, invited, words);
                GUI.color = Faded(Color.white);
            }
            // Anything else that opens down the right-hand side takes the place of what the hands hold.
            else if (!MapOpen && Panel == null && Menu == null && Lift == null) DrawInventory(area, unit);
            if (Lift != null) DrawFloors(area, unit, text);
            if (Menu != null) DrawMenu(area, unit);
            DrawMapFrame(area, unit, text);
            foreach (var aim in Aims()) Reticle(aim, area, unit);
            DrawBar(area, unit);
            GUI.EndGroup();
        }

        /// What is in each hand and the backpack, under the right-hand end of the top bar.
        void DrawInventory(Rect area, float unit)
        {
            var small = Style(true, (int)(unit * 0.75f), TextAnchor.MiddleLeft);
            // Each line leaves room at its start for a picture of what it is.
            string Hand(string key, Item? held) => $"       {key}  {(held is { } item ? Items.Name(item) : "empty")}";
            var contents = string.Join(", ", System.Linq.Enumerable.Select(Pack.Contents, entry => $"{Items.Name(entry.item)} x{entry.count}"));
            var lines = new[]
            {
                Hand(Says("Q", "LT", "Left"), Pack.Left), Hand(Says("R", "RT", "Right"), Pack.Right),
                $"       Backpack {Pack.Packed}/{Inventory.Capacity}{(contents == "" ? "" : ": " + contents)}",
            };
            var width = Mathf.Min(unit * 13, area.width - unit * 2);
            for (var i = 0; i < lines.Length; i++)
            {
                var down = unit * (BarHeight + 0.3f + i * 1.4f);
                GUI.Box(new Rect(area.width - width - unit * 0.3f, down, width, unit * 1.3f), lines[i], small);
                Picture(new Rect(area.width - width - unit * 0.05f, down + unit * 0.1f, unit * 1.1f, unit * 1.1f), (Sign)i);
            }
        }

        enum Sign { LeftHand, RightHand, Backpack, Map, Cog }

        /// A small picture built from blocks: an open hand with its thumb toward the body, or a backpack.
        void Picture(Rect box, Sign sign)
        {
            // Pieces are given in tenths of the box; a left hand is the right hand mirrored.
            void Piece(float x, float y, float width, float height, Color color)
            {
                if (sign == Sign.LeftHand) x = 10 - x - width;
                GUI.color = Faded(color);
                GUI.DrawTexture(new Rect(box.x + box.width * x / 10, box.y + box.height * y / 10, box.width * width / 10, box.height * height / 10), Texture2D.whiteTexture);
            }
            if (sign == Sign.Cog)
            {
                // Two squares, one turned an eighth, make the teeth; a dark middle makes it a cog.
                var tooth = new Rect(box.x + box.width * 0.15f, box.y + box.height * 0.15f, box.width * 0.7f, box.height * 0.7f);
                var before = GUI.matrix;
                GUI.DrawTexture(tooth, Texture2D.whiteTexture);
                GUIUtility.RotateAroundPivot(45, box.center);
                GUI.DrawTexture(tooth, Texture2D.whiteTexture);
                GUI.matrix = before;
                Piece(3.4f, 3.4f, 3.2f, 3.2f, new Color(0.2f, 0.2f, 0.22f));
            }
            else if (sign == Sign.Map)
            {
                // A sheet with two streets across it and a pin.
                Color paper = new(0.9f, 0.88f, 0.76f), street = new(0.45f, 0.45f, 0.48f);
                Piece(1, 1.5f, 8, 7, paper);
                Piece(1, 5.2f, 8, 1, street);
                Piece(5.6f, 1.5f, 1, 7, street);
                Piece(2.4f, 2.4f, 1.8f, 1.8f, new Color(0.9f, 0.25f, 0.2f));
            }
            else if (sign == Sign.Backpack)
            {
                Color canvas = new(0.8f, 0.45f, 0.2f), strap = new(0.5f, 0.27f, 0.12f);
                Piece(4, 0.5f, 2, 1.5f, strap);
                Piece(2, 2, 6, 7.5f, canvas);
                Piece(2, 2, 6, 2, strap);
                Piece(3.2f, 5.6f, 3.6f, 2.8f, strap);
            }
            else
            {
                var skin = new Color(0.96f, 0.8f, 0.66f);
                Piece(3.5f, 4.5f, 5, 5, skin);
                for (var finger = 0; finger < 4; finger++) Piece(3.5f + finger * 1.3f, new[] { 1.4f, 0.4f, 0.8f, 2 }[finger], 1.1f, 4.5f, skin);
                Piece(1.3f, 5, 2.4f, 1.5f, skin);
            }
            GUI.color = Faded(Color.white);
        }

        /// A small white mark where a toy in hand is pointed: four ticks round a dot.
        void Reticle(Vector3 aim, Rect area, float unit)
        {
            var seen = View.WorldToScreenPoint(aim);
            if (seen.z < 0.5f) return;
            var (x, y) = (seen.x - area.x, area.yMax - seen.y);
            float gap = unit * 0.22f, tick = unit * 0.34f, thick = Mathf.Max(2, unit * 0.08f);
            GUI.color = Faded(Color.white);
            foreach (var side in new[] { -1, 1 })
            {
                GUI.DrawTexture(new Rect(x + side * (gap + tick / 2) - tick / 2, y - thick / 2, tick, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - thick / 2, y + side * (gap + tick / 2) - tick / 2, thick, tick), Texture2D.whiteTexture);
            }
            GUI.DrawTexture(new Rect(x - thick / 2, y - thick / 2, thick, thick), Texture2D.whiteTexture);
        }

        /// How tall the bar across the top of a view is, in HUD units.
        public const float BarHeight = 2.4f;

        /// A top-bar button's box in a view that wide, Y down: bag, map, then menu at the right-hand end.
        /// Drawing, clicks and taps all go by this. A narrow view, as in split screen, gets slimmer buttons.
        public static Rect BarBox(TouchPad.Button button, float viewWidth, bool keyed)
        {
            var unit = HudUnit;
            var wide = unit * Mathf.Clamp((viewWidth / unit - 16) / 3 - 0.3f, 3, keyed ? 7 : 4.8f);
            return new Rect(viewWidth - (TouchPad.Button.Menu - button + 1) * (wide + unit * 0.3f), unit * 0.25f, wide, unit * (BarHeight - 0.5f));
        }

        Rect askingBox;

        /// Whether a point on screen is on the box that says someone wants to join.
        public bool OverAsking(Vector2 screen)
        {
            var view = View.pixelRect;
            return askingBox.width > 0 && askingBox.Contains(new Vector2(screen.x - view.x, view.yMax - screen.y));
        }

        /// The top-bar button under a screen point, for a pointer. A touchscreen's taps reach them as buttons.
        public TouchPad.Button? OverBar(Vector2 screen)
        {
            var view = View.pixelRect;
            // The inventory is shut by the button that opened it; any other panel has the screen to itself.
            if (Uses == Device.Touch || (Panel != null && !InventoryOpen)) return null;
            foreach (var button in BarButtons)
                if (BarBox(button, view.width, true).Contains(new Vector2(screen.x - view.x, view.yMax - screen.y))) return button;
            // The small map is a way to the big one.
            if (!MapOpen && Panel == null && MapFrame.Contains(screen)) return TouchPad.Button.Map;
            return null;
        }

        /// A click on a top-bar button does what its key does, and is not also a click on what lies behind.
        public Controls Pressing(Controls controls)
        {
            if (!controls.Click || OverBar(controls.Pointer) is not { } button) return controls;
            controls.Click = false;
            if (button == TouchPad.Button.Bag) controls.Inventory = true;
            else if (button == TouchPad.Button.Map) controls.Map = true;
            else controls.Menu = true;
            return controls;
        }

        static readonly TouchPad.Button[] BarButtons = { TouchPad.Button.Bag, TouchPad.Button.Map, TouchPad.Button.Menu };

        /// The bar across the top, over everything else: health and cash, what the player is busy with, and
        /// the buttons for the backpack, the map and the game menu, each with its key.
        void DrawBar(Rect area, float unit)
        {
            var tall = unit * BarHeight;
            // Darker than the boxes that sit on it, so its buttons read as buttons.
            GUI.color = Faded(new Color(0.5f, 0.5f, 0.55f));
            GUI.DrawTexture(new Rect(0, 0, area.width, tall), Build.Backing);
            GUI.color = Faded(Color.white);
            Bar(new Rect(unit * 0.6f, tall / 2 - unit * 0.45f, unit * 8, unit * 0.9f), Health / MaxHealth);
            GUI.Label(new Rect(unit * 9.2f, 0, unit * 5, tall), $"${Cash}", Style(false, (int)(unit * 1.05f), TextAnchor.MiddleLeft));
            var keyed = Uses != Device.Touch;
            var room = Rect.MinMaxRect(unit * 14, 0, BarBox(TouchPad.Button.Bag, area.width, keyed).x - unit * 0.3f, tall);
            if (Status != null && room.width > unit * 4) GUI.Label(room, Status, Style(false, (int)(unit * 0.85f), TextAnchor.MiddleCenter));
            var label = Style(true, (int)(unit * 0.8f), TextAnchor.MiddleLeft);
            foreach (var button in BarButtons)
            {
                var box = BarBox(button, area.width, keyed);
                var open = button == TouchPad.Button.Bag ? InventoryOpen : button == TouchPad.Button.Map ? MapOpen : Panel != null && !InventoryOpen;
                GUI.color = Faded(open || TouchPad.Held(button) ? Color.yellow : Panel != null ? new Color(1, 1, 1, 0.45f) : Color.white);
                var key = button == TouchPad.Button.Bag ? OnShift ? "shut" : Says("I", "D-pad ▲", "") : button == TouchPad.Button.Map ? Says("M", "Select", "") : Says("Tab", "Start", "");
                // A slim button keeps its picture and key and drops its name.
                var name = !keyed || box.width > unit * 6.5f ? button.ToString() : "";
                GUI.Box(box, $"        {name}{(name != "" && key != "" ? "   " : "")}{key}", label);
                Picture(new Rect(box.x + unit * 0.35f, box.center.y - unit * 0.6f, unit * 1.2f, unit * 1.2f), button == TouchPad.Button.Bag ? Sign.Backpack : button == TouchPad.Button.Map ? Sign.Map : Sign.Cog);
            }
            GUI.color = Faded(Color.white);
        }

        /// The touch buttons by the right thumb, and the stick while a thumb is on it. The top bar draws its own.
        void DrawTouchPad(float unit)
        {
            var label = Style(true, (int)(unit * 0.8f), TextAnchor.LowerCenter);
            var arrow = Style(true, (int)(unit * 2), TextAnchor.MiddleCenter);
            Rect Flip(Rect box) => new(box.x, Screen.height - box.yMax, box.width, box.height);
            for (var button = TouchPad.Button.Jump; button < TouchPad.Button.Bag && !TouchPad.Modal; button++)
            {
                GUI.color = Faded(TouchPad.Held(button) ? Color.yellow : new Color(1, 1, 1, 0.75f));
                var area = Flip(TouchPad.Area(button));
                // At a wheel the buttons say what they do there, and the one that does nothing is put away.
                var driving = Riding && !Vehicle.Flies;
                var word = Style(true, (int)unit, TextAnchor.MiddleCenter);
                if (button == TouchPad.Button.Down && driving) continue;
                if (button == TouchPad.Button.Jump && driving) GUI.Box(area, "Brake", word);
                else if (button == TouchPad.Button.Jump) GUI.Box(area, "▲", arrow);
                else if (button == TouchPad.Button.Down) GUI.Box(area, "▼", arrow);
                else if (button == TouchPad.Button.Use) GUI.Box(area, Riding ? Prompt == "Bail out" ? "Bail\nout" : "Exit" : "Use", word);
                else
                {
                    GUI.Box(area, button.ToString() + "\n", label);
                    Picture(new Rect(area.center.x - unit * 1.1f, area.y + unit * 0.5f, unit * 2.2f, unit * 2.2f), button == TouchPad.Button.Left ? Sign.LeftHand : Sign.RightHand);
                }
            }
            GUI.color = Faded(new Color(1, 1, 1, 0.6f));
            if (TouchPad.StickOrigin is { } origin)
            {
                var radius = TouchPad.StickRadius;
                GUI.Box(Flip(new Rect(origin.x - radius, origin.y - radius, radius * 2, radius * 2)), "", label);
                var knob = origin + TouchPad.Thumb * radius;
                GUI.Box(Flip(new Rect(knob.x - unit * 1.5f, knob.y - unit * 1.5f, unit * 3, unit * 3)), "", label);
            }
            GUI.color = Faded(Color.white);
        }

        /// The open panel: a title, its rows with the chosen one marked, and how to work it.
        void DrawPanel(Rect area, float unit)
        {
            var line = Style(true, (int)(unit * 0.85f), TextAnchor.MiddleLeft);
            var note = Style(true, (int)(unit * 0.7f), TextAnchor.MiddleCenter, wrap: true);
            var width = PanelWidth(area.width);
            var left = area.width - width - unit;
            GUI.Box(new Rect(left, unit * 3, width, unit * 1.7f), Panel.Title, new GUIStyle(line) { alignment = TextAnchor.MiddleCenter });
            var rows = Panel.Rows();
            var slots = Slots(rows.Count, area.height);
            for (var slot = 0; slot < slots.Count; slot++)
            {
                var i = slots[slot];
                if (i < 0)
                {
                    // More rows than fit: an arrow at each end, dim when there is nothing further that way.
                    var more = i == Up ? slots[1] > 0 : slots[^2] < rows.Count - 1;
                    GUI.color = Faded(more ? Color.white : new Color(1, 1, 1, 0.35f));
                    GUI.Box(PanelRow(slot, area.width), i == Up ? "▲  more" : "▼  more", new GUIStyle(line) { alignment = TextAnchor.MiddleCenter });
                    continue;
                }
                var row = rows[i];
                GUI.color = Faded(i == Panel.Choice ? Color.yellow : Color.white);
                var text = row.Change != null ? $"  {row.Label}    <  {row.Value}  >" : row.Value != null ? $"  {row.Label}    {row.Value}" : "  " + row.Label;
                var place = PanelRow(slot, area.width);
                if (row.Button == null)
                {
                    GUI.Box(place, text, line);
                    continue;
                }
                // The row's own button takes its right-hand end, in a warmer colour; the row's words stop short of it.
                var button = new Rect(place.xMax - unit * 5.2f, place.y, unit * 5.2f, place.height);
                GUI.Box(new Rect(place.x, place.y, place.width - button.width - unit * 0.15f, place.height), text, new GUIStyle(line) { clipping = TextClipping.Clip });
                GUI.color = Faded(i == Panel.Choice ? new Color(1, 0.55f, 0.3f) : new Color(1, 0.72f, 0.55f));
                GUI.Box(button, row.Button, new GUIStyle(line) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            }
            GUI.color = Faded(Color.white);
            // Changing is only mentioned where some row can be changed.
            var dials = rows.Exists(entry => entry.Change != null);
            var keys = Typing ? Says("Type a name.   Enter: done", "Type a name.   Enter: done", "Type on the keyboard, then tap Done")
                : Says($"W / S: choose{(dials ? "   A / D: change" : "")}   Enter: select", $"Stick: choose{(dials ? " and change" : "")}   Y: select",
                    dials ? "Tap the middle of a row to choose it, or either end to change it" : "Tap a row to choose it");
            var chosen = rows[Mathf.Min(Panel.Choice, rows.Count - 1)];
            if (chosen.Button != null && !Typing) keys += Says($"   D: {chosen.Button}", $"   Stick right: {chosen.Button}", $". Tap {chosen.Button} at the right of the row");
            var words = chosen.Hint ?? Panel.Note;
            GUI.Box(new Rect(left, unit * (5.3f + slots.Count * 1.7f), width, unit * (words == null ? 1.4f : words.Length > 90 ? 5 : 3.4f)), words != null ? $"{words}\n{keys}" : keys, note);
        }

        /// A list to choose from, with the highlighted row marked.
        void DrawMenu(Rect area, float unit)
        {
            var row = Style(true, (int)(unit * 0.85f), TextAnchor.MiddleLeft);
            for (var i = 0; i < Menu.Length; i++)
            {
                GUI.color = Faded(i == MenuChoice ? Color.yellow : Color.white);
                GUI.Box(new Rect(area.width - unit * 15, unit * (3 + i * 1.7f), unit * 14, unit * 1.5f), "  " + Menu[i], row);
            }
            GUI.color = Faded(Color.white);
        }

        /// The elevator's floor buttons, top floor first, with the highlighted one marked.
        void DrawFloors(Rect area, float unit, GUIStyle text)
        {
            for (var floor = Lift.Floors - 1; floor >= 0; floor--)
            {
                var box = new Rect(area.width - unit * 4, unit * (3 + (Lift.Floors - 1 - floor) * 1.7f), unit * 3, unit * 1.5f);
                GUI.color = Faded(floor == LiftChoice ? Color.yellow : floor == Lift.Floor ? Color.green : Color.white);
                GUI.Box(box, Elevator.Name(floor), text);
            }
            GUI.color = Faded(Color.white);
        }

        /// The map itself is a camera (see MapView); this adds its rim, the compass and, when open, the key guide.
        static Material still;

        void DrawMapFrame(Rect area, float unit, GUIStyle text)
        {
            var pixels = MapFrame;
            var frame = new Rect(pixels.x - area.x, area.yMax - pixels.yMax, pixels.width, pixels.height);
            if (map.Still != null && Event.current.type == EventType.Repaint)
            {
                still ??= new Material(Resources.Load<Shader>("Art/MapStill"));
                Graphics.DrawTexture(frame, map.Still, still);
            }
            GUI.color = Faded(new Color(0, 0, 0, 0.8f));
            foreach (var edge in new[]
                     {
                         new Rect(frame.x - 2, frame.y - 2, frame.width + 4, 2), new Rect(frame.x - 2, frame.yMax, frame.width + 4, 2),
                         new Rect(frame.x - 2, frame.y, 2, frame.height), new Rect(frame.xMax, frame.y, 2, frame.height),
                     })
                GUI.DrawTexture(edge, Texture2D.whiteTexture);

            // Compass: an N that rides the rim toward north.
            var bearing = (yaw - Town.NorthBearing) * Mathf.Deg2Rad;
            var north = frame.center - new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing)) * (frame.width / 2 - unit * 0.7f);
            var letter = new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 0.9f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            var badge = new Rect(north - Vector2.one * (unit * 0.6f), Vector2.one * (unit * 1.2f));
            GUI.DrawTexture(badge, Texture2D.whiteTexture);
            GUI.color = Faded(Color.white);
            GUI.Label(badge, "N", letter);

            if (!MapOpen)
            {
                // The small map's foot says whose town this is, so a world is never taken for the player's own.
                var foot = new Rect(frame.x, frame.yMax - unit * 1.1f, frame.width, unit * 1.1f);
                GUI.color = Faded(new Color(0, 0, 0, 0.7f));
                GUI.DrawTexture(foot, Texture2D.whiteTexture);
                GUI.color = Faded(game.Net.In != null ? new Color(1, 0.85f, 0.2f) : Color.white);
                GUI.Label(foot, Where, new GUIStyle(GUI.skin.label) { fontSize = (int)(unit * 0.62f), alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip });
                GUI.color = Faded(Color.white);
                return;
            }
            // On the full map everyone else playing is named beside their arrow.
            var name = Style(true, (int)(unit * 0.7f), TextAnchor.MiddleLeft);
            foreach (var other in game.Players)
            {
                if (other == this) continue;
                var at = map.ScreenAt(other.transform.position);
                GUI.color = Faded(Colors[other.Index]);
                GUI.Box(new Rect(at.x - area.x + unit * 0.9f, area.yMax - at.y - unit * 0.6f, unit * (1 + other.Look.Name.Length * 0.45f), unit * 1.2f), " " + other.Look.Name, name);
            }
            GUI.color = Faded(Color.white);
            // Key to the icons, down the right-hand side of the map; on a touchscreen the left, clear of the buttons.
            var entry = Style(true, (int)(unit * 0.75f), TextAnchor.MiddleLeft);
            var kinds = new[] { (MapIcon.Home, "Home"), (MapIcon.Parked, "Your vehicle"), (MapIcon.VehicleStore, "Vehicle store"), (MapIcon.FishMarket, "Fish market"), (MapIcon.Diner, "Diner"), (MapIcon.Grocery, "Grocery"), (MapIcon.Clothes, "Clothes"), (MapIcon.AutoShop, "Auto shop"), (MapIcon.Cafe, "Café"), (MapIcon.Marina, "Marina"), (MapIcon.Post, "Post office"), (MapIcon.Toys, "Toy shop"), (MapIcon.Taxi, "Taxi rank"), (MapIcon.Board, "Missions"), (MapIcon.Subway, "Subway"), (MapIcon.Shop, "Shop"), (MapIcon.IceCream, "Ice cream") };
            for (var i = 0; i < kinds.Length; i++)
            {
                var row = new Rect(Uses == Device.Touch ? frame.x - unit * 8 : frame.xMax + unit * 0.5f, frame.y + i * unit * 1.5f, unit * 7.5f, unit * 1.3f);
                GUI.Box(row, "        " + kinds[i].Item2, entry);
                GUI.color = Faded(kinds[i].Item1 is MapIcon.Home or MapIcon.Parked ? Colors[Index] : MapView.IconColor(kinds[i].Item1));
                GUI.DrawTexture(new Rect(row.x + unit * 0.3f, row.y + unit * 0.25f, unit * 0.8f, unit * 0.8f), Texture2D.whiteTexture);
                GUI.color = Faded(Color.white);
            }
            var keys = Says("Mouse or WASD: move   Wheel: zoom   Space: next place   Click or Enter: go there   Right-click or Shift: clear   M: close",
                "Stick: move   A: next place   Y: go there   B: clear   Select: close", "Tap: go there   Pinch: zoom   Drag: slide the map   ▲: next place   ▼: clear   Map: close");
            Caption(keys, frame.yMax + unit * 0.3f, area.width, text);
            GUI.Label(new Rect(frame.x, frame.y - unit * 1.2f, frame.width, unit), game.Layout.District.Map.credit, Style(false, (int)(unit * 0.55f), TextAnchor.MiddleCenter));
        }

        /// Text pinned over a place in the world, shrinking with distance.
        void WorldLabel(Vector3 point, string words, float range, float unit)
        {
            var screen = View.WorldToScreenPoint(point);
            if (screen.z < 0.5f || screen.z > range) return;
            var area = View.pixelRect;
            var scale = Mathf.Clamp(18 / screen.z, 0.8f, 1.2f);
            var tag = Style(true, (int)(unit * 0.8f * scale), TextAnchor.MiddleCenter);
            var width = unit * (2 + words.Length * 0.5f) * scale;
            GUI.Box(new Rect(screen.x - area.x - width / 2, area.yMax - screen.y - unit * 0.7f * scale, width, unit * 1.4f * scale), words, tag);
        }

        readonly Dictionary<(bool, int, TextAnchor, bool), GUIStyle> styles = new();

        /// A text style, made once for each size and kept: building one on every repaint is steady garbage.
        GUIStyle Style(bool box, int size, TextAnchor anchor, bool wrap = false)
        {
            if (!styles.TryGetValue((box, size, anchor, wrap), out var style))
                styles[(box, size, anchor, wrap)] = style = new GUIStyle(box ? GUI.skin.box : GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = wrap };
            return style;
        }

        const float MilesAnHour = 2.237f;
        float fade = 1;

        Color Faded(Color color) => new(color.r, color.g, color.b, color.a * fade);

        void WorldBar(Vector3 point, float fraction, float range, float unit)
        {
            var screen = View.WorldToScreenPoint(point);
            if (screen.z < 0.5f || screen.z > range) return;
            var area = View.pixelRect;
            var width = unit * 4 * Mathf.Clamp(12 / screen.z, 0.4f, 1.4f);
            Bar(new Rect(screen.x - area.x - width / 2, area.yMax - screen.y, width, unit * 0.35f), fraction);
        }

        void Bar(Rect rect, float fraction)
        {
            GUI.color = Faded(new Color(0, 0, 0, 0.6f));
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Faded(Color.Lerp(Color.red, Color.green, fraction));
            GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * fraction, rect.height - 2), Texture2D.whiteTexture);
            GUI.color = Faded(Color.white);
        }

        static void Caption(string caption, float top, float width, GUIStyle text)
        {
            var size = text.CalcSize(new GUIContent($"  {caption}  "));
            GUI.Box(new Rect(width / 2 - size.x / 2, top, size.x, size.y * 1.4f), caption, text);
        }
    }
}
