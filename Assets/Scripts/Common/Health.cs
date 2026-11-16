using System;
using UnityEngine;

namespace KnightTower
{
    /// <summary>HP와 피해 처리. 적·타워·플레이어 공용.</summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHp = 100f;
        [Tooltip("받는 피해 배율. 방패(0.5) 같은 감소 효과는 외부에서 이 값을 바꾼다.")]
        public float damageTakenMultiplier = 1f;

        public float MaxHp => maxHp;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Ratio => maxHp > 0f ? Current / maxHp : 0f;

        /// <summary>(피해 정보, 실제 적용된 피해량)</summary>
        public event Action<DamageInfo, float> Damaged;
        /// <summary>(현재 HP, 최대 HP)</summary>
        public event Action<float, float> HpChanged;
        public event Action Died;

        void Awake() => Current = maxHp;

        public void Init(float max)
        {
            maxHp = max;
            Current = max;
            damageTakenMultiplier = 1f;
            HpChanged?.Invoke(Current, maxHp);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead) return;
            float applied = Mathf.Max(0f, info.Amount * damageTakenMultiplier);
            Current = Mathf.Max(0f, Current - applied);
            Damaged?.Invoke(info, applied);
            if (applied > 0f) HpChanged?.Invoke(Current, maxHp);
            if (Current <= 0f) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHp, Current + amount);
            HpChanged?.Invoke(Current, maxHp);
        }

        /// <summary>최대 HP 증가(타워 강화: +25%, 즉시 30% 회복 등).</summary>
        public void AddMaxHp(float amount, float healRatioOfMax = 0f)
        {
            maxHp += amount;
            Current = Mathf.Min(maxHp, Current + amount + maxHp * healRatioOfMax);
            HpChanged?.Invoke(Current, maxHp);
        }
    }
}
