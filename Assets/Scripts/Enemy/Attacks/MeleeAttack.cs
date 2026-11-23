using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 근접 공격.
    /// - 일반 몬스터: 예고를 시작할 때의 어그로 대상(도발이면 기사, 아니면 타워) 한 명만 때린다.
    ///   예고가 끝나는 순간 대상이 사거리 밖으로 빠져 있으면 빗나간다.
    /// - 보스: 범위 공격. 타격 순간 범위(예고와 같은 모양) 안의 타워·기사 모두에게 피해.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Attacks/Melee", fileName = "MeleeAttack")]
    public class MeleeAttack : AttackBehaviour
    {
        [Tooltip("보스가 아닌 몬스터는 어그로 대상 한 명만 때린다")]
        public bool singleTargetForNonBoss = true;

        [Tooltip("단일 공격: 타격 순간 사거리에 더해 주는 여유(타일). 0이면 사거리를 벗어나는 즉시 빗나감")]
        public float reachLeeway = 0.35f;

        [Tooltip("단일 공격: 빗나갈 수 있는가. 끄면 예고가 끝나면 대상이 어디 있든 맞는다")]
        public bool canMiss = true;

        public override bool IsSingleTarget(EnemyController self) =>
            singleTargetForNonBoss && self.Data != null && !self.Data.isBoss;

        public override void Strike(EnemyController self, AttackContext ctx)
        {
            float dmg = Damage(self);
            var source = self.gameObject;

            if (IsSingleTarget(self))
            {
                var target = ctx.Target;
                if (!BattleTargets.IsValid(target)) return;
                if (canMiss)
                {
                    float edge = Vector2.Distance(self.Position, target.Position) - self.Radius - target.Radius;
                    if (edge > self.Data.attackRange + reachLeeway) return; // 빠져나감 → 빗나감
                }
                target.Damageable?.TakeDamage(DamageInfo.FromEnemy(source, dmg));
                return;
            }

            CombatQuery.ForEachAllyInShape(ctx.Shape, ctx.Origin, ctx.Direction,
                t => t.Damageable?.TakeDamage(DamageInfo.FromEnemy(source, dmg)));
        }
    }
}
