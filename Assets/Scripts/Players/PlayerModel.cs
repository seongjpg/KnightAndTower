using KnightTower.Data;
using UnityEngine;

namespace KnightTower.Players
{
    // 플레이어의 상태 데이터. 능력치, 체력, 경험치, 입력 방향을 가진다
    public class PlayerModel
    {
        private readonly Stat _maxHealthStat;
        private float _appliedMaxHealth;

        public PlayerModel(PlayerData data, Health health)
        {
            Stats = new StatSet();
            _maxHealthStat = Stats.Add(StatType.MaxHealth, data.MaxHealth);
            Stats.Add(StatType.MoveSpeed, data.MoveSpeed);
            Stats.Add(StatType.AggroGain, data.AggroGain);
            Stats.Add(StatType.AttackPower, data.AttackPower);

            Health = health;
            _appliedMaxHealth = _maxHealthStat.Value;
            Health.Init(_appliedMaxHealth);
            _maxHealthStat.Changed += HandleMaxHealthChanged;

            Experience = new PlayerExperience(data.BaseRequiredExperience, data.RequiredExperienceGrowth);
            BodyRadius = data.BodyRadius;
            AimDirection = Vector2.right;
        }

        public StatSet Stats { get; }
        public Health Health { get; }
        public PlayerExperience Experience { get; }
        public float BodyRadius { get; }
        public Vector2 MoveInput { get; set; }
        public Vector2 AimDirection { get; set; }
        public bool IsDead => Health.IsDead;
        public float MoveSpeed => Stats.GetValue(StatType.MoveSpeed);
        public float AggroGain => Stats.GetValue(StatType.AggroGain);
        public float AttackPower => Stats.GetValue(StatType.AttackPower);

        public void Release()
        {
            _maxHealthStat.Changed -= HandleMaxHealthChanged;
        }

        // 최대 체력 능력치가 오르면 오른 만큼 Health의 최대·현재 체력을 올린다
        private void HandleMaxHealthChanged(Stat stat)
        {
            float delta = stat.Value - _appliedMaxHealth;
            _appliedMaxHealth = stat.Value;
            Health.AddMaxHp(delta);
        }
    }
}