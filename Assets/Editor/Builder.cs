using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// Builds that need player settings the command line can't pass. Run with
/// `unity build . --target iOS --execute-method Builder.IosSimulator`.
public static class Builder
{
    public static void IosSimulator() => Ios(iOSSdkVersion.SimulatorSDK, "Builds/iOS-Simulator");

    public static void IosDevice() => Ios(iOSSdkVersion.DeviceSDK, "Builds/iOS");

    /// The headless Linux game a world server's image runs, for x86-64 machines (Mono).
    /// Needs Unity's Linux Dedicated Server build support.
    public static void LinuxServer() => Linux("x64", ScriptingImplementation.Mono2x);

    /// The same for ARM64 (AWS Graviton, or Docker on an Apple Silicon Mac), which Unity only builds with IL2CPP.
    public static void LinuxServerArm() => Linux("ARM64", ScriptingImplementation.IL2CPP);

    static void Linux(string architecture, ScriptingImplementation backend)
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, backend);
        // Shaders stay in: with them stripped, every material the town builds logs a warning, hundreds of thousands a start.
        PlayerSettings.dedicatedServerOptimizations = false;
        foreach (var platform in new[] { "Linux64", "LinuxStandalone", "LinuxServer" })
            EditorUserBuildSettings.SetPlatformSettings("Standalone", platform, "Architecture", architecture);
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = $"Server/gameserver/OpenTownServer.{(architecture == "x64" ? "x86_64" : "arm64")}",
            target = BuildTarget.StandaloneLinux64, subtarget = (int)StandaloneBuildSubtarget.Server,
        });
        Debug.Log($"Linux server build ({architecture}): {report.summary.result}, {report.summary.totalErrors} errors");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

#if UNITY_IOS
    /// iOS asks the player before an app may find or serve games on the local network, and shows this reason.
    [UnityEditor.Callbacks.PostProcessBuild]
    static void DeclareLocalNetwork(BuildTarget target, string folder)
    {
        if (target != BuildTarget.iOS) return;
        var path = System.IO.Path.Combine(folder, "Info.plist");
        var plist = new UnityEditor.iOS.Xcode.PlistDocument();
        plist.ReadFromFile(path);
        plist.root.SetString("NSLocalNetworkUsageDescription", "Lets you play with others on the same network.");
        plist.WriteToFile(path);

        // Game Center says who a player is to a world server: the app must link GameKit and hold the entitlement.
        var projectPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(folder);
        var project = new UnityEditor.iOS.Xcode.PBXProject();
        project.ReadFromFile(projectPath);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "GameKit.framework", false);
        project.WriteToFile(projectPath);
        var capabilities = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(projectPath, "OpenTown.entitlements", targetGuid: project.GetUnityMainTargetGuid());
        capabilities.AddGameCenter();
        // With a world's web address named, its short links open the game directly. It is each deployment's own, so not checked in.
        var links = System.Environment.GetEnvironmentVariable("OPENTOWN_LINK_DOMAIN");
        if (!string.IsNullOrEmpty(links)) capabilities.AddAssociatedDomains(new[] { $"applinks:{links}" });
        capabilities.WriteToFile();
    }
#endif

    /// An Xcode project for the Mac app, so Xcode can sign it with the Game Center entitlement (docs/runbook.md).
    public static void MacXcode()
    {
#if UNITY_STANDALONE_OSX
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = true;
        var bundle = System.Environment.GetEnvironmentVariable("OPENTOWN_BUNDLE_ID");
        if (!string.IsNullOrEmpty(bundle)) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, bundle);
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = "Builds/Mac-Xcode/OpenTown", target = BuildTarget.StandaloneOSX });
        UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = false;
        Debug.Log($"Mac Xcode build: {report.summary.result}, {report.summary.totalErrors} errors");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
#endif
    }

    /// Writes an Xcode project for iPad and iPhone, landscape only.
    static void Ios(iOSSdkVersion sdk, string folder)
    {
        PlayerSettings.iOS.sdkVersion = sdk;
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        // The signing team and bundle ID are each developer's own: read from the environment, never checked in.
        PlayerSettings.iOS.appleDeveloperTeamID = System.Environment.GetEnvironmentVariable("OPENTOWN_APPLE_TEAM") ?? "";
        var bundle = System.Environment.GetEnvironmentVariable("OPENTOWN_BUNDLE_ID");
        if (!string.IsNullOrEmpty(bundle)) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, bundle);
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        // So a world server's link, tapped in a message, opens the game.
        PlayerSettings.iOS.iOSUrlSchemes = new[] { "opentown" };
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;

        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = folder, target = BuildTarget.iOS });
        Debug.Log($"iOS build: {report.summary.result}, {report.summary.totalErrors} errors");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
