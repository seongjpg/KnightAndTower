using UnityEngine;

namespace KnightTower.Data
{
    // 타워 기본 능력치, 몸 반경·벽 크기, 화살(피해·넉백)·접촉 피해, 특수능력 업그레이드, 웨이브 클리어 회복 수치, 외형(그림과 너비, 먼지 그림과 크기)
    [CreateAssetMenu(fileName = "TowerData", menuName = "Knight and Tower/Tower Data")]
    public class TowerData : ScriptableObject
    {
        [Header("기본 능력치")]
        [SerializeField] private float _maxHealth = 1500f;
        [SerializeField] private float _attackPower = 25f;
        [SerializeField] private float _attackSpeed = 1f;

        [Header("판정")]
        [SerializeField] private float _bodyRadius = 1f;
        [SerializeField] private Vector2 _wallSize = new Vector2(2f, 2f);

        [Header("화살")]
        [SerializeField] private float _arrowSpeed = 22f;
        [SerializeField] private float _arrowDamageRate = 1f;
        [SerializeField] private float _arrowKnockback = 3f;

        [Header("특수능력")]
        [SerializeField] private int _maxSkillUpgradeCount = 5;
        [SerializeField] private float _skillDamageBonusPerLevel = 0.2f;

        [Header("접촉 피해")]
        [SerializeField] private float _contactRange = 1f;
        [SerializeField] private float _contactInterval = 0.5f;
        [SerializeField] private float _contactDamageRate = 0.2f;

        [Header("외형 (비워 두면 임시 도형, 너비는 타일 단위·비율 유지)")]
        [SerializeField] private Sprite _bodySprite;
        [SerializeField] private float _bodyWidth = 2f;
        [SerializeField] private Sprite _dustSprite;
        [SerializeField] private float _dustSize = 0.7f;

        [Header("회복")]
        [SerializeField] private float _waveClearHealRatio = 0.3f;

        public float MaxHealth => _maxHealth;
        public float AttackPower => _attackPower;
        public float AttackSpeed => _attackSpeed;
        public float BodyRadius => _bodyRadius;
        public Vector2 WallSize => _wallSize;
        public Sprite BodySprite => _bodySprite;
        public float BodyWidth => _bodyWidth;
        public Sprite DustSprite => _dustSprite;
        public float DustSize => _dustSize;
        public float ArrowSpeed => _arrowSpeed;
        public float ArrowDamageRate => _arrowDamageRate;
        public float ArrowKnockback => _arrowKnockback;
        public int MaxSkillUpgradeCount => _maxSkillUpgradeCount;
        public float SkillDamageBonusPerLevel => _skillDamageBonusPerLevel;
        public float ContactRange => _contactRange;
        public float ContactInterval => _contactInterval;
        public float ContactDamageRate => _contactDamageRate;
        public float WaveClearHealRatio => _waveClearHealRatio;
    }
}