using UnityEngine;
using UnityEngine.Serialization;

namespace KnightTower.Data
{
    // 강화 카드 1장의 정의. 능력치 강화, 특수능력 업그레이드, 특수능력 교체 중 하나
    [CreateAssetMenu(fileName = "UpgradeData", menuName = "Knight and Tower/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        [SerializeField] private string _displayName = "체력 강화";
        [SerializeField] private string _description = "최대 체력 +20%";
        [SerializeField] private UpgradeTarget _target = UpgradeTarget.Player;
        [SerializeField] private UpgradeKind _kind = UpgradeKind.Stat;
        [FormerlySerializedAs("_background")]
        [SerializeField] private Sprite _artwork;

        [Header("능력치 강화")]
        [SerializeField] private StatType _statType = StatType.MaxHealth;
        [SerializeField] private float _bonusRate = 0.2f;

        [Header("특수능력 교체")]
        [SerializeField] private BoonData _boon;

        // 다국어: 한국어는 에셋 값, 다른 언어는 번역표의 upgrade.<에셋 이름>.name/desc (없으면 에셋 값)
        public string DisplayName => Loc.Data("upgrade." + name + ".name", _displayName);
        public string Description => Loc.Data("upgrade." + name + ".desc", _description);
        public UpgradeTarget Target => _target;
        public UpgradeKind Kind => _kind;
        public Sprite Artwork => _artwork;
        public StatType StatType => _statType;
        public float BonusRate => _bonusRate;
        public BoonData Boon => _boon;
    }
}