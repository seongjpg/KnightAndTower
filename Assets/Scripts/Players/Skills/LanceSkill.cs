using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 랜스 어택. 제자리에서 조준 방향 직선 범위의 모든 적을 찌른다. 강화 시 길고 넓고 강해진다
    public class LanceSkill : PlayerSkill
    {
        public LanceSkill(PlayerSkillContext context) : base(context)
        {
        }

        public Vector2 LastOrigin { get; private set; }
        public Vector2 LastDirection { get; private set; }
        public float LastLength { get; private set; }
        public float LastWidth { get; private set; }

        public bool TryUse(bool isEnhanced)
        {
            if (!IsReady)
            {
                return false;
            }

            StartCooldown(Context.Model.GetLanceCooldown(Context.Data.LanceCooldown));

            LastOrigin = Context.Model.Position;
            LastDirection = Context.Model.AimDirection;
            LastLength = isEnhanced ? Context.Data.EnhancedLanceLength : Context.Data.LanceLength;
            LastWidth = isEnhanced ? Context.Data.EnhancedLanceWidth : Context.Data.LanceWidth;
            float damageRate = isEnhanced ? Context.Data.EnhancedLanceDamageRate : Context.Data.LanceDamageRate;

            List<EnemyController> buffer = Context.EnemyBuffer;
            buffer.Clear();
            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

            for (int i = 0; i < alive.Count; i++)
            {
                if (IsInLine(alive[i]))
                {
                    buffer.Add(alive[i]);
                }
            }

            for (int i = 0; i < buffer.Count; i++)
            {
                Context.HitEnemy(buffer[i], damageRate, Context.Data.LanceAggro);
            }

            buffer.Clear();
            return true;
        }

        private bool IsInLine(EnemyController enemy)
        {
            Vector2 toEnemy = enemy.Position - LastOrigin;
            float along = Vector2.Dot(toEnemy, LastDirection);
            float side = Mathf.Abs(toEnemy.x * LastDirection.y - toEnemy.y * LastDirection.x);
            return along >= 0f && along <= LastLength + enemy.Radius && side <= LastWidth * 0.5f + enemy.Radius;
        }
    }
}