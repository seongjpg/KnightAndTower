using UnityEngine;

namespace KnightTower.Players.Boons
{
    // 가시 갑옷. 받은 근접 피해의 일정 비율을 공격한 적에게 돌려준다
    [CreateAssetMenu(fileName = "Boon_Thorns", menuName = "Knight and Tower/Boons/Thorns")]
    public class ThornsBoon : PlayerBoon
    {
        [SerializeField] private float _baseReflectRate = 0.2f;
        [SerializeField] private float _reflectRatePerLevel = 0.1f;

        public override float GetMeleeReflectRate(int level)
        {
            return Scale(_baseReflectRate, _reflectRatePerLevel, level);
        }

        public override string GetSummary(int level)
        {
            return $"{DisplayName} Lv{level}: 근접 피해 {GetMeleeReflectRate(level) * 100f:0}% 반사";
        }
    }
}