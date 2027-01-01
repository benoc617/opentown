using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace OpenTown
{
    /// Launch flags for comparing builds: "-view px,py,pz,tx,ty,tz" holds the first player's camera still
    /// (nothing is saved), "-uncapped" lifts the frame cap, "-shot <file>" writes one screenshot.
    /// "-figures x,y,z,facing" stands a row of assorted people there to be looked at.
    // After the player's own camera work, so a held view wins.
    [DefaultExecutionOrder(1000)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Measure : MonoBehaviour
    {
        const float ShotAfter = 8;

        static (Vector3 from, Vector3 to)? view;
        static string shot;
        static (Vector3 at, float facing)? lineup;
        static ProfilerRecorder batches, setPasses, triangles, vertices;
        static bool started;

        public static void Read(string[] options)
        {
            string After(string flag)
            {
                var at = System.Array.IndexOf(options, flag);
                return at >= 0 && at + 1 < options.Length ? options[at + 1] : null;
            }
            shot = After("-shot");
            if (After("-view")?.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray() is { Length: 6 } n)
            {
                view = (new Vector3(n[0], n[1], n[2]), new Vector3(n[3], n[4], n[5]));
                Saves.Folder = null;
            }
            if (After("-figures")?.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray() is { Length: 4 } f)
                lineup = (new Vector3(f[0], f[1], f[2]), f[3]);
            if (options.Contains("-uncapped")) Application.targetFrameRate = -1;
        }

        public static void Attach(Game game, bool stats)
        {
            if (view == null && shot == null && lineup == null && !stats) return;
            game.gameObject.AddComponent<Measure>();
            if (!stats || started) return;
            started = true;
            ProfilerRecorder Count(string name) => ProfilerRecorder.StartNew(ProfilerCategory.Render, name);
            (batches, setPasses, triangles, vertices) = (Count("Batches Count"), Count("SetPass Calls Count"), Count("Triangles Count"), Count("Vertices Count"));
        }

        /// What the last frame asked of the graphics card; zeroes where the counters aren't available.
        public static string Drawn => $"{batches.LastValue} batches, {setPasses.LastValue} set-passes, {triangles.LastValue / 1000}k triangles, {vertices.LastValue / 1000}k vertices";

        bool first = true;
        float since;
        readonly List<(Figure figure, Pose pose)> row = new();

        void Start()
        {
            if (lineup is not { } stood) return;
            var turn = Quaternion.Euler(0, stood.facing, 0);
            var poses = new[] { Pose.Stand, Pose.Stand, Pose.Stand, Pose.Stand, Pose.Stand, Pose.Stand, Pose.Walk, Pose.Walk, Pose.Sit, Pose.Ride };
            for (var i = 0; i < poses.Length; i++)
            {
                var person = new GameObject("Sitter").transform;
                person.SetParent(transform, false);
                var figure = Figure.Create(person, Looks.RandomLook(i * 7 + 3), Looks.RandomOutfit(i * 11 + 1));
                person.SetPositionAndRotation(stood.at + turn * Vector3.right * ((i - (poses.Length - 1) / 2f) * 0.85f), turn);
                row.Add((figure, poses[i]));
            }
        }

        void LateUpdate()
        {
            foreach (var (figure, pose) in row) figure.Animate(pose, pose == Pose.Walk ? 2.4f : 0);
            // A long first frame, while the town is built, must not count as time the picture has had to settle.
            since += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            var player = GetComponent<Game>().Mine;
            if (first && player != null)
            {
                first = false;
                if (started) Debug.Log($"STATS first frame {Time.realtimeSinceStartup:0.0} s after launch");
            }
            if (view is { } held && player != null)
            {
                player.View.transform.position = held.from;
                player.View.transform.LookAt(held.to);
            }
            if (shot == null || since < ShotAfter) return;
            ScreenCapture.CaptureScreenshot(shot);
            shot = null;
        }
    }
}
