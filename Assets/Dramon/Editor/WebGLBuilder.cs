using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon.EditorTools
{
    /// <summary>
    /// itch.io용 웹(WebGL) 빌드: Build Profiles의 켜진 Scene으로 Builds/WebGL 에 빌드하고, index.html이 맨 위에 오는 zip을 Builds 폴더에 만든다.
    /// - itch.io는 압축 파일 헤더를 따로 보내지 않아서 Gzip + Decompression Fallback(브라우저가 직접 풀기)로 맞춰요. (항상)
    /// - 웹 화면 크기가 Unity 기본값(960×600)이면 1280×720(640×360의 2배)으로 바꿔요. 직접 바꾼 값은 그대로 둬요.
    /// - ESC 메뉴 [게임 종료] 버튼에 HideInWebBuild가 없으면 붙이고 Scene을 저장해요 (웹에서는 게임을 끌 수 없어서 숨김).
    /// - 빌드가 끝나면 원래 플랫폼(Windows 등)으로 되돌려요. 버전은 Project Settings > Player 의 Version.
    /// </summary>
    public static class WebGLBuilder
    {
        const string OutputFolder = "Builds/WebGL";
        const string ZipFolder = "Builds";
        const int WebWidth = 1280;
        const int WebHeight = 720;

        [MenuItem("Dramon/빌드 - itch.io 웹 WebGL (Builds 폴더)")]
        static void BuildWeb()
        {
            if (Directory.Exists(OutputFolder) && Directory.EnumerateFileSystemEntries(OutputFolder).Any() &&
                !EditorUtility.DisplayDialog("웹 빌드", OutputFolder + " 에 이전 빌드가 있어요. 덮어쓸까요?", "덮어쓰기", "취소"))
                return;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[Dramon] 빌드할 Scene이 없어요. Build Profiles의 Scene 목록에서 Scene을 켜 주세요.");
                return;
            }

            PrepareQuitButton();
            string settingsNote = ApplyWebSettings();

            var previous = EditorUserBuildSettings.activeBuildTarget;
            var previousGroup = BuildPipeline.GetBuildTargetGroup(previous);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var sum = report.summary;

            string zipPath = null;
            if (sum.result == BuildResult.Succeeded)
            {
                zipPath = Path.Combine(ZipFolder, $"Dramon_{PlayerSettings.bundleVersion}_WebGL.zip");
                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(OutputFolder, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            }

            string info = $"[Dramon] 웹(WebGL) 빌드 {sum.result}: {OutputFolder}" + (zipPath != null ? $" → {zipPath} ({new FileInfo(zipPath).Length / (1024f * 1024f):0.0} MB)" : "") + "\n" +
                          $"버전 {PlayerSettings.bundleVersion} · Scene {string.Join(", ", scenes)} · 시간 {sum.totalTime:mm\\:ss} · 오류 {sum.totalErrors} · 경고 {sum.totalWarnings}\n" +
                          settingsNote;
            if (sum.result == BuildResult.Succeeded) Debug.Log(info);
            else Debug.LogError(info);

            // 원래 플랫폼으로 되돌리기 (Windows 빌드·Play가 예전처럼)
            if (previous != BuildTarget.WebGL && previous != EditorUserBuildSettings.activeBuildTarget)
                EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previous);
        }

        /// <summary>itch.io에 맞는 웹 설정. 바꾼 것을 글로 돌려줘요</summary>
        static string ApplyWebSettings()
        {
            var notes = new System.Collections.Generic.List<string>();
            if (PlayerSettings.WebGL.compressionFormat != WebGLCompressionFormat.Gzip)
            {
                notes.Add($"압축 {PlayerSettings.WebGL.compressionFormat} → Gzip");
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            }
            if (!PlayerSettings.WebGL.decompressionFallback)
            {
                notes.Add("Decompression Fallback 켬");
                PlayerSettings.WebGL.decompressionFallback = true;
            }
            if (PlayerSettings.defaultWebScreenWidth == 960 && PlayerSettings.defaultWebScreenHeight == 600)
            {
                notes.Add($"웹 화면 960×600 → {WebWidth}×{WebHeight}");
                PlayerSettings.defaultWebScreenWidth = WebWidth;
                PlayerSettings.defaultWebScreenHeight = WebHeight;
            }
            if (notes.Count > 0) AssetDatabase.SaveAssets();
            return "웹 설정: " + (notes.Count > 0 ? string.Join(" · ", notes) : "바꾼 것 없음") +
                   $" (지금 {PlayerSettings.WebGL.compressionFormat} + Fallback {PlayerSettings.WebGL.decompressionFallback}, 화면 {PlayerSettings.defaultWebScreenWidth}×{PlayerSettings.defaultWebScreenHeight}, 템플릿 {PlayerSettings.WebGL.template})";
        }

        /// <summary>ESC 메뉴 [게임 종료] 버튼(PauseMenuUI의 게임 종료 글자가 들어 있는 버튼)에 HideInWebBuild가 없으면 붙이고 Scene 저장</summary>
        static void PrepareQuitButton()
        {
            var menu = Object.FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (menu == null) return;
            var label = new SerializedObject(menu).FindProperty("quitLabel")?.objectReferenceValue as Text;
            var button = label != null ? label.GetComponentInParent<Button>(true) : null;
            if (button == null || button.GetComponent<HideInWebBuild>() != null) return;
            Undo.AddComponent<HideInWebBuild>(button.gameObject);
            EditorSceneManager.MarkSceneDirty(button.gameObject.scene);
            EditorSceneManager.SaveScene(button.gameObject.scene);
            Debug.Log($"[Dramon] {button.name}에 HideInWebBuild를 붙였어요 (웹 빌드에서만 숨김). Scene 저장함");
        }
    }
}
