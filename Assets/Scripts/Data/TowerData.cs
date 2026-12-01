using UnityEngine;

namespace KnightTower.Data
{
    // 타워 기본 능력치, 몸 반경·벽 크기, 화살(피해·넉백)·접촉 피해, 특수능력 업그레이드, 웨이브 클리어 회복 수치, 외형(그림과 너비, 먼지 그림과 크기, 석궁 그림·애니메이터·개수와 위치)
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

        [Header("석궁 (그림은 오른쪽을 향하고 피벗이 회전 중심, 비워 두면 임시 막대)")]
        [SerializeField] private Sprite _crossbowSprite;
        [SerializeField] private float _crossbowLength = 1f;
        [Tooltip("발사 트리거 Fire를 가진 컨트롤러. 클립은 Sprite만 바꾸고 위치·회전·크기는 건드리지 않는다. 비우면 코드 반동")]
        [SerializeField] private RuntimeAnimatorController _crossbowAnimator;
        [Tooltip("석궁마다 타워 중심에서 회전 중심까지(타일). 개수 = 석궁 수 = 동시에 노리는 적 수")]
        [SerializeField] private Vector2[] _crossbowOffsets = { new Vector2(-0.45f, 0.6f), new Vector2(0.45f, 0.6f) };
        [Tooltip("회전 중심에서 화살이 나가는 곳까지(타일, 조준 방향)")]
        [SerializeField] private float _crossbowMuzzleDistance = 0.5f;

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
        public Sprite CrossbowSprite => _crossbowSprite;
        public float CrossbowLength => _crossbowLength;
        public RuntimeAnimatorController CrossbowAnimator => _crossbowAnimator;
        public int CrossbowCount => Mathf.Max(1, _crossbowOffsets != null ? _crossbowOffsets.Length : 0);
        public float CrossbowMuzzleDistance => _crossbowMuzzleDistance;

        // 목록이 비어 있으면 타워 중심 하나로 본다
        public Vector2 GetCrossbowOffset(int index)
        {
            return _crossbowOffsets != null && index < _crossbowOffsets.Length ? _crossbowOffsets[index] : Vector2.zero;
        }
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