using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace OpenTown
{
    /// Wakes a world server that sleeps while nobody is playing, and waits for it to say where it now is.
    /// The other end is the small contract in docs/vworld.md: any host can offer it.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class Waker
    {
        [Serializable]
        class Answer
        {
            public string state = "", host = "", message = "", fp = "";
            public int port, retry;
        }

        /// Sends one request and returns something to ask, each frame, whether the answer is in: its HTTP
        /// status (0 if it never arrived) and its text. Tests put their own here.
        public static Func<string, string, Func<(int status, string body)?>> Ask = Post;
        /// How long a world is given to wake before the game gives up on it.
        public static float Patience = 300;

        public readonly string Link;
        /// "starting", "ready" or "failed"; with it, where the world is, or why it isn't.
        public string State { get; private set; } = "starting";
        public (string host, int port) At { get; private set; }
        /// The world's certificate, as the wake address reports it: what a device that has never met the world pins.
        public string Pin { get; private set; } = "";
        public string Problem { get; private set; } = "";
        public float Waited => Time.unscaledTime - began;

        readonly string url, key;
        readonly float began = Time.unscaledTime;
        Func<(int status, string body)?> asking;
        float askAt;
        int dropped;

        /// Lets go of a request still in the air, when the player gives up or starts another join.
        public void Stop()
        {
            (State, asking) = ("failed", null);
            Abandon?.Invoke();
        }

        /// Set by whatever is sending, to cancel it.
        public static Action Abandon;

        public Waker(string link, string url, string key) => (Link, this.url, this.key) = (link, url, key);

        public void Tick()
        {
            if (State != "starting") return;
            if (Waited > Patience) Fail("It didn't wake in time");
            else if (asking == null && Time.unscaledTime >= askAt) asking = Ask(url, key);
            else if (asking?.Invoke() is var (status, body))
            {
                asking = null;
                Answer answer = null;
                try
                {
                    answer = JsonUtility.FromJson<Answer>(body);
                }
                catch (ArgumentException)
                {
                    // Not an answer at all: a wrong address, or something in between.
                }
                var retry = Mathf.Clamp(answer?.retry ?? 0, 1, 30);
                // Only a plain host will do: anything more could carry what a link is not allowed to say.
                if (answer?.state == "ready" && Worlds.Bare(answer.host) && answer.port is > 0 and < 65536) (State, At, Pin) = ("ready", (answer.host, answer.port), answer.fp is { Length: 64 } print && print.All(Uri.IsHexDigit) ? print.ToLowerInvariant() : "");
                else if (answer?.state == "ready") Fail("The wake address gave a place that makes no sense");
                else if (answer?.state is "starting" or "asleep") (askAt, dropped) = (Time.unscaledTime + (answer.retry > 0 ? retry : 3), 0);
                // A request that never arrived is tried a few times: one dropped packet shouldn't end the wait.
                else if (status == 0 && ++dropped <= 3) askAt = Time.unscaledTime + 3;
                // An answer that isn't the wake address's own, from whatever stands in front of it when busy, is asked
                // for again; a plain "no such thing" is not.
                else if (answer?.state is not "failed" && (status is 429 or >= 500)) askAt = Time.unscaledTime + 5;
                else Fail(answer?.message is { Length: > 0 } said ? (said.Length > 200 ? said[..200] : said) : status == 401 ? "The link's key was not accepted" : status == 429 ? "It has been woken too often lately. Try again later" : status == 0 ? "The wake address couldn't be reached" : $"The wake address answered {status}");
            }
        }

        void Fail(string why) => (State, Problem) = ("failed", why);

        static Func<(int, string)?> Post(string url, string key)
        {
            // The key must not go anywhere unencrypted, save to this same machine.
            if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || !(address.Scheme == "https" || (address.Scheme == "http" && address.IsLoopback))) return () => (0, "");
            var request = new UnityWebRequest(url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{\"v\": 1, \"wake\": true}")),
                downloadHandler = new DownloadHandlerBuffer(), timeout = 20, redirectLimit = 0,
            };
            request.SetRequestHeader("Authorization", "Bearer " + key);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SendWebRequest();
            var done = false;
            Abandon = () =>
            {
                if (!done) request.Abort();
            };
            return () =>
            {
                // An answer is a few lines; one that keeps coming is not an answer.
                if (!request.isDone && request.downloadedBytes > 1 << 16) request.Abort();
                if (!request.isDone) return null;
                done = true;
                var answer = ((int)request.responseCode, request.downloadHandler.text ?? "");
                request.Dispose();
                return answer;
            };
        }
    }
}
