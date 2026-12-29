using System;
using System.Runtime.InteropServices;

namespace OpenTown
{
    /// Who Game Center says is playing, and Apple's signature over that for a world server to check:
    /// the key's address, the time, the salt and the signature, a line each.
    public class Identity
    {
        public string Id, Name, Proof;
    }

    /// Game Center sign-in, where the platform has it. A world server takes it in place of an invite.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class GameCenter
    {
        /// Answers in Game Center's place: what the native side would return, or null while still waiting. For tests.
        public static Func<string> Fake;

#if (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
        const bool Native = true;
#if UNITY_STANDALONE_OSX
        const string Library = "OpenTownGameCenter";
#else
        const string Library = "__Internal";
#endif
        [DllImport(Library)] static extern void OTGameCenterBegin();
        [DllImport(Library)] static extern string OTGameCenterResult();
#else
        const bool Native = false;
        static void OTGameCenterBegin() { }
        static string OTGameCenterResult() => "error\nNo Game Center here";
#endif

        public static bool Available => Fake != null || Native;

        /// Asks Game Center who is playing, signing them in first if need be. `Poll` has the answer later.
        public static void Begin()
        {
            if (Fake == null) OTGameCenterBegin();
        }

        /// Null while Game Center is still answering; then who it is, or why it couldn't say.
        public static (Identity who, string problem)? Poll()
        {
            string answer;
            try
            {
                answer = Fake != null ? Fake() : OTGameCenterResult();
            }
            catch (Exception problem) when (problem is DllNotFoundException or EntryPointNotFoundException)
            {
                return (null, "Game Center isn't part of this build");
            }
            if (answer == null) return null;
            var parts = answer.Split('\n');
            if (parts.Length == 7 && parts[0] == "ok") return (new Identity { Id = parts[1], Name = parts[2], Proof = string.Join("\n", parts, 3, 4) }, null);
            return (null, parts.Length > 1 ? parts[1] : "Game Center didn't answer");
        }
    }
}
