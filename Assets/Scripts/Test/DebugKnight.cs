using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Testing
{
    /// <summary>
    /// [테스트용] 적 시스템 검증을 위한 최소 기사. 진짜 플레이어를 만들면 삭제.
    /// 수치는 기획서 3.3/3.4 기준. 패시브는 없음.
    ///   WASD 이동 / 좌클릭 기본 공격(+30) / 우클릭 유지 방패(피해 50%↓, 반경 3 도발 +100)
    ///   E 찍기(반경 2, +50, 기절 1초) / Shift 랜스 어택(마우스 방향 직선 4, +50)
    ///   T 모든 적 기절 2초 / N 진행 중 웨이브를 건너뛰고 다음 웨이브 / B 보스 웨이브로 / J 보스 HP 10% 깎기 (디버그)
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DebugKnight : MonoBehaviour, ITargetable
    {
        [Header("능력치")]
        [SerializeField] float radius = 0.4f;
        public float attack = 8f;
        [Tooltip("타일/초")] public float moveSpeed = 4f;
        [Tooltip("어그로 획득 배율(강화당 +25%)")] public float aggroGain = 1f;

        [Header("기본 공격")]
        [SerializeField] float basicRange = 1.7f;
        [SerializeField] float basicCooldown = 0.3f;
        [Header("방패")]
        [SerializeField] float shieldTauntRadius = 3f;
        [SerializeField] float shieldMaxHold = 5f;
        [SerializeField] float shieldCooldown = 5f;
        [Header("찍기")]
        [SerializeField] float slamRadius = 2f;
        [SerializeField] float slamStun = 1f;
        [SerializeField] float slamCooldown = 6f;
        [Header("랜스 어택")]
        [SerializeField] float lanceLength = 4f;
        [SerializeField] float lanceWidth = 1f;
        [SerializeField] float lanceCooldown = 8f;

        [Header("표시")]
        [SerializeField] GameObject shieldVisual;

        Health health;
        WaveManager waves;
        float basicCd, shieldCd, slamCd, lanceCd, shieldHeldTime;
        bool shielding;
        readonly List<EnemyController> buffer = new List<EnemyController>();

        public Vector2 Position => transform.position;
        public float Radius => radius;
        public bool IsAlive => health != null && !health.IsDead;
        public TargetKind Kind => TargetKind.Player;
        public IDamageable Damageable => health;

        void Awake()
        {
            health = GetComponent<Health>();
            health.Died += () => Debug.Log("[Knight] 사망 — 패배");
#if UNITY_2023_1_OR_NEWER
            waves = FindFirstObjectByType<WaveManager>();
#else
            waves = FindObjectOfType<WaveManager>();
#endif
        }

        void OnEnable() => BattleTargets.RegisterPlayer(this);
        void OnDisable() => BattleTargets.Unregister(this);

        void Update()
        {
            HandleDebugKeys(); // 기사가 죽어도 디버그 키는 동작
            if (!IsAlive) return;
            float dt = Time.deltaTime;
            basicCd -= dt; slamCd -= dt; lanceCd -= dt;
            if (!shielding) shieldCd -= dt;

            UpdateShield(dt);

            Vector2 move = DebugInput.Move();
            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = moveSpeed * (shielding ? 0.5f : 1f);
            transform.position = (Vector2)transform.position + move * speed * dt;

            if (DebugInput.AttackPressed && basicCd <= 0f) BasicAttack();
            if (DebugInput.SlamPressed && slamCd <= 0f) Slam();
            if (DebugInput.LancePressed && lanceCd <= 0f) Lance();

        }

        void HandleDebugKeys()
        {
            if (DebugInput.StunAllPressed)
                foreach (var e in EnemyRegistry.Alive) e.Status.ApplyStun(2f);
            if (DebugInput.NextWavePressed)
            {
                if (waves != null) waves.SkipToNextWave();
                else Debug.LogWarning("[Debug] 씬에 WaveManager가 없습니다.");
            }
            if (DebugInput.BossWavePressed && waves != null) waves.JumpToBossWave();
            if (DebugInput.HurtBossPressed) HurtBoss();
        }

        // (디버그) 보스 최대 HP의 10% 피해 — 포효(50%/25%) 확인용. 어그로는 쌓지 않는다.
        void HurtBoss()
        {
            for (int i = EnemyRegistry.Count - 1; i >= 0; i--)
            {
                var e = EnemyRegistry.Alive[i];
                if (!e.Data.isBoss) continue;
                e.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, e.Health.MaxHp * 0.1f, 0f));
                Debug.Log($"[Debug] 보스 HP {e.Health.Current:0}/{e.Health.MaxHp:0} ({e.Health.Ratio:P0})");
            }
        }

        void UpdateShield(float dt)
        {
            bool held = DebugInput.ShieldHeld;
            if (!shielding && held && shieldCd <= 0f)
            {
                shielding = true;
                shieldHeldTime = 0f;
                health.damageTakenMultiplier = 0.5f;
                // 드는 순간 도발: 반경 3 안의 적 어그로 +100
                EnemyRegistry.GetInRadius(Position, shieldTauntRadius, buffer);
                foreach (var e in buffer) e.AddAggro(100f * aggroGain);
                AttackFx.PlayStrike(AttackShape.Circle(shieldTauntRadius), Position, Vector2.right, Team.Ally, TelegraphStyle.Faint);
            }
            else if (shielding)
            {
                shieldHeldTime += dt;
                if (!held || shieldHeldTime >= shieldMaxHold)
                {
                    shielding = false;
                    health.damageTakenMultiplier = 1f;
                    shieldCd = shieldCooldown;
                }
            }
            if (shieldVisual != null) shieldVisual.SetActive(shielding);
        }

        void BasicAttack()
        {
            EnemyController best = null;
            float bestDist = float.MaxValue;
            foreach (var e in EnemyRegistry.Alive)
            {
                float d = Vector2.Distance(Position, e.Position) - e.Radius;
                if (d <= basicRange && d < bestDist) { bestDist = d; best = e; }
            }
            if (best == null) return;
            AttackFx.PlayStrike(AttackShape.Sector(basicRange + radius, 100f), Position, best.Position - Position,
                Team.Ally, TelegraphStyle.Strong);
            best.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, attack, 30f * aggroGain));
            basicCd = basicCooldown;
        }

        void Slam()
        {
            AttackFx.PlayStrike(AttackShape.Circle(slamRadius), Position, Vector2.right, Team.Ally, TelegraphStyle.Strong);
            EnemyRegistry.GetInRadius(Position, slamRadius, buffer);
            foreach (var e in buffer)
                e.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, attack * 1.5f, 50f * aggroGain, slamStun));
            slamCd = slamCooldown;
            // 기획서: 기절은 "랜스가 꽂힌 지점의 적"만. 테스트 편의상 범위 전체에 걸었다.
        }

        void Lance()
        {
            Vector2 dir = DebugInput.MouseWorld() - Position;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            dir.Normalize();
            var shape = AttackShape.Line(lanceLength, lanceWidth);
            AttackFx.PlayStrike(shape, Position, dir, Team.Ally, TelegraphStyle.Strong);
            EnemyRegistry.GetInShape(shape, Position, dir, buffer);
            foreach (var e in buffer)
                e.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, attack * 1.5f, 50f * aggroGain));
            lanceCd = lanceCooldown;
        }
    }
}
