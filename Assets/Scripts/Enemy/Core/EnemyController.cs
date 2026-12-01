using System;
using KnightTower.Audio;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 적의 두뇌. 상태머신만 돌리고 실제 기능은 모듈에 맡긴다.
    /// 상태: 추격 ⇄ 공격, 기절, 패턴(보스), 사망.
    /// 어그로는 상태를 바꾸지 않는다 — 추격/공격이 매 프레임 Aggro.CurrentTarget을 읽을 뿐이다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health), typeof(AggroModule), typeof(MovementModule))]
    [RequireComponent(typeof(StatusModule))]
    public class EnemyController : MonoBehaviour, ITargetable
    {
        public enum State { Inactive, Chase, Attack, Stunned, Pattern, Dead }

        [SerializeField] EnemyData data;
        [Tooltip("사망 연출 후 풀로 돌아가기까지(초)")]
        [SerializeField] float despawnDelay = 0.4f;
        [Tooltip("공격 상태에서 추격으로 돌아갈 때의 여유 거리(떨림 방지)")]
        [SerializeField] float rangeHysteresis = 0.2f;

        public EnemyData Data => data;
        public State CurrentState { get; private set; } = State.Inactive;

        public Health Health { get; private set; }
        public AggroModule Aggro { get; private set; }
        public MovementModule Movement { get; private set; }
        public StatusModule Status { get; private set; }
        public BossPatternModule Boss { get; private set; }
        public EnemyView View { get; private set; }

        /// <summary>(이전 상태, 새 상태)</summary>
        public event Action<State, State> StateChanged;

        /// <summary>현재 공격 진행(예고/후딜). 이벤트 구독용</summary>
        public AttackRunner Attack => attack;

        IEnemyModule[] modules;
        readonly AttackRunner attack = new AttackRunner();
        float attackCooldown;
        float despawnTimer;

        // ITargetable
        public Vector2 Position => Movement != null ? Movement.Position : (Vector2)transform.position;
        public float Radius => data != null ? data.bodyRadius : 0.35f;
        public bool IsAlive => CurrentState != State.Dead && CurrentState != State.Inactive;
        public TargetKind Kind => TargetKind.Enemy;
        public IDamageable Damageable => Health;

        void Awake()
        {
            Health = GetComponent<Health>();
            Aggro = GetComponent<AggroModule>();
            Movement = GetComponent<MovementModule>();
            Status = GetComponent<StatusModule>();
            Boss = GetComponent<BossPatternModule>();
            View = GetComponent<EnemyView>();
            modules = GetComponents<IEnemyModule>();

            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            Aggro.TauntChanged += t => EnemyEvents.RaiseTauntChanged(this, t);
        }

        void Start()
        {
            // 풀 없이 씬에 직접 놓은 경우(테스트) 자동 초기화
            if (CurrentState == State.Inactive && data != null && GetComponent<PooledObject>() == null)
                Init(data);
        }

        /// <summary>스폰 직후 호출. 모든 수치와 모듈을 초기화한다.</summary>
        public void Init(EnemyData enemyData)
        {
            if (enemyData != null) data = enemyData;
            if (data == null)
            {
                Debug.LogError($"{name}: EnemyData가 없습니다.", this);
                return;
            }

            attack.Cancel();
            Health.Init(data.maxHp);
            foreach (var m in modules)
            {
                m.Setup(this, data);
                m.ResetModule();
            }
            attackCooldown = 0f;
            SetState(State.Chase);
            EnemyRegistry.Add(this);
            EnemyEvents.RaiseSpawned(this);
        }

        /// <summary>피해 없이 어그로만 올릴 때(방패 도발 등). 적 배율은 AggroModule에서 곱한다.</summary>
        public void AddAggro(float amount) { if (IsAlive) Aggro.AddAggro(amount); }

        void Update()
        {
            float dt = Time.deltaTime;

            if (CurrentState == State.Dead)
            {
                despawnTimer -= dt;
                if (despawnTimer <= 0f) Despawn();
                return;
            }
            if (CurrentState == State.Inactive) return;

            Status.Tick(dt);
            Aggro.Tick(dt);
            attackCooldown -= dt;

            // 1) 기절: 예고 중인 공격과 보스 패턴(돌진 포함)이 끊긴다
            if (Status.IsStunned)
            {
                attack.Cancel();
                if (Boss != null) Boss.Interrupt();
                Movement.Stop();
                SetState(State.Stunned);
                Movement.Tick(dt);
                return;
            }

            // 2) 공격 진행 중(예고/후딜): 끝날 때까지 제자리. 대상이 범위를 벗어나도 그대로 휘두른다
            if (attack.Busy)
            {
                SetState(State.Attack);
                Movement.Stop();
                attack.Tick(dt);
                Movement.Tick(dt);
                return;
            }

            // 3) 보스 패턴
            if (Boss != null && (Boss.IsRunning || Boss.TryStartPattern()))
            {
                SetState(State.Pattern);
                Movement.Tick(dt);
                return;
            }

            // 4) 추격 / 공격 시작
            var target = Aggro.CurrentTarget;
            if (!BattleTargets.IsValid(target))
            {
                Movement.Stop();
                Movement.Tick(dt);
                return;
            }

            float edgeDistance = BattleTargets.EdgeDistance(target, Position) - Radius;
            float reach = data.attackRange + (CurrentState == State.Attack ? rangeHysteresis : 0f);

            if (edgeDistance <= reach)
            {
                SetState(State.Attack);
                Movement.Stop();
                Movement.FaceTowards(target.Position);
                if (attackCooldown <= 0f && data.attackBehaviour != null) BeginAttack(target);
            }
            else
            {
                SetState(State.Chase);
                Movement.MoveTowards(target.Position);
            }

            Movement.Tick(dt);
        }

        /// <summary>예고 시작. 위치·방향·범위는 이 순간 고정된다.</summary>
        void BeginAttack(ITargetable target)
        {
            var behaviour = data.attackBehaviour;
            bool single = behaviour.IsSingleTarget(this);
            var ctx = new AttackContext
            {
                Self = this,
                Target = target,
                Origin = Position,
                Direction = (target.Position - Position).normalized,
                // 단일 공격: 대상 발밑에 몸보다 조금 큰 원 표식. 사각 벽(타워)은 맞는 벽 지점에 이 적 크기의 표식
                Shape = single ? AttackShape.Single((target is ISurfaceTarget ? Radius : target.Radius) + 0.25f) : data.attackShape,
            };
            attackCooldown = data.attackInterval;
            if (data.attackWindup > 0f) data.windupSound.PlayAt(ctx.Origin);
            // 설정창 "몬스터 공격 예고"를 반영. 보스 예고는 항상 데이터대로(진하게)
            var style = data.isBoss ? data.telegraphStyle : GameSettings.ResolveMobTelegraph(data.telegraphStyle);
            attack.Begin(ctx.Shape, single ? MarkPoint(target) : ctx.Origin, ctx.Direction, data.attackWindup, data.attackRecover,
                Team.Enemy, style, behaviour.PlaysStrikeFx, () =>
                {
                    if (!IsAlive) return;
                    data.attackSound.PlayAt(Position);
                    behaviour.Strike(this, ctx);
                    if (View != null) View.PlayAttack();
                },
                single ? (Func<Vector2>)(() => BattleTargets.IsValid(target) ? MarkPoint(target) : Position) : null);
        }

        // 단일 공격 표식 위치. 원형 대상은 중심, 타워 벽은 이 적에게 가장 가까운 벽 위의 점
        Vector2 MarkPoint(ITargetable target) =>
            target is ISurfaceTarget ? BattleTargets.ClosestPoint(target, Position) : target.Position;

        void OnDamaged(DamageInfo info, float applied)
        {
            if (!IsAlive) return;
            if (info.AggroAmount > 0f) Aggro.AddAggro(info.AggroAmount);
            if (info.StunDuration > 0f) Status.ApplyStun(info.StunDuration);
            if (info.Knockback != Vector2.zero && Status.CanBeKnockedBack) Movement.ApplyKnockback(info.Knockback);
        }

        void OnDied()
        {
            attack.Cancel();
            if (Boss != null) Boss.Interrupt();
            Movement.Stop();
            SetState(State.Dead);
            EnemyRegistry.Remove(this);
            EnemyEvents.RaiseDied(this);
            despawnTimer = despawnDelay;
        }

        /// <summary>(테스트) 보상·사망 이벤트 없이 즉시 풀로 돌려보낸다.</summary>
        public void DespawnSilently()
        {
            attack.Cancel();
            if (Boss != null) Boss.Interrupt();
            EnemyRegistry.Remove(this);
            Despawn();
        }

        void Despawn()
        {
            SetState(State.Inactive);
            PrefabPool.Release(gameObject);
        }

        void OnDisable()
        {
            attack.Cancel();
            EnemyRegistry.Remove(this);
            if (CurrentState != State.Inactive) SetState(State.Inactive);
        }

        void SetState(State next)
        {
            if (CurrentState == next) return;
            var prev = CurrentState;
            CurrentState = next;
            StateChanged?.Invoke(prev, next);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (data == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.bodyRadius + data.attackRange);
        }
#endif
    }
}