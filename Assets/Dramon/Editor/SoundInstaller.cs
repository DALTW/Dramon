using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;
using Object = UnityEngine.Object;

namespace Dramon.EditorTools
{
    /// <summary>
    /// 사운드 시스템을 지금 열린 Forest Scene에 추가한다. 소리 파일은 만들지 않고 빈 칸으로 둔다.
    /// - Settings/Audio: DramonMixer (Master 아래 BGM / Ambient / SFX / UI, 볼륨 노출), SoundLibrary, PhaseMusicMap
    /// - Audio/BGM, Audio/SFX 폴더 (소리 파일 넣는 곳)
    /// - Managers/Sound: VolumeSettings, PhaseMusicHooks, PauseSoundHooks + SfxPlayer / BgmPlayer / AmbientPlayer / Hooks
    /// - 일시정지 메뉴 창에 볼륨 슬라이더 3개 (전체 / 음악 / 효과음)
    /// - 기존 소리 칸(드래곤 울음 AudioSource, 상점 안내 AudioSource)을 믹서 그룹에 연결
    /// 이미 있는 것은 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class SoundInstaller
    {
        public const string AudioFolder = "Assets/Dramon/Audio";
        const string SettingsFolder = DramonAssetBuilder.SettingsFolder + "/Audio";
        const string MixerPath = SettingsFolder + "/DramonMixer.mixer";
        const string LibraryPath = SettingsFolder + "/SoundLibrary.asset";
        const string MusicMapPath = SettingsFolder + "/PhaseMusicMap.asset";
        static readonly string[] MixerGroups = { "BGM", "Ambient", "SFX", "UI" };

        [MenuItem("Dramon/기능 설치 - 사운드 시스템 (현재 Scene)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            if (Install())
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Dramon] 사운드 시스템 설치 완료: " + scene.path + "\n소리 파일을 " + AudioFolder + " 에 넣고 'Dramon/사운드 - 폴더에서 소리 자동 연결'을 실행하세요.");
            }
        }

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        public static bool Install()
        {
            var managers = GameObject.Find("Managers");
            var hud = GameObject.Find("HUD Canvas");
            if (managers == null || hud == null)
            {
                EditorUtility.DisplayDialog("Dramon", "Forest Scene이 열려 있어야 해요 (Managers·HUD Canvas).", "확인");
                return false;
            }

            EnsureFolder(AudioFolder);
            EnsureFolder(AudioFolder + "/BGM");
            EnsureFolder(AudioFolder + "/SFX");
            EnsureFolder(SettingsFolder);

            var mixer = EnsureMixer();
            if (mixer == null) return false;
            var groups = new Dictionary<string, AudioMixerGroup>();
            foreach (var g in mixer.FindMatchingGroups(string.Empty)) groups[g.name] = g;
            AudioMixerGroup G(string n) => groups.TryGetValue(n, out var g) ? g : null;

            var library = EnsureLibrary(G);
            var musicMap = EnsureMusicMap();

            // ── Managers/Sound ───────────────────
            var soundGO = FindOrCreateChild(managers, "Sound");
            bool newVolume = soundGO.GetComponent<VolumeSettings>() == null;
            var volume = GetOrAdd<VolumeSettings>(soundGO);
            if (newVolume) FillVolumeChannels(volume);
            SetRefIfEmpty(volume, "mixer", mixer);

            var sfxGO = FindOrCreateChild(soundGO, "SfxPlayer");
            var sfx = GetOrAdd<SfxPlayer>(sfxGO);
            SetRefIfEmpty(sfx, "library", library);
            SetRefIfEmpty(sfx, "defaultGroup", G("SFX"));
            if (ListEmpty(sfx, "gameVoices"))
                for (int i = 0; i < 8; i++) AddToList(sfx, "gameVoices", NewSource(sfxGO, $"GameVoice_{i}", G("SFX"), false));
            if (ListEmpty(sfx, "uiVoices"))
                for (int i = 0; i < 4; i++) AddToList(sfx, "uiVoices", NewSource(sfxGO, $"UiVoice_{i}", G("UI"), false));

            var bgmGO = FindOrCreateChild(soundGO, "BgmPlayer");
            var bgm = GetOrAdd<BgmPlayer>(bgmGO);
            SetRefIfEmpty(bgm, "library", library);
            SetRefIfEmpty(bgm, "musicA", ExistingOrNewSource(bgmGO, "MusicA", G("BGM"), true));
            SetRefIfEmpty(bgm, "musicB", ExistingOrNewSource(bgmGO, "MusicB", G("BGM"), true));
            SetRefIfEmpty(bgm, "jingleSource", ExistingOrNewSource(bgmGO, "Jingle", G("BGM"), false));

            var ambGO = FindOrCreateChild(soundGO, "AmbientPlayer");
            var amb = GetOrAdd<AmbientPlayer>(ambGO);
            SetRefIfEmpty(amb, "library", library);
            var ambSource = ambGO.GetComponent<AudioSource>();
            if (ambSource == null) ambSource = SetupSource(ambGO.AddComponent<AudioSource>(), G("Ambient"), true);
            SetRefIfEmpty(amb, "source", ambSource);

            // 단계별 음악 · 일시정지
            var music = GetOrAdd<PhaseMusicHooks>(soundGO);
            SetRefIfEmpty(music, "map", musicMap);
            SetRefIfEmpty(music, "bgm", bgm);
            SetRefIfEmpty(music, "ambient", amb);
            SetRefIfEmpty(music, "phaseController", Find<GamePhaseController>());
            SetRefIfEmpty(music, "modeSelect", Find<ModeSelectUI>());
            SetRefIfEmpty(music, "duelSession", Find<DuelSession>());

            var pause = GetOrAdd<PauseSoundHooks>(soundGO);
            SetRefIfEmpty(pause, "sfx", sfx);
            SetRefIfEmpty(pause, "pauseState", Find<PauseState>());
            SetRefIfEmpty(pause, "bgm", bgm);

            // ── 효과음 연결 스크립트 ──────────────
            var hooksGO = FindOrCreateChild(soundGO, "Hooks");
            WireBoard(GetOrAdd<BoardSoundHooks>(hooksGO), sfx);
            WireEncounter(GetOrAdd<EncounterSoundHooks>(hooksGO), sfx);
            WireBattle(GetOrAdd<BattleSoundHooks>(hooksGO), sfx);
            var shop = GetOrAdd<ShopSoundHooks>(hooksGO);
            SetRefIfEmpty(shop, "sfx", sfx);
            SetRefIfEmpty(shop, "phaseController", Find<GamePhaseController>());
            SetRefIfEmpty(shop, "wallet", Find<PlayerWallet>());
            SetRefIfEmpty(shop, "cardRemover", Find<CardRemover>());
            var ui = GetOrAdd<UISoundHooks>(hooksGO);
            SetRefIfEmpty(ui, "sfx", sfx);
            SetRefIfEmpty(ui, "confirmDialog", Find<ConfirmDialogUI>());
            SetRefIfEmpty(ui, "stageProgress", Find<StageProgress>());

            // ── 기존 소리 칸: 믹서 그룹으로 ───────
            var battler = Find<DragonBattlerView>();
            if (battler != null) RouteExistingSource(battler, "audioSource", G("SFX"));
            var toast = Find<ShopToastUI>();
            if (toast != null) RouteExistingSource(toast, "audioSource", G("UI"));

            // ── 일시정지 메뉴 볼륨 슬라이더 ───────
            AddVolumeSliders(hud.transform, volume);
            return true;
        }

