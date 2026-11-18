using UnityEngine;

namespace KnightTower.Players.Boons
{
    // 나비처럼 날아서. 찍기와 강화 찍기의 기절 시간과 피해 계수를 늘린다
    [CreateAssetMenu(fileName = "Boon_Butterfly", menuName = "Knight and Tower/Boons/Butterfly")]
    public class ButterflyBoon : PlayerBoon
    {
        [Header("추가 기절 (초)")]
        [SerializeField] private float _baseStunBonus = 0.5f;
        [SerializeField] private float _stunBonusPerLevel = 0.25f;

        [Header("추가 피해 계수 (공격력 대비, 찍기 계수에 더함)")]
        [SerializeField] private float _baseDamageBonus = 0.25f;
        [SerializeField] private float _damageBonusPerLevel = 0.15f;

        public override float GetSlamStunBonus(int level)
        {
            return Scale(_baseStunBonus, _stunBonusPerLevel, level);
        }

        public override float GetSlamDamageBonus(int level)
        {
            return Scale(_baseDamageBonus, _damageBonusPerLevel, level);
        }

        public override string GetSummary(int level)
        {
            return $"{DisplayName} Lv{level}: 찍기 기절 +{GetSlamStunBonus(level):0.##}초, 피해 계수 +{GetSlamDamageBonus(level) * 100f:0}%";
        }
    }
}