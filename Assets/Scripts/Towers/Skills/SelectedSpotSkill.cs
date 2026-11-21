using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers.Skills
{
    // 원거리 광역. 마우스로 지정한 위치 주변의 모든 적에게 피해를 준다
    [CreateAssetMenu(fileName = "TowerSkill_SelectedSpot", menuName = "Knight and Tower/Tower Skills/SelectedSpot")]
    public class SelectedSpotSkill : TowerSkill
    {
        [SerializeField] private float _radius = 2f;

        public SelectedSpotSkill() : base(8f, 2.5f)
        {
        }

        public override void ShowAim(TowerSkillContext context, Vector2 aimPoint)
        {
            context.View.ShowAimCircle(aimPoint, _radius);
        }

        public override bool Fire(TowerSkillContext context, Vector2 aimPoint, float damageMultiplier)
        {
            float damage = GetDamage(context, damageMultiplier);
            List<EnemyController> buffer = context.EnemyBuffer;
            EnemyRegistry.GetInRadius(aimPoint, _radius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                context.Hit(buffer[i], damage);
            }

            buffer.Clear();
            context.View.ShowImpact(aimPoint, _radius);
            return true;
        }
    }
}