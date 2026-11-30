using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Dramon.EditorTools.DramonEditorUtil;

namespace Dramon.EditorTools
{
    /// <summary>
    /// v5 4단계: 새 카드 "동전" (에셋만, Scene은 바꾸지 않음).
    /// - Settings/Cards/Card_Coin: 특수, 코스트 0, 이번 턴 에너지 +1 (최대 에너지를 넘어도 됨), 소멸
    ///   강화: +1에서 "카드 1장 뽑기" 추가, 최대 강화 단계 1 (비늘 1 + 골드 30)
    ///   상점 60골드, 최대 2장. 그림은 임시 (상점 골드 아이콘, 완성 카드 이미지 없음 → 특수 틀 + 그림)
    /// - ShopCatalog 카드 구매 목록: 가격 순서 자리 (레몬즙 뿌리기 60 다음)
    /// - ShopCardRow Prefab (카드 구매·카드 강화·덱 탭): 완성 카드 이미지가 없는 카드는 손패처럼 틀 + 그림으로 (CardImage/CardArt)
    /// 이미 있으면 다시 만들지 않고, 사용자가 바꾼 값은 덮어쓰지 않는다.
    /// </summary>
    public static class CoinCardV5Installer
    {
        const string CardPath = DramonAssetBuilder.SettingsFolder + "/Cards/Card_Coin.asset";
        const string CatalogPath = DramonAssetBuilder.SettingsFolder + "/Shop/ShopCatalog.asset";
        const string ArtTemp = "Items/Shop/Shop_GoldCoin"; // 임시 카드 그림
        const string CardRowPath = DramonAssetBuilder.PrefabFolder + "/UI/Shop/ShopCardRow.prefab";
        const string CardViewPath = DramonAssetBuilder.PrefabFolder + "/UI/Battle/CardView.prefab";
        static readonly string[] FrameFields = { "attackFrame", "defenseFrame", "specialFrame", "powerFrame" };
        // 카드 틀(260×408) 안 그림 창 (Art/Battle/Cards/CardFrame_Layout.json의 artWindow 48, 47, 212, 195)
        static readonly Vector2 ArtAnchorMin = new Vector2(48f / 260f, 1f - 195f / 408f);
        static readonly Vector2 ArtAnchorMax = new Vector2(212f / 260f, 1f - 47f / 408f);

        const string Description = "이번 턴\n에너지 +{0}\n{?1}카드 {1}장 뽑기\n소멸";
        const string TempNote = "임시: 카드 그림 = 상점 골드 아이콘(Shop_GoldCoin). 완성 카드 이미지(Composed Image)가 없어 특수 틀(CardFrame_Special) + 그림으로 보여요. 완성 카드를 만들면 Composed Image에 넣기";

        static readonly List<string> report = new List<string>();

