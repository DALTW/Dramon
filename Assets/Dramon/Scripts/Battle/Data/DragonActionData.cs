using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 드래곤 행동 하나: 종류, 수치, 횟수, 부여할 상태와 수치, 방어 무시 비율, 공격 모션 여부.
    /// DragonSpecies의 행동 목록에 순서대로 넣으면 그 순서로 반복해요.
    /// </summary>
    [CreateAssetMenu(fileName = "DragonAction", menuName = "Dramon/Dragon Action")]
    public class DragonActionData : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 에셋 이름을 사용 (Act01_Ember_1 → action.Ember_1: .name). 이름 칸이 비어 있으면 종류 이름(action.type.Claw 등)")]
        [SerializeField] string locKey = "";

        [Header("행동 (이름은 원문 · 키가 없을 때 표시용, 실제 글자는 번역 표)")]
        [Tooltip("메시지에 보일 행동 이름 (비우면 종류 이름)")]
        [SerializeField] string displayName;
        [SerializeField] DragonActionType type = DragonActionType.Claw;
        [Tooltip("수치 (피해·방어·회복·강화량). 피해는 1번째 결투 기준이고, 결투 순서 강화가 곱해져요")]
        [Min(0)]
        [SerializeField] int value = 10;
        [Tooltip("때리는 횟수 (연타)")]
        [Min(1)]
        [SerializeField] int hits = 1;

        [Header("상태 (숨결)")]
        [Tooltip("숨결로 플레이어에게 줄 상태")]
        [SerializeField] StatusType status = StatusType.None;
        [Tooltip("상태 수치 (감전·빙결·젖음은 1 = 한 턴)")]
        [Min(0)]
        [SerializeField] int statusAmount;
        [Tooltip("플레이어 방어를 무시하는 비율 (0.5 = 방어의 절반만 계산)")]
        [Range(0f, 1f)]
        [SerializeField] float blockIgnoreRatio;

        [Header("모션")]
        [Tooltip("켜면 드래곤 공격 모션을 보여 줘요 (숨결이면 검사 속성 반응도)")]
        [SerializeField] bool playAttackMotion = true;

        public DragonActionType Type => type;
        public int Value => value;
        public int Hits => hits;
        public StatusType Status => status;
        public int StatusAmount => statusAmount;
        public float BlockIgnoreRatio => blockIgnoreRatio;
        public bool PlayAttackMotion => playAttackMotion;
        public bool IsAttack => type == DragonActionType.Claw || type == DragonActionType.MultiHit || type == DragonActionType.Breath;

        /// <summary>
        /// 실행 중에만 쓰는 행동 만들기 (보스 필살 숨결). 에셋으로 저장하지 않아요.
        /// nameLocKey = 이름 번역 키 앞부분 (예: boss.finisher → boss.finisher.name), 비우면 name 그대로
        /// </summary>
        public static DragonActionData CreateRuntime(string name, DragonActionType type, int value, int hits, StatusType status, int statusAmount, float blockIgnore, bool attackMotion = true, string nameLocKey = null)
        {
            var a = CreateInstance<DragonActionData>();
            a.name = "Runtime_" + name;
            a.hideFlags = HideFlags.DontSave;
            a.displayName = name;
            a.locKey = nameLocKey ?? "";
            a.runtimeOnly = string.IsNullOrEmpty(nameLocKey);
            a.type = type;
            a.value = value;
            a.hits = Mathf.Max(1, hits);
            a.status = status;
            a.statusAmount = statusAmount;
            a.blockIgnoreRatio = blockIgnore;
            a.playAttackMotion = attackMotion;
            return a;
        }

        bool runtimeOnly;

        /// <summary>원문(한국어) 행동 이름 (비우면 종류 이름). 화면에는 LocalizedName을 써요</summary>
        public string DisplayName => !string.IsNullOrEmpty(displayName) ? displayName : TypeName(type);

        /// <summary>번역 키 앞부분 (action.Ember_1 등)</summary>
        public string LocKey => Loc.AssetKey("action", this, locKey);

        /// <summary>지금 언어의 행동 이름 (메시지·예고 설명)</summary>
        public string LocalizedName
        {
            get
            {
                if (string.IsNullOrEmpty(displayName)) return LocalizedTypeName(type);
                if (runtimeOnly) return displayName;
                return Loc.GetOr(LocKey + ".name", displayName);
            }
        }

        /// <summary>종류 이름 원문 (이름 칸이 비었을 때)</summary>
        public static string TypeName(DragonActionType type)
        {
            switch (type)
            {
                case DragonActionType.Claw: return "할퀴기";
                case DragonActionType.MultiHit: return "연타";
                case DragonActionType.Breath: return "숨결";
                case DragonActionType.Defend: return "방어";
                case DragonActionType.Heal: return "회복";
                default: return "강화";
            }
        }

        /// <summary>지금 언어의 종류 이름 (키: action.type.Claw 등)</summary>
        public static string LocalizedTypeName(DragonActionType type) => Loc.GetOr("action.type." + type, TypeName(type));

        public void CollectLocEntries(List<LocEntry> into)
        {
            if (!string.IsNullOrEmpty(displayName)) into.Add(new LocEntry(LocKey + ".name", displayName));
        }

        /// <summary>빠진 번역 검사용: 종류 이름 키</summary>
        [LocKeyProvider]
        static void TypeNameKeys(List<LocEntry> into)
        {
            foreach (DragonActionType t in System.Enum.GetValues(typeof(DragonActionType)))
                into.Add(new LocEntry("action.type." + t, TypeName(t)));
        }
    }
}