        // ─────────────────────────────────────────
        // 믹서
        // ─────────────────────────────────────────
        static AudioMixer EnsureMixer()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var ctrlType = asm.GetType("UnityEditor.Audio.AudioMixerController");
                var groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController");
                var pathType = asm.GetType("UnityEditor.Audio.AudioGroupParameterPath");
                const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

                // 있으면 그대로 쓰고, 없으면 만든다
                object controller = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                bool created = controller == null;
                if (created) controller = ctrlType.GetMethod("CreateMixerControllerAtPath", All).Invoke(null, new object[] { MixerPath });

                var master = ctrlType.GetProperty("masterGroup", All).GetValue(controller);
                var createGroup = ctrlType.GetMethod("CreateNewGroup", All);
                var addChild = ctrlType.GetMethod("AddChildToParent", All);
                var addExposed = ctrlType.GetMethod("AddExposedParameter", All);
                var exposedProp = ctrlType.GetProperty("exposedParameters", All);
                var getVolumeGuid = groupType.GetMethod("GetGUIDForVolume", All);

                bool IsExposed(string name)
                {
                    foreach (var p in (Array)exposedProp.GetValue(controller))
                        if ((string)p.GetType().GetField("name", All).GetValue(p) == name) return true;
                    return false;
                }

