using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 찍기. 주변 범위 피해를 주고, 일반은 플레이어 가까이(기절 반경) 있는 적만, 강화는 범위 전체를 기절시킨다
    public class SlamSkill : PlayerSkill
    {
        public SlamSkill(PlayerSkillContext context) : base(context)
        {
        }

        public bool TryUse(bool isEnhanced)
        {
            if (!IsReady)
            {
                return false;
            }

            StartCooldown(Context.Data.SlamCooldown);

            Vector2 center = Context.Model.Position;
            float damageRate = (isEnhanced ? Context.Data.EnhancedSlamDamageRate : Context.Data.SlamDamageRate) + Context.Model.SlamDamageBonus;
            float stunDuration = (isEnhanced ? Context.Data.EnhancedSlamStunDuration : Context.Data.SlamStunDuration) + Context.Model.SlamStunBonus;

            List<EnemyController> buffer = Context.EnemyBuffer;
            EnemyRegistry.GetInRadius(center, Context.Data.SlamRadius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                EnemyController enemy = buffer[i];
                bool isStunned = isEnhanced || IsInStunRadius(center, enemy);
                Context.HitEnemy(enemy, damageRate, Context.Data.SlamAggro, isStunned ? stunDuration : 0f);
            }

            buffer.Clear();
            return true;
        }

        private bool IsInStunRadius(Vector2 center, EnemyController enemy)
        {
            return Vector2.Distance(center, enemy.Position) <= Context.Data.SlamStunRadius + enemy.Radius;
        }
    }
}