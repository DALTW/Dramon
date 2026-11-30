using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Dramon
{
    /// <summary>
    /// 드래곤 숨결 이펙트: 숨결 공격 때 흰 숨결 프레임(FX_Breath)을 그 드래곤의 속성 색으로 칠해서 한 번 보여 준다.
    /// 드래곤 입(DragonSpecies의 숨결 입 위치)에서 시작해 검사 쪽 지점(BreathTarget)으로 뿜어지고,
    /// 정한 프레임(닿는 프레임)에 검사에게 닿는다. 그때 검사 반응·피해가 나오도록 DragonActionExecutor가 TimeToHit만큼 기다린다.
    /// 재생 중에만 위치·회전·크기를 바꾸고, 끝나면 Scene에 둔 값으로 되돌린다.
    /// 색은 드래곤의 플레이어 피격 반응(화상·감전·빙결…)으로 골라요.
    /// </summary>
    public class BreathEffectView : MonoBehaviour
    {
        [Serializable]
        public class Tint
        {
            [Tooltip("드래곤의 플레이어 피격 반응 (DragonSpecies의 Player Hit Reaction)")]
            public HeroReactionType reaction;
            [Tooltip("숨결 색 (흰 그림에 곱해져요)")]
            public Color color = Color.white;
        }

        [Header("연결")]
        [Tooltip("숨결 프레임 재생기 (DuelScreen/Panel/BreathFX)")]
        [SerializeField] UIFramePlayer player;
        [Tooltip("드래곤 그림 Image (DuelScreen/Panel/DragonSide/Dragon/Motion/Sprite). 입 위치를 이 그림 기준으로 잡아요")]
        [SerializeField] Image dragonImage;
        [Tooltip("숨결이 날아갈 검사 쪽 지점 (DuelScreen/Panel/PlayerSide/BreathTarget). Scene에서 옮겨서 맞출 수 있어요")]
        [SerializeField] RectTransform target;

        [Header("색")]
        [Tooltip("목록에 없는 반응일 때 색")]
        [SerializeField] Color defaultColor = new Color(1f, 0.55f, 0.2f, 1f);
        [Tooltip("반응별 숨결 색")]
        [SerializeField] List<Tint> tints = new List<Tint>
        {
            new Tint { reaction = HeroReactionType.Burned, color = new Color(1f, 0.5f, 0.15f, 1f) },
            new Tint { reaction = HeroReactionType.Shocked, color = new Color(1f, 0.95f, 0.4f, 1f) },
            new Tint { reaction = HeroReactionType.Frozen, color = new Color(0.65f, 0.9f, 1f, 1f) },
            new Tint { reaction = HeroReactionType.Poisoned, color = new Color(0.6f, 0.95f, 0.3f, 1f) },
            new Tint { reaction = HeroReactionType.Drenched, color = new Color(0.45f, 0.75f, 1f, 1f) },
            new Tint { reaction = HeroReactionType.StoneHit, color = new Color(0.8f, 0.7f, 0.55f, 1f) },
            new Tint { reaction = HeroReactionType.Fear, color = new Color(0.65f, 0.45f, 0.9f, 1f) },
            new Tint { reaction = HeroReactionType.CrystalShards, color = new Color(1f, 0.65f, 0.9f, 1f) },
        };

        [Header("숨결 그림 기준점 (그림 안 비율: 왼쪽 아래 0,0 ~ 오른쪽 위 1,1)")]
        [Tooltip("켜면 숨결 그림이 원래 오른쪽으로 뿜는 그림이에요 (FX_Breath는 좁은 쪽이 왼쪽, 넓은 쪽이 오른쪽)")]
        [SerializeField] bool artFacesRight = true;
        [Tooltip("숨결이 시작되는 좁은 끝. 처음에 이 점이 드래곤 입에 와요")]
        [SerializeField] Vector2 nozzlePoint = new Vector2(0.35f, 0.5f);
        [Tooltip("검사에게 닿는 점. 닿는 프레임에 이 점이 검사 쪽 지점(Target)에 와요")]
        [SerializeField] Vector2 impactPoint = new Vector2(0.6f, 0.5f);

        [Header("크기·방향")]
        [Tooltip("Scene에 둔 BreathFX 크기(Width·Height·Scale)에 곱하는 배율")]
        [Min(0.1f)]
        [SerializeField] float sizeMultiplier = 1f;
        [Tooltip("입 → 검사 방향에 더하는 회전(도). + = 시계 반대 방향")]
        [SerializeField] float extraRotation;
        [Tooltip("켜면 검사가 입보다 왼쪽에 있을 때 그림을 좌우로 뒤집어요 (끄면 회전만 해서 위아래가 뒤집혀 보일 수 있어요)")]
        [SerializeField] bool mirrorTowardLeft = true;
        [Tooltip("입에서 검사 쪽으로 날아가는 움직임. 가로 = 시작~닿는 프레임까지 시간(0~1), 세로 = 이동한 정도(0 = 입, 1 = 검사). 기본은 처음엔 입에 붙어 있다가 점점 빨라져요")]
        [SerializeField] AnimationCurve travel = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 2f, 2f));

        [Header("타이밍")]
        [Tooltip("드래곤 공격 그림 몇 번째(0부터)에서 숨결이 입에서 나오기 시작하는지. 드래곤의 공격 그림 속도(Attack Fps)로 시간을 계산해요 (모든 드래곤 공격 그림 2번이 숨결을 뿜는 그림)")]
        [Min(0)]
        [SerializeField] int startOnDragonFrame = 2;
        [Tooltip("시작 시간에 더하는 값(초). - 값이면 더 일찍 나와요")]
        [SerializeField] float extraStartDelay;
        [Tooltip("숨결 그림 몇 번째(0부터)에서 검사에게 닿는지. 이때 검사 숨결 반응과 피해가 나와요 (FX_Breath 3번 = 부딪혀 퍼지는 구름)")]
        [Min(0)]
        [SerializeField] int hitFrame = 3;

        [Header("테스트 (에디터에서만)")]
        [Tooltip("테스트로 숨결을 볼 때 공격 모션을 보여 줄 결투 드래곤 (DragonSide/Dragon)")]
        [SerializeField] DragonBattlerView dragonView;
        [Tooltip("테스트로 숨결을 볼 때 닿는 순간 숨결 반응을 보여 줄 검사 (PlayerSide/Hero)")]
        [SerializeField] HeroBattlerView testHero;
        [Tooltip("켜면 Play 중 결투 화면에서 5 키로 지금 드래곤의 공격 모션 + 숨결 이펙트 + 검사 반응을 볼 수 있어요 (피해 없음)")]
        [SerializeField] bool testHotkey = true;

        RectTransform rt;
        Vector2 sceneAnchoredPosition;
        Quaternion sceneRotation;
        Vector3 sceneScale;
        bool sceneRecorded;
        Coroutine running;
        bool hitReached;

        void Awake() => RecordScene();

        void OnDisable() => Stop();

        void RecordScene()
        {
            if (sceneRecorded) return;
            rt = transform as RectTransform;
            if (rt == null) return;
            sceneAnchoredPosition = rt.anchoredPosition;
            sceneRotation = rt.localRotation;
            sceneScale = rt.localScale;
            sceneRecorded = true;
        }

        /// <summary>그 드래곤 색으로 숨결을 한 번 보여 준다 (드래곤 공격 모션과 같이 시작한다고 보고 숨결 그림 시작까지 기다려요)</summary>
        public void Play(DragonSpecies species) => Play(species, true);

        /// <summary>숨결을 한 번 보여 준다. withAttackMotion이 false면 기다리지 않고 바로 시작</summary>
        public void Play(DragonSpecies species, bool withAttackMotion)
        {
            Stop();
            hitReached = false;
            if (player == null || !isActiveAndEnabled) return;
            running = StartCoroutine(Run(species, StartDelay(species, withAttackMotion)));
        }

        /// <summary>
        /// Play 직후 부르면 숨결이 검사에게 닿는 프레임(닿는 프레임)이 보일 때까지 기다린다.
        /// 이펙트가 재생되지 못했으면 TimeToHit만큼 기다린다.
        /// </summary>
        public IEnumerator WaitForHit(DragonSpecies species, bool withAttackMotion = true)
        {
            if (running == null)
            {
                float t = TimeToHit(species, withAttackMotion);
                if (t > 0f) yield return new WaitForSeconds(t);
                yield break;
            }
            while (running != null && !hitReached) yield return null;
        }

        public void Stop()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            hitReached = true;
            if (player != null) player.Stop();
            RestoreScene();
        }

        /// <summary>Play를 부른 뒤 숨결이 검사에게 닿기까지 걸리는 시간(초). 이때 피해·검사 반응을 보여 주면 돼요</summary>
        public float TimeToHit(DragonSpecies species, bool withAttackMotion = true) =>
            StartDelay(species, withAttackMotion) + HitTime;

        float HitTime => player != null && player.Fps > 0f ? hitFrame / player.Fps : 0f;

        float StartDelay(DragonSpecies species, bool withAttackMotion)
        {
            float d = extraStartDelay;
            if (withAttackMotion && species != null && species.HasAttackFrames && species.AttackFps > 0f)
                d += startOnDragonFrame / species.AttackFps;
            return Mathf.Max(0f, d);
        }

        IEnumerator Run(DragonSpecies species, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            RecordScene();
            bool aimed = TryAim(species, out var start, out var end);
            if (aimed) rt.localPosition = start;
            player.Play(ColorFor(species));

            float hitTime = HitTime;
            for (float t = 0f; player.IsPlaying; t += Time.deltaTime)
            {
                if (aimed)
                {
                    // 닿는 프레임이 보이는 순간에는 반드시 검사 자리에 있도록
                    float k = player.FrameIndex >= hitFrame ? 1f : hitTime > 0f ? Mathf.Clamp01(t / hitTime) : 1f;
                    rt.localPosition = Vector3.LerpUnclamped(start, end, travel != null ? travel.Evaluate(k) : k);
                }
                if (player.FrameIndex >= hitFrame) hitReached = true;
                yield return null;
            }
            hitReached = true;
            running = null;
            RestoreScene();
        }

        /// <summary>
        /// 입 → 검사 방향으로 회전·뒤집기·크기를 맞추고, 시작 위치(좁은 끝이 입)와 닿는 위치(닿는 점이 검사)를 부모 좌표로 구한다.
        /// 입이나 검사 지점을 못 구하면 false (Scene에 둔 위치 그대로 재생)
        /// </summary>
        bool TryAim(DragonSpecies species, out Vector3 start, out Vector3 end)
        {
            start = end = Vector3.zero;
            if (rt == null || target == null || !(rt.parent is RectTransform parent)) return false;
            if (!TryMouthWorld(species, out var mouthWorld)) return false;

            Vector2 mouth = parent.InverseTransformPoint(mouthWorld);
            Vector2 aim = parent.InverseTransformPoint(target.TransformPoint(target.rect.center));
            Vector2 dir = aim - mouth;
            if (dir.sqrMagnitude < 0.01f) return false;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            bool mirror = mirrorTowardLeft && (dir.x < 0f) == artFacesRight;
            float forwardAngle = artFacesRight ? 0f : 180f;      // 그림이 원래 뿜는 방향
            if (mirror) forwardAngle = 180f - forwardAngle;       // 좌우로 뒤집으면 반대쪽
            float rotation = angle - forwardAngle + extraRotation;

            float s = Mathf.Abs(sceneScale.y) * sizeMultiplier;
            float sx = Mathf.Abs(sceneScale.x) * sizeMultiplier * (mirror ? -1f : 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotation);
            rt.localScale = new Vector3(sx, s, 1f);

            // Pivot에서 그림 안 점까지의 거리 (부모 좌표, 회전·크기·뒤집기 적용)
            Vector2 nozzle = rt.localRotation * Vector2.Scale(ArtOffset(nozzlePoint), new Vector2(sx, s));
            Vector2 impact = rt.localRotation * Vector2.Scale(ArtOffset(impactPoint), new Vector2(sx, s));

            start = mouth - nozzle;
            end = aim - impact;
            // 검사가 숨결 길이보다 가까우면 날아가지 않고 입에 붙은 채로 재생
            if (Vector2.Dot((Vector2)(end - start), dir) <= 0f) end = start;
            return true;
        }

        /// <summary>그림 안 비율 위치 → Pivot 기준 로컬 거리 (Preserve Aspect로 실제 그려지는 영역 기준)</summary>
        Vector2 ArtOffset(Vector2 point)
        {
            var r = rt.rect;
            var drawn = DrawnRect(player != null ? player.FrameImage : null, player != null ? player.FirstFrame : null, r, rt.pivot);
            var local = drawn.min + Vector2.Scale(point, drawn.size);
            return local; // rect 좌표는 Pivot이 원점
        }

        /// <summary>드래곤 그림 안의 입 위치 (월드 좌표)</summary>
        bool TryMouthWorld(DragonSpecies species, out Vector3 world)
        {
            world = Vector3.zero;
            if (dragonImage == null || species == null) return false;
            var drt = dragonImage.rectTransform;
            var drawn = DrawnRect(dragonImage, dragonImage.sprite, drt.rect, drt.pivot);
            var local = drawn.min + Vector2.Scale(species.BreathMouthPoint, drawn.size);
            world = drt.TransformPoint(local);
            return true;
        }

        /// <summary>Image가 실제로 그림을 그리는 영역 (Preserve Aspect면 그림 비율로 줄인 영역, Image 계산과 같음)</summary>
        static Rect DrawnRect(Image image, Sprite sprite, Rect r, Vector2 pivot)
        {
            if (image == null || !image.preserveAspect || sprite == null) return r;
            var size = sprite.rect.size;
            if (size.x <= 0f || size.y <= 0f || r.width <= 0f || r.height <= 0f) return r;
            float k = Mathf.Min(r.width / size.x, r.height / size.y);
            var drawn = size * k;
            var min = r.min + (r.size - drawn) * pivot;
            return new Rect(min, drawn);
        }

        void RestoreScene()
        {
            if (!sceneRecorded || rt == null) return;
            rt.anchoredPosition = sceneAnchoredPosition;
            rt.localRotation = sceneRotation;
            rt.localScale = sceneScale;
        }

        Color ColorFor(DragonSpecies species)
        {
            if (species == null) return defaultColor;
            foreach (var t in tints)
                if (t != null && t.reaction == species.PlayerHitReaction) return t.color;
            return defaultColor;
        }

        // ── 테스트 ───────────────────────────
        [ContextMenu("테스트/숨결 보기 (지금 드래곤, 피해 없음)")]
        void TestBreath()
        {
            if (dragonView != null) TestPreview(dragonView.Species);
        }

        /// <summary>테스트: 공격 모션 + 숨결 + 닿는 순간 검사 숨결 반응 (피해 없음)</summary>
        public void TestPreview(DragonSpecies species)
        {
            if (!Application.isPlaying || species == null) return;
            if (dragonView != null) dragonView.ShowAttack();
            Play(species, true);
            if (testHero != null && isActiveAndEnabled) StartCoroutine(HeroReactionAtHit(species));
        }

        IEnumerator HeroReactionAtHit(DragonSpecies species)
        {
            yield return WaitForHit(species, true);
            if (testHero != null) testHero.PlayDragonBreathReaction(species);
        }

#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        void Update()
        {
            if (!testHotkey || dragonView == null || dragonView.Species == null) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.digit5Key.wasPressedThisFrame) TestBreath();
        }
#endif
    }
}
