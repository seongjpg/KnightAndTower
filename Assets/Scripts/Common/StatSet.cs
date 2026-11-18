using System;

namespace KnightTower
{
    // 소유자가 가진 능력치만 담는 묶음. 플레이어와 타워가 각자 하나씩 가진다
    public class StatSet
    {
        private static readonly int StatTypeCount = Enum.GetValues(typeof(StatType)).Length;

        private readonly Stat[] _stats = new Stat[StatTypeCount];

        public Stat Add(StatType type, float baseValue)
        {
            Stat stat = new Stat(type, baseValue);
            _stats[(int)type] = stat;
            return stat;
        }

        public bool Has(StatType type)
        {
            return _stats[(int)type] != null;
        }

        // 가지고 있지 않은 능력치를 요청하면 null을 돌려준다
        public Stat Get(StatType type)
        {
            return _stats[(int)type];
        }

        public float GetValue(StatType type)
        {
            Stat stat = _stats[(int)type];
            return stat != null ? stat.Value : 0f;
        }
    }
}