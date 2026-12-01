using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the game for the web into Builds/WebGL (gitignored). Upload that folder, zipped, to
/// play.unity.com. Run it from Tools > Erasers Against Pencils > Build WebGL, or headless with
/// -executeMethod WebGLBuild.Build.
/// </summary>
public static class WebGLBuild
{
    public const string ScenePath = "Assets/_Project/Scenes/Desk.unity";
    public const string OutputPath = "Builds/WebGL";

    [MenuItem("Tools/Erasers Against Pencils/Build WebGL")]
    public static void Build()
    {
        string result = BuildAndReport();
        Debug.Log(result);
    }

    /// <summary>Applies web player settings, builds, and returns a one-line summary.</summary>
    public static string BuildAndReport()
    {
        ApplySettings();

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        return $"WebGL build {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings, " +
               $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s -> {Path.GetFullPath(OutputPath)}";
    }

    public static void ApplySettings()
    {
        PlayerSettings.productName = "Erasers Against Pencils";
        PlayerSettings.companyName = "IT 201";
        PlayerSettings.runInBackground = true;
        // Gzip with a decompression fallback works on any host, including Unity Play,
        // without special server headers.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;

        // The scene builder recreates Desk.unity (new GUID), so keep Build Settings pointing at it.
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
