using UnityEngine;
using UnityEngine.Rendering;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 표시 전용. 다른 모듈의 이벤트를 구독만 하고 로직에는 관여하지 않는다.
    /// 머리 위 어그로 게이지, 도발(!) 아이콘, 기절 아이콘, 피격 플래시, 좌우 반전.
    /// EnemyData.bodySprite가 있으면 그 그림을 bodyHeight 크기로 입히고, animatorController가 있으면 애니메이터로 움직인다.
    /// EnemyData.modelPrefab(파츠가 나뉜 리깅 모델)이 있으면 몸 그림 대신 모델을 만들고 모델의 Animator를 쓴다.
    /// 애니메이터 파라미터(있는 것만 보냄): Speed(float 0~1), Stunned(bool), Attack / Hit / Dead(trigger).
    /// 보스는 패턴 중 Pattern(bool)을 켜고, 시작 때 BossPattern.animatorTrigger에 적힌 트리거를 보낸다.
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

        // 리깅 모델: 바깥 틀(modelRoot)은 크기·반전을 맡고, 안쪽 인스턴스의 Animator는 클립만 재생한다
        Transform modelRoot;
        Animator modelAnimator;
        SpriteRenderer[] modelRenderers;
        Color[] modelBaseColors;
        float modelScale = 1f;
        float modelFacing = 1f;
        bool modelFacesLeft;
        bool modelTinted;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int StunnedHash = Animator.StringToHash("Stunned");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int HitHash = Animator.StringToHash("Hit");
        static readonly int DeadHash = Animator.StringToHash("Dead");
        static readonly int PatternHash = Animator.StringToHash("Pattern");
        bool hasSpeed, hasStunned, hasAttack, hasHit, hasDead, hasPattern;
        bool paramsDirty;

        Animator Anim => modelAnimator != null ? modelAnimator : animator;

        bool Animated
        {
            get
            {
                var anim = Anim;
                if (anim == null || anim.runtimeAnimatorController == null) return false;
                if (paramsDirty && anim.isActiveAndEnabled) ReadParameters();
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
                if (Animated && hasStunned) Anim.SetBool(StunnedHash, s);
            };
            health.Damaged += (_, applied) => { if (applied > 0f) Flash(); };
            health.Died += () => { if (Animated && hasDead) Anim.SetTrigger(DeadHash); HideOverlays(); };

            var bossPatterns = GetComponent<BossPatternModule>();
            if (bossPatterns != null)
            {
                bossPatterns.PatternStarted += OnPatternStarted;
                bossPatterns.PatternEnded += OnPatternEnded;
            }
        }

        // 보스 패턴 시작: Pattern을 켜고 패턴에 적힌 트리거를 보낸다
        void OnPatternStarted(BossPattern pattern)
        {
            if (!Animated) return;
            if (hasPattern) Anim.SetBool(PatternHash, true);
            if (pattern == null || string.IsNullOrEmpty(pattern.animatorTrigger)) return;
            int hash = Animator.StringToHash(pattern.animatorTrigger);
            if (HasTrigger(hash)) Anim.SetTrigger(hash);
            else Debug.LogWarning($"[EnemyView] {pattern.name}의 트리거 '{pattern.animatorTrigger}'가 {Anim.runtimeAnimatorController.name}에 Trigger로 없습니다", this);
        }

        // 패턴이 끝나거나 기절·사망으로 끊기면 Pattern을 끄고, 패턴 중 쓰이지 않고 남은 Attack·Hit 트리거를 지운다
        void OnPatternEnded(BossPattern pattern)
        {
            if (!Animated || !hasPattern) return;
            Anim.SetBool(PatternHash, false);
            if (hasAttack) Anim.ResetTrigger(AttackHash);
            if (hasHit) Anim.ResetTrigger(HitHash);
        }

        // 패턴 트리거는 이름이 데이터에 있으므로 시작할 때 컨트롤러에 있는지 확인한다
        bool HasTrigger(int hash)
        {
            foreach (var p in Anim.parameters)
                if (p.nameHash == hash) return p.type == AnimatorControllerParameterType.Trigger;
            return false;
        }

        public void Setup(EnemyController o, EnemyData data)
        {
            owner = o;
            if (data == enemyData) return;
            enemyData = data;
            ApplySkin(data);
        }

        // 데이터에 모델이 있으면 모델을, 그림이 있으면 그림을 지정 높이로 입힌다. 둘 다 없으면 프리팹의 임시 도형 그대로
        void ApplySkin(EnemyData data)
        {
            if (body == null || data == null) return;
            ClearModel();

            if (data.modelPrefab != null)
            {
                BuildModel(data);
                ApplyAnimator(modelAnimator, data.animatorController);
                return;
            }

            if (SpriteFit.ApplyHeight(body, data.bodySprite, data.bodyHeight))
            {
                baseColor = body.color;
                baseScale = body.transform.localScale;
            }
            ApplyAnimator(animator, data.animatorController);
        }

        // 리깅 모델을 몸 자리에 한 번 만든다(풀에서 재사용되므로 적 하나당 한 번). 파츠 전체 높이를 bodyHeight에 맞춘다
        void BuildModel(EnemyData data)
        {
            body.enabled = false;

            modelRoot = new GameObject("Model").transform;
            modelRoot.SetParent(body.transform.parent, false);
            modelRoot.localPosition = body.transform.localPosition + (Vector3)data.modelOffset;

            var group = modelRoot.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = body.sortingLayerID;
            group.sortingOrder = body.sortingOrder;

            var instance = Instantiate(data.modelPrefab, modelRoot, false);
            instance.transform.localPosition = Vector3.zero;

            modelAnimator = instance.GetComponentInChildren<Animator>(true);
            if (modelAnimator == null) modelAnimator = instance.AddComponent<Animator>();
            modelAnimator.applyRootMotion = false;

            modelRenderers = instance.GetComponentsInChildren<SpriteRenderer>(true);
            modelBaseColors = new Color[modelRenderers.Length];
            for (int i = 0; i < modelRenderers.Length; i++) modelBaseColors[i] = modelRenderers[i].color;

            modelFacesLeft = data.modelFacesLeft;
            modelFacing = 1f;
            modelScale = 1f;
            float height = MeasureModelHeight();
            if (height > 0f && data.bodyHeight > 0f) modelScale = data.bodyHeight / height;
            ApplyModelScale(1f);
        }

        // 기본 자세에서 파츠 전체의 세로 크기(로컬 단위)
        float MeasureModelHeight()
        {
            if (modelRenderers.Length == 0) return 0f;
            bool found = false;
            Bounds bounds = default;
            foreach (var r in modelRenderers)
            {
                if (r.sprite == null) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            float parentScale = modelRoot.lossyScale.y;
            return found && parentScale > 0f ? bounds.size.y / parentScale : 0f;
        }

        // 다른 데이터로 다시 입힐 때 이전 모델을 지운다
        void ClearModel()
        {
            if (modelRoot != null) Destroy(modelRoot.gameObject);
            modelRoot = null;
            modelAnimator = null;
            modelRenderers = null;
            modelBaseColors = null;
            modelTinted = false;
            if (body != null) body.enabled = true;
        }

        // 컨트롤러를 넣는다. 모델은 데이터에 컨트롤러가 없으면 프리팹에 원래 있던 것을 쓴다. 파라미터 목록은 활성 상태에서만 읽히므로 처음 쓸 때 읽는다
        void ApplyAnimator(Animator target, RuntimeAnimatorController controller)
        {
            if (target == null) return;
            if (controller != null || target == animator) target.runtimeAnimatorController = controller;
            hasSpeed = hasStunned = hasAttack = hasHit = hasDead = hasPattern = false;
            paramsDirty = target.runtimeAnimatorController != null;
        }

        // 컨트롤러에 실제로 있는 파라미터만 보내도록 기억해 둔다 (없는 파라미터 경고 방지)
        void ReadParameters()
        {
            paramsDirty = false;
            foreach (var p in Anim.parameters)
            {
                if (p.nameHash == SpeedHash) hasSpeed = p.type == AnimatorControllerParameterType.Float;
                else if (p.nameHash == StunnedHash) hasStunned = p.type == AnimatorControllerParameterType.Bool;
                else if (p.nameHash == AttackHash) hasAttack = p.type == AnimatorControllerParameterType.Trigger;
                else if (p.nameHash == HitHash) hasHit = p.type == AnimatorControllerParameterType.Trigger;
                else if (p.nameHash == DeadHash) hasDead = p.type == AnimatorControllerParameterType.Trigger;
                else if (p.nameHash == PatternHash) hasPattern = p.type == AnimatorControllerParameterType.Bool;
            }
        }

        // 설정창에서 어그로 표시를 켜고 끄면 바로 반영
        void OnEnable() => GameSettings.Changed += RefreshAggroVisibility;
        void OnDisable()
        {
            GameSettings.Changed -= RefreshAggroVisibility;
            RestoreLook();
        }

        // 풀로 돌아가 꺼질 때 색(사망 반투명·피격 색)을 원래대로 돌려 둔다.
        // 다시 켜질 때 Animator가 '그때의 색'을 기본값으로 기억해 매 프레임 덮어쓰므로, 반투명인 채로 꺼지면 다음 스폰에도 반투명이 남는다
        void RestoreLook()
        {
            flashTimer = 0f;
            if (body != null) body.color = baseColor;
            if (modelRoot == null || modelRenderers == null) return;
            for (int i = 0; i < modelRenderers.Length; i++)
                if (modelRenderers[i] != null) modelRenderers[i].color = modelBaseColors[i];
            modelTinted = false;
        }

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
            if (modelRoot != null)
            {
                TintModel(Color.white, 1f);
                ApplyModelScale(1f);
            }
            // 풀에서 다시 나올 때 사망 상태에서 처음 상태로 되돌린다
            if (Animated)
            {
                Anim.Rebind();
                Anim.Update(0f);
            }
        }

        public void PlayAttack()
        {
            if (Animated) { if (hasAttack) Anim.SetTrigger(AttackHash); }
            else punchTimer = 0.12f;
        }

        void Flash()
        {
            flashTimer = hitFlashTime;
            if (Animated && hasHit) Anim.SetTrigger(HitHash);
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

        // 모델 파츠 전체에 색을 곱한다. 원래 색으로 돌아온 뒤에는 다시 쓰지 않는다
        void TintModel(Color tint, float alpha)
        {
            bool plain = tint == Color.white && alpha >= 1f;
            if (plain && !modelTinted) return;
            modelTinted = !plain;
            for (int i = 0; i < modelRenderers.Length; i++)
            {
                var c = modelBaseColors[i] * tint;
                c.a = modelBaseColors[i].a * alpha;
                modelRenderers[i].color = c;
            }
        }

        // 크기 배율 × 공격 튕김 × 좌우 방향
        void ApplyModelScale(float punch)
        {
            float s = modelScale * punch;
            float side = modelFacesLeft ? -modelFacing : modelFacing;
            modelRoot.localScale = new Vector3(s * side, s, 1f);
        }

        void LateUpdate()
        {
            if (body == null || owner == null) return;

            if (owner.Movement != null && Mathf.Abs(owner.Movement.Facing.x) > 0.01f)
            {
                body.flipX = owner.Movement.Facing.x < 0f;
                modelFacing = owner.Movement.Facing.x < 0f ? -1f : 1f;
            }

            if (Animated && hasSpeed && owner.Movement != null && enemyData != null)
            {
                float speed = owner.IsAlive && enemyData.moveSpeed > 0f ? owner.Movement.Velocity.magnitude / enemyData.moveSpeed : 0f;
                Anim.SetFloat(SpeedHash, Mathf.Clamp01(speed));
            }

            if (modelRoot != null)
            {
                UpdateModel();
                return;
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

        // 모델용 피격 플래시·공격 튕김·반전·사망 반투명
        void UpdateModel()
        {
            if (flashTimer > 0f) flashTimer -= Time.deltaTime;
            bool dead = owner.CurrentState == EnemyController.State.Dead;
            TintModel(flashTimer > 0f ? hitFlashColor : Color.white, dead ? 0.4f : 1f);

            float k = 1f;
            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
                k = 1f + 0.15f * Mathf.Sin(Mathf.Clamp01(punchTimer / 0.12f) * Mathf.PI);
            }
            ApplyModelScale(k);
        }
    }
}