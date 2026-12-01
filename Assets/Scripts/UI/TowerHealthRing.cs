using UnityEngine;
using UnityEngine.UI;

namespace KnightTower.UI
{
    /// <summary>
    /// 타워를 둘러싸는 원형 체력 게이지(월드 공간). HUD 좌상단 타워 링과 같은 모양·색으로, 타워 그림 뒤에 깔아 그린다.
    /// - 체력이 줄면 시계 반대 방향으로 비고, 흰 잔상이 잠시 남았다가 따라온다(WorldHealthBar와 같은 규칙)
    /// - 지름을 0으로 두면 타워 그림 크기에 맞춰 자동으로 정한다
    /// - 같은 오브젝트의 머리 위 체력바(WorldHealthBar)는 겹치므로 기본으로 끈다
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class TowerHealthRing : MonoBehaviour
    {
        [Tooltip("링 그림(가운데가 빈 원). 비우면 링을 만들지 않는다")]
        [SerializeField] Sprite ringSprite;
        [SerializeField] Color fillColor = new Color(1f, 0.86f, 0.1f);
        [SerializeField] Color backColor = new Color(0.12f, 0.12f, 0.12f, 0.75f);
        [SerializeField] Color trailColor = new Color(1f, 1f, 1f, 0.85f);

        [Header("크기 (월드 단위)")]
        [Tooltip("0이면 타워 그림의 큰 쪽 길이 × autoScale")]
        [SerializeField] float diameter = 0f;
        [SerializeField] float autoScale = 1.2f;
        [SerializeField] Vector2 offset = Vector2.zero;
        [Tooltip("타워 그림 기준 그리기 순서. 음수면 타워 그림 뒤(밑)에 깔린다")]
        [SerializeField] int sortingOffset = -1;

        [Header("잔상")]
        [SerializeField] float trailDelay = 0.35f;
        [SerializeField] float trailSpeed = 1.5f;

        [SerializeField] bool hideWorldHealthBar = true;

        Health health;
        Image fill, trail;
        GameObject root;
        SpriteRenderer body;
        bool sized;
        float ratio = 1f, trailRatio = 1f, trailWait;

        void Awake()
        {
            health = GetComponent<Health>();
            health.HpChanged += OnHpChanged;
            health.Died += OnDied;

            if (hideWorldHealthBar)
            {
                var bar = GetComponent<WorldHealthBar>();
                if (bar != null) bar.enabled = false; // Start 전에 꺼서 머리 위 바를 만들지 않게 한다
            }
        }

        void Start()
        {
            if (ringSprite == null) return;
            Build();
            ratio = trailRatio = health.Ratio;
            Apply();
        }

        void OnDestroy()
        {
            if (health == null) return;
            health.HpChanged -= OnHpChanged;
            health.Died -= OnDied;
        }

        // 타워 스킨(그림·크기)은 다른 컴포넌트가 시작할 때 입히므로, 첫 프레임이 끝난 뒤 그림 크기를 재서 맞춘다
        void LateUpdate()
        {
            if (sized || root == null) return;
            sized = true;
            FitToBody();
        }

        void Update()
        {
            if (trail == null || trailRatio <= ratio) return;
            if (trailWait > 0f) trailWait -= Time.deltaTime;
            else trailRatio = Mathf.Max(ratio, trailRatio - trailSpeed * Time.deltaTime);
            trail.fillAmount = trailRatio;
        }

        void OnHpChanged(float current, float max)
        {
            float next = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (next < ratio) trailWait = trailDelay; // 맞았을 때만 잔상
            else trailRatio = next;                  // 회복은 바로
            ratio = next;
            Apply();
        }

        void OnDied()
        {
            ratio = trailRatio = 0f;
            Apply();
        }

        void Apply()
        {
            if (fill == null) return;
            fill.fillAmount = ratio;
            trail.fillAmount = Mathf.Max(ratio, trailRatio);
        }

        // ───────────── 생성 ─────────────

        void Build()
        {
            body = FindTowerSprite();
            root = new GameObject("HealthRing", typeof(RectTransform));
            root.transform.SetParent(transform, false);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            if (body != null)
            {
                canvas.sortingLayerID = body.sortingLayerID;
                canvas.sortingOrder = body.sortingOrder + sortingOffset;
            }
            Part("Back", backColor, false);
            trail = Part("Trail", trailColor, true);
            fill = Part("Fill", fillColor, true);
            FitToBody();
        }

        // 링을 타워 그림 가운데에, 그림의 큰 쪽 길이 × autoScale 크기로 둔다(diameter를 정하면 그 값)
        void FitToBody()
        {
            Vector2 center = (Vector2)transform.position + offset;
            float size = diameter;
            if (body != null)
            {
                Bounds b = body.bounds;
                center = (Vector2)b.center + offset;
                if (size <= 0f) size = Mathf.Max(b.size.x, b.size.y) * autoScale;
            }
            if (size <= 0f) size = 2.5f;

            root.transform.position = new Vector3(center.x, center.y, transform.position.z);
            ((RectTransform)root.transform).sizeDelta = new Vector2(size, size);
        }

        Image Part(string name, Color color, bool filled)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var image = go.GetComponent<Image>();
            image.sprite = ringSprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (filled)
            {
                // HUD 링과 같은 방향: 위에서 시작, 시계 반대 방향으로 채움
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = false;
            }
            return image;
        }

        // 타워 그림 = 자식 중 이름이 Body인 SpriteRenderer(조준 원·빔 등은 제외). 없으면 가장 큰 그림
        SpriteRenderer FindTowerSprite()
        {
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "Body") return r;
            SpriteRenderer best = null;
            float bestArea = 0f;
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.sprite == null) continue;
                float area = r.bounds.size.x * r.bounds.size.y;
                if (area > bestArea) { bestArea = area; best = r; }
            }
            return best;
        }
    }
}
