using UnityEngine;

namespace KnightTower.Data
{
    // 플레이어 기본 능력치, 몸 반경, 경험치 곡선, 특수능력 업그레이드 상한, 레벨업 회복 비율
    [CreateAssetMenu(fileName = "PlayerData", menuName = "Knight and Tower/Player Data")]
    public class PlayerData : ScriptableObject
    {
        [Header("기본 능력치")]
        [SerializeField] private float _maxHealth = 400f;
        [SerializeField] private float _moveSpeed = 4f;
        [SerializeField] private float _aggroGain = 1f;
        [SerializeField] private float _attackPower = 8f;

        [Header("판정")]
        [SerializeField] private float _bodyRadius = 0.4f;

        [Header("특수능력")]
        [SerializeField] private int _maxBoonUpgradeCount = 5;

        [Header("경험치")]
        [SerializeField] private float _baseRequiredExperience = 100f;
        [SerializeField] private float _requiredExperienceGrowth = 1.2f;

        [Header("회복")]
        [SerializeField] private float _levelUpHealRatio = 0.3f;

        public float MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float AggroGain => _aggroGain;
        public float AttackPower => _attackPower;
        public float BodyRadius => _bodyRadius;
        public int MaxBoonUpgradeCount => _maxBoonUpgradeCount;
        public float BaseRequiredExperience => _baseRequiredExperience;
        public float RequiredExperienceGrowth => _requiredExperienceGrowth;
        public float LevelUpHealRatio => _levelUpHealRatio;
    }
}