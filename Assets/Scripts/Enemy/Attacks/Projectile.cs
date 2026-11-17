using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 적 투사체. 물리 없이 직선 비행하며, 경로상의 타워·플레이어 중 처음 닿은 대상에게 피해.
    /// (방패로 막는 기능은 보류 — 막을 때는 플레이어 Health.damageTakenMultiplier만 적용됨)
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [Tooltip("투사체 자체 판정 반경(타일)")]
        [SerializeField] float hitRadius = 0.15f;

        GameObject source;
        Vector2 direction;
        float speed;
        float remaining;
        float damage;
        bool active;

        public void Launch(GameObject src, Vector2 dir, float spd, float maxDistance, float dmg)
        {
            source = src;
            direction = dir;
            speed = spd;
            remaining = maxDistance;
            damage = dmg;
            active = true;
        }

        void Update()
        {
            if (!active) return;

            float step = speed * Time.deltaTime;
            transform.position = (Vector2)transform.position + direction * step;
            remaining -= step;

            if (TryHit(BattleTargets.Player) || TryHit(BattleTargets.Tower) || remaining <= 0f)
            {
                active = false;
                PrefabPool.Release(gameObject);
            }
        }

        bool TryHit(ITargetable t)
        {
            if (!BattleTargets.IsValid(t)) return false;
            if (Vector2.Distance(transform.position, t.Position) > t.Radius + hitRadius) return false;
            t.Damageable?.TakeDamage(DamageInfo.FromEnemy(source, damage));
            return true;
        }
    }
}
