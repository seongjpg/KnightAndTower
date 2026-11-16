using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>근접: 사거리 안의 타겟에게 즉시 피해.</summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attacks/Melee", fileName = "MeleeAttack")]
    public class MeleeAttack : AttackBehaviour
    {
        public override void Execute(EnemyController self, ITargetable target)
        {
            target.Damageable?.TakeDamage(DamageInfo.FromEnemy(self.gameObject, Damage(self)));
        }
    }
}
