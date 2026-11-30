using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 드래곤을 이길 때마다 고정 골드를 준다 (일반·기습·보스 결투 모두, 스테이지와 상관없이).
    /// 재료를 굴린 직후(전리품 창보다 먼저)에 주고, 기습 결투는 골드 손실 벌칙이 먼저 적용된 뒤에 받는다.
    /// </summary>
    public class DuelWinGoldReward : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("결투 승리(재료 드랍)를 알려 주는 결투 진행")]
        [SerializeField] DuelSession duelSession;
        [Tooltip("골드를 넣을 지갑")]
        [SerializeField] PlayerWallet wallet;

        [Header("보상")]
        [Tooltip("드래곤을 이길 때마다 받는 골드")]
        [SerializeField, Min(0)] int goldPerWin = 20;

        /// <summary>골드를 줬을 때 (받은 골드)</summary>
        public event Action<int> Granted;

        /// <summary>가장 최근 승리에서 받은 골드 (전리품 창 표시용)</summary>
        public int LastGold { get; private set; }
        public int GoldPerWin => goldPerWin;

        void OnEnable()
        {
            if (duelSession != null) duelSession.LootGranted += HandleWon;
        }

        void OnDisable()
        {
            if (duelSession != null) duelSession.LootGranted -= HandleWon;
        }

        void HandleWon(DragonSpecies species, IReadOnlyList<LootEntry> loot)
        {
            LastGold = wallet != null ? goldPerWin : 0;
            if (LastGold <= 0) return;
            wallet.Add(LastGold);
            Granted?.Invoke(LastGold);
        }
    }
}
