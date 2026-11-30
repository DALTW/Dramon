using System;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 클리어 증표를 보관한다 (스테이지를 클리어할 때마다 받음, 에너지 강화 전용).
    /// 재료가 아니라서 팔 수 없고 판매 탭에도 나오지 않는다. 다시 시작하면 처음 개수로 돌아간다.
    /// </summary>
    public class ClearTokenWallet : MonoBehaviour
    {
        [Header("증표")]
        [Tooltip("게임을 시작할 때 가진 클리어 증표 수")]
        [SerializeField, Min(0)] int startingTokens = 0;
        [Tooltip("켜면 다시 시작(Restart)할 때 시작 개수로 되돌려요")]
        [SerializeField] bool resetOnRestart = true;

        [Header("연결")]
        [Tooltip("다시 시작을 알려 주는 단계 관리자")]
        [SerializeField] GamePhaseController phaseController;

        [Header("확인용 (실행 중)")]
        [Tooltip("지금 가진 클리어 증표 (확인용, 여기서 고쳐도 게임에는 반영되지 않아요)")]
        [SerializeField] int currentTokens;

        /// <summary>개수가 바뀌었을 때 (지금 개수)</summary>
        public event Action<int> Changed;

        public int Count { get; private set; }

        void Awake()
        {
            Count = startingTokens;
            currentTokens = Count;
        }

        void OnEnable()
        {
            if (phaseController != null) phaseController.Restarted += HandleRestarted;
        }

        void OnDisable()
        {
            if (phaseController != null) phaseController.Restarted -= HandleRestarted;
        }

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Set(Count + amount);
        }

        /// <summary>증표를 쓴다. 모자라면 false</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || Count < amount) return false;
            if (amount > 0) Set(Count - amount);
            return true;
        }

        void Set(int value)
        {
            Count = Mathf.Max(0, value);
            currentTokens = Count;
            Changed?.Invoke(Count);
        }

        void HandleRestarted()
        {
            if (resetOnRestart && Count != startingTokens) Set(startingTokens);
        }

        // ── 테스트 (에디터 Inspector 버튼) ─────
        public void TestAdd(int amount) { if (Application.isEditor) Add(amount); }
        public void TestClear() { if (Application.isEditor) Set(0); }
    }
}
