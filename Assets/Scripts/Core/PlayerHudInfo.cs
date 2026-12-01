using KnightTower.Data;

namespace KnightTower.Core
{
    // UI에 넘기는 플레이어 표시 정보. 경험치는 현재 레벨 안에서 얻은 양과 다음 레벨까지 필요한 총량, 능력치 레벨은 강화 횟수. 돌진은 사용 가능 여부와 쿨타임을 담는다
    public struct PlayerHudInfo
    {
        public int Level;
        public float CurrentExperience;
        public float RequiredExperience;
        public float CurrentHealth;
        public float MaxHealth;
        public CooldownInfo BasicAttack;
        public CooldownInfo Shield;
        public CooldownInfo Slam;
        public CooldownInfo Lance;
        public CooldownInfo Charge;
        public bool IsChargeEnabled;
        public BoonData Boon;
        public int BoonLevel;
        public int MaxBoonLevel;
        public int MaxHealthLevel;
        public int MoveSpeedLevel;
        public int AggroGainLevel;
        public int AttackPowerLevel;
    }
}