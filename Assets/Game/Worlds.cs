using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OpenTown
{
    /// What a world server tells the game it runs, when started with `-vworld -config <file>`: where to listen,
    /// where to write its heartbeat, and how busy to make the town.
    [Serializable]
    public class ServerConfig
    {
        public int port, frameRate, walkers, drivers;
        public string bind, status, map;
    }

    /// A world server this device has been let into: where it is, who we are there, and the certificate it showed.
    [Serializable]
    public class World
    {
        public string address, worldId, name, playerId, token, fingerprint;
        /// True for a server reached without encryption, as a test one on this machine or a private network is.
        public bool plain;
        /// For a world that sleeps while empty: where to ask it to wake, and the key that asking needs.
        public string wake = "", key = "";
    }

    /// What a world server tells its owners and admins about itself, so they can run it from the game menu.
    [Serializable]
    public class Roster
    {
        [Serializable]
        public class Member
        {
            public string id, name, role;
            public int home;
            public bool online, banned, you;
        }

        [Serializable]
        public class Asking
        {
            public string id, name;
        }

        public string world, access, characters;
        /// The world's link with no invite in it, for sending to a friend.
        public string link = "";
        public int max_players, walkers, drivers;
        public bool restart_needed;
        public List<Member> members = new();
        public List<Asking> requests = new();
    }

    /// The world servers this device remembers, kept in one file beside the saves.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Worlds
    {
        public const string Scheme = "opentown://";

        [Serializable]
        class Book
        {
            public List<World> worlds = new();
        }

        /// Where the list is kept, or null to keep it only while the game runs. Tests leave it null.
        public static string File;
        static Book book;

        public static List<World> All => (book ??= Read()).worlds;

        public static World At(string address) => All.Find(world => world.address == address);

        public static void Remember(World world)
        {
            All.RemoveAll(known => known.address == world.address);
            All.Add(world);
            Write();
        }

        public static void Forget(string address)
        {
            All.RemoveAll(known => known.address == address);
            Write();
        }

        /// Clears what is held in memory, so the file is read afresh. For tests.
        public static void Reset() => book = null;

        static Book Read()
        {
            try
            {
                if (File != null && System.IO.File.Exists(File)) return JsonUtility.FromJson<Book>(System.IO.File.ReadAllText(File)) ?? new Book();
            }
            catch (Exception problem) when (problem is IOException or ArgumentException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Couldn't read the list of world servers: {problem.Message}");
                // A list that can't be read is set aside, not written over: it holds the tokens for every world.
                try
                {
                    System.IO.File.Copy(File, File + ".unread", true);
                }
                catch (Exception second) when (second is IOException or UnauthorizedAccessException)
                {
                    // Nothing more to be done: the warning above has said so.
                }
            }
            return new Book();
        }

        static void Write()
        {
            if (File == null) return;
            try
            {
                // Swapped into place whole: this file holds the tokens that get this device into its worlds.
                var draft = File + ".new";
                System.IO.File.WriteAllText(draft, JsonUtility.ToJson(book, true));
                if (System.IO.File.Exists(File)) System.IO.File.Replace(draft, File, null);
                else System.IO.File.Move(draft, File);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Couldn't keep the list of world servers: {problem.Message}");
            }
        }

        /// A link to a world server from its parts.
        public static string Link(string address, string invite = "", string pin = "", bool tls = true, string wake = "", string key = "") =>
            $"{Scheme}{address}/?" + string.Join("&", new[]
            {
                pin.Length > 0 ? $"fp={Uri.EscapeDataString(pin)}" : null, invite.Length > 0 ? $"invite={Uri.EscapeDataString(invite)}" : null, tls ? null : "tls=off",
                wake.Length > 0 ? $"wake={Uri.EscapeDataString(wake)}" : null, key.Length > 0 ? $"key={Uri.EscapeDataString(key)}" : null,
            }.Where(part => part != null));

        /// True for a plain host name or address: letters, digits, dots and hyphens, and nothing a link could hide in.
        public static bool Bare(string host) => host is { Length: > 0 and <= 128 } && host.All(letter => letter < 128 && (char.IsLetterOrDigit(letter) || letter is '.' or '-'));

        /// A short link, `https://<domain>/j/<code>` with an invite after `#` if there is one, written out in full:
        /// the domain names the world, `https://<domain>/w` wakes it, and the code is the key for that. The same
        /// with `opentown://` in front is what a web page hands the game. Anything else comes back as it was.
        public static string Expand(string text)
        {
            text = (text ?? "").Trim();
            var rest = text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? text[8..] : text.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase) ? text[Scheme.Length..] : null;
            if (rest == null) return text;
            var (path, invite) = rest.IndexOf('#') is var mark and >= 0 ? (rest[..mark], rest[(mark + 1)..]) : (rest, "");
            var parts = path.Split('/');
            bool Plain(string word, string also) => word.Length is > 0 and <= 128 && word.All(letter => letter < 128 && (char.IsLetterOrDigit(letter) || also.Contains(letter)));
            if (parts.Length != 3 || parts[1] != "j" || !Plain(parts[0], ".-") || !Plain(parts[2], "-") || (invite.Length > 0 && !Plain(invite, "-"))) return text;
            var domain = parts[0].ToLowerInvariant();
            return Link($"{domain}:{Session.DefaultPort}", invite, wake: $"https://{domain}/w", key: parts[2]);
        }

        /// The same link with its invite taken out: what is left still says where the world is and how to wake it.
        public static string Uninvited(string text)
        {
            text = Expand(text);
            if (Parse(text) is not { } door) return text;
            var (wake, key) = Extras(text);
            return Link($"{door.host}:{door.port}", "", door.pin, door.tls, wake, key);
        }

        /// What else a link may carry: for a world that sleeps, the address that wakes it and its key. Where a
        /// world is and which certificate it shows are never taken from a link beyond its own name and `fp`.
        public static (string wake, string key) Extras(string text)
        {
            var query = (text ?? "").IndexOf('?') is var mark and >= 0 ? text[(mark + 1)..] : "";
            string Value(string name) => query.Split('&').Select(pair => pair.Split('=')).Where(pair => pair.Length == 2 && pair[0] == name).Select(pair => Uri.UnescapeDataString(pair[1])).FirstOrDefault() ?? "";
            return (Value("wake"), Value("key"));
        }

        /// Reads a world server's address as typed (`host` or `host:port`) or as an invite link, which can also
        /// carry the certificate's fingerprint, an invite code, and `tls=off` for testing. Null if it makes no sense.
        public static (string host, int port, string pin, string invite, bool tls)? Parse(string text)
        {
            text = (text ?? "").Trim();
            if (text.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)) text = text[Scheme.Length..];
            var (place, query) = text.IndexOf('?') is var mark and >= 0 ? (text[..mark], text[(mark + 1)..]) : (text, "");
            var parts = place.TrimEnd('/').Split(':');
            var port = Session.DefaultPort;
            if (parts.Length > 2 || !Bare(parts[0])) return null;
            if (parts.Length == 2 && (!int.TryParse(parts[1], out port) || port is < 1 or > 65535)) return null;
            string Value(string key) => query.Split('&').Select(pair => pair.Split('=')).Where(pair => pair.Length == 2 && pair[0] == key).Select(pair => Uri.UnescapeDataString(pair[1])).FirstOrDefault() ?? "";
            return (parts[0].ToLowerInvariant(), port, Value("fp").ToLowerInvariant(), Value("invite"), Value("tls") != "off");
        }
    }
}
