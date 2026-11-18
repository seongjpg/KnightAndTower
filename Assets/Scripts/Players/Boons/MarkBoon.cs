using UnityEngine;

namespace KnightTower.Players.Boons
{
    // 표식 강화. 랜스 어택 쿨타임을 줄인다
    [CreateAssetMenu(fileName = "Boon_Mark", menuName = "Knight and Tower/Boons/Mark")]
    public class MarkBoon : PlayerBoon
    {
        [SerializeField] private float _baseCooldownReduction = 2f;
        [SerializeField] private float _reductionPerLevel = 0.5f;

        public override float ModifyLanceCooldown(float baseCooldown, int level)
        {
            return Mathf.Max(0f, baseCooldown - Scale(_baseCooldownReduction, _reductionPerLevel, level));
        }

        public override string GetSummary(int level)
        {
            return $"{DisplayName} Lv{level}: 랜스 어택 쿨타임 -{Scale(_baseCooldownReduction, _reductionPerLevel, level):0.##}초";
        }
    }
}