using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 고정 문구 Text에 붙여서 번역 표의 글자로 바꿔 준다 (버튼 글자, 창 제목 등).
    /// Text 칸의 글자는 한국어 원문 그대로 두고, 실행하면 켜질 때와 언어가 바뀔 때 글자를 바꿔요.
    /// 스크립트가 실행 중에 글자를 넣는 Text에는 붙이지 않아요 (서로 덮어써서).
    /// </summary>
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour, ILocalizedSource
    {
        [Tooltip("번역 표(CSV)에서 찾을 키 (예: ui.pause.sound). 표에 없으면 Text 칸의 원문을 그대로 보여 줘요")]
        [SerializeField] string key;

        Text label;
        string original;
        bool captured;

        public string Key => key;

        void Awake() => Capture();

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() => Loc.Changed -= Apply;

        void Capture()
        {
            if (captured) return;
            label = GetComponent<Text>();
            original = label != null ? label.text : "";
            captured = true;
        }

        /// <summary>지금 언어 글자로 다시 쓰기</summary>
        public void Apply()
        {
            if (!Application.isPlaying) return;
            Capture();
            if (label != null) label.text = Loc.GetOr(key, original);
        }

        public void CollectLocEntries(List<LocEntry> into)
        {
            var text = captured ? original : (GetComponent<Text>() != null ? GetComponent<Text>().text : "");
            into.Add(new LocEntry(key, text));
        }
    }
}
