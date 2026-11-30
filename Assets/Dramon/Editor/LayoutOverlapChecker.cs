using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Dramon.EditorTools
{
    /// <summary>
    /// Play 중 지금 화면에서 UI끼리(그리고 드래곤·검사 그림, 숲 칸과) 겹치는 곳과 칸 밖으로 넘치는 글자를 찾아
    /// Console과 Logs/Dramon_LayoutCheck.txt에 적는다. 해상도를 바꿔 가며 다시 실행해 확인용으로 써요.
    /// 화면에 실제로 그려지는 그림·글자만 재요 (투명한 판, 꺼진 오브젝트는 빼고).
    /// </summary>
    public static class LayoutOverlapChecker
    {
        const string LogPath = "Logs/Dramon_LayoutCheck.txt";

        // 구역: 경로 끝부분 → 이름. 위에 있는 것이 먼저 잡혀요 (자식 구역은 부모 구역에서 빠져요)
        static readonly (string path, string label)[] Zones =
        {
            // 결투 화면
            ("HealthWindow/Block", "드래곤 방어"),
            ("HealthWindow/Intent", "드래곤 예고"),
            ("HealthWindow/DragonStatus", "드래곤 상태 아이콘"),
            ("Panel/HealthWindow/HealthText", "드래곤 체력 숫자"),
            ("Panel/HealthWindow", "드래곤 체력 창"),
            ("PlayerHealthWindow/Block", "플레이어 방어"),
            ("PlayerHealthWindow/PlayerStatus", "플레이어 상태 아이콘"),
            ("Panel/PlayerHealthWindow", "플레이어 체력 창"),
            ("Panel/MessageWindow", "메시지 창"),
            ("Panel/BossNameBand", "보스 이름 띠"),
            ("Battle/BattleLogPanel", "로그 창"),
            ("Battle/Energy", "에너지"),
            ("Battle/DrawPile", "뽑을 더미"),
            ("Battle/DiscardPile", "버린 더미"),
            ("Battle/EndTurnButton", "턴 종료"),
            ("Panel/LootWindow", "전리품 창"),
            ("DragonSide/Dragon", "드래곤 그림"),
            ("PlayerSide/Hero", "검사 그림"),
            ("Tooltip/Window", "설명 창"),
            // 숲 화면
            ("TopBar/LemonCounter", "레몬 수"),
            ("TopBar/TimerPanel", "타이머"),
            ("TopBar/PhasePanel", "단계 이름"),
            ("TopBar/MaterialPanel", "재료 수"),
            ("TopBar/TokenPanel", "증표 수"),
            ("TopBar/ShopButton", "상점 버튼"),
            ("HUD Canvas/TopBar", "위쪽 막대"),
            ("HUD Canvas/StageLabel", "스테이지 표시"),
            ("HUD Canvas/RewardPenaltyLabel", "보상 감소 표시"),
            ("MarkingToast/Window", "빈칸 알림"),
            ("HUD Canvas/ToolIndicator", "도구 표시"),
            ("LootWindow/AmbushNote", "기습 안내"),
        };

        // 겹쳐도 되는 짝 (그림 위 UI가 아니라 원래 같이 쓰는 것)
        static readonly (string a, string b)[] Allowed =
        {
            ("위쪽 막대", "레몬 수"), ("위쪽 막대", "타이머"), ("위쪽 막대", "단계 이름"), ("위쪽 막대", "재료 수"), ("위쪽 막대", "증표 수"), ("위쪽 막대", "상점 버튼"),
        };

        static readonly HashSet<string> ForestLabels = new HashSet<string>
            { "레몬 수", "타이머", "단계 이름", "재료 수", "증표 수", "상점 버튼", "위쪽 막대", "스테이지 표시", "도구 표시", "보상 감소 표시", "빈칸 알림" };

        static bool DuelScreenVisible()
        {
            var screen = Object.FindAnyObjectByType<DuelScreenUI>();
            var panel = screen != null ? screen.transform.Find("Panel") : null;
            return panel != null && panel.gameObject.activeInHierarchy;
        }

        class Zone
        {
            public string label;
            public Rect rect;
            public bool hoveredCard;
            public Vector2[] quad; // 기울어진 손패 카드의 실제 네 모서리 (없으면 rect 그대로)
        }

        [MenuItem("Dramon/점검 - 화면 겹침·글자 넘침 찾기 (Play 중, 지금 화면) #F9")] // Shift+F9 (F9만 누르면 Unity 프로파일러 단축키와 겹쳐요)
        public static void Check()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Dramon", "Play 중에 확인하고 싶은 화면을 띄운 뒤 실행해 주세요.", "확인");
                return;
            }
            var zones = new List<Zone>();
            var overflow = new List<string>();
            float scale = 1f;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                scale = canvas.scaleFactor;
                Collect(canvas.transform, canvas.transform, null, zones);
                foreach (var t in canvas.GetComponentsInChildren<Text>(false)) CheckText(t, overflow);
            }
            AddHandCards(zones);
            if (DuelScreenVisible()) zones.RemoveAll(z => ForestLabels.Contains(z.label)); // 결투 화면이 숲 화면을 다 덮어요
            else AddBoard(zones);

            var sb = new StringBuilder();
            sb.AppendLine($"== {System.DateTime.Now:HH:mm:ss} 화면 {Screen.width}×{Screen.height} (UI 배율 {scale:0.##}) ==");
            int found = 0;
            for (int i = 0; i < zones.Count; i++)
            for (int j = i + 1; j < zones.Count; j++)
            {
                var a = zones[i]; var b = zones[j];
                if (a.label == b.label || IsAllowed(a.label, b.label)) continue;
                if (a.label.StartsWith("손패 카드") && b.label.StartsWith("손패 카드")) continue;
                if ((a.hoveredCard || b.hoveredCard))
                {
                    // 마우스를 올린 카드는 턴 종료·에너지만 가리면 안 돼요
                    var other = a.hoveredCard ? b : a;
                    if (other.label != "턴 종료" && other.label != "에너지") continue;
                }
                var o = Overlap(a, b);
                if (o.width < scale || o.height < scale) continue; // 1 UI px 미만은 닿은 것으로 봄
                found++;
                sb.AppendLine($"겹침: {a.label} ↔ {b.label}  ({o.width / scale:0}×{o.height / scale:0} UI px, 위치 {o.x / scale:0},{o.y / scale:0})");
            }
            if (found == 0) sb.AppendLine("겹침 없음");
            if (overflow.Count == 0) sb.AppendLine("글자 넘침 없음");
            else foreach (var line in overflow) sb.AppendLine(line);
            sb.AppendLine("구역: " + string.Join(", ", ZoneSummary(zones, scale)));
            var under = UnderMouse();
            if (under != null) sb.AppendLine("마우스 아래 UI (앞쪽부터): " + under);

            Debug.Log("[Dramon 겹침 점검]\n" + sb);
            Directory.CreateDirectory("Logs");
            File.AppendAllText(LogPath, sb.ToString() + "\n");
        }

        static IEnumerable<string> ZoneSummary(List<Zone> zones, float scale)
        {
            foreach (var z in zones)
                if (!z.label.StartsWith("손패 카드") || z.hoveredCard)
                    yield return $"{z.label}[{z.rect.xMin / scale:0}..{z.rect.xMax / scale:0}, {z.rect.yMin / scale:0}..{z.rect.yMax / scale:0}]";
        }

        static bool IsAllowed(string a, string b)
        {
            foreach (var (x, y) in Allowed) if ((x == a && y == b) || (x == b && y == a)) return true;
            return false;
        }

        static void Collect(Transform t, Transform canvasRoot, Zone current, List<Zone> zones)
        {
            if (!t.gameObject.activeInHierarchy) return;
            if (t.GetComponent<CardView>() != null) return; // 손패 카드는 따로
            string label = ZoneOf(Path(t, canvasRoot));
            if (label != null)
            {
                current = new Zone { label = label, rect = Rect.zero };
                zones.Add(current);
            }
            if (current != null && t.TryGetComponent<Graphic>(out var g) && Visible(g))
            {
                var r = DrawnRect(g);
                current.rect = current.rect == Rect.zero ? r : Union(current.rect, r);
            }
            for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i), canvasRoot, current, zones);
            if (label != null && current.rect == Rect.zero) zones.Remove(current);
        }

        static string ZoneOf(string path)
        {
            foreach (var (p, label) in Zones) if (path.EndsWith(p)) return label;
            return null;
        }

        static string Path(Transform t, Transform root)
        {
            var sb = new StringBuilder(t.name);
            for (var p = t.parent; p != null && p != root.parent; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        static bool Visible(Graphic g)
        {
            if (!g.enabled || g.canvasRenderer.cull) return false;
            if (g.color.a * g.canvasRenderer.GetInheritedAlpha() < 0.05f) return false;
            if (g is Text text && string.IsNullOrWhiteSpace(text.text)) return false;
            if (g is Image img && img.sprite == null && g.color.a < 0.05f) return false;
            return true;
        }

        /// <summary>그려지는 화면 사각형 (글자는 실제 글자 크기, 비율 유지 그림은 그림 크기)</summary>
        static Rect DrawnRect(Graphic g)
        {
            var rt = g.rectTransform;
            var r = rt.rect;
            if (g is Image img && img.sprite != null && (img.type == Image.Type.Simple || img.type == Image.Type.Filled))
            {
                if (img.preserveAspect)
                {
                    float sa = img.sprite.rect.width / img.sprite.rect.height, ra = r.width / r.height;
                    if (sa > ra) { float h = r.width / sa; r = new Rect(r.x, r.y + (r.height - h) * 0.5f, r.width, h); }
                    else { float w = r.height * sa; r = new Rect(r.x + (r.width - w) * 0.5f, r.y, w, r.height); }
                }
                r = OpaquePart(img.sprite, r); // 그림의 투명한 가장자리는 빼고
            }
            else if (g is Text text)
            {
                float w = Mathf.Min(r.width, text.preferredWidth), h = Mathf.Min(r.height, text.preferredHeight);
                if (text.horizontalOverflow == HorizontalWrapMode.Overflow) w = text.preferredWidth;
                if (text.verticalOverflow == VerticalWrapMode.Overflow) h = text.preferredHeight;
                float x = r.x + (r.width - w) * AlignX(text.alignment), y = r.y + (r.height - h) * AlignY(text.alignment);
                r = new Rect(x, y, w, h);
            }
            return WorldToScreen(rt, r);
        }

        /// <summary>스프라이트 메시(Tight)의 꼭짓점으로 실제 그림이 있는 부분만 (FullRect면 그대로)</summary>
        static Rect OpaquePart(Sprite sprite, Rect r)
        {
            var verts = sprite.vertices;
            if (verts == null || verts.Length == 0) return r;
            float ppu = sprite.pixelsPerUnit;
            var sr = sprite.rect;
            float x0 = 1f, y0 = 1f, x1 = 0f, y1 = 0f;
            foreach (var v in verts)
            {
                float fx = (v.x * ppu + sprite.pivot.x) / sr.width, fy = (v.y * ppu + sprite.pivot.y) / sr.height;
                x0 = Mathf.Min(x0, fx); y0 = Mathf.Min(y0, fy); x1 = Mathf.Max(x1, fx); y1 = Mathf.Max(y1, fy);
            }
            x0 = Mathf.Clamp01(x0); y0 = Mathf.Clamp01(y0); x1 = Mathf.Clamp01(x1); y1 = Mathf.Clamp01(y1);
            if (x1 <= x0 || y1 <= y0) return r;
            return new Rect(r.x + r.width * x0, r.y + r.height * y0, r.width * (x1 - x0), r.height * (y1 - y0));
        }

        static float AlignX(TextAnchor a) => (int)a % 3 * 0.5f;
        static float AlignY(TextAnchor a) => 1f - (int)a / 3 * 0.5f;

        static Rect WorldToScreen(RectTransform rt, Rect local)
        {
            var c = new Vector3[]
            {
                rt.TransformPoint(new Vector3(local.xMin, local.yMin)), rt.TransformPoint(new Vector3(local.xMax, local.yMin)),
                rt.TransformPoint(new Vector3(local.xMin, local.yMax)), rt.TransformPoint(new Vector3(local.xMax, local.yMax)),
            };
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in c) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        static void AddHandCards(List<Zone> zones)
        {
            var hand = Object.FindAnyObjectByType<HandView>();
            if (hand == null || !hand.isActiveAndEnabled) return;
            int n = 0;
            foreach (var view in hand.GetComponentsInChildren<CardView>(false))
            {
                var rt = (RectTransform)view.transform;
                bool hovered = rt.localScale.x > 0.33f; // 마우스를 올린 카드는 크게 그려져요
                zones.Add(new Zone { label = hovered ? "손패 카드(마우스 올림)" : $"손패 카드 {++n}", rect = WorldToScreen(rt, rt.rect), hoveredCard = hovered, quad = Corners(rt) });
            }
        }

        static void AddBoard(List<Zone> zones)
        {
            var board = Object.FindAnyObjectByType<ForestBoard>();
            var cam = Camera.main;
            if (board == null || cam == null || !board.isActiveAndEnabled || board.Width == 0) return;
            var phase = Object.FindAnyObjectByType<GamePhaseController>();
            if (phase != null && phase.Phase != GamePhase.LemonMarking && phase.Phase != GamePhase.SwordHunt && phase.Phase != GamePhase.MarkingComplete) return;
            var b = board.WorldBounds;
            var p0 = cam.WorldToScreenPoint(b.min);
            var p1 = cam.WorldToScreenPoint(b.max);
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            var r = Intersect(Rect.MinMaxRect(p0.x, p0.y, p1.x, p1.y), screen);
            if (r.width > 0) zones.Add(new Zone { label = "숲 칸", rect = r });
        }

        static void CheckText(Text t, List<string> list)
        {
            if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.resizeTextForBestFit) return;
            if (t.color.a * t.canvasRenderer.GetInheritedAlpha() < 0.05f) return;
            var r = t.rectTransform.rect;
            bool wrapH = t.horizontalOverflow == HorizontalWrapMode.Wrap, truncV = t.verticalOverflow == VerticalWrapMode.Truncate;
            string problem = null;
            if (!wrapH && t.preferredWidth > r.width + 2f) problem = $"가로로 넘침 ({t.preferredWidth:0} > {r.width:0})";
            else if (t.preferredHeight > r.height + 2f) problem = truncV ? $"아래가 잘림 ({t.preferredHeight:0} > {r.height:0})" : $"세로로 넘침 ({t.preferredHeight:0} > {r.height:0})";
            if (problem == null) return;
            if (t.GetComponentInParent<HandView>() != null && t.transform.lossyScale.x < 0.3f) { } // 작은 손패 카드도 그대로 적음
            string text = t.text.Replace("\n", " ");
            if (text.Length > 24) text = text.Substring(0, 24) + "…";
            list.Add($"글자 넘침: {Path(t.transform, t.canvas.rootCanvas.transform)} \"{text}\" — {problem}");
        }

        /// <summary>마우스 아래에서 클릭·설명 창을 받는 UI (앞쪽부터 5개). 설명 창이 안 뜰 때 무엇이 가리는지 찾기용</summary>
        static string UnderMouse()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (es == null || mouse == null) return null;
            var data = new UnityEngine.EventSystems.PointerEventData(es) { position = mouse.position.ReadValue() };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(data, hits);
            var names = new List<string>();
            for (int i = 0; i < hits.Count && i < 5; i++) names.Add(Path(hits[i].gameObject.transform, hits[i].gameObject.transform.root));
            var result = names.Count > 0 ? string.Join(" > ", names) : "(없음)";
            return result;
        }

        static Vector2[] Corners(RectTransform rt)
        {
            var r = rt.rect;
            return new Vector2[]
            {
                rt.TransformPoint(new Vector3(r.xMin, r.yMin)), rt.TransformPoint(new Vector3(r.xMax, r.yMin)),
                rt.TransformPoint(new Vector3(r.xMax, r.yMax)), rt.TransformPoint(new Vector3(r.xMin, r.yMax)),
            };
        }

        /// <summary>두 구역이 겹치는 부분의 사각형. 기울어진 카드는 네 모서리 모양 그대로 잘라서 재요</summary>
        static Rect Overlap(Zone a, Zone b)
        {
            if (a.quad == null && b.quad == null) return Intersect(a.rect, b.rect);
            if (a.quad != null && b.quad != null) return Intersect(a.rect, b.rect);
            var quad = a.quad ?? b.quad;
            var box = a.quad != null ? b.rect : a.rect;
            var poly = new List<Vector2>(quad);
            poly = Clip(poly, p => p.x >= box.xMin, (p, q) => Lerp(p, q, (box.xMin - p.x) / (q.x - p.x)));
            poly = Clip(poly, p => p.x <= box.xMax, (p, q) => Lerp(p, q, (box.xMax - p.x) / (q.x - p.x)));
            poly = Clip(poly, p => p.y >= box.yMin, (p, q) => Lerp(p, q, (box.yMin - p.y) / (q.y - p.y)));
            poly = Clip(poly, p => p.y <= box.yMax, (p, q) => Lerp(p, q, (box.yMax - p.y) / (q.y - p.y)));
            if (poly.Count < 3) return Rect.zero;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in poly) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        static Vector2 Lerp(Vector2 p, Vector2 q, float t) => p + (q - p) * t;

        /// <summary>다각형을 한 변(안쪽 판정)으로 자르기 (Sutherland–Hodgman)</summary>
        static List<Vector2> Clip(List<Vector2> poly, System.Func<Vector2, bool> inside, System.Func<Vector2, Vector2, Vector2> cross)
        {
            var result = new List<Vector2>();
            for (int i = 0; i < poly.Count; i++)
            {
                var cur = poly[i];
                var prev = poly[(i + poly.Count - 1) % poly.Count];
                bool curIn = inside(cur), prevIn = inside(prev);
                if (curIn)
                {
                    if (!prevIn) result.Add(cross(prev, cur));
                    result.Add(cur);
                }
                else if (prevIn) result.Add(cross(prev, cur));
            }
            return result;
        }

        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        static Rect Intersect(Rect a, Rect b)
        {
            float x0 = Mathf.Max(a.xMin, b.xMin), y0 = Mathf.Max(a.yMin, b.yMin), x1 = Mathf.Min(a.xMax, b.xMax), y1 = Mathf.Min(a.yMax, b.yMax);
            return x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : Rect.zero;
        }
    }
}
