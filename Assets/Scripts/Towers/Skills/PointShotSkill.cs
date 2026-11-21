using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers.Skills
{
    // 단일 고출력. 타워가 공격 중인 적에게 큰 피해를 즉시 준다. 대상이 없으면 불발
    [CreateAssetMenu(fileName = "TowerSkill_PointShot", menuName = "Knight and Tower/Tower Skills/PointShot")]
    public class PointShotSkill : TowerSkill
    {
        [SerializeField] private float _markerRadius = 0.6f;

        public PointShotSkill() : base(10f, 6f)
        {
        }

        public override void ShowAim(TowerSkillContext context, Vector2 aimPoint)
        {
            EnemyController target = context.CurrentTarget;

            if (target == null)
            {
                context.View.HideAim();
                return;
            }

            context.View.ShowAimCircle(target.Position, target.Radius + _markerRadius);
        }

        public override bool Fire(TowerSkillContext context, Vector2 aimPoint, float damageMultiplier)
        {
            EnemyController target = context.CurrentTarget;

            if (target == null || !target.IsAlive)
            {
                return false;
            }

            Vector2 origin = context.Model.Position;
            context.Hit(target, GetDamage(context, damageMultiplier));
            context.View.ShowShot(origin, target.Position);
            return true;
        }
    }
}