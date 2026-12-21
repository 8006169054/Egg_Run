using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EggRun.UnityPrototype
{
    public static class EditorTools
    {
        private const string ScenePath = "Assets/Scenes/Greenhouse.unity";

        [MenuItem("알 들고 튀어!/온실 장면 열기")]
        public static void OpenGreenhouse()
        {
            if (SceneManager.GetActiveScene().path == ScenePath)
                return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("알 들고 튀어!/Windows 테스트 앱 빌드")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/AlDeulgoTwieo.exe");

        [MenuItem("알 들고 튀어!/macOS 테스트 앱 빌드")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/AlDeulgoTwieo.app");

        private static void Build(BuildTarget target, string output)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                EditorUtility.DisplayDialog("빌드 모듈 필요",
                    "Unity Hub에서 현재 편집기의 해당 운영체제 빌드 모듈을 추가해 주세요.", "확인");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = target,
                locationPathName = output,
                options = BuildOptions.None
            });
            if (result.summary.result == BuildResult.Succeeded)
                EditorUtility.DisplayDialog("빌드 완료", Path.GetFullPath(output), "확인");
            else
                Debug.LogError($"테스트 앱 빌드 결과: {result.summary.result}");
        }
    }
}
