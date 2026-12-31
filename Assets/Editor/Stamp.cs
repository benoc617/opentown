using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace OpenTown
{
    /// Writes which commit a build was made from, and when, where the game can read it: every build reports
    /// the same version number, so this is the only way to tell two of them apart on a device.
    public class Stamp : IPreprocessBuildWithReport
    {
        public const string File = "Assets/Game/Resources/Stamp.txt";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var commit = Git("rev-parse --short HEAD");
            var changed = Git("status --porcelain --untracked-files=no") != "";
            System.IO.File.WriteAllText(File, $"{commit}{(changed ? "+" : "")}  {System.DateTime.Now:d MMM HH:mm}");
            AssetDatabase.ImportAsset(File);
        }

        static string Git(string arguments)
        {
            try
            {
                using var git = Process.Start(new ProcessStartInfo("git", arguments) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Directory.GetCurrentDirectory() });
                var said = git.StandardOutput.ReadToEnd().Trim();
                git.WaitForExit();
                return said;
            }
            catch (System.Exception)
            {
                return "";
            }
        }
    }
}
