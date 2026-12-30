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

            Bar(new Rect(unit, unit, unit * 8, unit * 0.8f), Health / MaxHealth);
            GUI.Box(new Rect(unit * 9.5f, unit * 0.6f, unit * 4.5f, unit * 1.6f), $"${Cash}", text);
            var key = !PromptActs ? "" : Says("Enter   ", "Y   ", "Use:   ");
            if (Prompt != null) Caption(key + Prompt, area.height - unit * 3.5f, area.width, text);
            if (Tip != null) Caption(Tip, area.height - unit * 5.8f, area.width, text);

            if (Dash is var (speed, soundness) && Panel == null && !MapOpen)
            {
                var dial = new Rect(area.width / 2 - unit * 5.5f, area.height - unit * 8.2f, unit * 4.5f, unit * 1.6f);
                GUI.Box(dial, $"{Mathf.RoundToInt(speed * MilesAnHour)} mph", text);
                if (soundness >= 0) Bar(new Rect(dial.xMax + unit * 0.5f, dial.y + unit * 0.4f, unit * 6, unit * 0.8f), soundness);
            }
            if (Status != null) Caption(Status, unit * 0.6f, area.width, text);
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
            // The open map's key guide sits where the inventory panel goes.
            if (Uses == Device.Touch) DrawTouchPad(unit);
            else if (Panel == null) DrawGear(area, unit);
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
            else if (!MapOpen) DrawInventory(area, unit);
            if (Lift != null) DrawFloors(area, unit, text);
            if (Menu != null) DrawMenu(area, unit);
            DrawMapFrame(area, unit, text);
            GUI.EndGroup();
        }

        /// What is in each hand and the backpack, at the bottom right.
        void DrawInventory(Rect area, float unit)
        {
            var small = Style(true, (int)(unit * 0.75f), TextAnchor.MiddleLeft);
            // Each line leaves room at its start for a picture of what it is.
            string Hand(string key, Item? held) => $"       {key}  {(held is { } item ? Items.Name(item) : "empty")}";
            var contents = string.Join(", ", System.Linq.Enumerable.Select(Pack.Contents, entry => $"{Items.Name(entry.item)} x{entry.count}"));
            var lines = new[]
            {
                Hand(Says("Q", "LT", "Left"), Pack.Left), Hand(Says("R", "RT", "Right"), Pack.Right),
                $"       {(OnShift ? "Shut" : Says("I", "D-pad up", "Bag"))}  Backpack {Pack.Packed}/{Inventory.Capacity}{(contents == "" ? "" : ": " + contents)}",
            };
            var width = unit * 13;
            for (var i = 0; i < lines.Length; i++)
            {
                // On a touchscreen the bottom corner belongs to the buttons, so this moves to the top.
                var down = Uses == Device.Touch ? unit * (0.6f + i * 1.4f) : area.height - unit * (1 + (lines.Length - i) * 1.4f);
                GUI.Box(new Rect(area.width - width - unit, down, width, unit * 1.3f), lines[i], small);
                Picture(new Rect(area.width - width - unit * 0.75f, down + unit * 0.1f, unit * 1.1f, unit * 1.1f), (Sign)i);
            }
        }

        enum Sign { LeftHand, RightHand, Backpack }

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
            if (sign == Sign.Backpack)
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

        /// Where the game-menu button sits, in the player's own view with Y down. Clicks are tested against the same box.
        static Rect GearBox(float viewWidth)
        {
            var unit = HudUnit;
            return new Rect(viewWidth - unit * 8.5f, unit * 0.6f, unit * 7.5f, unit * 1.6f);
        }

        /// True if a screen point is on the game-menu button.
        Rect askingBox;

        /// Whether a point on screen is on the box that says someone wants to join.
        public bool OverAsking(Vector2 screen)
        {
            var view = View.pixelRect;
            return askingBox.width > 0 && askingBox.Contains(new Vector2(screen.x - view.x, view.yMax - screen.y));
        }

        public bool OverGear(Vector2 screen)
        {
            var view = View.pixelRect;
            return Uses != Device.Touch && Panel == null && GearBox(view.width).Contains(new Vector2(screen.x - view.x, view.yMax - screen.y));
        }

        /// The game-menu button: a cog, and the key that does the same.
        void DrawGear(Rect area, float unit)
        {
            var box = GearBox(area.width);
            GUI.Box(box, $"        Menu    {Says("Tab", "Start", "")}", Style(true, (int)(unit * 0.8f), TextAnchor.MiddleLeft));
            // Two squares, one turned an eighth, make the teeth; a dark middle makes it a cog.
            var hub = new Vector2(box.x + unit * 1.1f, box.center.y);
            var tooth = new Rect(hub.x - unit * 0.42f, hub.y - unit * 0.42f, unit * 0.84f, unit * 0.84f);
            var before = GUI.matrix;
            GUI.DrawTexture(tooth, Texture2D.whiteTexture);
            GUIUtility.RotateAroundPivot(45, hub);
            GUI.DrawTexture(tooth, Texture2D.whiteTexture);
            GUI.matrix = before;
            GUI.color = Faded(new Color(0.2f, 0.2f, 0.22f));
            GUI.DrawTexture(new Rect(hub.x - unit * 0.2f, hub.y - unit * 0.2f, unit * 0.4f, unit * 0.4f), Texture2D.whiteTexture);
            GUI.color = Faded(Color.white);
        }

        /// The touch buttons, each labelled with the key it stands in for, and the stick while a thumb is on it.
        void DrawTouchPad(float unit)
        {
            var label = Style(true, (int)(unit * 0.8f), TextAnchor.MiddleCenter);
            Rect Flip(Rect box) => new(box.x, Screen.height - box.yMax, box.width, box.height);
            foreach (TouchPad.Button button in System.Enum.GetValues(typeof(TouchPad.Button)))
            {
                if (TouchPad.Modal) break;
                GUI.color = Faded(TouchPad.Held(button) ? Color.yellow : new Color(1, 1, 1, 0.75f));
                var area = Flip(TouchPad.Area(button));
                GUI.Box(area, button.ToString(), label);
                if (button is TouchPad.Button.Left or TouchPad.Button.Right or TouchPad.Button.Bag)
                    Picture(new Rect(area.x + unit * 0.15f, area.y + unit * 0.15f, unit, unit), button == TouchPad.Button.Left ? Sign.LeftHand : button == TouchPad.Button.Right ? Sign.RightHand : Sign.Backpack);
            }
            GUI.color = Faded(new Color(1, 1, 1, 0.6f));
            if (TouchPad.StickOrigin is { } origin)
            {
                var radius = TouchPad.StickRadius;
                GUI.Box(Flip(new Rect(origin.x - radius, origin.y - radius, radius * 2, radius * 2)), "", label);
                var knob = origin + TouchPad.Move * radius;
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
        void DrawMapFrame(Rect area, float unit, GUIStyle text)
        {
            var pixels = MapFrame;
            var frame = new Rect(pixels.x - area.x, area.yMax - pixels.yMax, pixels.width, pixels.height);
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
            var kinds = new[] { (MapIcon.Home, "Home"), (MapIcon.VehicleStore, "Vehicle store"), (MapIcon.FishMarket, "Fish market"), (MapIcon.Diner, "Diner"), (MapIcon.Grocery, "Grocery"), (MapIcon.Clothes, "Clothes"), (MapIcon.AutoShop, "Auto shop"), (MapIcon.Cafe, "Café"), (MapIcon.Marina, "Marina"), (MapIcon.Post, "Post office"), (MapIcon.Toys, "Toy shop"), (MapIcon.Taxi, "Taxi rank"), (MapIcon.Board, "Missions"), (MapIcon.Subway, "Subway"), (MapIcon.Shop, "Shop") };
            for (var i = 0; i < kinds.Length; i++)
            {
                var row = new Rect(Uses == Device.Touch ? frame.x - unit * 8 : frame.xMax + unit * 0.5f, frame.y + i * unit * 1.5f, unit * 7.5f, unit * 1.3f);
                GUI.Box(row, "        " + kinds[i].Item2, entry);
                GUI.color = Faded(kinds[i].Item1 == MapIcon.Home ? Colors[Index] : MapView.IconColor(kinds[i].Item1));
                GUI.DrawTexture(new Rect(row.x + unit * 0.3f, row.y + unit * 0.25f, unit * 0.8f, unit * 0.8f), Texture2D.whiteTexture);
                GUI.color = Faded(Color.white);
            }
            var keys = Says("Mouse or WASD: move   Space: next place   Click or Enter: go there   Right-click or Shift: clear   M: close",
                "Stick: move   A: next place   Y: go there   B: clear   Select: close", "Tap: go there   Jump: next place   Down: clear   Map: close");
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
