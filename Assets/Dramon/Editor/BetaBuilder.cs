using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 베타 빌드: Build Settings(Build Profiles)의 Scene 목록에서 켜진 Scene으로 Windows 64bit 빌드를 Builds/Beta 에 만든다.
    /// 버전은 Project Settings > Player 의 Version 값을 그대로 쓴다. 끝나면 결과(성공·크기·시간)를 Console에 적는다.
    /// </summary>
    public static class BetaBuilder
    {
        const string OutputFolder = "Builds/Beta";
        const string ExeName = "Dramon.exe";

        [MenuItem("Dramon/빌드 - 베타 Windows 64bit (Builds 폴더)")]
        static void BuildBeta()
        {
            if (Directory.Exists(OutputFolder) && Directory.EnumerateFileSystemEntries(OutputFolder).Any() &&
                !EditorUtility.DisplayDialog("베타 빌드", OutputFolder + " 에 이전 빌드가 있어요. 덮어쓸까요?", "덮어쓰기", "취소"))
                return;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[Dramon] 빌드할 Scene이 없어요. Build Profiles의 Scene 목록에서 Scene을 켜 주세요.");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputFolder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;
            string info = $"[Dramon] 베타 빌드 {sum.result}: {sum.outputPath}\n" +
                          $"버전 {PlayerSettings.bundleVersion} · Scene {string.Join(", ", scenes)} · " +
                          $"크기 {sum.totalSize / (1024f * 1024f):0.0} MB · 시간 {sum.totalTime:mm\\:ss} · 오류 {sum.totalErrors} · 경고 {sum.totalWarnings}";
            if (sum.result == BuildResult.Succeeded) Debug.Log(info);
            else Debug.LogError(info);
        }
    }
}
