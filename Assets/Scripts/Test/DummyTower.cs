using KnightTower.Audio;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Testing
{
    /// <summary>
    /// [테스트용] 타워 대역. 진짜 타워를 만들면 같은 ITargetable/Health 구조로 교체.
    /// 사거리 제한 없이 가장 가까운 적을 골라 처치할 때까지 고정 공격(기획서 2.2, 4.1).
    /// 공격 중인 적 머리 위에 표식, 발사 때 화살 궤적 + 대상 위 번쩍.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DummyTower : MonoBehaviour, ITargetable
    {
        [SerializeField] float radius = 1f;
        public float attack = 25f;
        [Tooltip("회/초")] public float attackSpeed = 1f;
        [SerializeField] LineRenderer shotLine;
        [Tooltip("표식 색")] [SerializeField] Color markerColor = new Color(1f, 0.9f, 0.2f);
        [Tooltip("타워 소리 묶음(기본 공격 + 특수능력)")] public TowerSoundSet sounds;

        Health health;
        float cooldown;
        float lineTimer;
        EnemyController target;
        SpriteRenderer marker;

        public Vector2 Position => transform.position;
        public float Radius => radius;
        public bool IsAlive => health != null && !health.IsDead;
        public TargetKind Kind => TargetKind.Tower;
        public IDamageable Damageable => health;
        /// <summary>지금 공격 중인 적(UI·표식용)</summary>
        public EnemyController CurrentTarget => target;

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

            // 처치할 때까지 고정, 죽으면 다시 가장 가까운 적
            if (target == null || !target.IsAlive) target = EnemyRegistry.GetClosest(Position);

            cooldown -= Time.deltaTime;
            if (cooldown <= 0f && target != null)
            {
                Vector2 at = target.Position;
                target.Health.TakeDamage(DamageInfo.FromTower(gameObject, attack));
                cooldown = 1f / Mathf.Max(0.01f, attackSpeed);
                ShowShot(at);
                if (sounds != null) sounds.PlayAttack(transform.position);
                AttackFx.PlayStrike(AttackShape.Single(0.45f), at, Vector2.right, Team.Ally, TelegraphStyle.Strong);
            }

            if (shotLine != null && lineTimer > 0f)
            {
                lineTimer -= Time.deltaTime;
                if (lineTimer <= 0f) shotLine.enabled = false;
            }
        }

        void LateUpdate()
        {
            bool show = IsAlive && target != null && target.IsAlive;
            if (show && marker == null) marker = CreateMarker();
            if (marker == null) return;
            marker.enabled = show;
            if (show)
            {
                marker.transform.position = target.Position + Vector2.up * (target.Radius + 1f);
                marker.transform.localScale = Vector3.one * (0.22f + 0.04f * Mathf.Sin(Time.time * 10f));
            }
        }

        SpriteRenderer CreateMarker()
        {
            var cfg = AttackVisualSettings.Instance;
            if (cfg == null || cfg.targetMarkerSprite == null) return null;
            var go = new GameObject("TowerTargetMarker");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cfg.targetMarkerSprite;
            sr.color = markerColor;
            sr.sortingOrder = 15;
            return sr;
        }

        void OnDestroy()
        {
            if (marker != null) Destroy(marker.gameObject);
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
