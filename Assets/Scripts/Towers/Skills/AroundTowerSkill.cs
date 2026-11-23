using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers.Skills




{
    // 범위(주변 반경). 타워 중심 반경 안의 모든 적에게 피해를 주고 바깥으로 밀쳐낸다
    [CreateAssetMenu(fileName = "TowerSkill_AroundTower", menuName = "Knight and Tower/Tower/AroundTower")]
    public class AroundTowerSkill : TowerSkill
    {
        [SerializeField] private float _radius = 4f;
        [SerializeField] private float _knockbackSpeed = 10f;

        public AroundTowerSkill() : base(10f, 2f)
        {
        }

        public override void ShowAim(TowerSkillContext context, Vector2 aimPoint)
        {
            context.View.ShowAimCircle(context.Model.Position, _radius);
        }

        public override bool Fire(TowerSkillContext context, Vector2 aimPoint, float damageMultiplier)
        {
            Vector2 center = context.Model.Position;
            float damage = GetDamage(context, damageMultiplier);
            List<EnemyController> buffer = context.EnemyBuffer;
            EnemyRegistry.GetInRadius(center, _radius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                EnemyController enemy = buffer[i];
                context.Hit(enemy, damage, GetDirection(center, enemy.Position) * _knockbackSpeed);
            }

            buffer.Clear();
            context.View.ShowImpact(center, _radius);
            return true;
        }
    }
}