using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 원거리: 예고 동안 조준선(직선)을 보여주고, 끝나는 순간 그 방향으로 투사체 발사(유도 없음).
    /// 조준 방향은 예고 시작 때 고정 → 조준선을 보고 옆으로 빠지면 피할 수 있다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attacks/Ranged", fileName = "RangedAttack")]
    public class RangedAttack : AttackBehaviour
    {
        public Projectile projectilePrefab;
        [Tooltip("타일/초")] public float projectileSpeed = 8f;
        [Tooltip("최대 비행 거리(타일). 사거리보다 약간 길게")] public float maxDistance = 8f;

        public override bool PlaysStrikeFx => false;

        public override void Strike(EnemyController self, AttackContext ctx)
        {
            if (projectilePrefab == null)
            {
                Debug.LogWarning($"{name}: projectilePrefab이 비어 있어 범위 판정으로 처리합니다.", this);
                float dmg = Damage(self);
                CombatQuery.ForEachAllyInShape(ctx.Shape, ctx.Origin, ctx.Direction,
                    t => t.Damageable?.TakeDamage(DamageInfo.FromEnemy(self.gameObject, dmg)));
                return;
            }

            Vector2 dir = ctx.Direction;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var go = PrefabPool.Get(projectilePrefab.gameObject, ctx.Origin, Quaternion.Euler(0f, 0f, angle));
            go.GetComponent<Projectile>().Launch(self.gameObject, dir, projectileSpeed, maxDistance, Damage(self));
        }
    }
}
