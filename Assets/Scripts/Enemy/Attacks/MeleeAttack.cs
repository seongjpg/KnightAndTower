using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 근접: 타격 순간 범위(예고와 같은 모양) 안에 있는 타워·기사 모두에게 피해.
    /// 예고를 보고 범위 밖으로 피하면 안 맞는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attacks/Melee", fileName = "MeleeAttack")]
    public class MeleeAttack : AttackBehaviour
    {
        public override void Strike(EnemyController self, AttackContext ctx)
        {
            float dmg = Damage(self);
            var source = self.gameObject;
            CombatQuery.ForEachAllyInShape(ctx.Shape, ctx.Origin, ctx.Direction,
                t => t.Damageable?.TakeDamage(DamageInfo.FromEnemy(source, dmg)));
        }
    }
}
