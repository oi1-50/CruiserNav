using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CruiserNav
{
    public class CruiserNavigator : MonoBehaviour
    {
        private static readonly Color MainColor = new Color(1f, 0.05f, 0.05f);  // 정문: 빨강
        private static readonly Color FireColor = new Color(0.1f, 0.3f, 1f);    // 후문: 파랑
        private static readonly Color GoalColor = new Color(0.1f, 1f, 0.2f);    // 도착지: 초록
        private const float GroundLift = 0.3f;

        private readonly List<GameObject> drawn = new List<GameObject>();
        private readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        private float timer;
        private int groundMask;

        // 착륙할 때마다 한 번만 계산하는 월드 좌표 경로
        private string cachedLevel;
        private List<Vector3> worldMain, worldFire;

        private void Start() => groundMask = LayerMask.GetMask("Default", "Room", "Colliders");

        private void Update()
        {
            HandleToggleKey();
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Plugin.RefreshInterval.Value;
            Refresh();
        }

        private float lastDrawTime;
        private string status = "";

        // ---------- N키로 켜기/끄기 + 상태 안내 ----------
        private void HandleToggleKey()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb[Plugin.ToggleKey.Value].wasPressedThisFrame) return;

            // 채팅·터미널 입력 중에는 무시
            var player = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.localPlayerController : null;
            if (player != null && (player.isTypingChat || player.inTerminalMenu)) return;

            Plugin.ShowArrows.Value = !Plugin.ShowArrows.Value;
            if (!Plugin.ShowArrows.Value) { Clear(); lastDrawTime = -100f; }
            Refresh();   // 바로 갱신해서 현재 상태(status)를 확정
            timer = Plugin.RefreshInterval.Value;

            // 인게임 폰트에 한글이 없을 수 있어 영어로 표시
            string body = Plugin.ShowArrows.Value ? "Arrows: ON\n" + status : "Arrows: OFF";
            if (HUDManager.Instance != null) HUDManager.Instance.DisplayTip("CruiserNav", body, false);
        }

        private void Refresh()
        {
            // 운전 상태가 잠깐 흔들려도(기어 변경 등) 화살표가 깜빡이지 않도록 1초간 유지
            if (!TryDraw() && Time.time - lastDrawTime > 1f) Clear();
        }

        private bool TryDraw()
        {
            if (!Plugin.ShowArrows.Value) { status = "Off"; return false; }

            var round = StartOfRound.Instance;
            if (round == null || !round.shipHasLanded || round.currentLevel == null)
            {
                cachedLevel = null; status = "Waiting for the ship to land"; return false;
            }

            var player = GameNetworkManager.Instance != null ? GameNetworkManager.Instance.localPlayerController : null;
            if (player == null) { status = "No player"; return false; }
            if (player.isInsideFactory) { status = "Hidden inside the facility"; return false; }

            var cruiser = FindObjectOfType<VehicleController>();
            if (cruiser == null) { status = "No Cruiser found"; return false; }
            if (Plugin.OnlyWhileDriving.Value && !cruiser.localPlayerInControl)
            {
                status = "Get in the Cruiser driver seat to see them"; return false;
            }

            string level = round.currentLevel.PlanetName;
            if (cachedLevel != level) { BuildWorldRoutes(level); cachedLevel = level; }
            if (worldMain == null) { status = "No route data for this moon"; return false; }

            Clear();
            Vector3 pos = cruiser.transform.position;
            DrawFromNearest(worldMain, pos, MainColor);
            if (Plugin.ShowFireExits.Value && worldFire != null) DrawFromNearest(worldFire, pos, FireColor);
            lastDrawTime = Time.time;
            status = "Showing routes";
            return true;
        }

        // ---------- 지도 픽셀 → 게임 좌표 변환 ----------
        // 지도의 '우주선'과 '정문' 두 점을 게임 속 실제 위치에 맞춰
        // 크기·회전·이동(닮음 변환)을 구한다. 좌우 반전 여부는
        // 후문 경로 끝이 실제 비상구에 더 가까운 쪽으로 자동 선택.
        private void BuildWorldRoutes(string level)
        {
            worldMain = worldFire = null;
            var data = RouteDatabase.Find(level);
            if (data == null) { Plugin.Log.LogWarning($"경로 데이터 없음: {level}"); return; }

            var entrances = FindObjectsOfType<EntranceTeleport>().Where(e => e.isEntranceToBuilding).ToList();
            var main = entrances.FirstOrDefault(e => e.entranceId == 0);
            var ship = StartOfRound.Instance.elevatorTransform;
            if (main == null || ship == null) return;

            Vector2 shipW = Flat(ship.position), mainW = Flat(main.transform.position);
            var fires = entrances.Where(e => e.entranceId != 0).Select(e => e.transform.position).ToList();

            bool mirror = false;
            if (fires.Count > 0 && data.FireRoute.Count > 0)
            {
                Vector2 endA = Map(data.FireRoute[data.FireRoute.Count - 1], data, shipW, mainW, false);
                Vector2 endB = Map(data.FireRoute[data.FireRoute.Count - 1], data, shipW, mainW, true);
                mirror = MinDist(endB, fires) < MinDist(endA, fires);
            }

            float refY = ship.position.y;

            // 정문 경로: 지도 좌표 → 게임 좌표, 끝점은 실제 정문에 맞춤
            var mainPts = data.MainRoute.Select(p => Map(p, data, shipW, mainW, mirror)).ToList();
            mainPts.Add(Flat(main.transform.position));
            worldMain = BuildRoute(mainPts, refY);

            // 후문 경로: 끝점은 가까운 실제 비상구에 맞춤
            if (data.FireRoute.Count > 0)
            {
                var firePts = data.FireRoute.Select(p => Map(p, data, shipW, mainW, mirror)).ToList();
                if (fires.Count > 0)
                {
                    Vector2 end = firePts[firePts.Count - 1];
                    Vector3 nearest = fires.OrderBy(f => Vector2.Distance(Flat(f), end)).First();
                    if (Vector2.Distance(Flat(nearest), end) < 25f) firePts.Add(Flat(nearest));
                }
                worldFire = BuildRoute(firePts, refY);
            }
            Plugin.Log.LogInfo($"{level}: 경로 변환 완료 (mirror={mirror})");
        }

        private static Vector2 Map(Vector2 px, MapRoute d, Vector2 shipW, Vector2 mainW, bool mirror)
        {
            // 이미지 y축은 아래로 증가 → 기본은 뒤집어서 사용
            Vector2 P(Vector2 v) => mirror ? v : new Vector2(v.x, -v.y);
            Vector2 sp = P(d.Ship), mp = P(d.Main), p = P(px);
            Vector2 a = CDiv(mainW - shipW, mp - sp);   // 크기+회전
            return CMul(a, p - sp) + shipW;
        }

        // 경로를 1.5m 간격으로 촘촘히 나눈 뒤, 점마다 바닥 높이를 맞춘다.
        // (점 사이를 직선으로 이으면 바위·벽을 뚫고 지나가기 때문)
        private List<Vector3> BuildRoute(List<Vector2> pts, float refY)
        {
            const float step = 1.5f;
            var dense = new List<Vector2>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                for (int k = 0; k < n; k++) dense.Add(Vector2.Lerp(a, b, (float)k / n));
            }
            dense.Add(pts[pts.Count - 1]);

            // 1) 점마다 지면 높이 측정
            var ys = new List<float>();
            float y = refY;
            foreach (var p in dense) { y = GroundY(p, y); ys.Add(y); }

            // 2) 앞뒤 점 중 가장 높은 지면 기준으로 띄움 → 언덕·경사에서 선이 땅속에 묻혀 끊겨 보이는 것 방지
            var list = new List<Vector3>();
            for (int i = 0; i < dense.Count; i++)
            {
                float top = ys[i];
                if (i > 0) top = Mathf.Max(top, ys[i - 1]);
                if (i < ys.Count - 1) top = Mathf.Max(top, ys[i + 1]);
                list.Add(new Vector3(dense[i].x, top + GroundLift, dense[i].y));
            }
            return list;
        }

        // ---------- 그리기 ----------
        private void DrawFromNearest(List<Vector3> route, Vector3 pos, Color color)
        {
            // 트럭에서 가장 가까운 경로 지점부터 끝까지만 표시
            int bestSeg = 0; float bestD = float.MaxValue; Vector3 bestP = route[0];
            for (int i = 0; i < route.Count - 1; i++)
            {
                Vector3 p = ClosestOnSegment(route[i], route[i + 1], pos);
                float d = Vector3.Distance(Flat3(p), Flat3(pos));
                if (d < bestD) { bestD = d; bestSeg = i; bestP = p; }
            }
            var pts = new List<Vector3> { bestP };
            pts.AddRange(route.Skip(bestSeg + 1));
            if (pts.Count < 2) return;

            var line = MakeLine(color, 0.25f);
            line.positionCount = pts.Count;
            line.SetPositions(pts.ToArray());
            DrawArrows(pts, color);
            DrawGoal(pts[pts.Count - 1]);
        }

        private void DrawArrows(List<Vector3> pts, Color color)
        {
            float spacing = Mathf.Max(1f, Plugin.ArrowSpacing.Value), carry = spacing;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                float seg = Vector3.Distance(a, b);
                Vector3 dir = (b - a).normalized;
                float d = carry;
                for (; d < seg; d += spacing) DrawArrowHead(a + dir * d, dir, color);
                carry = d - seg;
            }
        }

        private void DrawArrowHead(Vector3 pos, Vector3 dir, Color color)
        {
            Vector3 f = new Vector3(dir.x, 0f, dir.z).normalized;
            if (f == Vector3.zero) return;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            var lr = MakeLine(color, 0.2f);
            lr.positionCount = 3;
            lr.SetPositions(new[] { pos - f * 0.8f + r * 0.6f, pos, pos - f * 0.8f - r * 0.6f });
        }

        private void DrawGoal(Vector3 c)
        {
            const int n = 24;
            var lr = MakeLine(GoalColor, 0.3f);
            lr.loop = true;
            lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float t = i * Mathf.PI * 2f / n;
                lr.SetPosition(i, c + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * 1.5f);
            }
        }

        private LineRenderer MakeLine(Color color, float width)
        {
            var go = new GameObject("CruiserNavLine");
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            drawn.Add(go);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.widthMultiplier = width;
            lr.material = GetMaterial(color);
            lr.startColor = lr.endColor = color;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private Material GetMaterial(Color c)
        {
            if (mats.TryGetValue(c, out var m)) return m;
            var shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            m = new Material(shader) { color = c };
            if (m.HasProperty("_UnlitColor")) m.SetColor("_UnlitColor", c);
            return mats[c] = m;
        }

        // ---------- 유틸 ----------
        // 1차: 직전 높이 근처에서 측정 / 2차: 언덕·절벽으로 솟아 있으면 더 높은 곳에서 다시 측정
        private float GroundY(Vector2 p, float prevY)
        {
            if (Cast(p, prevY + 4f, 14f, out float y)) return y;
            if (Cast(p, prevY + 25f, 50f, out y) && Mathf.Abs(y - prevY) < 8f) return y;
            return prevY;
        }

        private bool Cast(Vector2 p, float fromY, float dist, out float y)
        {
            if (Physics.Raycast(new Vector3(p.x, fromY, p.y), Vector3.down, out var hit, dist, groundMask, QueryTriggerInteraction.Ignore)
                && hit.normal.y > 0.3f)   // 거의 수직인 벽만 제외
            {
                y = hit.point.y;
                return true;
            }
            y = 0f;
            return false;
        }

        private static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return a + ab * t;
        }

        private static float MinDist(Vector2 p, List<Vector3> pts) => pts.Min(q => Vector2.Distance(p, Flat(q)));
        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        private static Vector3 Flat3(Vector3 v) => new Vector3(v.x, 0f, v.z);
        private static Vector2 CMul(Vector2 a, Vector2 b) => new Vector2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x);
        private static Vector2 CDiv(Vector2 a, Vector2 b) { float d = b.sqrMagnitude; return new Vector2((a.x * b.x + a.y * b.y) / d, (a.y * b.x - a.x * b.y) / d); }

        private void Clear()
        {
            foreach (var go in drawn) if (go != null) Destroy(go);
            drawn.Clear();
        }

        private void OnDestroy() => Clear();
    }
}
