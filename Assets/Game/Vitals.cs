using System.Linq;
using System.Runtime.InteropServices;
using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenTown
{
    /// How the game is doing on this device: the memory the system counts against it, how much more it may
    /// take, how hot the device is and how smoothly frames are coming. Shown on the About page and logged once
    /// a minute, so a device can be asked instead of guessed at from a Mac.
    [AutoStaticsCleanup]
    public static partial class Vitals
    {
#if (UNITY_IOS || UNITY_TVOS || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
#if UNITY_STANDALONE_OSX
        const string Library = "OpenTownGameCenter";
#else
        const string Library = "__Internal";
#endif
        [DllImport(Library)] static extern long OTMemoryUsed();
        [DllImport(Library)] static extern long OTMemoryLeft();
        [DllImport(Library)] static extern int OTHeat();
        [DllImport(Library)] static extern double OTCpuSeconds();

        static T Asked<T>(System.Func<T> ask, T otherwise)
        {
            // The ordinary Mac build has no plugin beside it.
            try { return ask(); }
            catch (System.Exception) { return otherwise; }
        }

        /// Megabytes the system counts against the game.
        public static long Used
        {
            get
            {
                var used = Asked(() => OTMemoryUsed(), 0L);
                return used > 0 ? used >> 20 : Tracked;
            }
        }
        /// Megabytes more it may take before the system closes it; 0 where the device doesn't say.
        public static long Left => Asked(() => OTMemoryLeft(), 0L) >> 20;
        public static string Heat => Asked(() => OTHeat(), -1) switch { 0 => "cool", 1 => "warm", 2 => "hot: slowing down", 3 => "too hot", _ => "not known" };
        static double Burned => Asked(() => OTCpuSeconds(), 0d);
#else
        static double Burned => 0;
        public static long Used => Tracked;
        public static long Left => 0;
        public static string Heat => "not known";
#endif
        static long Tracked => UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20;

        const float Window = 10;
        /// Seconds between lines in the log; shorter while measuring.
        public static float LogEvery = 60;
        static float since, frames, slowest, nextLog;
        static ProfilerRecorder triangles, batches;
        static readonly FrameTiming[] timing = new FrameTiming[1];
        static double main, drawing, timed, burned;

        /// Milliseconds a frame takes the main thread and the graphics chip, and how many processor cores the
        /// game keeps busy, over the last few seconds; zeros where the device doesn't say. A frame rate pinned
        /// at the screen's own says nothing of how much is to spare: these do.
        public static (float cpu, float gpu, float cores) Work { get; private set; }

        /// Frames a second over the last few seconds, and the rate the slowest of them alone would give.
        public static (int usual, int worst) Rate { get; private set; }

        /// Triangles and batches in the last frame, in thousands and ones; zero where the build doesn't count them.
        public static (long triangles, long batches) Drawn => (triangles.Valid ? triangles.LastValue / 1000 : 0, batches.Valid ? batches.LastValue : 0);

        /// Called once a frame by the game.
        public static void Tick(bool log)
        {
            if (!triangles.Valid) (triangles, batches) = (ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"), ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"));
            var frame = Time.unscaledDeltaTime;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0) (main, drawing, timed) = (main + timing[0].cpuMainThreadFrameTime, drawing + timing[0].gpuFrameTime, timed + 1);
            (since, frames, slowest) = (since + frame, frames + 1, Mathf.Max(slowest, frame));
            if (since >= Window || Rate.usual == 0 && since > 1)
            {
                Rate = (Mathf.RoundToInt(frames / since), Mathf.RoundToInt(1 / Mathf.Max(slowest, 0.0001f)));
                var now = Burned;
                Work = (timed > 0 ? (float)(main / timed) : 0, timed > 0 ? (float)(drawing / timed) : 0, burned > 0 && now > burned ? (float)((now - burned) / since) : 0);
                (since, frames, slowest, main, drawing, timed, burned) = (0, 0, 0, 0, 0, 0, now);
            }
            // The first line waits until there is a frame rate to report.
            if (!log || Rate.usual == 0 || Time.unscaledTime < nextLog) return;
            nextLog = Time.unscaledTime + LogEvery;
            Debug.Log($"VITALS {Summary}");
        }

        public static string Memory => Left > 0 ? $"{Used} MB used, {Left} MB to spare" : $"{Used} MB used";
        public static string Frames => Rate.usual == 0 ? "measuring" : $"{Rate.usual} a second, slowest {Rate.worst}";
        /// What was drawn last frame, or nothing where this build doesn't count it.
        public static string Load => Drawn.triangles > 0 ? $"{Drawn.triangles}k triangles in {Drawn.batches} batches" : "";
        /// How hard the device is working, or nothing where it doesn't say.
        public static string Effort => string.Join(", ", new[] { Work.cpu > 0 ? $"processor {Work.cpu:0.0} ms a frame" : null, Work.gpu > 0 ? $"graphics {Work.gpu:0.0} ms" : null,
            Work.cores > 0 ? $"{Work.cores:0.0} of {SystemInfo.processorCount} cores busy" : null }.Where(part => part != null));
        public static string Summary => $"{Memory}; {Frames}; {(Effort == "" ? "" : Effort + "; ")}heat {Heat}; {(Load == "" ? "" : Load + "; ")}{SystemInfo.deviceModel}, {SystemInfo.systemMemorySize} MB";
    }
}
