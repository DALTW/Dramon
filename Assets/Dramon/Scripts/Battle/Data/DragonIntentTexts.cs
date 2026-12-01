using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 드래곤 머리 위 예고 아이콘의 설명 문구 (마우스를 올리면 설명 창에 보임).
    /// 쓸 수 있는 자리: {name} 행동 이름, {damage} 한 번 피해(강화 포함), {perHit} 연타 한 번 피해(강화 전), {hits} 횟수,
    /// {bonus} 강화, {status} 숨결 상태 이름, {amount} 숨결 상태 양, {ignore} 방어 무시 %, {value} 방어·회복·강화 수치
    /// 아래 칸은 원문(한국어)이고, 화면에는 번역 표의 글자가 나와요 (키: intent.claw.title, intent.bonusLine 등)
    /// </summary>
    [CreateAssetMenu(fileName = "DragonIntentTexts", menuName = "Dramon/전투/드래곤 예고 설명 (DragonIntentTexts)")]
    public class DragonIntentTexts : ScriptableObject, ILocalizedSource
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("설명 창 제목")]
            public string title = "";
            [Tooltip("설명 창 본문")]
            [TextArea(2, 4)]
            public string body = "";

            public Entry() { }
            public Entry(string title, string body) { this.title = title; this.body = body; }
        }

        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 intent (intent.claw.title · intent.claw.body · intent.bonusLine …)")]
        [SerializeField] string locKey = "";

        [Header("행동별 (원문 · 실제 글자는 번역 표)")]
        public Entry claw = new Entry("{name} {damage}", "나에게 {damage} 피해를 줘요. 방어로 막을 수 있어요.");
        public Entry multiHit = new Entry("{name} {perHit}×{hits}", "나에게 {perHit} 피해를 {hits}번 줘요. 한 번마다 방어로 막아요.");
        public Entry breath = new Entry("{name} {damage} + {status} {amount}", "나에게 {damage} 피해를 주고 {status} {amount}을(를) 걸어요.");
        public Entry defend = new Entry("방어 {value}", "드래곤이 방어 {value}를 얻어요. 내 공격 피해를 먼저 막고, 다음 드래곤 턴이 시작되면 사라져요.");
        public Entry heal = new Entry("회복 {value}", "드래곤이 체력을 {value} 회복해요.");
        public Entry buff = new Entry("강화: 다음 공격 +{value}", "드래곤의 다음 공격 피해가 {value} 늘어나요. 연타라면 첫 번째에만 붙어요.");

        [Header("덧붙이는 줄 (해당할 때만) (원문 · 실제 글자는 번역 표)")]
        [Tooltip("강화가 쌓여 있는 공격")]
        public string bonusLine = "강화 +{bonus}: 첫 번째 공격 피해가 {bonus} 늘어나 있어요.";
        [Tooltip("내 방어를 일부 무시하는 공격")]
        public string ignoreLine = "내 방어의 {ignore}%는 무시해요.";
        [Tooltip("보스의 필살 숨결")]
        public string finisherLine = "보스의 필살 숨결이에요!";
        [Tooltip("연막 구르기(무효)가 준비돼 있을 때 공격")]
        public string negateLine = "연막 구르기로 이 공격의 피해를 피해요 (숨결의 상태 효과는 못 막아요).";

        string Prefix => string.IsNullOrEmpty(locKey) ? "intent" : locKey;

        /// <summary>행동 종류 이름 (claw · multiHit · breath · defend · heal · buff)</summary>
        public Entry EntryOf(string kind)
        {
            switch (kind)
            {
                case "multiHit": return multiHit;
                case "breath": return breath;
                case "defend": return defend;
                case "heal": return heal;
                case "buff": return buff;
                default: return claw;
            }
        }

        /// <summary>지금 언어의 제목 (자리표시 그대로)</summary>
        public string Title(string kind) => Loc.GetOr($"{Prefix}.{kind}.title", EntryOf(kind).title);
        /// <summary>지금 언어의 본문 (자리표시 그대로)</summary>
        public string Body(string kind) => Loc.GetOr($"{Prefix}.{kind}.body", EntryOf(kind).body);
        public string BonusLine => Loc.GetOr(Prefix + ".bonusLine", bonusLine);
        public string IgnoreLine => Loc.GetOr(Prefix + ".ignoreLine", ignoreLine);
        public string FinisherLine => Loc.GetOr(Prefix + ".finisherLine", finisherLine);
        public string NegateLine => Loc.GetOr(Prefix + ".negateLine", negateLine);

        static readonly string[] Kinds = { "claw", "multiHit", "breath", "defend", "heal", "buff" };

        public void CollectLocEntries(List<LocEntry> into)
        {
            foreach (var k in Kinds)
            {
                var e = EntryOf(k);
                into.Add(new LocEntry($"{Prefix}.{k}.title", e.title));
                into.Add(new LocEntry($"{Prefix}.{k}.body", e.body));
            }
            into.Add(new LocEntry(Prefix + ".bonusLine", bonusLine));
            into.Add(new LocEntry(Prefix + ".ignoreLine", ignoreLine));
            into.Add(new LocEntry(Prefix + ".finisherLine", finisherLine));
            into.Add(new LocEntry(Prefix + ".negateLine", negateLine));
        }
    }
}
