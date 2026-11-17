using KnightTower.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI
{
    /// <summary>
    /// 화면 HUD(기획서 7장 배치). 빈 오브젝트에 붙이면 Canvas를 런타임에 만든다(프리팹 작업 없음).
    ///   중앙 상단: 타워 HP(크게)   그 아래: 보스 HP(보스가 있을 때만)
    ///   좌하단: 기사 HP             좌상단: 웨이브 / 남은 적
    /// 대상은 BattleTargets·EnemyRegistry에서 매 프레임 찾으므로 연결할 필드가 없다.
    /// </summary>
    public class BattleHUD : MonoBehaviour
    {
        [SerializeField] Color towerColor = new Color(0.95f, 0.75f, 0.25f);
        [SerializeField] Color knightColor = new Color(0.3f, 0.8f, 0.4f);
        [SerializeField] Color bossColor = new Color(0.85f, 0.2f, 0.2f);
        [SerializeField] int fontSize = 22;

        class Bar
        {
            public GameObject Root;
            public RectTransform Fill, Trail;
            public Text Label, Value;
            public float Ratio = 1f, TrailRatio = 1f, TrailWait;
        }

        Bar tower, knight, boss;
        Text waveText;
        Font font;
        WaveManager waves;
        EnemyController currentBoss;

        void Start()
        {
            font = LoadFont();
            var canvas = BuildCanvas();
            tower = BuildBar(canvas, "Tower", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(720f, 28f), towerColor);
            boss = BuildBar(canvas, "Boss", new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 22f), bossColor);
            knight = BuildBar(canvas, "Knight", new Vector2(0f, 0f), new Vector2(40f, 50f), new Vector2(360f, 22f), knightColor);
            waveText = BuildText(canvas, "Wave", new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(500f, 40f), TextAnchor.UpperLeft);
            boss.Root.SetActive(false);
#if UNITY_2023_1_OR_NEWER
            waves = FindFirstObjectByType<WaveManager>();
#else
            waves = FindObjectOfType<WaveManager>();
#endif
        }

        void Update()
        {
            if (tower == null) return;

            UpdateBar(tower, HealthOf(BattleTargets.Tower), "타워");
            UpdateBar(knight, HealthOf(BattleTargets.Player), "기사");

            if (currentBoss == null || !currentBoss.IsAlive) currentBoss = FindBoss();
            boss.Root.SetActive(currentBoss != null);
            if (currentBoss != null) UpdateBar(boss, currentBoss.Health, currentBoss.Data.displayName);

            if (waves != null)
                waveText.text = $"WAVE {Mathf.Max(1, waves.CurrentWave)} / {waves.WaveCount}    남은 적 {waves.RemainingEnemies}";
            else
                waveText.text = $"적 {EnemyRegistry.Count}";
        }

        // ───────────── 갱신 ─────────────

        void UpdateBar(Bar bar, Health h, string label)
        {
            bar.Root.SetActive(h != null);
            if (h == null) return;

            float r = h.Ratio;
            if (r < bar.Ratio) bar.TrailWait = 0.35f;
            else if (r > bar.Ratio) bar.TrailRatio = r;
            bar.Ratio = r;

            if (bar.TrailRatio > r)
            {
                if (bar.TrailWait > 0f) bar.TrailWait -= Time.deltaTime;
                else bar.TrailRatio = Mathf.Max(r, bar.TrailRatio - 1.2f * Time.deltaTime);
            }

            SetFill(bar.Fill, r);
            SetFill(bar.Trail, bar.TrailRatio);
            bar.Label.text = label;
            bar.Value.text = $"{Mathf.CeilToInt(h.Current)} / {Mathf.CeilToInt(h.MaxHp)}";
        }

        static void SetFill(RectTransform rt, float r)
        {
            rt.anchorMax = new Vector2(Mathf.Clamp01(r), 1f);
        }

        static Health HealthOf(ITargetable t)
        {
            var c = t as Component;
            return c != null ? c.GetComponent<Health>() : null;
        }

        static EnemyController FindBoss()
        {
            var list = EnemyRegistry.Alive;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Data != null && list[i].Data.isBoss) return list[i];
            return null;
        }

        // ───────────── 생성 ─────────────

        RectTransform BuildCanvas()
        {
            var go = new GameObject("BattleHUD_Canvas");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        Bar BuildBar(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var bar = new Bar();
            var root = Rect(parent, name + "Bar", anchor, anchor, pos, size);
            bar.Root = root.gameObject;

            Img(root, "Back", new Color(0f, 0f, 0f, 0.7f), new Vector2(-3f, -3f), new Vector2(3f, 3f));
            bar.Trail = Img(root, "Trail", new Color(1f, 1f, 1f, 0.8f), Vector2.zero, Vector2.zero);
            bar.Fill = Img(root, "Fill", color, Vector2.zero, Vector2.zero);

            bar.Label = BuildText(root, "Label", new Vector2(0f, 1f), new Vector2(0f, 4f), new Vector2(size.x, 30f), TextAnchor.LowerLeft);
            bar.Value = BuildText(root, "Value", new Vector2(1f, 1f), new Vector2(0f, 4f), new Vector2(size.x, 30f), TextAnchor.LowerRight);
            ((RectTransform)bar.Label.transform).pivot = new Vector2(0f, 0f);
            ((RectTransform)bar.Value.transform).pivot = new Vector2(1f, 0f);
            return bar;
        }

        /// <summary>부모를 꽉 채우는 Image. 왼쪽 기준이라 anchorMax.x로 길이를 조절한다.</summary>
        static RectTransform Img(RectTransform parent, string name, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        Text BuildText(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, TextAnchor align)
        {
            var rt = Rect(parent, name, anchor, anchor, pos, size);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = align;
            text.color = Color.white;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            return text;
        }

        static RectTransform Rect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>한글이 나오도록 OS 폰트 사용(윈도우 맑은 고딕, 맥 애플 SD 고딕).</summary>
        Font LoadFont()
        {
            var f = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Arial" }, fontSize);
            return f;
        }
    }
}
