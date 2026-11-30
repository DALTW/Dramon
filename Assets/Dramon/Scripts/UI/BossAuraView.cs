using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 보스 기운: 드래곤 뒤의 그림이 천천히 밝아졌다 어두워진다. 분노하면 더 진하고 빠르게.
    /// - Image 하나 (예전 붉은 기운 TEMP_BossAura): Image의 투명도를 바꾸고, Color는 그림에 곱해지는 색이에요.
    /// - Canvas Group (보스 빛 테두리 BossGlow): 그룹 전체의 투명도만 바꾸고, 색은 각 조각 Image의 Color 그대로예요.
    /// </summary>
    public class BossAuraView : MonoBehaviour
    {
        [Tooltip("밝기를 바꿀 Image (Canvas Group을 넣었으면 비워 둬도 돼요)")]
        [SerializeField] Image image;
        [Tooltip("넣으면 Image 대신 이 그룹 전체(빛 테두리 조각들)의 투명도를 바꿔요")]
        [SerializeField] CanvasGroup group;

        [Header("평소")]
        [Tooltip("Image에 곱해지는 색 (Canvas Group을 쓸 때는 안 써요)")]
        [SerializeField] Color color = new Color(0.9f, 0.1f, 0.05f, 1f);
        [Range(0f, 1f)] [SerializeField] float minAlpha = 0.15f;
        [Range(0f, 1f)] [SerializeField] float maxAlpha = 0.45f;
        [Tooltip("한 번 밝아졌다 어두워지는 시간(초)")]
        [Min(0.1f)] [SerializeField] float period = 1.6f;

        [Header("분노")]
        [Range(0f, 1f)] [SerializeField] float enragedMinAlpha = 0.35f;
        [Range(0f, 1f)] [SerializeField] float enragedMaxAlpha = 0.8f;
        [Min(0.1f)] [SerializeField] float enragedPeriod = 0.7f;
        [Tooltip("분노하면 이 배율로 커져요")]
        [Min(0.1f)] [SerializeField] float enragedScale = 1.15f;

        [Header("임시 에셋 표시")]
        [TextArea(1, 2)]
        [SerializeField] string tempAssetNote = "임시: Unity 기본 원(Knob) 그림을 붉게 칠해서 씀. 붉은 기운 이펙트 그림으로 교체";

        bool enraged;
        bool shown;
        float t;
        Vector3 baseScale = Vector3.one;

        public string TempAssetNote => tempAssetNote;

        void Reset()
        {
            image = GetComponent<Image>();
            group = GetComponent<CanvasGroup>();
        }

        void Awake()
        {
            if (image == null && group == null) image = GetComponent<Image>();
            baseScale = transform.localScale; // 처음에는 Scene에서 꺼 둔 상태 (설치 메뉴가 꺼 둠)
            if (group != null && !shown) group.alpha = 0f;
        }

        public void Show(bool enrage)
        {
            enraged = enrage;
            shown = true;
            if (group != null) group.alpha = enraged ? enragedMinAlpha : minAlpha;
            else if (image != null) image.enabled = true;
            transform.localScale = baseScale * (enraged ? enragedScale : 1f);
        }

        public void Hide()
        {
            enraged = false;
            shown = false;
            if (group != null) group.alpha = 0f;
            else if (image != null) image.enabled = false;
            transform.localScale = baseScale;
        }

        void Update()
        {
            if (group != null) { if (!shown) return; }
            else if (image == null || !image.enabled) return;
            t += Time.deltaTime;
            float p = enraged ? enragedPeriod : period;
            float k = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / p);
            float a = Mathf.Lerp(enraged ? enragedMinAlpha : minAlpha, enraged ? enragedMaxAlpha : maxAlpha, k);
            if (group != null) group.alpha = a;
            else image.color = new Color(color.r, color.g, color.b, a);
        }
    }
}
