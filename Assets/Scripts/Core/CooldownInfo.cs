namespace KnightTower.Core
{
    // 스킬 하나의 최대 쿨타임과 남은 쿨타임
    public struct CooldownInfo
    {
        public float Max;
        public float Remaining;

        public CooldownInfo(float max, float remaining)
        {
            Max = max;
            Remaining = remaining;
        }

        public float RemainingRatio => Max > 0f ? Remaining / Max : 0f;
    }
}