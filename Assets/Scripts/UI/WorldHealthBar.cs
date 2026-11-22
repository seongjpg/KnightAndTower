using UnityEngine;

namespace KnightTower.UI
{
    /// <summary>
    /// 머리 위 체력바. Health가 있는 오브젝트에 붙이면 런타임에 바를 만든다(프리팹 작업 없음).
    /// - 줄어든 만큼 흰색 잔상이 잠깐 남았다가 따라 내려온다
    /// - showWhenFull을 끄면 피해를 입었을 때만 보인다(잡몹 권장)
    /// - 위치·폭은 ITargetable.Radius로 자동 계산(끄면 수동 값)
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] bool showWhenFull = false;
        [SerializeField] Color fillColor = new Color(0.85f, 0.2f, 0.2f);
        [SerializeField] Color backColor = new Color(0f, 0f, 0f, 0.65f);
        [SerializeField] Color trailColor = new Color(1f, 1f, 1f, 0.85f);

        [Header("크기·위치 (타일)")]
        [Tooltip("켜면 몸 반경으로 위치·폭 자동 계산")]
        [SerializeField] bool autoLayout = true;
        [SerializeField] Vector2 offset = new Vector2(0f, 0.6f);
        [SerializeField] float width = 0.8f;
        [SerializeField] float height = 0.09f;
        [SerializeField] int sortingOrder = 13;

        [Header("잔상")]
        [SerializeField] float trailDelay = 0.35f;
        [SerializeField] float trailSpeed = 1.5f;

        Health health;
        Transform root, fillPivot, trailPivot;
        float ratio = 1f, trailRatio = 1f, trailWait;

        public void Configure(bool showFull, Color fill)
        {
            showWhenFull = showFull;
            fillColor = fill;
        }

        void Awake()
        {
            health = GetComponent<Health>();
            health.HpChanged += OnHpChanged;
            health.Died += Refresh;
        }

        void Start()
        {
            Build();
            ratio = trailRatio = health.Ratio;
            Refresh();
        }

        void OnEnable()
        {
            GameSettings.Changed += Refresh;
            // 풀에서 다시 나온 적: 가득 찬 상태로
            if (root == null) return;
            ratio = trailRatio = 1f;
            Refresh();
        }

        void Build()
        {
            if (autoLayout)
            {
                var t = GetComponent<ITargetable>();
                float r = t != null ? t.Radius : 0.4f;
                width = Mathf.Max(0.8f, r * 1.8f);
                offset = new Vector2(0f, r + 0.15f);
            }

            var white = RuntimeSprites.White;
            root = new GameObject("HpBar").transform;
            root.SetParent(transform, false);
            root.localPosition = offset;

            Quad(root, "Back", white, backColor, new Vector3(width + 0.04f, height + 0.04f, 1f), Vector3.zero, sortingOrder);
            trailPivot = Pivot(root, "TrailPivot");
            Quad(trailPivot, "Trail", white, trailColor, new Vector3(width, height, 1f), new Vector3(width * 0.5f, 0f, 0f), sortingOrder + 1);
            fillPivot = Pivot(root, "FillPivot");
            Quad(fillPivot, "Fill", white, fillColor, new Vector3(width, height, 1f), new Vector3(width * 0.5f, 0f, 0f), sortingOrder + 2);
        }

        Transform Pivot(Transform parent, string name)
        {
            var p = new GameObject(name).transform;
            p.SetParent(parent, false);
            p.localPosition = new Vector3(-width * 0.5f, 0f, 0f);
            return p;
        }

        static void Quad(Transform parent, string name, Sprite sprite, Color color, Vector3 scale, Vector3 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        void OnHpChanged(float current, float max)
        {
            float next = max > 0f ? current / max : 0f;
            if (next < ratio) trailWait = trailDelay; // 맞았을 때만 잔상
            else trailRatio = next;                  // 회복은 바로
            ratio = next;
            Refresh();
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            if (trailRatio > ratio)
            {
                if (trailWait > 0f) trailWait -= Time.deltaTime;
                else trailRatio = Mathf.Max(ratio, trailRatio - trailSpeed * Time.deltaTime);
                SetScale(trailPivot, trailRatio);
            }
        }

        void OnDisable() => GameSettings.Changed -= Refresh;

        void Refresh()
        {
            if (root == null) return;
            // showWhenFull = 이 바의 기본 동작(기사·타워 항상). 설정창 "머리 위 체력바"가 덮어쓴다
            bool visible = !health.IsDead && GameSettings.HealthBarVisible(showWhenFull, ratio < 0.999f);
            root.gameObject.SetActive(visible);
            SetScale(fillPivot, ratio);
            SetScale(trailPivot, trailRatio);
        }

        static void SetScale(Transform pivot, float x)
        {
            if (pivot == null) return;
            pivot.localScale = new Vector3(Mathf.Clamp01(x), 1f, 1f);
        }
    }
}
