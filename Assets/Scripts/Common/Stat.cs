using System;

namespace KnightTower
{
    // 기본값에 강화 비율을 합연산으로 더해 최종값을 내는 능력치 하나. 강화 횟수를 능력치 레벨로 센다
    public class Stat
    {
        private readonly float _baseValue;
        private float _bonusRate;

        public event Action<Stat> Changed;

        public Stat(StatType type, float baseValue)
        {
            Type = type;
            _baseValue = baseValue;
        }

        public StatType Type { get; }
        public float BaseValue => _baseValue;
        public float BonusRate => _bonusRate;
        public float Value => _baseValue * (1f + _bonusRate);
        public int UpgradeCount { get; private set; }

        // 강화 비율을 누적한다. 0.2를 두 번 더하면 +40%가 된다
        public void AddBonusRate(float rate)
        {
            _bonusRate += rate;
            UpgradeCount++;
            Changed?.Invoke(this);
        }
    }
}