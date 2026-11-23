using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 범위 표시 오브젝트 1개(풀링). 두 가지 용도:
    /// 1) 예고: 흐린 테두리(Base) + 시간에 따라 차오르는 안쪽(Fill). SetProgress로 진행도.
    /// 2) 타격 모션: 모양별 짧은 연출 후 스스로 풀로 돌아간다.
    ///    부채꼴 = 호를 따라 휘두르기 / 직선 = 찌르기 / 원 = 충격파 / 단일 = 대상 위 번쩍
    /// </summary>
    public class AttackVisual : MonoBehaviour
    {
        [SerializeField] MeshFilter baseFilter;
        [SerializeField] MeshRenderer baseRenderer;
        [SerializeField] MeshFilter fillFilter;
        [SerializeField] MeshRenderer fillRenderer;

        enum Mode { Idle, Telegraph, Swing, Thrust, Shockwave }

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int RendererColorId = Shader.PropertyToID("_RendererColor");
        const float SwingBladeAngle = 26f;

        MaterialPropertyBlock block;
        Mode mode;
        AttackShape shape;
        Color color;
        float alpha;
        float elapsed;
        float moveTime;
        float fadeTime;

        void Awake() => block = new MaterialPropertyBlock();

        // ───────────── 예고 ─────────────

        public void ShowTelegraph(AttackShape s, Vector2 origin, Vector2 dir, Color c, float baseAlpha, float fillAlpha)
        {
            mode = Mode.Telegraph;
            shape = s;
            Place(s, origin, dir);
            var mesh = ShapeMesh.Get(s);

            baseFilter.sharedMesh = mesh;
            baseRenderer.enabled = true;
            SetColor(baseRenderer, c, baseAlpha);

            fillFilter.sharedMesh = mesh;
            fillFilter.transform.localRotation = Quaternion.identity;
            fillRenderer.enabled = true;
            SetColor(fillRenderer, c, fillAlpha);
            SetProgress(0f);
        }

        /// <summary>표시 위치만 옮긴다(대상을 따라가는 예고).</summary>
        public void MoveTo(Vector2 anchor) => transform.position = anchor;

        /// <summary>예고 진행도 0~1. 원·부채꼴은 바깥으로, 직선은 앞으로 차오른다.</summary>
        public void SetProgress(float p)
        {
            p = Mathf.Clamp01(p);
            fillFilter.transform.localScale = shape.type == ShapeType.Line
                ? new Vector3(p, 1f, 1f)
                : new Vector3(p, p, 1f);
        }

        // ───────────── 타격 모션 ─────────────

        public void PlayStrike(AttackShape s, Vector2 origin, Vector2 dir, Color c, float strikeAlpha, AttackVisualSettings cfg)
        {
            shape = s;
            color = c;
            alpha = strikeAlpha;
            elapsed = 0f;
            fadeTime = cfg.fadeTime;
            Place(s, origin, dir);
            baseRenderer.enabled = false;
            fillRenderer.enabled = true;
            fillFilter.transform.localRotation = Quaternion.identity;

            if (s.type == ShapeType.Sector && s.angle < 300f)
            {
                mode = Mode.Swing;
                moveTime = cfg.swingTime;
                fillFilter.sharedMesh = ShapeMesh.Sector(s.radius, Mathf.Min(SwingBladeAngle, s.angle));
                fillFilter.transform.localScale = Vector3.one;
            }
            else if (s.type == ShapeType.Line)
            {
                mode = Mode.Thrust;
                moveTime = cfg.thrustTime;
                fillFilter.sharedMesh = ShapeMesh.Rect(s.length, s.width);
                fillFilter.transform.localScale = new Vector3(0f, 1f, 1f);
            }
            else // 원, 360도 부채꼴, 단일
            {
                mode = Mode.Shockwave;
                moveTime = cfg.shockwaveTime;
                fillFilter.sharedMesh = ShapeMesh.Get(s);
                fillFilter.transform.localScale = Vector3.one * 0.3f;
            }
            SetColor(fillRenderer, color, alpha);
            Animate(0f);
        }

        void Update()
        {
            if (mode == Mode.Idle || mode == Mode.Telegraph) return;
            elapsed += Time.deltaTime;
            Animate(elapsed);
            if (elapsed >= moveTime + fadeTime)
            {
                mode = Mode.Idle;
                PrefabPool.Release(gameObject);
            }
        }

        void Animate(float t)
        {
            float move = moveTime > 0f ? Mathf.Clamp01(t / moveTime) : 1f;
            float fade = t <= moveTime ? 1f : 1f - Mathf.Clamp01((t - moveTime) / Mathf.Max(0.001f, fadeTime));
            float eased = 1f - (1f - move) * (1f - move); // ease-out

            switch (mode)
            {
                case Mode.Swing:
                {
                    // 칼날(얇은 부채꼴)이 범위 한쪽 끝에서 반대쪽 끝까지 휩쓴다
                    float half = Mathf.Max(0f, shape.angle * 0.5f - Mathf.Min(SwingBladeAngle, shape.angle) * 0.5f);
                    fillFilter.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(half, -half, eased));
                    break;
                }
                case Mode.Thrust:
                    fillFilter.transform.localScale = new Vector3(eased, 1f - 0.4f * move, 1f);
                    break;
                case Mode.Shockwave:
                {
                    float sc = Mathf.Lerp(0.3f, 1f, eased);
                    fillFilter.transform.localScale = new Vector3(sc, sc, 1f);
                    fade *= 1f - 0.5f * move; // 퍼지면서 옅어짐
                    break;
                }
            }
            SetColor(fillRenderer, color, alpha * fade);
        }

        // ───────────── 공용 ─────────────

        void Place(AttackShape s, Vector2 origin, Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.000001f) dir = Vector2.right;
            dir.Normalize();
            transform.position = s.Anchor(origin, dir);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            transform.localScale = Vector3.one;
        }

        void SetColor(Renderer r, Color c, float a)
        {
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, new Color(c.r, c.g, c.b, a));
            block.SetColor(RendererColorId, Color.white);
            r.SetPropertyBlock(block);
        }

        void OnDisable() => mode = Mode.Idle;
    }
}