        [MenuItem("Dramon/기능 설치 - v5 4단계 (동전 카드)")]
        public static void InstallFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 모드를 끈 뒤 실행해 주세요.", "확인");
                return;
            }
            report.Clear();
            var coin = CoinCard();
            AddToCatalog(coin);
            CardRowFrameFallback();
            AssetDatabase.SaveAssets();
            if (report.Count == 0) report.Add("- 바꿀 것 없음 (이미 설치됐거나 직접 바꾼 값)");
            Debug.Log("[Dramon] v5 4단계 (동전 카드) 설치 완료\n" + string.Join("\n", report));
        }

        static CardData CoinCard()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CardData>(CardPath);
            if (existing != null) return existing;
            var card = ScriptableObject.CreateInstance<CardData>();
            AssetDatabase.CreateAsset(card, CardPath);
            var so = new SerializedObject(card);
            so.FindProperty("displayName").stringValue = "동전";
            so.FindProperty("type").enumValueIndex = (int)CardType.Special;
            so.FindProperty("cost").intValue = 0;
            so.FindProperty("art").objectReferenceValue = DramonAssetBuilder.LoadSprite(ArtTemp);
            so.FindProperty("description").stringValue = Description;
            so.FindProperty("tags").intValue = (int)CardTag.None;

            var effects = so.FindProperty("effects");
            effects.arraySize = 2;
            SetEffect(effects.GetArrayElementAtIndex(0), CardEffectType.Energy, 1);
            SetEffect(effects.GetArrayElementAtIndex(1), CardEffectType.Draw, 0); // +1에서 1장
            so.FindProperty("exhaust").boolValue = true;
            so.FindProperty("heroAction").enumValueIndex = (int)HeroCardAction.DrawCard;
            so.FindProperty("heroActionRepeat").intValue = 1;

            so.FindProperty("upgradable").boolValue = true;
            so.FindProperty("maxUpgradeLevel").intValue = 1;
            so.FindProperty("upgradePrice").intValue = 30;
            so.FindProperty("upgradeStyle").enumValueIndex = (int)CardUpgradeStyle.GrowFromFirst;
            so.FindProperty("upgradedCost").intValue = -1;
            so.FindProperty("upgradedEffects").arraySize = 0;
            var growth = so.FindProperty("levelGrowth");
            growth.arraySize = 1;
            var g = growth.GetArrayElementAtIndex(0);
            g.FindPropertyRelative("effectIndex").intValue = 1;
            g.FindPropertyRelative("target").enumValueIndex = (int)CardGrowthTarget.Value;
            g.FindPropertyRelative("amount").intValue = 1;
            g.FindPropertyRelative("everyLevels").intValue = 1;
            g.FindPropertyRelative("firstLevel").intValue = 0;

            so.FindProperty("shopPrice").intValue = 60;
            so.FindProperty("maxOwned").intValue = 2;
            so.FindProperty("tempAssetNote").stringValue = TempNote;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
            report.Add("- 만듦: " + CardPath + " (특수, 코스트 0, 이번 턴 에너지 +1, 소멸 · +1에서 카드 1장 뽑기, 최대 강화 +1 · 상점 60골드, 최대 2장 · 그림 임시 Shop_GoldCoin)");
            return card;
        }

        /// <summary>ShopCardRow Prefab: CardImage 안에 CardArt(틀의 그림 창 자리)를 만들고 종류별 틀을 CardView에서 가져옴</summary>
        static void CardRowFrameFallback()
        {
            var cardView = AssetDatabase.LoadAssetAtPath<CardView>(CardViewPath);
            var root = PrefabUtility.LoadPrefabContents(CardRowPath);
            if (root == null) { report.Add("- ShopCardRow Prefab 없음"); return; }
            try
            {
                var row = root.GetComponent<ShopCardRow>();
                if (row == null) return;
                var so = new SerializedObject(row);
                var cardImage = so.FindProperty("cardImage").objectReferenceValue as Image;
                if (cardImage == null) { report.Add("- ShopCardRow의 Card Image가 비어 있어 건너뜀"); return; }
                var parts = new List<string>();

                var artProp = so.FindProperty("cardArt");
                if (artProp.objectReferenceValue == null)
                {
                    var t = cardImage.transform.Find("CardArt");
                    Image art;
                    if (t == null)
                    {
                        var go = NewUI("CardArt", cardImage.transform);
                        var rt = (RectTransform)go.transform;
                        rt.anchorMin = ArtAnchorMin;
                        rt.anchorMax = ArtAnchorMax;
                        rt.offsetMin = rt.offsetMax = Vector2.zero;
                        art = go.AddComponent<Image>();
                        art.raycastTarget = false;
                        art.enabled = false;
                        parts.Add("CardImage/CardArt 만듦 (틀의 그림 창 자리)");
                    }
                    else art = t.GetComponent<Image>();
                    artProp.objectReferenceValue = art;
                }
                if (cardView != null)
                {
                    var cv = new SerializedObject(cardView);
                    int linked = 0;
                    foreach (var f in FrameFields)
                    {
                        var p = so.FindProperty(f);
                        if (p.objectReferenceValue != null) continue;
                        p.objectReferenceValue = cv.FindProperty(f).objectReferenceValue;
                        if (p.objectReferenceValue != null) linked++;
                    }
                    if (linked > 0) parts.Add($"종류별 틀 {linked}개 연결 (CardView와 같은 그림)");
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (parts.Count == 0) return;
                PrefabUtility.SaveAsPrefabAsset(root, CardRowPath);
                report.Add("- ShopCardRow Prefab (카드 구매·카드 강화·덱 탭 공용): " + string.Join(", ", parts) +
                    " → 완성 카드 이미지가 없는 카드(동전)도 손패처럼 틀 + 그림으로 보여요");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void SetEffect(SerializedProperty e, CardEffectType type, int value)
        {
            e.FindPropertyRelative("type").enumValueIndex = (int)type;
            e.FindPropertyRelative("value").intValue = value;
            e.FindPropertyRelative("count").intValue = 1;
            e.FindPropertyRelative("bonus").intValue = 0;
        }

        /// <summary>카드 구매 목록에 가격 순서 자리로 (같은 가격이면 그 뒤)</summary>
        static void AddToCatalog(CardData coin)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
            if (catalog == null || coin == null) { report.Add("- ShopCatalog 없음 (동전을 카드 구매 목록에 넣지 못함)"); return; }
            var so = new SerializedObject(catalog);
            var cards = so.FindProperty("cards");
            int at = cards.arraySize;
            for (int i = 0; i < cards.arraySize; i++)
            {
                var c = cards.GetArrayElementAtIndex(i).objectReferenceValue as CardData;
                if (c == coin) return;
                if (c != null && c.ShopPrice > coin.ShopPrice && at == cards.arraySize) at = i;
            }
            cards.InsertArrayElementAtIndex(at);
            cards.GetArrayElementAtIndex(at).objectReferenceValue = coin;
            so.ApplyModifiedPropertiesWithoutUndo();
            string before = at > 0 ? (cards.GetArrayElementAtIndex(at - 1).objectReferenceValue as CardData)?.DisplayName : null;
            report.Add($"- ShopCatalog 카드 구매 목록: {(before != null ? before + " 다음" : "맨 앞")}에 동전 추가 (가격 순서)");
        }
    }
}
