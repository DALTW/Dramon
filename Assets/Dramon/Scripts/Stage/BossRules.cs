using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>일반 모드 보스 규칙 (그 종의 마지막 스테이지 값 기준 배율, 분노, 이름, 힌트)</summary>
    [CreateAssetMenu(fileName = "BossRules", menuName = "Dramon/Boss Rules")]
    public class BossRules : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 boss (boss.finisher.name · boss.enrage · boss.nameFormat). 아래 이름·문구 칸은 원문이에요")]
        [SerializeField] string locKey = "";

        [Header("능력 (마지막 스테이지 값 기준)")]
        [Tooltip("체력 배율 (5 스테이지 값 × 1.8)")]
        [Min(0.1f)] [SerializeField] float healthMultiplier = 1.8f;
        [Tooltip("할퀴기·연타·숨결 피해 배율 (5 스테이지 값 × 1.2)")]
        [Min(0.1f)] [SerializeField] float attackMultiplier = 1.2f;

        [Header("분노 (2단계)")]
        [Tooltip("체력이 이 비율 아래로 떨어지면 분노 (0.5 = 절반)")]
        [Range(0f, 1f)] [SerializeField] float enrageHealthRatio = 0.5f;
        [Tooltip("분노하면 행동 순서에 추가되는 필살 숨결의 이름")]
        [SerializeField] string finisherName = "필살 숨결";
        [Tooltip("필살 숨결 피해 = 그 종의 숨결 피해 × 이 값")]
        [Min(0.1f)] [SerializeField] float finisherDamageMultiplier = 1.5f;
        [Tooltip("필살 숨결 상태 수치 = 그 종의 숨결 상태 × 이 값")]
        [Min(0.1f)] [SerializeField] float finisherStatusMultiplier = 2f;
        [Tooltip("분노할 때 메시지. {0} = 보스 이름")]
        [SerializeField] string enrageMessage = "{0}이(가) 분노했다!";

        [Header("모습")]
        [Tooltip("보스 드래곤 크기 배율 (결투 화면)")]
        [Min(0.1f)] [SerializeField] float sizeMultiplier = 1.25f;
        [Tooltip("보스 이름. {0} = 드래곤 이름")]
        [SerializeField] string nameFormat = "숲의 주인 – {0}";

        [Header("힌트")]
        [Tooltip("이 스테이지부터 보스 힌트 메시지를 보여 줘요 (0 = 안 보임)")]
        [Min(0)] [SerializeField] int hintFromStage = 3;

        public float HealthMultiplier => healthMultiplier;
        public float AttackMultiplier => attackMultiplier;
        public float EnrageHealthRatio => enrageHealthRatio;
        /// <summary>원문(한국어) 필살 숨결 이름</summary>
        public string FinisherName => finisherName;
        public float FinisherDamageMultiplier => finisherDamageMultiplier;
        public float FinisherStatusMultiplier => finisherStatusMultiplier;
        /// <summary>원문(한국어) 분노 메시지</summary>
        public string EnrageMessage => enrageMessage;
        public float SizeMultiplier => sizeMultiplier;
        /// <summary>원문(한국어) 보스 이름 형식</summary>
        public string NameFormat => nameFormat;
        public int HintFromStage => hintFromStage;

        /// <summary>번역 키 앞부분 (boss)</summary>
        public string LocKey => string.IsNullOrEmpty(locKey) ? "boss" : locKey;
        /// <summary>필살 숨결 이름의 번역 키 앞부분 (행동 이름 키 = 이것 + ".name")</summary>
        public string FinisherLocKey => LocKey + ".finisher";
        /// <summary>지금 언어의 필살 숨결 이름</summary>
        public string LocalizedFinisherName => Loc.GetOr(FinisherLocKey + ".name", finisherName);
        /// <summary>지금 언어의 분노 메시지. {0} = 보스 이름</summary>
        public string LocalizedEnrageMessage => Loc.GetOr(LocKey + ".enrage", enrageMessage);
        /// <summary>지금 언어의 보스 이름 형식. {0} = 드래곤 이름</summary>
        public string LocalizedNameFormat => Loc.GetOr(LocKey + ".nameFormat", nameFormat);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(FinisherLocKey + ".name", finisherName));
            into.Add(new LocEntry(LocKey + ".enrage", enrageMessage));
            into.Add(new LocEntry(LocKey + ".nameFormat", nameFormat));
        }
    }
}
