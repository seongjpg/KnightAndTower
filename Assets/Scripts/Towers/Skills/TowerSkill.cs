using KnightTower.Data;
using UnityEngine;

namespace KnightTower.Towers.Skills
{
    // 타워 특수능력의 공통 부모. 조준 미리보기와 발동을 정의하고, 피해는 공격력 × 계수 × 레벨 배율이다. HUD Q 슬롯에 보일 아이콘을 가진다
    public abstract class TowerSkill : BoonData
    {
        [SerializeField] private float _cooldown;
        [SerializeField] private float _damageRate;
        [SerializeField] private Sprite _icon;

        // 새 에셋을 만들 때 쓰일 능력별 기본값
        protected TowerSkill(float cooldown, float damageRate)
        {
            _cooldown = cooldown;
            _damageRate = damageRate;
        }

        public float Cooldown => _cooldown;
        public float DamageRate => _damageRate;
        public Sprite Icon => _icon;

        public abstract void ShowAim(TowerSkillContext context, Vector2 aimPoint);

        // 발동한다. 대상이 없어 불발이면 false를 돌려주고 쿨타임을 쓰지 않는다
        public abstract bool Fire(TowerSkillContext context, Vector2 aimPoint, float damageMultiplier);

        public virtual string GetSummary(int level, float damageMultiplier)
        {
            return $"{DisplayName} Lv{level}: 공격력 {DamageRate * damageMultiplier * 100f:0}%, 쿨타임 {Cooldown:0.##}초";
        }

        protected float GetDamage(TowerSkillContext context, float damageMultiplier)
        {
            return context.Model.AttackPower * _damageRate * damageMultiplier;
        }

        protected static Vector2 GetDirection(Vector2 from, Vector2 to)
        {
            Vector2 offset = to - from;
            return offset.sqrMagnitude > Mathf.Epsilon ? offset.normalized : Vector2.right;
        }
    }
}