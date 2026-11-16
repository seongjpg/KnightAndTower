using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Testing
{
    /// <summary>
    /// [테스트용] 타워 대역. 진짜 타워를 만들면 같은 ITargetable/Health 구조로 교체.
    /// 사거리 제한 없이 가장 가까운 적을 자동 공격(기획서 2.2, 4.2).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DummyTower : MonoBehaviour, ITargetable
    {
        [SerializeField] float radius = 1f;
        public float attack = 25f;
        [Tooltip("회/초")] public float attackSpeed = 1f;
        [SerializeField] LineRenderer shotLine;

        Health health;
        float cooldown;
        float lineTimer;

        public Vector2 Position => transform.position;
        public float Radius => radius;
        public bool IsAlive => health != null && !health.IsDead;
        public TargetKind Kind => TargetKind.Tower;
        public IDamageable Damageable => health;

        void Awake()
        {
            health = GetComponent<Health>();
            health.Died += () => Debug.Log("[Tower] 파괴 — 패배");
        }

        void OnEnable() => BattleTargets.RegisterTower(this);
        void OnDisable() => BattleTargets.Unregister(this);

        void Update()
        {
            if (!IsAlive) return;

            cooldown -= Time.deltaTime;
            if (cooldown <= 0f)
            {
                var target = EnemyRegistry.GetClosest(Position);
                if (target != null)
                {
                    target.Health.TakeDamage(DamageInfo.FromTower(gameObject, attack));
                    cooldown = 1f / Mathf.Max(0.01f, attackSpeed);
                    ShowShot(target.Position);
                }
            }

            if (shotLine != null && lineTimer > 0f)
            {
                lineTimer -= Time.deltaTime;
                if (lineTimer <= 0f) shotLine.enabled = false;
            }
        }

        void ShowShot(Vector2 to)
        {
            if (shotLine == null) return;
            shotLine.enabled = true;
            shotLine.SetPosition(0, transform.position);
            shotLine.SetPosition(1, to);
            lineTimer = 0.08f;
        }
    }
}
