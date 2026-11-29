using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 플레이 확인 도우미: 플레이하는 동안 실제로 재생된 소리를 모았다가, 플레이를 멈출 때 Console에 정리한다.
    /// - 들린 소리 수 / Assets/Dramon/Audio 의 전체 소리 수
    /// - 이번 플레이에서 한 번도 안 들린 소리 목록 (그 장면까지 안 갔거나, 연결이 빠졌을 수 있음)
    /// 메뉴 'Dramon/사운드 - 재생할 때마다 Console에 적기'를 켜면 재생될 때마다 한 줄씩 적는다.
    /// </summary>
    [InitializeOnLoad]
    public static class SoundPlayCheck
    {
        const string MenuPath = "Dramon/사운드 - 재생할 때마다 Console에 적기";
        const string PrefKey = "Dramon.SoundPlayCheck.LogEach";
        static readonly Dictionary<string, int> played = new Dictionary<string, int>();

        static SoundPlayCheck()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;
            SoundPlayLog.Played -= OnPlayed;
            SoundPlayLog.Played += OnPlayed;
        }

        static void OnPlayed(string clipName)
        {
            played.TryGetValue(clipName, out int n);
            played[clipName] = n + 1;
            if (EditorPrefs.GetBool(PrefKey, false)) Debug.Log($"[Dramon 소리] {clipName}");
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) played.Clear();   // 플레이 시작 직전에 비움 (첫 장면 소리도 세도록)
            else if (state == PlayModeStateChange.ExitingPlayMode) Summarize();
        }

        static void Summarize()
        {
            var all = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundInstaller.AudioFolder })
                .Select(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)))
                .Distinct().OrderBy(n => n).ToList();
            var notHeard = all.Where(n => !played.ContainsKey(n)).ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"[Dramon] 이번 플레이에서 들린 소리 {all.Count - notHeard.Count}/{all.Count}개. 아직 안 들린 소리 {notHeard.Count}개:");
            foreach (var n in notHeard) sb.AppendLine("  " + n);
            Debug.Log(sb.ToString());
            try
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/Dramon_SoundPlayCheck.txt", sb.ToString());   // 같은 내용을 파일로도 남김 (프로젝트의 Logs 폴더)
            }
            catch (IOException) { }
        }

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(PrefKey, !EditorPrefs.GetBool(PrefKey, false));

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PrefKey, false));
            return true;
        }
    }
}
