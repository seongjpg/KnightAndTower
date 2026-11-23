using System;
using KnightTower.Data;
using KnightTower.Towers.Skills;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워의 상태 데이터. 능력치, 체력, 특수능력과 레벨을 가진다
    public class TowerModel
    {
        private readonly Stat _maxHealthStat;
        private readonly int _maxSkillLevel;
        private readonly float _skillDamageBonusPerLevel;
        private float _appliedMaxHealth;

        public event Action SkillChanged;

        public TowerModel(TowerData data, Health health, Vector2 position)
        {
            Stats = new StatSet();
            _maxHealthStat = Stats.Add(StatType.MaxHealth, data.MaxHealth);
            Stats.Add(StatType.AttackPower, data.AttackPower);
            Stats.Add(StatType.AttackSpeed, data.AttackSpeed);

            Health = health;
            _appliedMaxHealth = _maxHealthStat.Value;
            Health.Init(_appliedMaxHealth);
            _maxHealthStat.Changed += HandleMaxHealthChanged;

            BodyRadius = data.BodyRadius;
            Position = position;
            _maxSkillLevel = GameConstants.StartLevel + Mathf.Max(0, data.MaxSkillUpgradeCount);
            _skillDamageBonusPerLevel = data.SkillDamageBonusPerLevel;
        }

        public StatSet Stats { get; }
        public Health Health { get; }
        public float BodyRadius { get; }
        public Vector2 Position { get; }
        public TowerSkill Skill { get; private set; }
        public int SkillLevel { get; private set; }
        public int MaxSkillLevel => _maxSkillLevel;
        public bool IsSkillMaxLevel => SkillLevel >= _maxSkillLevel;
        public float SkillDamageMultiplier => 1f + _skillDamageBonusPerLevel * Mathf.Max(0, SkillLevel - GameConstants.StartLevel);
        public bool IsDead => Health.IsDead;
        public float AttackPower => Stats.GetValue(StatType.AttackPower);
        public float AttackSpeed => Stats.GetValue(StatType.AttackSpeed);

        // 특수능력을 장착하거나 교체한다. 레벨은 그대로 이어지고, 처음 장착하면 Lv1
        public void SetSkill(TowerSkill skill)
        {
            if (skill == null)
            {
                return;
            }

            Skill = skill;
            SkillLevel = Mathf.Max(SkillLevel, GameConstants.StartLevel);
            SkillChanged?.Invoke();
        }

        // 공통 상한(TowerData의 업그레이드 횟수)에 닿았으면 false
        public bool UpgradeSkill()
        {
            if (Skill == null || IsSkillMaxLevel)
            {
                return false;
            }

            SkillLevel++;
            SkillChanged?.Invoke();
            return true;
        }

        // 타워 대상 강화 카드를 종류에 맞게 적용한다. 적용할 수 없으면 false
        public bool ApplyUpgrade(UpgradeData upgrade)
        {
            if (upgrade == null || upgrade.Target != UpgradeTarget.Tower)
            {
                return false;
            }

            switch (upgrade.Kind)
            {
                case UpgradeKind.Stat:
                    return ApplyStatUpgrade(upgrade);
                case UpgradeKind.BoonUpgrade:
                    return UpgradeSkill();
                case UpgradeKind.BoonSwap:
                    TowerSkill skill = upgrade.Boon as TowerSkill;

                    if (skill == null)
                    {
                        return false;
                    }

                    SetSkill(skill);
                    return true;
                default:
                    return false;
            }
        }

        // 최대 체력 대비 비율만큼 회복한다. 웨이브 클리어 회복이 쓴다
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
        }

        // 체력 강화는 늘어난 최대 체력만큼만 현재 체력이 오른다 (HandleMaxHealthChanged)
        private bool ApplyStatUpgrade(UpgradeData upgrade)
        {
            Stat stat = Stats.Get(upgrade.StatType);

            if (stat == null || Health.IsDead)
            {
                return false;
            }

            stat.AddBonusRate(upgrade.BonusRate);
            return true;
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