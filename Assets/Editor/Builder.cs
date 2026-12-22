using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class Builder
{
    [MenuItem("Egg/Build APK")]
    public static void Apk()
    {
        Rules.SelfCheck();
        const string tools = @"C:\EggTools\"; // used when the SDK was not installed through Unity Hub
        if (System.IO.Directory.Exists(tools))
        {
            UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = tools + "JDK";
            UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = tools + "SDK";
            UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = tools + "NDK";
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");

        PlayerSettings.productName = "알을 되찾아라";
        PlayerSettings.companyName = "Family";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.family.eggrescue");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.stripEngineCode = false; // everything is created from code, so nothing in the scene marks modules as used
        PlayerSettings.bundleVersion = "1.0.0";
        EditorUserBuildSettings.buildAppBundle = false;

        System.IO.Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, "Builds/egg.apk", BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("APK build failed");
    }
}
