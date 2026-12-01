using UnityEngine;

namespace KnightTower.Data
{
    // 플레이어 기본 능력치, 몸 반경, 돌진 사용 여부, 경험치 곡선, 특수능력 업그레이드 상한, 레벨업 회복 비율, 외형(몸·랜스·방패 그림과 크기)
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

        [Header("돌진 (끄면 Space 돌진이 동작하지 않는다)")]
        [SerializeField] private bool _isChargeEnabled = true;

        [Header("특수능력")]
        [SerializeField] private int _maxBoonUpgradeCount = 5;

        [Header("경험치")]
        [SerializeField] private float _baseRequiredExperience = 100f;
        [SerializeField] private float _requiredExperienceGrowth = 1.2f;

        [Header("회복")]
        [SerializeField] private float _levelUpHealRatio = 0.3f;

        [Header("외형 (비워 두면 임시 도형, 크기는 타일 단위·비율 유지)")]
        [SerializeField] private Sprite _bodySprite;
        [SerializeField] private float _bodyHeight = 1f;
        [SerializeField] private Sprite _lanceSprite;
        [SerializeField] private float _lanceLength = 1.2f;
        [SerializeField] private Sprite _shieldSprite;
        [SerializeField] private float _shieldHeight = 0.6f;

        public float MaxHealth => _maxHealth;
        public float MoveSpeed => _moveSpeed;
        public float AggroGain => _aggroGain;
        public float AttackPower => _attackPower;
        public float BodyRadius => _bodyRadius;
        public bool IsChargeEnabled => _isChargeEnabled;
        public int MaxBoonUpgradeCount => _maxBoonUpgradeCount;
        public float BaseRequiredExperience => _baseRequiredExperience;
        public float RequiredExperienceGrowth => _requiredExperienceGrowth;
        public float LevelUpHealRatio => _levelUpHealRatio;
        public Sprite BodySprite => _bodySprite;
        public float BodyHeight => _bodyHeight;
        public Sprite LanceSprite => _lanceSprite;
        public float LanceLength => _lanceLength;
        public Sprite ShieldSprite => _shieldSprite;
        public float ShieldHeight => _shieldHeight;
    }
}