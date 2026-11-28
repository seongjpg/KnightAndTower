using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 표시 전용. 다른 모듈의 이벤트를 구독만 하고 로직에는 관여하지 않는다.
    /// 머리 위 어그로 게이지, 도발(!) 아이콘, 기절 아이콘, 피격 플래시, 좌우 반전.
    /// EnemyData.bodySprite가 있으면 그 그림을 bodyHeight 크기로 입히고, SpriteMotion이 있으면 코드 움직임(통통 튀기·찌그러짐)을 쓴다.
    /// </summary>
    public class EnemyView : MonoBehaviour, IEnemyModule
    {
        [SerializeField] SpriteRenderer body;
        [Tooltip("어그로 게이지 전체(0이면 숨김)")]
        [SerializeField] GameObject aggroBarRoot;
        [Tooltip("왼쪽 끝 피벗. localScale.x = 비율")]
        [SerializeField] Transform aggroBarFill;
        [SerializeField] GameObject tauntIcon;
        [SerializeField] GameObject stunIcon;
        [Tooltip("있으면 Attack / Hit / Dead 트리거를 보낸다")]
        [SerializeField] Animator animator;
        [Tooltip("있으면 이동 중 통통 튀기·피격 찌그러짐·공격 튕김을 코드로 준다 (크기 연출은 이쪽이 맡는다)")]
        [SerializeField] SpriteMotion motion;
        [SerializeField] Color hitFlashColor = new Color(1f, 0.4f, 0.4f);
        [SerializeField] float hitFlashTime = 0.1f;

        EnemyController owner;
        EnemyData enemyData;
        Color baseColor = Color.white;
        float flashTimer;
        float punchTimer;
        Vector3 baseScale = Vector3.one;
        AggroModule aggroModule;

        void Awake()
        {
            owner = GetComponent<EnemyController>();
            if (body != null)
            {
                baseColor = body.color;
                baseScale = body.transform.localScale;
            }

            var aggro = GetComponent<AggroModule>();
            aggroModule = aggro;
            var status = GetComponent<StatusModule>();
            var health = GetComponent<Health>();
            aggro.GaugeChanged += OnGaugeChanged;
            aggro.TauntChanged += t => { if (tauntIcon) tauntIcon.SetActive(t && GameSettings.ShowAggro); };
            status.StunChanged += s => { if (stunIcon) stunIcon.SetActive(s); };
            health.Damaged += (_, applied) => { if (applied > 0f) Flash(); };
            health.Died += () => { if (animator) animator.SetTrigger("Dead"); if (motion) motion.Stop(); HideOverlays(); };
        }

        public void Setup(EnemyController o, EnemyData data)
        {
            owner = o;
            if (data == enemyData) return;
            enemyData = data;
            ApplySkin(data);
        }

        // 데이터에 그림이 있으면 지정 높이로 입히고 기준 색·크기를 다시 잡는다. 없으면 프리팹의 임시 도형 그대로
        void ApplySkin(EnemyData data)
        {
            if (body == null || data == null) return;
            if (SpriteFit.ApplyHeight(body, data.bodySprite, data.bodyHeight))
            {
                baseColor = body.color;
                baseScale = body.transform.localScale;
            }
            if (motion) motion.Rebase();
        }

        // 설정창에서 어그로 표시를 켜고 끄면 바로 반영
        void OnEnable() => GameSettings.Changed += RefreshAggroVisibility;
        void OnDisable() => GameSettings.Changed -= RefreshAggroVisibility;

        void RefreshAggroVisibility()
        {
            if (aggroModule == null || owner == null || !owner.IsAlive) return;
            OnGaugeChanged(aggroModule.Gauge, aggroModule.Max);
            if (tauntIcon) tauntIcon.SetActive(aggroModule.IsTaunted && GameSettings.ShowAggro);
        }

        public void ResetModule()
        {
            HideOverlays();
            flashTimer = 0f;
            punchTimer = 0f;
            if (body != null)
            {
                body.color = baseColor;
                if (motion) motion.ResetMotion();
                else body.transform.localScale = baseScale;
            }
        }

        public void PlayAttack()
        {
            if (animator) animator.SetTrigger("Attack");
            else if (motion) motion.PlayAction();
            else punchTimer = 0.12f;
        }

        void Flash()
        {
            flashTimer = hitFlashTime;
            if (animator) animator.SetTrigger("Hit");
            if (motion) motion.PlayHit();
        }

        void OnGaugeChanged(float gauge, float max)
        {
            if (aggroBarRoot) aggroBarRoot.SetActive(gauge > 0f && owner != null && owner.IsAlive && GameSettings.ShowAggro);
            if (aggroBarFill)
            {
                var s = aggroBarFill.localScale;
                s.x = max > 0f ? Mathf.Clamp01(gauge / max) : 0f;
                aggroBarFill.localScale = s;
            }
        }

        void HideOverlays()
        {
            if (aggroBarRoot) aggroBarRoot.SetActive(false);
            if (tauntIcon) tauntIcon.SetActive(false);
            if (stunIcon) stunIcon.SetActive(false);
        }

        void LateUpdate()
        {
            if (body == null || owner == null) return;

            if (owner.Movement != null && Mathf.Abs(owner.Movement.Facing.x) > 0.01f)
                body.flipX = owner.Movement.Facing.x < 0f;

            if (motion && owner.Movement != null && enemyData != null && owner.IsAlive)
                motion.SetMoving(enemyData.moveSpeed > 0f ? owner.Movement.Velocity.magnitude / enemyData.moveSpeed : 0f);

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                body.color = flashTimer > 0f ? hitFlashColor : baseColor;
            }

            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
                float k = 1f + 0.15f * Mathf.Sin(Mathf.Clamp01(punchTimer / 0.12f) * Mathf.PI);
                body.transform.localScale = baseScale * k;
            }

            if (owner.CurrentState == EnemyController.State.Dead)
                body.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.4f);
        }
    }
}