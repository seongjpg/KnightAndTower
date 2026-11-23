using KnightTower.Data;

namespace KnightTower.Core
{
    // UI에 넘기는 타워 표시 정보. 능력치 레벨은 강화 횟수
    public struct TowerHudInfo
    {
        public float CurrentHealth;
        public float MaxHealth;
        public BoonData Skill;
        public int SkillLevel;
        public int MaxSkillLevel;
        public CooldownInfo SkillCooldown;
        public int MaxHealthLevel;
        public int AttackPowerLevel;
        public int AttackSpeedLevel;
    }
}