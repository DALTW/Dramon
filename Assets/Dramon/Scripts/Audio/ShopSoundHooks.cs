using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 상점 소리: 상점 열기, 골드 증가, 카드 제거.
    /// 판매·구매·강화·실패 소리는 ShopToastUI의 소리 칸이 그대로 낸다.
    /// </summary>
    public class ShopSoundHooks : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] SfxPlayer sfx;
        [Tooltip("상점 단계에 들어갈 때 확인용")]
        [SerializeField] GamePhaseController phaseController;
        [SerializeField] PlayerWallet wallet;
        [SerializeField] CardRemover cardRemover;

        [Header("소리 키")]
        [SerializeField] string shopOpen = "SFX_Shop_Open";
        [SerializeField] string coin = "SFX_Shop_Coin";
        [SerializeField] string removeCard = "SFX_Shop_RemoveCard";

        int lastMoney = -1;

        void OnEnable()
        {
            if (phaseController != null) phaseController.PhaseChanged += HandlePhase;
            if (wallet != null) { lastMoney = wallet.Money; wallet.MoneyChanged += HandleMoney; }
            if (cardRemover != null) cardRemover.Removed += HandleRemoved;
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.PhaseChanged -= HandlePhase;
            if (wallet != null) wallet.MoneyChanged -= HandleMoney;
            if (cardRemover != null) cardRemover.Removed -= HandleRemoved;
        }

        void Play(string key) { if (sfx != null) sfx.Play(key); }

        void HandlePhase(GamePhase phase) { if (phase == GamePhase.Shop) Play(shopOpen); }

        void HandleMoney(int money)
        {
            if (lastMoney >= 0 && money > lastMoney) Play(coin);
            lastMoney = money;
        }

        void HandleRemoved(CardData card, int price) => Play(removeCard);
    }
}
