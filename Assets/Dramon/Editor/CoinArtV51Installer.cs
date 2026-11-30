using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5.1 2단계: 완성 카드 이미지가 없는 카드(동전)의 그림 칸 고치기 (Prefab만, Scene은 바꾸지 않음).
    /// 원인: 카드 틀 그림의 그림 창이 투명하게 뚫려 있고, 동전 그림(Shop_GoldCoin)은 배경이 투명해서 그 사이로 카드 뒤 화면이 비침.
    /// 고침: 틀 → 단색 배경(어두운 청록) → 그림 → 틀(한 번 더, 그림 창 밖을 가림) 순서로 그림.
    /// - Prefabs/UI/Battle/CardView (손패): Art 앞에 ArtBackground, 뒤에 FrameOverlay
    /// - Prefabs/UI/Shop/ShopCardRow (카드 구매·카드 강화·덱/카드 제거 탭): CardArt 앞에 CardArtBackground, 뒤에 CardFrameOverlay
    /// - Card_Coin의 임시 에셋 메모에 정식 완성 카드(Art/Battle/Cards/Composed/Card_Coin.png, 260×408, 특수 틀) 적기
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 연결·값은 덮어쓰지 않는다.
    /// </summary>
    public static class CoinArtV51Installer
    {
        const string CardViewPath = DramonAssetBuilder.PrefabFolder + "/UI/Battle/CardView.prefab";
        const string CardRowPath = DramonAssetBuilder.PrefabFolder + "/UI/Shop/ShopCardRow.prefab";
        const string CoinPath = DramonAssetBuilder.SettingsFolder + "/Cards/Card_Coin.asset";
        const string OldCoinNoteStart = "임시: 카드 그림 = 상점 골드 아이콘";
        const string CoinNote = "임시: 카드 그림 = 상점 골드 아이콘(Shop_GoldCoin, 배경 투명 → 그림 칸 뒤에 단색 배경을 깔아 보여 줌). " +
            "정식 완성 카드 필요: Art/Battle/Cards/Composed/Card_Coin.png (260×408, 특수 틀) → 만들면 Composed Image에 넣기";

        // 카드(260×408) 안 그림 창: 틀 4종의 투명한 창이 x 45.6~214, y 46~196 → 넉넉히 덮고 바깥은 위에 그리는 틀이 가림
        const float BgLeft = 44f, BgTop = 44f, BgRight = 216f, BgBottom = 198f;
        static readonly Color BgColor = new Color32(22, 60, 62, 255); // 다른 카드 그림 가장자리 평균 (어두운 청록)

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5.1 2단계 (동전 카드 그림)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            HandCard();
            ShopRow();
            CoinNoteUpdate();
            AssetDatabase.SaveAssets();
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5.1 2단계 (동전 카드 그림) 설치 완료\n" + string.Join("\n", report));
        }

        // ── 손패 카드 ─────────────────────────
        static void HandCard()
        {
            var root = PrefabUtility.LoadPrefabContents(CardViewPath);
            try
            {
                var view = root.GetComponent<CardView>();
                if (view == null) return;
                var so = new SerializedObject(view);
                var frame = so.FindProperty("frame").objectReferenceValue as Image;
                var art = so.FindProperty("art").objectReferenceValue as Image;
                if (frame == null || art == null) { report.Add("- CardView의 Frame·Art 연결이 비어 있어 건너뜀"); return; }
                var parts = new List<string>();

                var bgProp = so.FindProperty("artBackground");
                if (bgProp.objectReferenceValue == null)
                {
                    var bg = art.transform.parent.Find("ArtBackground")?.GetComponent<Image>();
                    if (bg == null)
                    {
                        var go = NewUI("ArtBackground", art.transform.parent);
                        go.transform.SetSiblingIndex(art.transform.GetSiblingIndex());
                        SetAnchored((RectTransform)go.transform, new Vector2(0, 1), new Vector2(0, 1),
                            new Vector2(BgLeft, -BgTop), new Vector2(BgRight - BgLeft, BgBottom - BgTop));
                        bg = go.AddComponent<Image>();
                        bg.color = BgColor;
                        bg.raycastTarget = false;
                        parts.Add("ArtBackground 만듦 (Art 뒤, 어두운 청록 #163C3E)");
                    }
                    bgProp.objectReferenceValue = bg;
                }

                var ovProp = so.FindProperty("frameOverlay");
                if (ovProp.objectReferenceValue == null)
                {
                    var ov = art.transform.parent.Find("FrameOverlay")?.GetComponent<Image>();
                    if (ov == null)
                    {
                        ov = Overlay("FrameOverlay", art.transform.parent, frame);
                        ov.transform.SetSiblingIndex(art.transform.GetSiblingIndex() + 1);
                        parts.Add("FrameOverlay 만듦 (Art 위, 틀을 한 번 더 그려 그림 창 밖을 가림)");
                    }
                    ovProp.objectReferenceValue = ov;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (parts.Count == 0) return;
                PrefabUtility.SaveAsPrefabAsset(root, CardViewPath);
                report.Add("- Prefabs/UI/Battle/CardView (손패): " + string.Join(", ", parts));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── 상점 카드 줄 ─────────────────────
        static void ShopRow()
        {
            var root = PrefabUtility.LoadPrefabContents(CardRowPath);
            try
            {
                var row = root.GetComponent<ShopCardRow>();
                if (row == null) return;
                var so = new SerializedObject(row);
                var cardImage = so.FindProperty("cardImage").objectReferenceValue as Image;
                var cardArt = so.FindProperty("cardArt").objectReferenceValue as Image;
                if (cardImage == null || cardArt == null) { report.Add("- ShopCardRow의 Card Image·Card Art 연결이 비어 있어 건너뜀 (v5 4단계 설치 먼저)"); return; }
                var parts = new List<string>();

                var bgProp = so.FindProperty("cardArtBackground");
                if (bgProp.objectReferenceValue == null)
                {
                    var bg = cardImage.transform.Find("CardArtBackground")?.GetComponent<Image>();
                    if (bg == null)
                    {
                        var go = NewUI("CardArtBackground", cardImage.transform);
                        go.transform.SetSiblingIndex(cardArt.transform.GetSiblingIndex());
                        var rt = (RectTransform)go.transform;
                        rt.anchorMin = new Vector2(BgLeft / 260f, 1f - BgBottom / 408f);
                        rt.anchorMax = new Vector2(BgRight / 260f, 1f - BgTop / 408f);
                        rt.offsetMin = rt.offsetMax = Vector2.zero;
                        bg = go.AddComponent<Image>();
                        bg.color = BgColor;
                        bg.raycastTarget = false;
                        bg.enabled = false;
                        parts.Add("CardImage/CardArtBackground 만듦 (CardArt 뒤, 어두운 청록)");
                    }
                    bgProp.objectReferenceValue = bg;
                }

                var ovProp = so.FindProperty("cardFrameOverlay");
                if (ovProp.objectReferenceValue == null)
                {
                    var ov = cardImage.transform.Find("CardFrameOverlay")?.GetComponent<Image>();
                    if (ov == null)
                    {
                        ov = Overlay("CardFrameOverlay", cardImage.transform, cardImage);
                        ov.transform.SetSiblingIndex(cardArt.transform.GetSiblingIndex() + 1);
                        parts.Add("CardImage/CardFrameOverlay 만듦 (CardArt 위)");
                    }
                    ovProp.objectReferenceValue = ov;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (parts.Count == 0) return;
                PrefabUtility.SaveAsPrefabAsset(root, CardRowPath);
                report.Add("- Prefabs/UI/Shop/ShopCardRow (카드 구매·카드 강화·덱 탭 공용, 카드 강화 줄 Variant도 함께): " + string.Join(", ", parts));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>틀 Image와 같은 설정으로 부모를 꽉 채우는 틀 덮개 (처음엔 꺼 둠, 완성 카드가 없을 때만 켜져요)</summary>
        static Image Overlay(string name, Transform parent, Image like)
        {
            var go = NewUI(name, parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.type = like.type;
            img.preserveAspect = like.preserveAspect;
            img.pixelsPerUnitMultiplier = like.pixelsPerUnitMultiplier;
            img.color = like.color;
            img.material = like.material;
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        static void CoinNoteUpdate()
        {
            var coin = AssetDatabase.LoadAssetAtPath<CardData>(CoinPath);
            if (coin == null) return;
            var so = new SerializedObject(coin);
            var note = so.FindProperty("tempAssetNote");
            if (note.stringValue == CoinNote || !note.stringValue.StartsWith(OldCoinNoteStart)) return;
            note.stringValue = CoinNote;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(coin);
            report.Add("- Card_Coin 임시 에셋 메모: 정식 완성 카드 Art/Battle/Cards/Composed/Card_Coin.png (260×408, 특수 틀) 필요");
        }
    }
}
