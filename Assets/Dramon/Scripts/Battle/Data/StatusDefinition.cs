using UnityEngine;

namespace Dramon
{
    /// <summary>
    /// 상태 하나의 설명 문구 (아이콘에 마우스를 올리면 설명 창에 보임). {value} 자리에 지금 수치가 들어가요.
    /// 문구 속 고정 숫자(감전 −1, 공포 −25% 등)는 규칙 값(StatusEffectProcessor·CardStatCalculator)을 바꾸면 여기도 같이 고쳐 주세요.
    /// </summary>
    [CreateAssetMenu(fileName = "Status_", menuName = "Dramon/전투/상태 설명 (StatusDefinition)")]
    public class StatusDefinition : ScriptableObject
    {
        [Header("이름")]
        [Tooltip("설명 창 제목에 쓰는 이름")]
        [SerializeField] string displayName = "상태";
        [Tooltip("제목에 지금 수치를 붙일지 (\"산미 3\"). 감전·빙결·젖음처럼 걸려 있기만 하면 되는 상태는 꺼요")]
        [SerializeField] bool showValueInTitle = true;

        [Header("설명 ({value} = 지금 수치)")]
        [Tooltip("효과 (지금 수치를 넣어서)")]
        [TextArea(2, 4)]
        [SerializeField] string effect = "";
        [Tooltip("언제 줄어들거나 풀리는지")]
        [TextArea(1, 3)]
        [SerializeField] string timing = "";

        public string DisplayName => displayName;

        public string Title(int value) => showValueInTitle ? $"{displayName} {value}" : displayName;

        public string Body(int value)
        {
            string e = Fill(effect, value), t = Fill(timing, value);
            if (string.IsNullOrEmpty(e)) return t;
            if (string.IsNullOrEmpty(t)) return e;
            return e + "\n" + t;
        }

        static string Fill(string text, int value) => string.IsNullOrEmpty(text) ? "" : text.Replace("{value}", value.ToString());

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
