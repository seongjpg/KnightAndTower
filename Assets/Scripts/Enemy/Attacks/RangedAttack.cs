using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 원거리: 발사 순간의 타겟 위치로 직선 투사체를 쏜다(유도 없음 → 기사가 피할 수 있음).
    /// 타겟은 발사 순간의 Aggro.CurrentTarget(도발이면 플레이어, 아니면 타워).
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attacks/Ranged", fileName = "RangedAttack")]
    public class RangedAttack : AttackBehaviour
    {
        public Projectile projectilePrefab;
        [Tooltip("타일/초")] public float projectileSpeed = 8f;
        [Tooltip("최대 비행 거리(타일). 사거리보다 약간 길게")] public float maxDistance = 8f;
        [Tooltip("발사 위치 오프셋(몸 중심 기준)")] public Vector2 muzzleOffset = new Vector2(0f, 0.2f);

        public override void Execute(EnemyController self, ITargetable target)
        {
            if (projectilePrefab == null)
            {
                Debug.LogWarning($"{name}: projectilePrefab이 비어 있어 근접처럼 처리합니다.", this);
                target.Damageable?.TakeDamage(DamageInfo.FromEnemy(self.gameObject, Damage(self)));
                return;
            }

            Vector2 origin = self.Position + muzzleOffset;
            Vector2 dir = (target.Position - origin).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var go = PrefabPool.Get(projectilePrefab.gameObject, origin, Quaternion.Euler(0f, 0f, angle));
            go.GetComponent<Projectile>().Launch(self.gameObject, dir, projectileSpeed, maxDistance, Damage(self));
        }
    }
}
