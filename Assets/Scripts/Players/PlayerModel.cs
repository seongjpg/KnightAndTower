using System;
using KnightTower.Data;
using KnightTower.Players.Boons;
using UnityEngine;

namespace KnightTower.Players
{
    // 플레이어의 상태 데이터. 능력치, 체력, 경험치, 특수능력, 입력 방향을 가진다
    public class PlayerModel
    {
        private readonly Stat _maxHealthStat;
        private readonly int _maxBoonLevel;
        private readonly float _levelUpHealRatio;
        private float _appliedMaxHealth;

        public event Action BoonChanged;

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
            _levelUpHealRatio = data.LevelUpHealRatio;
            Experience.LeveledUp += HandleLeveledUp;
            BodyRadius = data.BodyRadius;
            _maxBoonLevel = GameConstants.StartLevel + Mathf.Max(0, data.MaxBoonUpgradeCount);
            AimDirection = Vector2.right;
        }

        public StatSet Stats { get; }
        public Health Health { get; }
        public PlayerExperience Experience { get; }
        public float BodyRadius { get; }
        public PlayerBoon Boon { get; private set; }
        public int BoonLevel { get; private set; }
        public int MaxBoonLevel => _maxBoonLevel;
        public bool IsBoonMaxLevel => BoonLevel >= _maxBoonLevel;
        public Vector2 Position { get; set; }
        public Vector2 MoveInput { get; set; }
        public Vector2 AimDirection { get; set; }
        public Vector2 AimPoint { get; set; }
        public bool IsDead => Health.IsDead;
        public float MoveSpeed => Stats.GetValue(StatType.MoveSpeed);
        public float AggroGain => Stats.GetValue(StatType.AggroGain);
        public float AttackPower => Stats.GetValue(StatType.AttackPower);

        public float SlamDamageBonus => Boon != null ? Boon.GetSlamDamageBonus(BoonLevel) : 0f;
        public float SlamStunBonus => Boon != null ? Boon.GetSlamStunBonus(BoonLevel) : 0f;
        public float MeleeReflectRate => Boon != null ? Boon.GetMeleeReflectRate(BoonLevel) : 0f;

        public float GetDamageReduction(bool isAttackerTaunted)
        {
            return Boon != null ? Boon.GetDamageReduction(BoonLevel, isAttackerTaunted) : 0f;
        }

        public float GetLanceCooldown(float baseCooldown)
        {
            return Boon != null ? Boon.ModifyLanceCooldown(baseCooldown, BoonLevel) : baseCooldown;
        }

        // 특수능력을 장착하거나 교체한다. 레벨은 그대로 이어지고, 처음 장착하면 Lv1
        public void SetBoon(PlayerBoon boon)
        {
            if (boon == null)
            {
                return;
            }

            Boon = boon;
            BoonLevel = Mathf.Max(BoonLevel, GameConstants.StartLevel);
            BoonChanged?.Invoke();
        }

        // 공통 상한(PlayerData의 업그레이드 횟수)에 닿았으면 false
        public bool UpgradeBoon()
        {
            if (Boon == null || IsBoonMaxLevel)
            {
                return false;
            }

            BoonLevel++;
            BoonChanged?.Invoke();
            return true;
        }

        // 플레이어 대상 강화 카드를 종류에 맞게 적용한다. 적용할 수 없으면 false
        public bool ApplyUpgrade(UpgradeData upgrade)
        {
            if (upgrade == null || upgrade.Target != UpgradeTarget.Player)
            {
                return false;
            }

            switch (upgrade.Kind)
            {
                case UpgradeKind.Stat:
                    return ApplyStatUpgrade(upgrade);
                case UpgradeKind.BoonUpgrade:
                    return UpgradeBoon();
                case UpgradeKind.BoonSwap:
                    PlayerBoon boon = upgrade.Boon as PlayerBoon;

                    if (boon == null)
                    {
                        return false;
                    }

                    SetBoon(boon);
                    return true;
                default:
                    return false;
            }
        }

        // 최대 체력 대비 비율만큼 회복한다. 레벨업·회복 아이템이 쓴다
        public void RecoverByMaxHealthRatio(float ratio)
        {
            if (ratio <= 0f)
            {
                return;
            }

            Health.Heal(Health.MaxHp * ratio);
        }

        public void Release()
        {
            _maxHealthStat.Changed -= HandleMaxHealthChanged;
            Experience.LeveledUp -= HandleLeveledUp;
        }

        // 체력 강화는 늘어난 최대 체력만큼만 현재 체력이 오른다 (HandleMaxHealthChanged)
        private bool ApplyStatUpgrade(UpgradeData upgrade)
        {
            Stat stat = Stats.Get(upgrade.StatType);

            if (stat == null)
            {
                return false;
            }

            stat.AddBonusRate(upgrade.BonusRate);
            return true;
        }

        private void HandleLeveledUp(int level)
        {
            RecoverByMaxHealthRatio(_levelUpHealRatio);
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