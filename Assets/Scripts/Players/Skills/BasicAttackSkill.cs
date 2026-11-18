using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 기본 공격. 조준 방향 부채꼴 안에서 가장 가까운 적 1명을 친다
    public class BasicAttackSkill : PlayerSkill
    {
        public BasicAttackSkill(PlayerSkillContext context) : base(context)
        {
        }

        public bool TryUse()
        {
            if (!IsReady)
            {
                return false;
            }

            StartCooldown(Context.Data.BasicCooldown);
            EnemyController target = FindTarget();

            if (target != null)
            {
                Context.HitEnemy(target, Context.Data.BasicDamageRate, Context.Data.BasicAggro);
            }

            return true;
        }

        private EnemyController FindTarget()
        {
            Vector2 origin = Context.Model.Position;
            Vector2 aim = Context.Model.AimDirection;
            float range = Context.Data.BasicRange;
            float halfAngle = Context.Data.BasicHalfAngle;
            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;
            EnemyController best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < alive.Count; i++)
            {
                EnemyController enemy = alive[i];
                Vector2 toEnemy = enemy.Position - origin;
                float edgeDistance = toEnemy.magnitude - enemy.Radius;

                if (edgeDistance > range || edgeDistance >= bestDistance)
                {
                    continue;
                }

                if (toEnemy.sqrMagnitude > Mathf.Epsilon && Vector2.Angle(aim, toEnemy) > halfAngle)
                {
                    continue;
                }

                bestDistance = edgeDistance;
                best = enemy;
            }

            return best;
        }
    }
}