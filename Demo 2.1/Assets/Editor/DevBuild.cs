using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// A development build in Builds/Dev (separate from the real one in Builds/Windows), used to take screenshots of the maps:
///   Unity -batchmode -projectPath . -executeMethod DevBuild.BuildAndExit
///   "Builds/Dev/Poker dhe Blackjack.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -devshots shots
/// </summary>
public static class DevBuild
{
    [MenuItem("Demo/Dev build (for screenshots)")]
    public static void Build()
    {
        BuildDemo.PrepareOnly();
        string dir = Path.Combine("Builds", "Dev");
        Directory.CreateDirectory(dir);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Demo.unity" },
            locationPathName = Path.Combine(dir, "Poker dhe Blackjack.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport r = BuildPipeline.BuildPlayer(options);
        Debug.Log("[DevBuild] " + r.summary.result + " in " + r.summary.totalTime);
        if (r.summary.result != BuildResult.Succeeded) throw new System.Exception("Dev build failed: " + r.summary.result);
    }

    public static void BuildAndExit()
    {
        int code = 0;
        try { Build(); }
        catch (System.Exception e) { Debug.LogException(e); code = 1; }
        EditorApplication.Exit(code);
    }
}
