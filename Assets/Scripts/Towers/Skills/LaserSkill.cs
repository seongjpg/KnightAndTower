using UnityEngine;

namespace KnightTower.Towers.Skills
{
    // 레이저. 타워에서 마우스 방향으로 뻗는 직선 위의 모든 적에게 일정 시간 지속 피해를 준다
    [CreateAssetMenu(fileName = "TowerSkill_Laser", menuName = "Knight and Tower/Tower Skills/Laser")]
    public class LaserSkill : TowerSkill
    {
        [SerializeField] private float _length = 30f;
        [SerializeField] private float _width = 0.75f;
        [SerializeField] private float _duration = 2f;

        public LaserSkill() : base(12f, 1.5f)
        {
        }

        public override void ShowAim(TowerSkillContext context, Vector2 aimPoint)
        {
            Vector2 origin = context.Model.Position;
            context.View.ShowAimLine(origin, GetDirection(origin, aimPoint), _length, _width);
        }

        // 피해 계수는 초당 피해 비율이다
        public override bool Fire(TowerSkillContext context, Vector2 aimPoint, float damageMultiplier)
        {
            Vector2 origin = context.Model.Position;
            context.StartBeam(origin, GetDirection(origin, aimPoint), _length, _width, GetDamage(context, damageMultiplier), _duration);
            return true;
        }

        public override string GetSummary(int level, float damageMultiplier)
        {
            return $"{DisplayName} Lv{level}: {_duration:0.##}초간 초당 공격력 {DamageRate * damageMultiplier * 100f:0}%, 쿨타임 {Cooldown:0.##}초";
        }
    }
}