using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v4 4단계: 화면 겹침 정리를 지금 열린 Forest Scene에 저장한다 (실행 중 스크립트로 옮기지 않음).
    /// - 보스 빛 테두리: 드래곤 뒤 붉은 기운(TEMP_BossAura)이 날개·다리 사이로 비쳐 그림이 깨져 보이던 것을
    ///   드래곤 모양을 따라 빛나는 테두리(Dragon/Motion/BossGlow)로 바꿈
    /// - 결투 화면: 메시지 창 폭, 드래곤 방어를 체력 바 아래 상태 줄로, 보스 이름 띠 순서, 로그 창 펼친 높이,
    ///   플레이어 체력 창 높이·폭, 플레이어 상태 줄 자리
    /// - 숲: 재료 칸 자리, 큰 숲(24×16)일 때 카메라 여백
    /// - 창: 엔딩 그림이 위 막대를 가리지 않게
    /// 값은 처음 설치했을 때 값 그대로일 때만 바꾸고, 사용자가 Scene에서 바꾼 값은 그대로 둔다.
    /// </summary>
    public static class LayoutFixV4Installer
    {
        const string SilhouetteShaderPath = DramonAssetBuilder.Root + "/Shaders/UISilhouette.shader";
        const string SilhouetteMaterialPath = DramonAssetBuilder.Root + "/Shaders/UISilhouette.mat";

        // 빛 테두리: 안쪽(밝은 주황) 1.5칸, 바깥쪽(붉은빛) 3칸 떨어진 8방향 조각
        const float InnerDistance = 1.5f;
        const float OuterDistance = 3f;
        static readonly Color InnerColor = new Color(1f, 0.6f, 0.2f, 1f);
        static readonly Color OuterColor = new Color(0.95f, 0.2f, 0.05f, 0.5f);

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v4 화면 겹침 정리 (현재 Scene)")]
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
                Debug.Log("[Dramon] v4 화면 겹침 정리 완료: " + scene.path + "\n" + string.Join("\n", report));
            }
        }

        public static bool Install()
        {
            report.Clear();
            var ui = GameObject.Find("UI");
            var hud = ui != null ? ui.transform.Find("HUD Canvas") : null;
            var duel = hud != null ? hud.Find("DuelScreen/Panel") : null;
            if (hud == null || duel == null)
            {
                EditorUtility.DisplayDialog("Dramon", "Forest Scene이 열려 있어야 하고 결투 화면(DuelScreen)이 있어야 해요.", "확인");
                return false;
            }

            InstallBossGlow(duel);
            FixDuelLayout(duel);
            FixForest(hud);
            FixWindows(hud);
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 정리됐거나 Scene에서 직접 바꾼 값)");
            return true;
        }

        // ── 보스 빛 테두리 ───────────────────────
        static void InstallBossGlow(Transform duel)
        {
            var dragon = duel.Find("DragonSide/Dragon");
            var motion = dragon != null ? dragon.Find("Motion") : null;
            var spriteT = motion != null ? motion.Find("Sprite") : null;
            var sprite = spriteT != null ? spriteT.GetComponent<Image>() : null;
            if (sprite == null) { report.Add("- 보스 빛 테두리: Dragon/Motion/Sprite를 못 찾아서 건너뜀"); return; }

            BossAuraView view;
            var existing = motion.Find("BossGlow");
            if (existing != null) view = existing.GetComponent<BossAuraView>();
            else view = BuildGlow(motion, sprite);

            // 보스전이 쓰는 기운을 새 빛 테두리로 (예전 붉은 기운을 가리키고 있을 때만)
            var boss = Object.FindAnyObjectByType<BossFight>(FindObjectsInactive.Include);
            var oldAura = dragon.Find("TEMP_BossAura");
            var oldView = oldAura != null ? oldAura.GetComponent<BossAuraView>() : null;
            if (boss != null && view != null)
            {
                var so = new SerializedObject(boss);
                var prop = so.FindProperty("aura");
                if (prop != null && (prop.objectReferenceValue == null || (oldView != null && prop.objectReferenceValue == oldView)))
                {
                    prop.objectReferenceValue = view;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.Add("- BossFight의 Aura: TEMP_BossAura → Dragon/Motion/BossGlow");
                    if (oldAura != null && oldAura.gameObject.activeSelf)
                    {
                        oldAura.gameObject.SetActive(false);
                        report.Add("- TEMP_BossAura 끔 (지우지 않음, 그림 FX_BossAura도 그대로)");
                    }
                }
            }
        }

        static BossAuraView BuildGlow(Transform motion, Image sprite)
        {
            var mat = EnsureSilhouetteMaterial();
            var root = NewUI("BossGlow", motion);
            root.transform.SetSiblingIndex(sprite.transform.GetSiblingIndex()); // 드래곤 그림 바로 뒤
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = ((RectTransform)motion).pivot;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var layers = new List<Image>();
            AddRing(root.transform, "Outer", OuterDistance, OuterColor, sprite, mat, layers);
            AddRing(root.transform, "Inner", InnerDistance, InnerColor, sprite, mat, layers);

            var outline = root.AddComponent<BossGlowOutline>();
            var so = new SerializedObject(outline);
            so.FindProperty("source").objectReferenceValue = sprite;
            var arr = so.FindProperty("layers");
            arr.arraySize = layers.Count;
            for (int i = 0; i < layers.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = layers[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var view = root.AddComponent<BossAuraView>();
            var vso = new SerializedObject(view);
            vso.FindProperty("image").objectReferenceValue = null;
            vso.FindProperty("group").objectReferenceValue = group;
            vso.FindProperty("color").colorValue = Color.white;
            vso.FindProperty("minAlpha").floatValue = 0.55f;
            vso.FindProperty("maxAlpha").floatValue = 1f;
            vso.FindProperty("period").floatValue = 1.6f;
            vso.FindProperty("enragedMinAlpha").floatValue = 0.85f;
            vso.FindProperty("enragedMaxAlpha").floatValue = 1f;
            vso.FindProperty("enragedPeriod").floatValue = 0.7f;
            vso.FindProperty("enragedScale").floatValue = 1f; // 테두리는 드래곤과 같은 크기여야 해서 키우지 않음
            vso.FindProperty("tempAssetNote").stringValue = "";
            vso.ApplyModifiedPropertiesWithoutUndo();

            report.Add("- 추가: DuelScreen/Panel/DragonSide/Dragon/Motion/BossGlow (Outer_0~7, Inner_0~7)");
            return view;
        }

        static void AddRing(Transform parent, string prefix, float distance, Color color, Image sprite, Material mat, List<Image> layers)
        {
            var src = sprite.rectTransform;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                offset = new Vector2(Mathf.Round(offset.x * 100f) / 100f, Mathf.Round(offset.y * 100f) / 100f);
                var go = NewUI(prefix + "_" + i, parent);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax;
                rt.pivot = src.pivot; rt.sizeDelta = src.sizeDelta;
                rt.anchoredPosition = src.anchoredPosition + offset;
                var img = go.AddComponent<Image>();
                img.material = mat;
                img.color = color;
                img.raycastTarget = false;
                img.preserveAspect = sprite.preserveAspect;
                img.enabled = false; // 그림은 실행 중 드래곤 그림을 따라 채워짐
                layers.Add(img);
            }
        }

        static Material EnsureSilhouetteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SilhouetteMaterialPath);
            if (mat != null) return mat;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(SilhouetteShaderPath);
            if (shader == null) { Debug.LogError("[Dramon] " + SilhouetteShaderPath + "이 없어요."); return null; }
            mat = new Material(shader) { name = "UISilhouette" };
            AssetDatabase.CreateAsset(mat, SilhouetteMaterialPath);
            AssetDatabase.SaveAssets();
            report.Add("- 추가: " + SilhouetteMaterialPath);
            return mat;
        }

        // ── 결투 화면 ───────────────────────────
        static void FixDuelLayout(Transform duel)
        {
            // 메시지 창: 16:10에서 드래곤 체력 창과 겹치지 않게 폭만 줄임 (위치·가운데 그대로)
            var msg = duel.Find("MessageWindow") as RectTransform;
            SizeIf(msg, new Vector2(300, 32), new Vector2(276, 32), "메시지 창 크기");
            var msgText = msg != null ? msg.Find("MessageText") : null;
            SizeIf(msgText as RectTransform, new Vector2(284, 22), new Vector2(260, 22), "메시지 글자(MessageText) 크기");
            var text = msgText != null ? msgText.GetComponent<Text>() : null;
            if (text != null && !text.resizeTextForBestFit && text.fontSize == 12)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 8;
                text.resizeTextMaxSize = 12;
                EditorUtility.SetDirty(text);
                report.Add("- MessageText: Best Fit 켬 (8~12) — 긴 문구는 글자를 줄여서 창 안에");
            }

            // 드래곤 방어: 체력 창 오른쪽 따로 있던 아이콘(메시지 창과 겹침) → 체력 바 아래 상태 줄 맨 앞에 산미처럼
            MoveBlockIntoStatusRow(duel);
            MovePlayerBlockIntoStatusRow(duel);

            // 보스 이름 띠: 떠오르는 숫자(Battle/FloatingNumbers)를 가리지 않게 Battle 앞으로
            var band = duel.Find("BossNameBand");
            var battle = duel.Find("Battle");
            if (band != null && battle != null && band.GetSiblingIndex() > battle.GetSiblingIndex())
            {
                band.SetSiblingIndex(battle.GetSiblingIndex());
                report.Add("- BossNameBand 순서: Battle 뒤 → Battle 앞 (떠오르는 숫자가 띠 위에 보임)");
            }

            // 로그 창: 펼쳤을 때 검사 그림·손패까지 내려오지 않게
            SizeIf(duel.Find("Battle/BattleLogPanel") as RectTransform, new Vector2(250, 170), new Vector2(250, 100), "로그 창(BattleLogPanel) 크기");

            // 플레이어 체력 창: 16:10에서 손패 오른쪽 카드 모서리와 겹치지 않게 조금 위로 + 폭 160 → 120
            var phw = duel.Find("PlayerHealthWindow") as RectTransform;
            MoveIf(phw, new Vector2(-16, 76), new Vector2(-16, 84), "플레이어 체력 창 위치");
            SizeIf(phw, new Vector2(160, 40), new Vector2(120, 40), "플레이어 체력 창 크기");
            if (phw != null)
            {
                SizeIf(phw.Find("BarBack") as RectTransform, new Vector2(140, 10), new Vector2(100, 10), "플레이어 체력 막대(BarBack) 크기");
                SizeIf(phw.Find("Title") as RectTransform, new Vector2(60, 14), new Vector2(40, 14), "플레이어 이름(Title) 크기");
                SizeIf(phw.Find("HealthText") as RectTransform, new Vector2(80, 14), new Vector2(60, 14), "플레이어 체력 숫자(HealthText) 크기");
            }
            // "포켓몬 구도 적용" 메뉴를 다시 눌러도 같은 자리·크기로 오게 설정값도 같이
            var layoutSettings = AssetDatabase.LoadAssetAtPath<DuelLayoutSettings>(DuelLayoutApplier.SettingsPath);
            if (layoutSettings != null)
            {
                var lso = new SerializedObject(layoutSettings);
                bool changed = false;
                var pos = lso.FindProperty("playerHealthPosition");
                if (pos != null && Approximately(pos.vector2Value, new Vector2(-16, 76)))
                {
                    pos.vector2Value = new Vector2(-16, 84);
                    changed = true;
                    report.Add("- Settings/DuelLayoutSettings Player Health Position: (-16, 76) → (-16, 84)");
                }
                var size = lso.FindProperty("playerHealthSize");
                if (size != null && Approximately(size.vector2Value, new Vector2(160, 40)))
                {
                    size.vector2Value = new Vector2(120, 40);
                    changed = true;
                    report.Add("- Settings/DuelLayoutSettings Player Health Size: 160×40 → 120×40");
                }
                if (changed)
                {
                    lso.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                }
            }

            // 플레이어 상태 줄: 턴 종료 버튼 왼쪽에서 끝나도록 창 오른쪽 기준으로 (오른쪽 정렬, 왼쪽으로 늘어남)
            var status = phw != null ? phw.Find("PlayerStatus") as RectTransform : null;
            if (status != null && status.anchorMin == new Vector2(0, 1) && status.anchorMax == new Vector2(0, 1)
                && (Approximately(status.anchoredPosition, new Vector2(0, 3)) || Approximately(status.anchoredPosition, new Vector2(-164, 3))))
            {
                status.anchorMin = status.anchorMax = new Vector2(1, 1);
                status.pivot = new Vector2(1, 0);
                status.anchoredPosition = new Vector2(-80, 2);
                status.sizeDelta = new Vector2(244, 18);
                EditorUtility.SetDirty(status);
                var layout = status.GetComponent<HorizontalLayoutGroup>();
                if (layout != null && layout.childAlignment == TextAnchor.MiddleLeft)
                {
                    layout.childAlignment = TextAnchor.MiddleRight;
                    EditorUtility.SetDirty(layout);
                }
                report.Add("- 플레이어 상태 줄(PlayerStatus): 창 오른쪽 기준 Pos (-80, 2), 244×18, 오른쪽 정렬 → 턴 종료 버튼 왼쪽에서 끝남");
            }
            MoveIf(status, new Vector2(-80, 0), new Vector2(-80, 2), "플레이어 상태 줄(PlayerStatus) 위치 (아이콘 숫자가 체력 창에 닿지 않게)");

            // 에너지: 손패가 많을 때 맨 왼쪽 카드(마우스 올렸을 때 포함)가 가리지 않게 뽑을 더미 바로 위로
            var energy = duel.Find("Battle/Energy") as RectTransform;
            if (energy != null && energy.anchorMin == new Vector2(0.5f, 0f) && energy.anchorMax == new Vector2(0.5f, 0f)
                && Approximately(energy.anchoredPosition, new Vector2(-218, 26)))
            {
                energy.anchorMin = energy.anchorMax = new Vector2(0f, 0f);
                energy.pivot = new Vector2(0.5f, 0f);
                energy.anchoredPosition = new Vector2(26, 60);
                EditorUtility.SetDirty(energy);
                report.Add("- 에너지(Battle/Energy): 가운데 기준 (-218, 26) → 왼쪽 아래 기준 (26, 60), 뽑을 더미 바로 위");
            }

            // 턴 종료: 16:10에서 마우스 올린 맨 오른쪽 카드가 가리지 않게 폭 76 → 56, 오른쪽 여백 16 → 10
            var endTurn = duel.Find("Battle/EndTurnButton") as RectTransform;
            SizeIf(endTurn, new Vector2(76, 26), new Vector2(56, 26), "턴 종료 버튼 크기");
            MoveIf(endTurn, new Vector2(-16, 124), new Vector2(-10, 124), "턴 종료 버튼 위치");
        }

        static void MoveBlockIntoStatusRow(Transform duel)
        {
            var healthWindow = duel.Find("HealthWindow");
            var blockUI = healthWindow != null ? healthWindow.GetComponent<DragonBlockUI>() : null;
            var statusT = healthWindow != null ? healthWindow.Find("DragonStatus") : null;
            var row = statusT != null ? statusT.GetComponent<StatusIconsUI>() : null;
            var block = healthWindow != null ? healthWindow.Find("Block") as RectTransform : null;
            if (blockUI == null || row == null) return;

            var so = new SerializedObject(row);
            var dragonBlock = so.FindProperty("dragonBlock");
            if (dragonBlock == null || dragonBlock.objectReferenceValue != null) return; // 이미 연결됨 (사용자가 바꾼 연결은 그대로)
            var stats = new SerializedObject(blockUI).FindProperty("stats").objectReferenceValue;
            if (stats == null) return;
            dragonBlock.objectReferenceValue = stats;
            var icon = so.FindProperty("blockIcon");
            var blockImage = block != null ? block.GetComponent<Image>() : null;
            if (icon.objectReferenceValue == null && blockImage != null) icon.objectReferenceValue = blockImage.sprite;
            var def = so.FindProperty("blockDefinition");
            if (def.objectReferenceValue == null)
                def.objectReferenceValue = AssetDatabase.LoadAssetAtPath<StatusDefinition>(DramonAssetBuilder.SettingsFolder + "/Battle/Tooltips/Status_DragonBlock.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- 드래곤 상태 줄(HealthWindow/DragonStatus): Dragon Block·Block Icon·Block Definition 연결 → 방어가 산미처럼 체력 바 아래 줄 맨 앞에");

            // 예전 방어 표시는 끔 (지우지 않음): DragonBlockUI를 끄면 Block을 다시 켜지 않아요
            blockUI.enabled = false;
            EditorUtility.SetDirty(blockUI);
            if (block != null)
            {
                if (Approximately(block.anchoredPosition, new Vector2(-92, -46))) block.anchoredPosition = new Vector2(4, 0); // 이번 정리 중에 옮겼던 자리 되돌림
                block.gameObject.SetActive(false);
                EditorUtility.SetDirty(block);
            }
            report.Add("- 예전 드래곤 방어 표시 끔: HealthWindow의 DragonBlockUI 체크 해제, HealthWindow/Block 끔 (지우지 않음)");
        }

        static void MovePlayerBlockIntoStatusRow(Transform duel)
        {
            var phw = duel.Find("PlayerHealthWindow");
            var healthUI = phw != null ? phw.GetComponent<PlayerHealthUI>() : null;
            var statusT = phw != null ? phw.Find("PlayerStatus") : null;
            var row = statusT != null ? statusT.GetComponent<StatusIconsUI>() : null;
            var block = phw != null ? phw.Find("Block") as RectTransform : null;
            if (healthUI == null || row == null) return;

            var so = new SerializedObject(row);
            var playerBlock = so.FindProperty("playerBlock");
            if (playerBlock == null || playerBlock.objectReferenceValue != null) return; // 이미 연결됨
            var hso = new SerializedObject(healthUI);
            var stats = hso.FindProperty("stats").objectReferenceValue;
            if (stats == null) return;
            playerBlock.objectReferenceValue = stats;
            var icon = so.FindProperty("blockIcon");
            var blockImage = block != null ? block.GetComponent<Image>() : null;
            if (icon.objectReferenceValue == null && blockImage != null) icon.objectReferenceValue = blockImage.sprite;
            var def = so.FindProperty("blockDefinition");
            if (def.objectReferenceValue == null)
                def.objectReferenceValue = AssetDatabase.LoadAssetAtPath<StatusDefinition>(DramonAssetBuilder.SettingsFolder + "/Battle/Tooltips/Status_PlayerBlock.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            report.Add("- 플레이어 상태 줄(PlayerHealthWindow/PlayerStatus): Player Block·Block Icon·Block Definition 연결 → 방어가 상태 아이콘처럼 줄 맨 앞에");

            // 예전 방어 배지는 끔 (지우지 않음): 체력 창이 다시 켜지 않게 연결만 비움 (예전 Block을 가리킬 때만)
            var root = hso.FindProperty("blockRoot");
            var label = hso.FindProperty("blockLabel");
            if (block != null && root.objectReferenceValue == block.gameObject)
            {
                root.objectReferenceValue = null;
                var labelObj = label.objectReferenceValue as Component;
                if (labelObj != null && labelObj.transform.IsChildOf(block)) label.objectReferenceValue = null;
                hso.ApplyModifiedPropertiesWithoutUndo();
                if (Approximately(block.anchoredPosition, new Vector2(-16, 0))) block.anchoredPosition = new Vector2(-4, 0); // 이번 정리 중에 옮겼던 자리 되돌림
                block.gameObject.SetActive(false);
                EditorUtility.SetDirty(block);
                report.Add("- 예전 플레이어 방어 배지 끔: PlayerHealthUI의 Block Root·Block Label 비움, PlayerHealthWindow/Block 끔 (지우지 않음)");
            }
        }

        // ── 숲 ────────────────────────────────
        static void FixForest(Transform hud)
        {
            // 재료 칸: 16:10에서 단계 이름 칸과 겹치지 않게
            MoveIf(hud.Find("TopBar/MaterialPanel") as RectTransform, new Vector2(-160, 0), new Vector2(-152, 0), "재료 칸(TopBar/MaterialPanel) 위치");

            // 큰 숲: 왼쪽 위 스테이지 표시와 겹치지 않게 양옆 여백을 넓히고, 칸이 조금 더 작아질 수 있게
            var fitter = Object.FindAnyObjectByType<ForestCameraFitter>(FindObjectsInactive.Include);
            if (fitter != null)
            {
                var so = new SerializedObject(fitter);
                IntIf(so, "sideReserved", 8, 112, "ForestCameraFitter Side Reserved");
                IntIf(so, "minTilePixels", 20, 16, "ForestCameraFitter Min Tile Pixels");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ── 창 ────────────────────────────────
        static void FixWindows(Transform hud)
        {
            // 엔딩: 창 위에 붙은 그림이 숲 위 막대(TopBar)를 가리지 않게 창을 28 아래로
            MoveIf(hud.Find("Ending/Panel/Window") as RectTransform, new Vector2(0, 0), new Vector2(0, -28), "엔딩 창(Ending/Panel/Window) 위치");
        }

        // ── 도우미 ──────────────────────────────
        static void MoveIf(RectTransform rt, Vector2 from, Vector2 to, string label)
        {
            if (rt == null || !Approximately(rt.anchoredPosition, from)) return;
            rt.anchoredPosition = to;
            MarkChanged(rt);
            report.Add($"- {label}: ({from.x}, {from.y}) → ({to.x}, {to.y})");
        }

        static void SizeIf(RectTransform rt, Vector2 from, Vector2 to, string label)
        {
            if (rt == null || !Approximately(rt.sizeDelta, from)) return;
            rt.sizeDelta = to;
            MarkChanged(rt);
            report.Add($"- {label}: {from.x}×{from.y} → {to.x}×{to.y}");
        }

        static void IntIf(SerializedObject so, string property, int from, int to, string label)
        {
            var p = so.FindProperty(property);
            if (p == null || p.intValue != from) return;
            p.intValue = to;
            report.Add($"- {label}: {from} → {to}");
        }

        static void MarkChanged(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o); // 턴 종료 버튼처럼 Prefab에서 온 것
        }

        static bool Approximately(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 0.01f;
    }
}
