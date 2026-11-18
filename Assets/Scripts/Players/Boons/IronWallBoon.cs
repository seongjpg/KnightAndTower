using UnityEngine;

namespace KnightTower.Players.Boons
{
    // 철벽. 플레이어를 노리는 중인 적에게 받는 피해를 줄인다
    [CreateAssetMenu(fileName = "Boon_IronWall", menuName = "Knight and Tower/Boons/IronWall")]
    public class IronWallBoon : PlayerBoon
    {
        [SerializeField] private float _baseReduction = 0.3f;
        [SerializeField] private float _reductionPerLevel = 0.05f;

        public override float GetDamageReduction(int level, bool isAttackerTaunted)
        {
            return isAttackerTaunted ? Scale(_baseReduction, _reductionPerLevel, level) : 0f;
        }

        public override string GetSummary(int level)
        {
            return $"{DisplayName} Lv{level}: 도발 상태 적의 피해 -{GetDamageReduction(level, true) * 100f:0}%";
        }
    }
}