#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Menu items that build the game without folder dialogs.</summary>
public static class CrystalIslandBuild
{
    private static string Root => Path.GetDirectoryName(Application.dataPath);

    [MenuItem("Crystal Island/Build Windows")]
    public static void BuildWindows()
    {
        string dir = Path.Combine(Root, "Builds", "Windows");
        Directory.CreateDirectory(dir);
        Build(BuildTarget.StandaloneWindows64, Path.Combine(dir, "CrystalIsland.exe"));
    }

    [MenuItem("Crystal Island/Build WebGL (docs folder)")]
    public static void BuildWebGL()
    {
        string dir = Path.Combine(Root, "docs");
        Directory.CreateDirectory(dir);
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        // Unity 6.3 + Collections 2.7.1 on Web: the engine expects the safety-check overloads,
        // so the Collections package must be compiled with this define for the Web player.
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.WebGL, "ENABLE_UNITY_COLLECTIONS_CHECKS");
        Build(BuildTarget.WebGL, dir);
        File.WriteAllText(Path.Combine(dir, ".nojekyll"), "");
    }

    private static void Build(BuildTarget target, string path)
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = path,
            target = target,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Build " + target + ": " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " MB) -> " + path);
    }
}
#endif
