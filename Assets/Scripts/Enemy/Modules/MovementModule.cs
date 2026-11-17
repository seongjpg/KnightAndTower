using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 직선 이동 + 적끼리 약한 밀어내기(separation) + 넉백.
    /// 맵이 평야라 길찾기 없이 타겟 방향으로 곧장 간다.
    /// </summary>
    public class MovementModule : MonoBehaviour, IEnemyModule
    {
        [Header("겹침 방지")]
        [SerializeField] float separationRadius = 0.7f;
        [SerializeField] float separationStrength = 1.5f;
        [Header("넉백")]
        [Tooltip("넉백 속도 감쇠(유닛/초²)")]
        [SerializeField] float knockbackDamping = 12f;

        EnemyController owner;
        float baseSpeed;
        Vector2 desiredDir;
        float speedOverride = -1f;
        bool ignoreSeparation;
        Vector2 knockbackVelocity;

        public Vector2 Position => transform.position;
        public Vector2 Facing { get; private set; } = Vector2.down;
        public Vector2 Velocity { get; private set; }
        public float BaseSpeed => baseSpeed;
        /// <summary>외부 이동속도 배율(둔화 등 확장용)</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        public void Setup(EnemyController o, EnemyData data)
        {
            owner = o;
            baseSpeed = data.moveSpeed;
        }

        public void ResetModule()
        {
            desiredDir = Vector2.zero;
            speedOverride = -1f;
            ignoreSeparation = false;
            knockbackVelocity = Vector2.zero;
            Velocity = Vector2.zero;
            SpeedMultiplier = 1f;
        }

        public void MoveTowards(Vector2 point)
        {
            Vector2 d = point - Position;
            desiredDir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.zero;
            if (desiredDir != Vector2.zero) Facing = desiredDir;
            speedOverride = -1f;
            ignoreSeparation = false;
        }

        /// <summary>정해진 방향·속도로 이동(보스 돌진). 겹침 방지 무시.</summary>
        public void MoveDirection(Vector2 dir, float speed)
        {
            desiredDir = dir.normalized;
            if (desiredDir != Vector2.zero) Facing = desiredDir;
            speedOverride = speed;
            ignoreSeparation = true;
        }

        public void Stop()
        {
            desiredDir = Vector2.zero;
            speedOverride = -1f;
            ignoreSeparation = false;
        }

        public void FaceTowards(Vector2 point)
        {
            Vector2 d = point - Position;
            if (d.sqrMagnitude > 0.0001f) Facing = d.normalized;
        }

        public void ApplyKnockback(Vector2 velocity) => knockbackVelocity += velocity;

        public void Tick(float dt)
        {
            float speed = speedOverride >= 0f ? speedOverride : baseSpeed * SpeedMultiplier;
            Vector2 v = desiredDir * speed;
            if (!ignoreSeparation) v += Separation() * separationStrength;
            v += knockbackVelocity;
            knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, knockbackDamping * dt);

            Velocity = v;
            if (v != Vector2.zero) transform.position = (Vector2)transform.position + v * dt;
        }

        Vector2 Separation()
        {
            Vector2 push = Vector2.zero;
            Vector2 me = Position;
            var list = EnemyRegistry.Alive;
            for (int i = 0; i < list.Count; i++)
            {
                var other = list[i];
                if (other == owner) continue;
                Vector2 diff = me - other.Position;
                float dist = diff.magnitude;
                float range = separationRadius + (other.Radius - 0.35f); // 큰 적(보스)은 더 멀리 밀어냄
                if (dist <= 0.0001f || dist >= range) continue;
                push += diff / dist * (1f - dist / range);
            }
            return push;
        }
    }
}
