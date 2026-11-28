using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 표시 전용. 다른 모듈의 이벤트를 구독만 하고 로직에는 관여하지 않는다.
    /// 머리 위 어그로 게이지, 도발(!) 아이콘, 기절 아이콘, 피격 플래시, 좌우 반전.
    /// EnemyData.bodySprite가 있으면 그 그림을 bodyHeight 크기로 입히고, animatorController가 있으면 애니메이터로 움직인다.
    /// 애니메이터 파라미터(있는 것만 보냄): Speed(float 0~1), Stunned(bool), Attack / Hit / Dead(trigger).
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
        [Tooltip("몸(body)에 붙은 Animator. 컨트롤러는 EnemyData.animatorController로 넣는다")]
        [SerializeField] Animator animator;
        [SerializeField] Color hitFlashColor = new Color(1f, 0.4f, 0.4f);
        [SerializeField] float hitFlashTime = 0.1f;

        EnemyController owner;
        EnemyData enemyData;
        Color baseColor = Color.white;
        float flashTimer;
        float punchTimer;
        Vector3 baseScale = Vector3.one;
        AggroModule aggroModule;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int StunnedHash = Animator.StringToHash("Stunned");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DeadHash = Animator.StringToHash("Dead");
        bool hasSpeed, hasStunned, hasAttack, hasHit, hasDead;
        bool paramsDirty;

        bool Animated
        {
            get
            {
                if (animator == null || animator.runtimeAnimatorController == null) return false;
                if (paramsDirty && animator.isActiveAndEnabled) ReadParameters();
                return true;
            }
        }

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
            status.StunChanged += s =>
            {
                if (stunIcon) stunIcon.SetActive(s);
                if (Animated && hasStunned) animator.SetBool(StunnedHash, s);
            };
            health.Damaged += (_, applied) => { if (applied > 0f) Flash(); };
            health.Died += () => { if (Animated && hasDead) animator.SetTrigger(DeadHash); HideOverlays(); };
        }

        public void Setup(EnemyController o, EnemyData data)
        {
            owner = o;
            if (data == enemyData) return;
            enemyData = data;
            ApplySkin(data);
        }

        // 데이터에 그림이 있으면 지정 높이로 입히고 기준 색·크기를 다시 잡는다. 없으면 프리팹의 임시 도형 그대로. 컨트롤러도 여기서 넣는다
        void ApplySkin(EnemyData data)
        {
            if (body == null || data == null) return;
            if (SpriteFit.ApplyHeight(body, data.bodySprite, data.bodyHeight))
            {
                baseColor = body.color;
                baseScale = body.transform.localScale;
            }
            ApplyAnimator(data.animatorController);
        }

        // 컨트롤러를 넣는다. 파라미터 목록은 활성 상태에서만 읽히므로 처음 쓸 때 읽는다
        void ApplyAnimator(RuntimeAnimatorController controller)
        {
            if (animator == null) return;
            animator.runtimeAnimatorController = controller;
            hasSpeed = hasStunned = hasAttack = hasHit = hasDead = false;
            paramsDirty = controller != null;
        }

        // 컨트롤러에 실제로 있는 파라미터만 보내도록 기억해 둔다 (없는 파라미터 경고 방지)
        void ReadParameters()
        {
            paramsDirty = false;
            foreach (var p in animator.parameters)
            {
                if (p.nameHash == SpeedHash) hasSpeed = p.type == AnimatorControllerParameterType.Float;
                else if (p.nameHash == StunnedHash) hasStunned = p.type == AnimatorControllerParameterType.Bool;
                else if (p.nameHash == AttackHash) hasAttack = p.type == AnimatorControllerParameterType.Trigger;
                else if (p.nameHash == HitHash) hasHit = p.type == AnimatorControllerParameterType.Trigger;
                else if (p.nameHash == DeadHash) hasDead = p.type == AnimatorControllerParameterType.Trigger;
            }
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
                body.transform.localScale = baseScale;
            }
            // 풀에서 다시 나올 때 사망 상태에서 처음 상태로 되돌린다
            if (Animated)
            {
                animator.Rebind();
                animator.Update(0f);
            }
        }

        public void PlayAttack()
        {
            if (Animated) { if (hasAttack) animator.SetTrigger(AttackHash); }
            else punchTimer = 0.12f;
        }

        void Flash()
        {
            flashTimer = hitFlashTime;
            if (Animated && hasHit) animator.SetTrigger(HitHash);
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

            if (Animated && hasSpeed && owner.Movement != null && enemyData != null)
            {
                float speed = owner.IsAlive && enemyData.moveSpeed > 0f ? owner.Movement.Velocity.magnitude / enemyData.moveSpeed : 0f;
                animator.SetFloat(SpeedHash, Mathf.Clamp01(speed));
            }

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