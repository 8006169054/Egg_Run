using UnityEditor;
using UnityEditor.SceneManagement;

// Used by tools/test.sh in its own copy of the project: builds the game for this computer with AutoTest inside.
public static class TestBuild
{
    public static void Go()
    {
        Rules.SelfCheck();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.companyName = "EggTest"; // keeps the save apart from a real one
        PlayerSettings.productName = "EggRunPC";
        PlayerSettings.fullScreenMode = UnityEngine.FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 740;
        PlayerSettings.resizableWindow = true;
        bool mac = UnityEngine.Application.platform == UnityEngine.RuntimePlatform.OSXEditor;
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, mac ? "Play/EggRun.app" : "Play/EggRun.exe", mac ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneWindows64, BuildOptions.None);
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 3);
    }
}
