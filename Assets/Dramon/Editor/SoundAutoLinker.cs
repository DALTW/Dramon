using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dramon.EditorTools
{
    /// <summary>
    /// Assets/Dramon/Audio 아래 소리 파일을 이름으로 찾아 빈 소리 칸에 연결한다. 이미 연결된 칸은 덮어쓰지 않는다.
    /// - 소리 목록(SoundLibrary): 파일 이름 = 키. 같은 키에 번호를 붙인 파일(SFX_Tile_Open_1, _2 …)은 모두 넣어 무작위 재생
    /// - 드래곤 10종: Cry_종이름 → 울음, SFX_Breath_종이름 → 숨결 (종이름 = 에셋 이름의 마지막 부분, 예: Dragon01_Ember → Ember)
    /// - 상점 안내(ShopToastUI): SFX_Shop_Sell / _Buy / _Upgrade / _Fail
    /// 끝나면 Console에 빈 소리 목록을 출력한다.
    /// </summary>
    public static class SoundAutoLinker
    {
        const string LibraryPath = DramonAssetBuilder.SettingsFolder + "/Audio/SoundLibrary.asset";

        static readonly (string field, string key)[] ToastSounds =
        {
            ("sellSound", "SFX_Shop_Sell"), ("buySound", "SFX_Shop_Buy"),
            ("upgradeSound", "SFX_Shop_Upgrade"), ("failSound", "SFX_Shop_Fail"),
        };

        [MenuItem("Dramon/사운드 - 폴더에서 소리 자동 연결")]
        public static void LinkFromMenu()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            var clips = CollectClips();
            var used = new HashSet<AudioClip>();
            int linked = 0;
            var log = new StringBuilder();

            // 소리 목록
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib != null)
            {
                Undo.RecordObject(lib, "소리 자동 연결");
                foreach (var e in lib.Entries)
                {
                    if (e == null || string.IsNullOrEmpty(e.key)) continue;
                    var found = Match(clips, e.key);
                    foreach (var c in found) used.Add(c);
                    if (e.HasClip || found.Count == 0) continue;
                    e.clips.RemoveAll(c => c == null);
                    e.clips.AddRange(found);
                    linked++;
                    log.AppendLine($"  {e.key} ← {string.Join(", ", found.Select(c => c.name))}");
                }
                EditorUtility.SetDirty(lib);
            }
            else Debug.LogWarning("[Dramon] 소리 목록이 없어요. 먼저 'Dramon/기능 설치 - 사운드 시스템'을 실행해 주세요.");

            // 드래곤 울음 · 숨결
            foreach (var species in AllSpecies())
            {
                var so = new SerializedObject(species);
                string suffix = SpeciesSuffix(species);
                linked += LinkField(so, "cry", clips, "Cry_" + suffix, used, log, species.name);
                linked += LinkField(so, "breathSound", clips, "SFX_Breath_" + suffix, used, log, species.name);
                so.ApplyModifiedProperties();
            }

            // 상점 안내 소리 (현재 Scene)
            var toast = Object.FindAnyObjectByType<ShopToastUI>(FindObjectsInactive.Include);
            if (toast != null)
            {
                var so = new SerializedObject(toast);
                foreach (var (field, key) in ToastSounds) linked += LinkField(so, field, clips, key, used, log, "ShopToastUI");
                if (so.ApplyModifiedProperties()) EditorSceneManager.MarkSceneDirty(toast.gameObject.scene);
            }

            AssetDatabase.SaveAssets();
            if (toast != null && toast.gameObject.scene.isDirty) EditorSceneManager.SaveScene(toast.gameObject.scene);

            Debug.Log($"[Dramon] 소리 자동 연결: 파일 {clips.Values.Sum(l => l.Count)}개, 새로 연결 {linked}칸\n{log}");
            var unused = clips.Values.SelectMany(l => l).Where(c => !used.Contains(c)).Select(c => c.name).ToList();
            if (unused.Count > 0)
                Debug.LogWarning($"[Dramon] 이름이 맞는 칸이 없는 파일 {unused.Count}개 (파일 이름을 확인해 주세요):\n  " + string.Join("\n  ", unused));
            PrintEmpty();
        }

        [MenuItem("Dramon/사운드 - 빈 소리 목록")]
        public static void PrintEmpty()
        {
            var empty = new List<string>();
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib != null)
                foreach (var e in lib.Entries)
                    if (e != null && !e.HasClip) empty.Add(e.key);
            foreach (var species in AllSpecies())
            {
                string suffix = SpeciesSuffix(species);
                if (species.Cry == null) empty.Add($"Cry_{suffix}  ({species.name} 울음)");
                if (species.BreathSound == null) empty.Add($"SFX_Breath_{suffix}  ({species.name} 숨결)");
            }
            var toast = Object.FindAnyObjectByType<ShopToastUI>(FindObjectsInactive.Include);
            if (toast != null)
            {
                var so = new SerializedObject(toast);
                foreach (var (field, key) in ToastSounds)
                    if (so.FindProperty(field)?.objectReferenceValue == null) empty.Add($"{key}  (ShopToastUI)");
            }
            if (empty.Count == 0) Debug.Log("[Dramon] 빈 소리 칸이 없어요. 모든 소리가 연결됐어요.");
            else Debug.Log($"[Dramon] 빈 소리 목록 {empty.Count}개 (파일을 {SoundInstaller.AudioFolder} 에 이 이름으로 넣고 자동 연결을 실행하세요):\n  " + string.Join("\n  ", empty));
        }

        // ── 도우미 ──────────────────────────────
        static Dictionary<string, List<AudioClip>> CollectClips()
        {
            var map = new Dictionary<string, List<AudioClip>>();
            if (!AssetDatabase.IsValidFolder(SoundInstaller.AudioFolder)) return map;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SoundInstaller.AudioFolder }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip == null) continue;
                if (!map.TryGetValue(clip.name, out var list)) map[clip.name] = list = new List<AudioClip>();
                list.Add(clip);
            }
            return map;
        }

        /// <summary>키와 같은 이름 + 번호 붙은 이름(키_1, 키_02, 키1)</summary>
        static List<AudioClip> Match(Dictionary<string, List<AudioClip>> clips, string key)
        {
            var result = new List<AudioClip>();
            var variant = new Regex("^" + Regex.Escape(key) + @"_?\d+$");
            foreach (var kv in clips.OrderBy(k => k.Key))
                if (kv.Key == key || variant.IsMatch(kv.Key)) result.AddRange(kv.Value);
            return result;
        }

        static int LinkField(SerializedObject so, string field, Dictionary<string, List<AudioClip>> clips, string key,
            HashSet<AudioClip> used, StringBuilder log, string owner)
        {
            var prop = so.FindProperty(field);
            var found = Match(clips, key);
            foreach (var c in found) used.Add(c);
            if (prop == null || prop.objectReferenceValue != null || found.Count == 0) return 0;
            prop.objectReferenceValue = found[0];
            log.AppendLine($"  {owner}.{field} ← {found[0].name}");
            return 1;
        }

        static IEnumerable<DragonSpecies> AllSpecies()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:DragonSpecies"))
            {
                var s = AssetDatabase.LoadAssetAtPath<DragonSpecies>(AssetDatabase.GUIDToAssetPath(guid));
                if (s != null) yield return s;
            }
        }

        static string SpeciesSuffix(DragonSpecies s)
        {
            int i = s.name.LastIndexOf('_');
            return i >= 0 ? s.name.Substring(i + 1) : s.name;
        }
    }
}
