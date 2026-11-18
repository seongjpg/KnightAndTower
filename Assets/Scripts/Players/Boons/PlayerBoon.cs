using KnightTower.Data;
using UnityEngine;

namespace KnightTower.Players.Boons
{
    // 플레이어 특수능력의 공통 부모. 레벨을 받아 각 효과 수치를 돌려주며, 해당 없는 효과는 0이다
    public abstract class PlayerBoon : BoonData
    {
        public virtual float GetDamageReduction(int level, bool isAttackerTaunted)
        {
            return 0f;
        }

        public virtual float GetMeleeReflectRate(int level)
        {
            return 0f;
        }

        public virtual float GetSlamDamageBonus(int level)
        {
            return 0f;
        }

        public virtual float GetSlamStunBonus(int level)
        {
            return 0f;
        }

        public virtual float ModifyLanceCooldown(float baseCooldown, int level)
        {
            return baseCooldown;
        }

        // 테스트 로그용 현재 레벨 효과 요약
        public abstract string GetSummary(int level);

        // Lv1 값에서 레벨마다 증가량을 더한다. 레벨 상한은 PlayerModel이 관리한다
        protected static float Scale(float baseValue, float perLevel, int level)
        {
            return baseValue + perLevel * Mathf.Max(0, level - 1);
        }
    }
}