namespace KnightTower.Core
{
    // UI에 넘기는 보스 표시 정보. 살아 있는 보스가 없으면 IsActive가 false
    public struct BossHudInfo
    {
        public bool IsActive;
        public string Name;
        public float CurrentHealth;
        public float MaxHealth;
    }
}