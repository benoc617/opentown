using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenTown
{
    /// One line of a panel: a value to change left and right, something to select, or both.
    public class Row
    {
        public string Label, Value;
        /// What selecting this row would do, shown under the list while it is the chosen one.
        public string Hint;
        public Action<int> Change;
        public Action Pick;
        /// A button drawn at the row's right-hand end, for something the row can do besides being selected
        /// (forget it, clear it), and what pressing it does.
        public string Button;
        public Action Press;
    }

    /// A full-attention screen. While one is open the player stands still, facing the camera.
    public class Panel
    {
        public string Title, Note;
        public Func<List<Row>> Rows;
        public int Choice;
        /// The chosen row's label, so the choice stays on it when rows come and go above it.
        public string Held;
        /// One that has to be answered: the bar's map and menu buttons don't put it away.
        public bool Stays;
    }

    /// Every panel a player can open, each built by one method here.
    public static class Panels
    {
        static readonly string[] heights = { "Short", "Shorter", "Medium", "Taller", "Tall" }, builds = { "Slim", "Lean", "Medium", "Solid", "Broad" };
        static readonly string[] hairs = { "Black", "Brown", "Light brown", "Blond", "Red", "Grey" }, eyes = { "Brown", "Blue", "Green", "Grey", "Hazel" };
        static readonly string[] names = { "Alex", "Sam", "Riley", "Jordan", "Casey", "Morgan", "Robin", "Quinn", "Avery", "Jamie", "Taylor", "Skye" };

        static string Title(string text) => char.ToUpper(text[0]) + text[1..];

        static int Turn(int value, int by, int count, bool wrap) => wrap ? (value + by + count) % count : Math.Clamp(value + by, 0, count - 1);

        /// The mirror, and the first screen of a new character: name, size and colouring.
        public static Panel Appearance(Player player, string title, string done, Action finish)
        {
            var look = player.Look;
            Row Dial(string label, string value, Action<int> change) => new()
            {
                Label = label, Value = value,
                Change = by =>
                {
                    change(by);
                    player.Refresh();
                },
            };
            return new Panel
            {
                Stays = title == "New character",
                Title = title,
                Rows = () => new List<Row>
                {
                    new()
                    {
                        Label = "Name", Value = player.Typing ? look.Name + "_" : look.Name,
                        Change = by => look.Name = names[Turn(Array.IndexOf(names, look.Name), by, names.Length, true)],
                        Pick = () => player.Edit("Name", () => look.Name, name => look.Name = name, Player.NameLength),
                    },
                    Dial("Height", heights[look.Height], by => look.Height = Turn(look.Height, by, heights.Length, false)),
                    Dial("Build", builds[look.Build], by => look.Build = Turn(look.Build, by, builds.Length, false)),
                    Dial("Skin", $"Tone {look.Skin + 1}", by => look.Skin = Turn(look.Skin, by, Looks.Skins.Length, true)),
                    Dial("Hair", hairs[look.Hair], by => look.Hair = Turn(look.Hair, by, hairs.Length, true)),
                    Dial("Hairstyle", Looks.Cuts[look.Cut], by => look.Cut = Turn(look.Cut, by, Looks.Cuts.Length, true)),
                    Dial("Eyes", eyes[look.Eyes], by => look.Eyes = Turn(look.Eyes, by, eyes.Length, true)),
                    new() { Label = done, Pick = finish },
                },
                Note = "Select Name to write your own.",
            };
        }

        /// Everything the player owns, one layer to a row.
        public static Panel Wardrobe(Player player)
        {
            Row Layer(Slot slot)
            {
                var choices = player.Closet.Where(g => g.Slot == slot).ToList();
                var worn = player.Worn.FindIndex(g => g.Slot == slot);
                var optional = slot is Slot.Hat or Slot.Shoes;
                // "None" comes after the last garment for the layers that can be left off.
                var count = choices.Count + (optional ? 1 : 0);
                var at = worn < 0 ? choices.Count : choices.IndexOf(player.Worn[worn]);
                var value = worn >= 0 ? Title(player.Worn[worn].Name) : optional ? "None" : "Covered by the dress";
                return new Row
                {
                    Label = slot.ToString(), Value = value,
                    Change = by =>
                    {
                        if (count == 0) return;
                        var next = worn < 0 && !optional ? (by > 0 ? 0 : count - 1) : (at + by + count) % count;
                        if (next == choices.Count) player.Worn.RemoveAll(g => g.Slot == slot);
                        else Looks.Wear(player.Worn, choices[next], player.Closet);
                        player.Refresh();
                    },
                };
            }
            return new Panel
            {
                Title = "Wardrobe",
                Rows = () =>
                {
                    var rows = new List<Row> { Layer(Slot.Hat), Layer(Slot.Top), Layer(Slot.Bottom), Layer(Slot.Shoes) };
                    // Saved outfits: wearing one puts on whichever of its pieces are still owned.
                    for (var i = 0; i < player.Outfits.Count; i++)
                    {
                        var outfit = player.Outfits[i];
                        rows.Add(new Row
                        {
                            Label = $"Outfit {i + 1}", Value = $"{outfit.Garments.Count} pieces", Hint = "Wear " + string.Join(", ", outfit.Garments.Select(garment => garment.Name)),
                            Pick = () =>
                            {
                                player.Worn.Clear();
                                player.Worn.AddRange(outfit.Garments.Where(player.Closet.Contains));
                                player.Refresh();
                            },
                        });
                    }
                    if (player.Outfits.Count < Player.MaxOutfits)
                        rows.Add(new Row { Label = "Save what I'm wearing as an outfit", Pick = () => player.Outfits.Add(new Outfit { Garments = new List<Garment>(player.Worn) }) });
                    if (player.Outfits.Count > 0) rows.Add(new Row { Label = "Forget the last outfit", Pick = () => player.Outfits.RemoveAt(player.Outfits.Count - 1) });
                    rows.Add(new Row { Label = "Done", Pick = () => player.Open(null) });
                    return rows;
                },
            };
        }

        /// The clothes store: pick a kind and a colour, see it on, and buy it.
        public static Panel Store(Player player)
        {
            var (style, color) = (0, 0);
            Garment Chosen() => new((Style)style, color);
            void TryOn()
            {
                var outfit = new List<Garment>(player.Worn);
                Looks.Wear(outfit, Chosen(), player.Closet);
                player.Show(player.Look, outfit);
            }
            TryOn();
            return new Panel
            {
                Title = "Clothes store",
                Rows = () =>
                {
                    var garment = Chosen();
                    var owned = player.Closet.Contains(garment);
                    return new List<Row>
                    {
                        new()
                        {
                            Label = "Kind", Value = Title(Looks.StyleNames[style]),
                            Change = by =>
                            {
                                style = Turn(style, by, Looks.StyleNames.Length, true);
                                TryOn();
                            },
                        },
                        new()
                        {
                            Label = "Colour", Value = Looks.ClothNames[color],
                            Change = by =>
                            {
                                color = Turn(color, by, Looks.Cloth.Length, true);
                                TryOn();
                            },
                        },
                        new()
                        {
                            Label = owned ? "Wear it" : player.Cash < garment.Price ? "Not enough cash" : "Buy it", Value = owned ? "owned" : $"${garment.Price}",
                            Pick = () =>
                            {
                                if (!owned && !player.Spend(garment.Price)) return;
                                if (!owned) player.Closet.Add(garment);
                                Looks.Wear(player.Worn, garment, player.Closet);
                            },
                        },
                        new() { Label = "Leave", Pick = () => player.Open(null) },
                    };
                },
                Note = "What you buy also goes to the wardrobe at home.",
            };
        }

        /// Everything carried: a row for each hand and each kind of thing in the backpack, then a way out.
        public static Panel Inventory(Player player) => new()
        {
            Title = "Inventory",
            Rows = () =>
            {
                var rows = player.Carried().Select((entry, index) => new Row { Label = entry.row, Hint = entry.offer, Pick = () => player.Rearrange(index) }).ToList();
                rows.Add(new Row { Label = $"Backpack: {player.Pack.Packed} of {OpenTown.Inventory.Capacity} used", Hint = "Items in a hand can be packed; packed items go to a free hand" });
                rows.Add(new Row { Label = "Close", Hint = "Close the inventory", Pick = () => player.Open(null) });
                return rows;
            },
        };

        /// The auto shop's menu for the vehicle the player has driven in.
        public static Panel AutoShop(Player player, Vehicle vehicle)
        {
            Row Upgrade(Tune part)
            {
                var level = vehicle.Tuning[(int)part];
                var price = VehicleSpecs.TunePrice(vehicle.Kind, level);
                var full = level >= VehicleSpecs.MaxTune;
                return new Row
                {
                    Label = part.ToString(), Value = $"{level} of {VehicleSpecs.MaxTune}" + (full ? "" : $"    next ${price:N0}"),
                    Pick = () =>
                    {
                        if (!full && player.Spend(price)) vehicle.Tuning[(int)part]++;
                    },
                };
            }
            return new Panel
            {
                Title = $"Auto shop: {vehicle.Name}",
                Note = "Engine: top speed. Transmission: acceleration. Brakes: stopping. Steering: turning. Each level adds 8%. Repairs and paint are free.",
                Rows = () => new List<Row>
                {
                    new()
                    {
                        Label = "Paint", Value = vehicle.PaintIndex < 0 ? "Original" : VehicleSpecs.Paints[vehicle.PaintIndex].name,
                        Change = by => vehicle.Repaint(Turn(vehicle.PaintIndex, by, VehicleSpecs.Paints.Length, true)),
                    },
                    Upgrade(Tune.Engine), Upgrade(Tune.Transmission), Upgrade(Tune.Brakes), Upgrade(Tune.Steering),
                    new() { Label = "Done", Pick = () => player.Open(null) },
                },
            };
        }

        /// Writing a piece of text without a keyboard: choose a letter, add it, and so on.
        public static Panel Letters(Player player, string title, Func<string> read, Action<string> write, int limit, Panel back)
        {
            var sets = new[] { ("Capitals", "ABCDEFGHIJKLMNOPQRSTUVWXYZ"), ("Small letters", "abcdefghijklmnopqrstuvwxyz"), ("Numbers and marks", "0123456789.-' ") };
            var (set, letter) = (0, 0);
            return new Panel
            {
                Stays = true,
                Title = title,
                Rows = () => new List<Row>
                {
                    new() { Label = read() + "_" },
                    new()
                    {
                        Label = "From", Value = sets[set].Item1,
                        Change = by => (set, letter) = (Turn(set, by, sets.Length, true), 0),
                    },
                    new() { Label = "Letter", Value = sets[set].Item2[letter] == ' ' ? "space" : sets[set].Item2[letter].ToString(), Change = by => letter = Turn(letter, by, sets[set].Item2.Length, true) },
                    new()
                    {
                        Label = "Add it",
                        Pick = () =>
                        {
                            if (read().Length < limit) write(read() + sets[set].Item2[letter]);
                            // After a capital the next letter is most likely a small one.
                            if (set == 0) (set, letter) = (1, 0);
                        },
                    },
                    new()
                    {
                        Label = "Rub out the last",
                        Pick = () =>
                        {
                            if (read().Length > 0) write(read()[..^1]);
                        },
                    },
                    new() { Label = "Done", Pick = () => player.Open(back) },
                },
            };
        }

        /// The game menu: letting other devices join this town, or leaving it to play in someone else's.
        public static Panel Network(Game game, Player player)
        {
            if (game.IsClient)
                return new Panel
                {
                    Title = game.Net.In != null ? $"Playing in {game.Net.In.name}" : "Playing in someone else's town",
                    // Someone waiting at the door is what the menu was most likely opened for.
                    Choice = game.Net.Requests.Count > 0 ? 1 : 0,
                    Rows = () =>
                    {
                        var rows = new List<Row> { new() { Label = "Keep playing", Pick = () => player.Open(null) } };
                        // An owner or admin of a world answers those asking to join it.
                        foreach (var (id, name) in game.Net.Requests.ToArray())
                        {
                            rows.Add(new Row { Label = $"Let {name} in", Hint = "They asked to join this world. Saying yes makes them a member", Pick = () => game.Net.Answer(id, true) });
                            rows.Add(new Row { Label = $"Turn {name} away", Pick = () => game.Net.Answer(id, false) });
                        }
                        if (game.Net.Board == null && game.Net.Standing is "owner" or "admin")
                            rows.Add(new Row { Label = "Running this world", Value = "not from this device yet", Hint = "Join once with a code for this device, from the server's own pages" });
                        if (game.Net.Board != null) rows.Add(new Row { Label = $"Run {game.Net.Board.world}", Hint = "Who may play here, their homes, and the world's settings", Pick = () => player.Open(World(game, player)) });
                        rows.AddRange(new List<Row>
                        {
                        new() { Label = "About and credits", Hint = "Who and what this game is built on, and where its source is", Pick = () => player.Open(Credits(game, player)) },
                        new() { Label = "Display", Value = $"{UnityEngine.Mathf.RoundToInt(game.HudOpacity * 100)}% solid", Hint = "How see-through the health, map, prompts and buttons are drawn", Change = by => game.HudOpacity += by * 0.1f },
                        Graphics(),
                        new() { Label = game.Net.In != null ? "Leave this world" : "Leave this town", Hint = "Go back to your local world", Pick = () => game.Leave() },
                        });
                        // A phone or tablet has no quitting, and saves by itself all the time: nothing to offer there.
                        if (!UnityEngine.Application.isMobilePlatform) rows.Add(new() { Label = "Save and quit", Hint = "Save your character and close the game", Pick = () => game.Quit() });
                        return rows;
                    },
                };
            game.Net.Listen();
            // Forgetting a world takes two presses of its button, so a slip doesn't throw away the way in.
            string forgetting = null;
            var unread = false;
            return new Panel
            {
                Title = "Play together",
                Note = "Others on the same network can join by picking this town from their own menu.",
                Rows = () =>
                {
                    var rows = new List<Row>
                    {
                        new()
                        {
                            // Selected, not nudged: a sideways push meant for walking must not shut everyone out.
                            Label = "Let others join", Value = game.Net.Role != NetRole.Host ? "Off" : $"On    {Session.Address()}",
                            Hint = game.Net.Role == NetRole.Host ? "Select to stop hosting; anyone visiting goes home" : "Select to let others join",
                            Pick = () =>
                            {
                                var opening = game.Net.Role != NetRole.Host;
                                game.Net.Host(opening);
                                if (opening && game.Net.Role != NetRole.Host) player.Say("Couldn't open the town: another program is using the network port");
                            },
                        },
                    };
                    rows.AddRange(game.Net.Found.Select(found => new Row { Label = $"Join {found.Value}", Value = found.Key, Pick = () => game.Join(found.Key) }));
                    rows.Add(new Row
                    {
                        Label = "Address", Value = (game.JoinAddress.Length > 0 ? game.JoinAddress : "none") + (player.Typing ? "_" : ""),
                        Hint = "Select to write the address of a town on this network", Pick = () => player.Edit("Address", () => game.JoinAddress, typed => game.JoinAddress = typed, 40),
                        Button = game.JoinAddress.Length > 0 ? "Clear" : null, Press = () => game.JoinAddress = "",
                    });
                    if (game.JoinAddress.Length > 0) rows.Add(new Row { Label = $"Join {game.JoinAddress}", Pick = () => game.Join(game.JoinAddress) });
                    // Over the internet a town is a world server's: reached by its address, and the first time by an invite.
                    foreach (var world in Worlds.All.ToArray())
                        rows.Add(new Row
                        {
                            Label = $"Play in {world.name}", Value = world.address.Length > 30 ? world.address[..28] + "…" : world.address,
                            Hint = forgetting == world.address ? "Press Sure? to remove this world from this device. You would need its link again to go back" : "A world this device knows. Forget removes it from this device, as when its owner sends a new link",
                            Pick = () => game.JoinWorld(Worlds.Link(world.address, tls: !world.plain, wake: world.wake ?? "", key: world.key ?? "")),
                            Button = forgetting == world.address ? "Sure?" : "Forget",
                            Press = () =>
                            {
                                if (forgetting == world.address) Worlds.Forget(world.address);
                                forgetting = forgetting == world.address ? null : world.address;
                            },
                        });
                    rows.Add(new Row
                    {
                        Label = "World server", // Shown short: what matters is whose world it is, and whether the link came through whole.
                        Value = (game.ServerAddress.Length > 60 ? game.ServerAddress[..40] + "… " + (Worlds.Extras(game.ServerAddress).key.Length > 0 ? "(sleeps when empty)" : "") : game.ServerAddress.Length > 0 ? game.ServerAddress : "none") + (player.Typing ? "_" : ""),
                        Hint = "For playing over the internet: the link you were sent, or a world server's address",
                        // A link to a world that sleeps carries its wake address and key as well: some 300 characters.
                        Pick = () => player.Edit("World server", () => game.ServerAddress, typed => game.ServerAddress = typed, 600),
                        Button = game.ServerAddress.Length > 0 ? "Clear" : null, Press = () => (game.ServerAddress, game.InviteCode) = ("", ""),
                    });
                    // A link is long: one copied from a message can be put in whole.
                    // The clipboard is read only when asked: a phone tells its owner each time an app looks.
                    rows.Add(new Row
                    {
                        Label = "Paste a link", Value = unread ? "that isn't a world's link" : null, Hint = "Use a world server link you have copied from a message",
                        Pick = () =>
                        {
                            unread = !(UnityEngine.GUIUtility.systemCopyBuffer is { Length: < 600 } copied && Worlds.Parse(Worlds.Expand(copied)) != null);
                            if (!unread) game.ServerAddress = UnityEngine.GUIUtility.systemCopyBuffer.Trim();
                        },
                    });
                    var address = Worlds.Expand(game.ServerAddress);
                    if (Worlds.Parse(address) is { } door)
                    {
                        if (door.invite.Length == 0)
                            rows.Add(new Row
                            {
                                Label = "Invite code", Value = game.InviteCode.Length > 0 ? game.InviteCode : "none",
                                Hint = GameCenter.Available ? "Only if the world's owner gave you a code. Without one, joining asks them to let you in" : "The code the world's owner gave you. It is only needed the first time, or if they send a new one",
                                Pick = () => player.Edit("Invite code", () => game.InviteCode, typed => game.InviteCode = typed.Trim().ToUpperInvariant(), 40),
                                Button = game.InviteCode.Length > 0 ? "Clear" : null, Press = () => game.InviteCode = "",
                            });
                        rows.Add(new Row
                        {
                            Label = $"Join {door.host}", Hint = GameCenter.Available ? "Take this character into that world, or ask its owner to let you in. Game Center says who you are" : "Take this character into that world",
                            Pick = () => game.JoinWorld(Worlds.Link($"{door.host}:{door.port}", door.invite.Length > 0 ? door.invite : game.InviteCode, door.pin, door.tls, Worlds.Extras(address).wake, Worlds.Extras(address).key)),
                        });
                    }
                    rows.Add(new Row { Label = "Display", Value = $"{UnityEngine.Mathf.RoundToInt(game.HudOpacity * 100)}% solid", Hint = "How see-through the health, map, prompts and buttons are drawn", Change = by => game.HudOpacity += by * 0.1f });
                    rows.Add(Graphics());
                    if (Saves.On) rows.Add(new Row { Label = "Switch character", Hint = "Put this character away and choose or make another", Pick = () => game.Switch(player) });
                    rows.Add(new Row { Label = "About and credits", Hint = "Who and what this game is built on, and where its source is", Pick = () => player.Open(Credits(game, player)) });
                    if (!UnityEngine.Application.isMobilePlatform) rows.Add(new Row { Label = "Save and quit", Hint = "Save your character and close the game", Pick = () => game.Quit() });
                    rows.Add(new Row { Label = "Close", Pick = () => player.Open(null) });
                    return rows;
                },
            };
        }

        /// The quality switch. Wall textures and model detail follow it from the next start.
        static Row Graphics() => new() { Label = "Graphics", Value = Picture.Chosen.ToString(), Hint = "Shadows, smoothing and lighting. Choose Low if the game stutters", Change = by => Picture.Chosen += by };

        /// What the game is built on and whose data it uses. `README.md` says the same at more length.
        /// A link to another world arrived while playing in this one: the player says whether to go.
        public static Panel Elsewhere(Game game, Player player, string link) => new()
        {
            Title = "You were sent a link to a world", Stays = true,
            Note = Worlds.Parse(Worlds.Expand(link)) is { } door ? $"It is at {door.host}." : null,
            Rows = () => new List<Row>
            {
                new() { Label = "Stay here", Pick = () => player.Open(null) },
                new() { Label = "Leave this one and go there", Hint = "You will go back to your local world first, then on to the other", Pick = () => game.Follow(link) },
            },
        };

        /// Shown while Game Center is asked who is playing, which can take a sign-in: says so, and lets the player stop.
        public static Panel Asking(Game game, Player player)
        {
            var since = UnityEngine.Time.unscaledTime;
            return new Panel
            {
                Title = "Game Center", Stays = true,
                Rows = () => new List<Row>
                {
                    new() { Label = "Checking who you are" + new string('.', 1 + (int)(UnityEngine.Time.unscaledTime - since) % 3), Hint = "A world knows its players by Game Center. If a sign-in sheet appears, finish it and you'll carry on from here" },
                    new()
                    {
                        Label = "Cancel", Pick = () =>
                        {
                            game.StopJoining();
                            player.Open(Network(game, player));
                        },
                    },
                },
            };
        }

        /// Shown while a world that sleeps when empty is starting up: how it is going, and what to do if it doesn't.
        public static Panel Waking(Game game, Player player) => new()
        {
            Title = "Waking the world", Stays = true,
            Rows = () =>
            {
                var rows = new List<Row>();
                if (game.Waking is not { } waking) return new List<Row> { new() { Label = "Back", Pick = () => player.Open(Network(game, player)) } };
                if (waking.State == "failed")
                {
                    rows.Add(new Row { Label = "It didn't wake", Hint = waking.Problem });
                    rows.Add(new Row
                    {
                        Label = "Try again", Pick = () =>
                        {
                            game.StopJoining();
                            game.JoinWorld(waking.Link);
                        },
                    });
                }
                else
                    rows.Add(new Row
                    {
                        Label = "Waking the world" + new string('.', 1 + (int)waking.Waited % 3), Value = $"{(int)waking.Waited} s",
                        Hint = "It was asleep because nobody was playing. This can take a minute or two; you will go in by yourself when it is up",
                    });
                rows.Add(new Row
                {
                    Label = "Cancel", Pick = () =>
                    {
                        game.StopJoining();
                        player.Open(Network(game, player));
                    },
                });
                return rows;
            },
        };

        /// A world server's owner or admin runs it from here: everything goes to the server, which says what happened.
        public static Panel World(Game game, Player player)
        {
            // Changes are made here first and sent when chosen, so a slip of the stick changes nothing.
            string name = null, sent = null;
            var staged = new Dictionary<string, string>();
            var copied = false;
            return new Panel
            {
                Title = "Running this world",
                Rows = () =>
                {
                    var (net, rows) = (game.Net, new List<Row>());
                    if (net.Board is not { } board) return new List<Row> { new() { Label = "Back", Pick = () => player.Open(Network(game, player)) } };
                    var owner = net.Standing == "owner";
                    // Always there, so the rows below don't shift under the player's choice when an answer arrives.
                    rows.Add(new Row { Label = net.Reply.Length > 0 ? net.Reply : "What you change here goes to the world's server" });
                    foreach (var asking in board.requests)
                    {
                        rows.Add(new Row { Label = $"Let {asking.name} in", Hint = "They asked to join. Saying yes makes them a member", Pick = () => net.Ask("approve", asking.id) });
                        rows.Add(new Row { Label = $"Turn {asking.name} away", Pick = () => net.Ask("decline", asking.id) });
                        if (owner) rows.Add(new Row { Label = $"Turn {asking.name} away for good", Hint = "They can't ask again", Pick = () => net.Ask("block", asking.id) });
                    }
                    foreach (var member in board.members)
                        rows.Add(new Row
                        {
                            Label = member.name + (member.you ? " (you)" : ""),
                            Value = $"{member.role}{(member.home > 0 ? $", home {member.home}" : "")}{(member.banned ? ", banned" : member.online ? ", playing" : "")}",
                            Hint = member.you || member.role == "owner" ? "Owners are changed from the server's own pages" : "Select to change their home or role, or to send them away",
                            Pick = member.you || member.role == "owner" ? null : () => player.Open(Member(game, player, member.id)),
                        });
                    if (board.link is { Length: > 0 })
                        rows.Add(new Row
                        {
                            Label = "Invite a friend", Value = copied ? "copied: paste it in a message to them" : board.link.Length > 44 ? board.link[..44] + "…" : board.link,
                            Hint = "Copies this world's link for you to send. When they open it you'll be asked to let them in",
                            Pick = () =>
                            {
                                UnityEngine.GUIUtility.systemCopyBuffer = board.link;
                                copied = true;
                            },
                        });
                    if (owner)
                    {
                        string[] access = { "invite", "open" }, modes = { "world", "import", "bring" };
                        // The new name goes to the server once, when the writing is done; it is shown meanwhile, and
                        // until the server's own account of the world catches up or it says no.
                        if (name != null && !player.Writing)
                        {
                            if (name.Trim().Length > 0 && name != board.world) net.Ask("set", "name", sent = name.Trim());
                            name = null;
                        }
                        if (sent == board.world || net.Reply.Length > 0) sent = null;
                        rows.Add(new Row { Label = "World's name", Value = (name ?? sent ?? board.world) + (player.Typing ? "_" : ""), Pick = () => player.Edit("World's name", () => name ?? board.world, text => name = text, 40) });
                        // Each setting is turned to a new value here and sent only when selected, so a slip changes nothing.
                        Row Dial(string label, string key, string now, Func<string, int, string> turn, Func<string, string> show, string hint = null)
                        {
                            var want = staged.TryGetValue(key, out var chosen) ? chosen : now;
                            return new Row
                            {
                                Label = label, Value = show(want) + (want != now ? "    select to change" : ""), Hint = hint,
                                Change = by => staged[key] = turn(want, by),
                                Pick = () =>
                                {
                                    if (want != now) net.Ask("set", key, want);
                                    staged.Remove(key);
                                },
                            };
                        }
                        string Step(string value, int by, int size, int low, int high) => $"{Math.Clamp((int.TryParse(value, out var number) ? number : low) + by * size, low, high)}";
                        rows.Add(Dial("Who may come in", "access", board.access, (value, by) => access[Turn(Math.Max(0, Array.IndexOf(access, value)), by, 2, true)], value => value == "open" ? "Anyone, as a guest" : "Only those you let in"));
                        rows.Add(Dial("Characters", "characters", board.characters, (value, by) => modes[Turn(Math.Max(0, Array.IndexOf(modes, value)), by, 3, true)],
                            value => value switch { "import" => "Brought once, then kept here", "bring" => "Each player's own", _ => "Kept by this world" }, "Applies to players as they next come in"));
                        rows.Add(Dial("Players at once", "max_players", $"{board.max_players}", (value, by) => Step(value, by, 1, 1, Game.MaxPlayers), value => value));
                        rows.Add(Dial("People on foot", "walkers", $"{board.walkers}", (value, by) => Step(value, by, 10, 0, 200), value => value, "Takes effect when the town restarts"));
                        rows.Add(Dial("Traffic", "drivers", $"{board.drivers}", (value, by) => Step(value, by, 2, 0, 60), value => value, "Takes effect when the town restarts"));
                        rows.Add(new Row { Label = "Back up now", Hint = "Keep a copy of everyone's characters and the settings on the server", Pick = () => net.Ask("backup") });
                        rows.Add(new Row
                        {
                            Label = "Restart the town", Value = board.restart_needed ? "needed for your changes" : null,
                            Hint = "Everyone is put out for a moment and can come straight back", Pick = () => net.Ask("restart-game"),
                        });
                    }
                    rows.Add(new Row { Label = "Back", Pick = () => player.Open(Network(game, player)) });
                    return rows;
                },
            };
        }

        /// One member of a world, for its owner or an admin to change.
        public static Panel Member(Game game, Player player, string id)
        {
            var sure = false;
            (int? home, string role) wanted = (null, null);
            return new Panel
            {
                Title = "A member of this world",
                Rows = () =>
                {
                    var net = game.Net;
                    var back = new Row { Label = "Back", Pick = () => player.Open(World(game, player)) };
                    if (net.Board?.members.Find(found => found.id == id) is not { } member) return new List<Row> { back };
                    string[] roles = { "member", "admin", "guest" }, homes = { "none", "1", "2", "3", "4" };
                    var rows = new List<Row> { new() { Label = member.name, Value = net.Reply.Length > 0 ? net.Reply : member.online ? "playing now" : "" } };
                    var (home, role) = (wanted.home ?? member.home, wanted.role ?? member.role);
                    rows.Add(new Row
                    {
                        Label = "Home", Value = (home > 0 ? $"{home}" : "whichever is free") + (home != member.home ? "    select to change" : ""),
                        Change = by => wanted.home = Turn(home, by, homes.Length, true),
                        Pick = () =>
                        {
                            if (home != member.home) net.Ask("home", id, homes[home]);
                            wanted.home = null;
                        },
                    });
                    if (net.Standing == "owner")
                        rows.Add(new Row
                        {
                            Label = "Role", Value = role + (role != member.role ? "    select to change" : ""), Hint = "An admin can let people in and send them away. A guest's character isn't kept",
                            Change = by => wanted.role = roles[Turn(Math.Max(0, Array.IndexOf(roles, role)), by, roles.Length, true)],
                            Pick = () =>
                            {
                                if (role != member.role) net.Ask("role", id, role);
                                wanted.role = null;
                            },
                        });
                    if (member.online) rows.Add(new Row { Label = "Send them out", Hint = "They can come back", Pick = () => net.Ask("kick", id) });
                    rows.Add(new Row { Label = member.banned ? "Let them back" : "Ban", Hint = member.banned ? null : "They can't come back until you say so", Pick = () => net.Ask(member.banned ? "unban" : "ban", id) });
                    if (net.Standing == "owner")
                        rows.Add(new Row
                        {
                            Label = sure ? "Really remove them? Select again" : "Remove for good", Hint = "Their character here is deleted",
                            Pick = () =>
                            {
                                if (sure) net.Ask("remove", id);
                                sure = !sure;
                            },
                        });
                    rows.Add(back);
                    return rows;
                },
            };
        }

        public static Panel Credits(Game game, Player player) => new()
        {
            Title = "About OpenTown",
            Note = Game.Home,
            Rows = () => new List<Row>
            {
                new() { Label = "OpenTown", Value = "MIT licence", Hint = "The game's own code is free to use, change and share under the MIT licence" },
                new() { Label = "This device", Value = $"{UnityEngine.SystemInfo.deviceModel}, {UnityEngine.SystemInfo.systemMemorySize / 1024f:0.#} GB", Hint = $"Graphics: {game.Quality}, {UnityEngine.Screen.width} x {UnityEngine.Screen.height}. {Vitals.Load}" },
                new() { Label = "Memory", Value = Vitals.Memory, Hint = "What the device counts against the game, and how much more it may take before the device closes it" },
                new() { Label = "Work", Value = Vitals.Effort == "" ? "not known here" : Vitals.Effort, Hint = "A frame has 16.7 ms at 60 a second: what the processor and the graphics chip each spend of it" },
                new() { Label = "Frame rate", Value = Vitals.Frames, Hint = $"Over the last ten seconds. Heat: {Vitals.Heat}" },
                new() { Label = "This build", Value = Game.Stamp, Hint = $"The commit this copy of the game was built from, and when. It speaks version {Session.Version} to a world." },
                new() { Label = "Map data", Value = "(c) OpenStreetMap contributors", Hint = game.Layout.District.Map.credit + ": openstreetmap.org/copyright" },
                new() { Label = "Building details", Value = "City of Cambridge", Hint = "Wall materials, roofs, storeys and ages: Cambridge Assessing Department open data. Roof colours: MassGIS 2025 aerial imagery" },
                new() { Label = "Made with", Value = "Unity", Hint = "Unity is a trademark of Unity Technologies. OpenTown is not sponsored by or affiliated with Unity Technologies." },
                new() { Label = "Places", Value = "Cambridge, Massachusetts", Hint = "Central Square's streets, buildings and names are real; the game is not endorsed by anyone named in it" },
                new() { Label = "Written with", Value = "Claude Code", Hint = "Much of the code was written with Anthropic's Claude Code" },
                new() { Label = "Open the project page", Hint = Game.Home, Pick = () => UnityEngine.Application.OpenURL(Game.Home) },
                new() { Label = "Back", Pick = () => player.Open(Network(game, player)) },
            },
        };

        /// Shown when a player joins: their saved characters, a new one, and a way to delete.
        public static Panel Characters(Game game, Player player)
        {
            return new Panel
            {
                Title = "Choose a character", Stays = true,
                Rows = () =>
                {
                    var saved = game.Available();
                    var rows = saved.Select(save => new Row
                    {
                        Label = save.Look.Name, Value = $"${save.Cash}",
                        Pick = () =>
                        {
                            game.Load(player, save);
                            player.Open(null);
                        },
                    }).ToList();
                    rows.Add(new Row { Label = "New character", Pick = () => player.Open(Fresh(game, player)) });
                    if (saved.Count > 0) rows.Add(new Row { Label = "Delete a character...", Pick = () => player.Open(Deleting(game, player)) });
                    return rows;
                },
            };
        }

        /// The appearance editor for someone new. Nothing is saved until they choose to start.
        public static Panel Fresh(Game game, Player player) => Appearance(player, "New character", "Start playing", () =>
        {
            game.Enrol(player);
            player.Open(null);
        });

        static Panel Deleting(Game game, Player player) => new()
        {
            Title = "Delete which character?",
            Rows = () =>
            {
                var rows = game.Available().Select(save => new Row { Label = save.Look.Name, Value = $"${save.Cash}", Pick = () => player.Open(Confirm(game, player, save)) }).ToList();
                rows.Add(new Row { Label = "Back", Pick = () => player.Open(Characters(game, player)) });
                return rows;
            },
        };

        /// The warning before a delete. It opens on the row that keeps the character.
        static Panel Confirm(Game game, Player player, CharacterSave save) => new()
        {
            Title = $"Delete {save.Look.Name}?",
            Note = $"{save.Look.Name} and everything they own will be gone for good. This can't be undone.",
            Rows = () => new List<Row>
            {
                new() { Label = $"Keep {save.Look.Name}", Pick = () => player.Open(Characters(game, player)) },
                new()
                {
                    Label = "Delete forever",
                    Pick = () =>
                    {
                        Saves.Delete(save.Id);
                        player.Open(Characters(game, player));
                    },
                },
            },
        };
    }
}
