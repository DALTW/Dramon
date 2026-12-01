using System.Collections.Generic;
using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 상태 하나의 설명 문구 (아이콘에 마우스를 올리면 설명 창에 보임). {value} 자리에 지금 수치가 들어가요.
    /// 문구 속 고정 숫자(감전 −1, 공포 −25% 등)는 규칙 값(StatusEffectProcessor·CardStatCalculator)을 바꾸면 여기도 같이 고쳐 주세요.
    /// </summary>
    [CreateAssetMenu(fileName = "Status_", menuName = "Dramon/전투/상태 설명 (StatusDefinition)")]
    public class StatusDefinition : ScriptableObject, ILocalizedSource
    {
        [Header("번역")]
        [Tooltip("번역 표에서 찾을 키 앞부분. 비워 두면 에셋 이름을 사용 (Status_Sour → status.Sour: .name · .effect · .timing)")]
        [SerializeField] string locKey = "";

        [Header("이름 (원문 · 키가 없을 때 표시용, 실제 글자는 번역 표)")]
        [Tooltip("설명 창 제목에 쓰는 이름")]
        [SerializeField] string displayName = "상태";
        [Tooltip("제목에 지금 수치를 붙일지 (\"산미 3\"). 감전·빙결·젖음처럼 걸려 있기만 하면 되는 상태는 꺼요")]
        [SerializeField] bool showValueInTitle = true;

        [Header("설명 ({value} = 지금 수치) (원문 · 실제 글자는 번역 표)")]
        [Tooltip("효과 (지금 수치를 넣어서)")]
        [TextArea(2, 4)]
        [SerializeField] string effect = "";
        [Tooltip("언제 줄어들거나 풀리는지")]
        [TextArea(1, 3)]
        [SerializeField] string timing = "";

        /// <summary>원문(한국어) 이름</summary>
        public string DisplayName => displayName;
        /// <summary>번역 키 앞부분 (status.Sour 등)</summary>
        public string LocKey => Loc.AssetKey("status", this, locKey);
        /// <summary>지금 언어의 이름</summary>
        public string LocalizedName => Loc.GetOr(LocKey + ".name", displayName);

        public string Title(int value) => showValueInTitle ? $"{LocalizedName} {value}" : LocalizedName;

        public string Body(int value)
        {
            string e = Fill(L("effect", effect), value), t = Fill(L("timing", timing), value);
            if (string.IsNullOrEmpty(e)) return t;
            if (string.IsNullOrEmpty(t)) return e;
            return e + "\n" + t;
        }

        static string Fill(string text, int value) => string.IsNullOrEmpty(text) ? "" : text.Replace("{value}", value.ToString());

        string L(string part, string original) => string.IsNullOrEmpty(original) ? "" : Loc.GetOr(LocKey + "." + part, original);

        public void CollectLocEntries(List<LocEntry> into)
        {
            into.Add(new LocEntry(LocKey + ".name", displayName));
            if (!string.IsNullOrEmpty(effect)) into.Add(new LocEntry(LocKey + ".effect", effect));
            if (!string.IsNullOrEmpty(timing)) into.Add(new LocEntry(LocKey + ".timing", timing));
        }

#if UNITY_EDITOR
        /// <summary>설치 메뉴가 처음 만들 때 기본 문구를 넣는다</summary>
        public void EditorSetup(string name, bool showValue, string effectText, string timingText)
        {
            displayName = name;
            showValueInTitle = showValue;
            effect = effectText;
            timing = timingText;
        }
#endif
    }
}
