using UnityEngine;
using UnityEngine.UI;

namespace Dramon
{
    /// <summary>
    /// 보스 빛 테두리: 드래곤 그림(Dragon/Motion/Sprite)과 같은 모양을 단색으로 칠한 조각 여러 장을
    /// 드래곤 뒤에 조금씩 어긋나게 깔아서, 드래곤 테두리를 따라 빛나 보이게 한다.
    /// 매 프레임 드래곤 그림의 지금 프레임·위치·크기만 따라가고, 조각의 색과 어긋난 거리는 Scene 값을 그대로 쓴다.
    /// - 색: 조각 Image의 Color (재질은 단색 실루엣 UISilhouette)
    /// - 어긋난 거리: 조각 오브젝트의 Pos X·Y (드래곤 그림의 Scene 위치 기준)
    /// - 밝아졌다 어두워지기: 같은 오브젝트의 BossAuraView + Canvas Group
    /// </summary>
    public class BossGlowOutline : MonoBehaviour
    {
        [Tooltip("따라 그릴 드래곤 그림 (Dragon/Motion/Sprite)")]
        [SerializeField] Image source;
        [Tooltip("테두리 조각들. Scene에서 놓인 위치만큼 드래곤 그림에서 어긋나 그려지고, 색은 각 조각의 Color예요")]
        [SerializeField] Image[] layers = new Image[0];

        Vector2[] offsets;
        Color[] baseColors;
        Sprite lastSprite;
        bool recorded;

        void Awake() => Record();

        /// <summary>조각마다 Scene에 놓인 어긋남(드래곤 그림 기준)과 색을 기억한다.</summary>
        void Record()
        {
            if (recorded || source == null || layers == null) return;
            recorded = true;
            offsets = new Vector2[layers.Length];
            baseColors = new Color[layers.Length];
            var origin = source.rectTransform.anchoredPosition;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                offsets[i] = layers[i].rectTransform.anchoredPosition - origin;
                baseColors[i] = layers[i].color;
            }
        }

        void LateUpdate()
        {
            if (source == null || layers == null) return;
            Record();
            var sprite = source.sprite;
            bool show = source.enabled && sprite != null;
            var from = source.rectTransform;
            float alpha = source.color.a;
            bool spriteChanged = sprite != lastSprite;
            lastSprite = sprite;

            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer == null) continue;
                if (layer.enabled != show) layer.enabled = show;
                if (!show) continue;
                if (spriteChanged)
                {
                    layer.sprite = sprite;
                    layer.preserveAspect = source.preserveAspect;
                    layer.useSpriteMesh = source.useSpriteMesh;
                }
                var to = layer.rectTransform;
                to.anchorMin = from.anchorMin;
                to.anchorMax = from.anchorMax;
                to.pivot = from.pivot;
                to.sizeDelta = from.sizeDelta;
                to.anchoredPosition = from.anchoredPosition + offsets[i];
                to.localScale = from.localScale;
                to.localRotation = from.localRotation;
                var c = baseColors[i];
                c.a *= alpha;
                if (layer.color != c) layer.color = c;
            }
        }
    }
}