                void Expose(object group, string name)
                {
                    if (IsExposed(name)) return;
                    var guid = (GUID)getVolumeGuid.Invoke(group, null);
                    var path = Activator.CreateInstance(pathType, All, null, new[] { group, (object)guid }, null);
                    addExposed.Invoke(controller, new[] { path });
                    var arr = (Array)exposedProp.GetValue(controller);
                    for (int i = 0; i < arr.Length; i++)
                    {
                        var p = arr.GetValue(i);
                        if ((GUID)p.GetType().GetField("guid", All).GetValue(p) != guid) continue;
                        p.GetType().GetField("name", All).SetValue(p, name);
                        arr.SetValue(p, i);
                    }
                    exposedProp.SetValue(controller, arr);
                }

                var mixerAsset = (AudioMixer)controller;
                Expose(master, "MasterVolume");
                foreach (var name in MixerGroups)
                {
                    object g = null;
                    foreach (var existing in mixerAsset.FindMatchingGroups(string.Empty))
                        if (existing.name == name) { g = existing; break; }
                    if (g == null)
                    {
                        g = createGroup.Invoke(controller, new object[] { name, false });
                        addChild.Invoke(controller, new[] { g, master });
                    }
                    Expose(g, name + "Volume");
                }
                EditorUtility.SetDirty(mixerAsset);
                AssetDatabase.SaveAssets();
                if (created) Debug.Log("[Dramon] 믹서 만듦: " + MixerPath + " (Master 아래 BGM / Ambient / SFX / UI, 볼륨 노출 파라미터 MasterVolume·BGMVolume·AmbientVolume·SFXVolume·UIVolume)");
                return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Dramon] 믹서를 자동으로 만들지 못했어요. Project 창에서 Create > Audio Mixer로 " + MixerPath +
                               " 를 만들고 BGM / Ambient / SFX / UI 그룹을 추가한 뒤 다시 실행해 주세요.\n" + e);
                return null;
            }
        }

        // ─────────────────────────────────────────
        // 소리 목록 · 음악 표
        // ─────────────────────────────────────────
        struct Def
        {
            public string key, group;
            public float volume, pitchMin, pitchMax, minInterval;
            public int max;
            public bool ui;
        }

        static Def Sfx(string key, float minInterval = 0.05f, int max = 3, bool vary = true, float volume = 1f) =>
            new Def { key = key, group = "SFX", volume = volume, pitchMin = vary ? 0.95f : 1f, pitchMax = vary ? 1.05f : 1f, minInterval = minInterval, max = max };
        static Def Ui(string key, float minInterval = 0.05f, int max = 2, float volume = 1f, bool whilePaused = true) =>
            new Def { key = key, group = "UI", volume = volume, pitchMin = 1f, pitchMax = 1f, minInterval = minInterval, max = max, ui = whilePaused };
        static Def Music(string key, string group = "BGM", float volume = 0.8f) =>
            new Def { key = key, group = group, volume = volume, pitchMin = 1f, pitchMax = 1f, minInterval = 0f, max = 1 };

        static IEnumerable<Def> Defaults()
        {
            // 배경음악 · 징글 · 환경음
            foreach (var k in new[] { "BGM_Title", "BGM_Forest_Marking", "BGM_Forest_Hunt", "BGM_Duel", "BGM_Boss", "BGM_Ending",
                                       "Jingle_DuelWin", "Jingle_StageClear", "Jingle_GameOver" }) yield return Music(k);
            yield return Music("AMB_ForestNight", "Ambient", 0.6f);
            // 숲 · 레몬 표시
            yield return Sfx("SFX_Tile_Open", 0.04f, 2);
            yield return Sfx("SFX_Tile_OpenChain", 0.2f, 1);
            yield return Sfx("SFX_Lemon_Place");
            yield return Sfx("SFX_Lemon_Remove");
            yield return Sfx("SFX_Lemon_Wrong", 0.3f, 1, false);
            yield return Sfx("SFX_Marking_Complete", 0.3f, 1, false);
            yield return Sfx("SFX_Tool_Switch", 0.1f, 1);
            yield return Sfx("SFX_Nest_HoverGlow", 0.3f, 1);
            yield return Sfx("SFX_Nest_Enter", 0.2f, 1);
            // 등장 연출
            yield return Sfx("SFX_Encounter_Flash", 0.2f, 1, false);
            yield return Sfx("SFX_Encounter_Wipe", 0.2f, 1, false);
            yield return Sfx("SFX_Nest_Rumble", 0.3f, 1, false);
            // 카드 결투
            yield return Sfx("SFX_Card_Draw", 0.06f, 3);
            yield return Sfx("SFX_Card_Shuffle", 0.2f, 1);
            yield return Sfx("SFX_Card_Hover", 0.05f, 1, true, 0.6f);
            yield return Sfx("SFX_Card_Play");
            yield return Sfx("SFX_Card_NoEnergy", 0.2f, 1, false);
            yield return Sfx("SFX_Turn_Start", 0.3f, 1, false);
            yield return Sfx("SFX_Turn_End", 0.3f, 1, false);
            foreach (var k in new[] { "SFX_Hero_Slash", "SFX_Hero_Block", "SFX_Hero_Roll", "SFX_Hero_LemonThrow", "SFX_Hero_LemonSqueeze",
                                       "SFX_Hero_Herb", "SFX_Hero_Hit" }) yield return Sfx(k, 0.05f, 2);
            yield return Sfx("SFX_Hero_Defeat", 0.5f, 1, false);
            yield return Sfx("SFX_Hit_Dragon", 0.05f, 3);
            yield return Sfx("SFX_Block_Absorb", 0.05f, 2);
            yield return Sfx("SFX_Heal", 0.1f, 1);
            foreach (var k in new[] { "SFX_Dragon_Claw", "SFX_Dragon_Defend", "SFX_Dragon_Heal", "SFX_Dragon_Buff" }) yield return Sfx(k, 0.1f, 2);
            yield return Sfx("SFX_Dragon_Defeat", 0.5f, 1, false);
            foreach (var s in new[] { "Sour", "Burn", "Poison", "Shock", "Frozen", "Drenched", "Fear", "Bleed" }) yield return Sfx("SFX_Status_" + s, 0.1f, 1);
            yield return Sfx("SFX_Loot_Drop", 0.3f, 1);
            // 보스
            yield return Sfx("SFX_Boss_Appear", 0.5f, 1, false);
            yield return Sfx("SFX_Boss_Rage", 0.5f, 1, false);
            // 상점 (판매·구매·강화·실패는 ShopToastUI 칸)
            yield return Ui("SFX_Shop_Open", 0.2f, 1, 1f, false);
            yield return Ui("SFX_Shop_Coin", 0.1f, 2, 1f, false);
            yield return Ui("SFX_Shop_RemoveCard", 0.2f, 1, 1f, false);
            // UI (일시정지 중에도 재생)
            yield return Ui("SFX_UI_Click", 0.03f, 2);
            yield return Ui("SFX_UI_Hover", 0.05f, 1, 0.5f);
            yield return Ui("SFX_UI_PauseOpen", 0.1f, 1);
            yield return Ui("SFX_UI_PauseClose", 0.1f, 1);
            yield return Ui("SFX_UI_Confirm", 0.1f, 1);
            yield return Ui("SFX_UI_Unlock", 0.5f, 1);
        }

        /// <summary>소리 목록 키 전체 (자동 연결 메뉴가 빈 칸을 셀 때도 씀)</summary>
        public static IEnumerable<string> DefaultKeys()
        {
            foreach (var d in Defaults()) yield return d.key;
        }

        static SoundLibrary EnsureLibrary(Func<string, AudioMixerGroup> group)
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            var existingKeys = new HashSet<string>();
            foreach (var e in lib.Entries) if (e != null) existingKeys.Add(e.key);
            foreach (var d in Defaults())
            {
                var entry = lib.EditorEnsure(d.key);
                if (existingKeys.Contains(d.key))
                {
                    if (entry.group == null) entry.group = group(d.group); // 비어 있는 그룹만 채움
                    continue;
                }
                entry.volume = d.volume;
                entry.pitchRange = new Vector2(d.pitchMin, d.pitchMax);
                entry.group = group(d.group);
                entry.minInterval = d.minInterval;
                entry.maxConcurrent = d.max;
                entry.playWhilePaused = d.ui;
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        static PhaseMusicMap EnsureMusicMap()
        {
            var map = AssetDatabase.LoadAssetAtPath<PhaseMusicMap>(MusicMapPath);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<PhaseMusicMap>();
                AssetDatabase.CreateAsset(map, MusicMapPath);
            }
            map.EditorEnsure(GamePhase.LemonMarking, "BGM_Forest_Marking", "", true);
            map.EditorEnsure(GamePhase.MarkingComplete, "BGM_Forest_Marking", "", true);
            map.EditorEnsure(GamePhase.SwordHunt, "BGM_Forest_Hunt", "", true);
            map.EditorEnsure(GamePhase.Shop, "BGM_Forest_Hunt", "", true);
            map.EditorEnsure(GamePhase.Encounter, "BGM_Duel", "", false);
            map.EditorEnsure(GamePhase.Duel, "BGM_Duel", "", false);
            map.EditorEnsure(GamePhase.StageClear, "", "Jingle_StageClear", false);
            map.EditorEnsure(GamePhase.GameOver, "", "Jingle_GameOver", false);
            map.EditorEnsure(GamePhase.Ending, "BGM_Ending", "", false);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
            return map;
        }

        static void FillVolumeChannels(VolumeSettings volume)
        {
            var so = new SerializedObject(volume);
            var list = so.FindProperty("channels");
            void Add(string label, string key, float def, params string[] parameters)
            {
                list.arraySize++;
                var c = list.GetArrayElementAtIndex(list.arraySize - 1);
                c.FindPropertyRelative("label").stringValue = label;
                c.FindPropertyRelative("prefsKey").stringValue = key;
                c.FindPropertyRelative("defaultValue").floatValue = def;
                var ps = c.FindPropertyRelative("mixerParameters");
                ps.arraySize = parameters.Length;
                for (int i = 0; i < parameters.Length; i++) ps.GetArrayElementAtIndex(i).stringValue = parameters[i];
            }
            list.arraySize = 0;
            Add("전체", "Dramon.Volume.Master", 0.8f, "MasterVolume");
            Add("음악", "Dramon.Volume.Music", 0.7f, "BGMVolume");
            Add("효과음", "Dramon.Volume.Sfx", 0.8f, "SFXVolume", "UIVolume", "AmbientVolume");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─────────────────────────────────────────
        // 연결
        // ─────────────────────────────────────────
        static void WireBoard(BoardSoundHooks h, SfxPlayer sfx)
        {
            SetRefIfEmpty(h, "sfx", sfx);
            SetRefIfEmpty(h, "tileOpener", Find<TileOpener>());
            SetRefIfEmpty(h, "lemonMarker", Find<LemonMarker>());
            SetRefIfEmpty(h, "nestMarkCounter", Find<NestMarkCounter>());
            SetRefIfEmpty(h, "toolSwitcher", Find<ToolSwitcher>());
            SetRefIfEmpty(h, "nestHover", Find<SealedNestHoverDetector>());
            SetRefIfEmpty(h, "duelSession", Find<DuelSession>());
        }

        static void WireEncounter(EncounterSoundHooks h, SfxPlayer sfx)
        {
            SetRefIfEmpty(h, "sfx", sfx);
            SetRefIfEmpty(h, "flash", Find<ScreenFlashUI>());
            SetRefIfEmpty(h, "wipe", Find<ScreenWipeTransition>());
            SetRefIfEmpty(h, "nestWake", Find<NestWakeSpriteView>());
            SetRefIfEmpty(h, "duelSession", Find<DuelSession>());
        }

        static void WireBattle(BattleSoundHooks h, SfxPlayer sfx)
        {
            SetRefIfEmpty(h, "sfx", sfx);
            var turn = Find<PlayerTurn>();
            SetRefIfEmpty(h, "playerTurn", turn);
            SetRefIfEmpty(h, "drawPile", Find<DrawPile>());
            SetRefIfEmpty(h, "hand", Find<HandView>());
            SetRefIfEmpty(h, "hero", Find<HeroBattlerView>());
            SetRefIfEmpty(h, "playerStats", Find<PlayerBattleStats>());
            SetRefIfEmpty(h, "dragonStats", Find<DragonBattleStats>());
            SetRefIfEmpty(h, "dragonActions", Find<DragonActionExecutor>());
            SetRefIfEmpty(h, "duelSession", Find<DuelSession>());
            SetRefIfEmpty(h, "bossFight", Find<BossFight>());
            // 상태 효과: 플레이어 쪽·드래곤 쪽 (CardBattleController 연결을 그대로 따라감)
            var battle = Find<CardBattleController>();
            if (battle != null)
            {
                var so = new SerializedObject(battle);
                SetRefIfEmpty(h, "playerStatus", so.FindProperty("playerStatus")?.objectReferenceValue);
                SetRefIfEmpty(h, "dragonStatus", so.FindProperty("dragonStatus")?.objectReferenceValue);
            }
        }

        static void RouteExistingSource(Component owner, string property, AudioMixerGroup group)
        {
            var source = new SerializedObject(owner).FindProperty(property)?.objectReferenceValue as AudioSource;
            if (source == null)
            {
                source = owner.GetComponent<AudioSource>();
                if (source == null) source = SetupSource(Undo.AddComponent<AudioSource>(owner.gameObject), group, false);
                SetRefIfEmpty(owner, property, source);
            }
            if (source.outputAudioMixerGroup == null && group != null)
            {
                Undo.RecordObject(source, "소리 그룹");
                source.outputAudioMixerGroup = group;
            }
        }

        // ─────────────────────────────────────────
        // 일시정지 메뉴 볼륨 슬라이더
        // ─────────────────────────────────────────
        static void AddVolumeSliders(Transform hud, VolumeSettings volume)
        {
            var window = hud.Find("PauseMenu/Panel/Window") as RectTransform;
            if (window == null)
            {
                Debug.LogWarning("[Dramon] 일시정지 메뉴가 없어서 볼륨 슬라이더를 못 넣었어요. 'ESC 일시정지 메뉴' 설치 후 다시 실행해 주세요.");
                return;
            }
            if (window.Find("Volume") != null) return; // 이미 있음

            window.sizeDelta = new Vector2(Mathf.Max(window.sizeDelta.x, 220f), Mathf.Max(window.sizeDelta.y, 250f));
            var top = new Vector2(0.5f, 1f);
            var root = NewUI("Volume", window);
            SetAnchored((RectTransform)root.transform, top, top, new Vector2(0, -144), new Vector2(200, 96));
            NewText("Title", root.transform, top, top, new Vector2(0, 0), new Vector2(200, 18), TextAnchor.MiddleCenter, 12, "소리");

            string[] labels = { "전체", "음악", "효과음" };
            string[] names = { "Master", "Music", "Sfx" };
            for (int i = 0; i < 3; i++)
            {
                var row = NewUI("Row_" + names[i], root.transform);
                SetAnchored((RectTransform)row.transform, top, top, new Vector2(0, -22 - i * 24), new Vector2(196, 22));
                var left = new Vector2(0f, 0.5f);
                var label = NewText("Label", row.transform, left, left, new Vector2(4, 0), new Vector2(52, 20), TextAnchor.MiddleLeft, 12, labels[i]);
                var slider = NewSlider("TEMP_VolumeSlider_" + names[i], row.transform);
                var ui = row.AddComponent<VolumeSliderUI>();
                SetRef(ui, "settings", volume);
                var so = new SerializedObject(ui);
                so.FindProperty("channel").intValue = i;
                so.ApplyModifiedPropertiesWithoutUndo();
                SetRef(ui, "slider", slider);
                SetRef(ui, "label", label);
            }
        }

        /// <summary>단색 임시 슬라이더 (그림 에셋이 생기면 TEMP_ 이미지만 바꾸면 됨)</summary>
        static Slider NewSlider(string name, Transform parent)
        {
            var go = NewUI(name, parent);
            var right = new Vector2(1f, 0.5f);
            SetAnchored((RectTransform)go.transform, right, right, new Vector2(-6, 0), new Vector2(128, 12));
            var bg = NewUI("TEMP_Background", go.transform);
            StretchRT((RectTransform)bg.transform);
            bg.AddComponent<Image>().color = new Color(0.32f, 0.2f, 0.1f, 1f);

            var fillArea = NewUI("Fill Area", go.transform);
            var fa = (RectTransform)fillArea.transform;
            fa.anchorMin = new Vector2(0, 0.2f); fa.anchorMax = new Vector2(1, 0.8f);
            fa.offsetMin = new Vector2(2, 0); fa.offsetMax = new Vector2(-6, 0);
            var fill = NewUI("TEMP_Fill", fillArea.transform);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.98f, 0.84f, 0.22f, 1f);
            var fr = (RectTransform)fill.transform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1); fr.sizeDelta = new Vector2(4, 0);

            var handleArea = NewUI("Handle Slide Area", go.transform);
            var ha = (RectTransform)handleArea.transform;
            ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one;
            ha.offsetMin = new Vector2(4, 0); ha.offsetMax = new Vector2(-4, 0);
            var handle = NewUI("TEMP_Handle", handleArea.transform);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(1f, 0.96f, 0.82f, 1f);
            var hr = (RectTransform)handle.transform;
            hr.anchorMin = Vector2.zero; hr.anchorMax = new Vector2(0, 1); hr.sizeDelta = new Vector2(8, 4);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fr;
            slider.handleRect = hr;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        // ─────────────────────────────────────────
        // 도우미
        // ─────────────────────────────────────────
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        static AudioSource NewSource(GameObject parent, string name, AudioMixerGroup group, bool loop)
        {
            var go = NewChild(parent, name);
            return SetupSource(go.AddComponent<AudioSource>(), group, loop);
        }

        static AudioSource ExistingOrNewSource(GameObject parent, string name, AudioMixerGroup group, bool loop)
        {
            var t = parent.transform.Find(name);
            if (t != null && t.TryGetComponent<AudioSource>(out var s)) return s;
            return NewSource(parent, name, group, loop);
        }

        static AudioSource SetupSource(AudioSource s, AudioMixerGroup group, bool loop)
        {
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = group;
            return s;
        }

        static void StretchRT(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static bool ListEmpty(Object target, string property)
        {
            var p = new SerializedObject(target).FindProperty(property);
            return p == null || p.arraySize == 0;
        }

        static void SetRefIfEmpty(Object target, string property, Object value)
        {
            if (target == null || value == null) return;
            var so = new SerializedObject(target);
            var prop = so.FindProperty(property);
            if (prop == null) { Debug.LogError($"[Dramon] {target.GetType().Name}에 '{property}' 항목이 없어요."); return; }
            if (prop.objectReferenceValue != null) return;
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddToList(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var list = so.FindProperty(property);
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
