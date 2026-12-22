using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CrewBuild
{
    [MenuItem("SenseAndServe/Build Windows Multiplayer Check")]
    public static void Build()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building");
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = BuildTarget.StandaloneWindows64,
            locationPathName = $"LocalArchive~/CrewBuild/{DateTime.UtcNow:yyyyMMdd-HHmmss}/Kitchen.exe",
            options = BuildOptions.Development
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Multiplayer build failed: " + result.summary.result);
        Debug.Log("[Crew] Windows build ready");
    }
}
