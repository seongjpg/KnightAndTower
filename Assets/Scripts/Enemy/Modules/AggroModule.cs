using System;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 확률식 어그로.
    /// - 게이지(0~최대)를 가지고, 일정 주기마다 "현재 게이지 / 최대치" 확률로 플레이어를 타겟으로 삼는다.
    ///   예) 20/100 → 20% 확률로 플레이어, 80% 확률로 타워.
    /// - 게이지가 최대치면 항상 플레이어, 0이면 항상 타워.
    /// - 어그로를 받는 순간에도 즉시 한 번 판정한다(방패 도발 반응성).
    /// - 마지막 어그로 획득 후 2초가 지나면 초당 10씩 감소.
    /// </summary>
    public class AggroModule : MonoBehaviour, IEnemyModule
    {
        public const float DecayDelay = 2f;
        public const float DecayPerSecond = 10f;

        [Tooltip("확률 판정 주기(초). 0이면 매 프레임 판정 — 타겟이 떨릴 수 있어 0.3~0.5 권장")]
        [SerializeField] float rollInterval = 0.5f;

        float max = 100f;
        float multiplier = 1f;
        float lastGainTime = float.NegativeInfinity;
        float rollTimer;
        float tauntedSince;

        public float Gauge { get; private set; }
        public float Max => max;
        public float Ratio => max > 0f ? Gauge / max : 0f;
        /// <summary>현재 판정 결과가 플레이어인가(= 도발 상태)</summary>
        public bool IsTaunted { get; private set; }
        /// <summary>도발 상태가 끊기지 않고 이어진 시간(초). 도발 상태가 아니면 0 (보스 어그로 떨치기)</summary>
        public float TauntedDuration => IsTaunted ? Time.time - tauntedSince : 0f;

        /// <summary>추격·공격 대상. 도발 상태여도 플레이어가 없으면 타워.</summary>
        public ITargetable CurrentTarget =>
            IsTaunted && BattleTargets.IsValid(BattleTargets.Player) ? BattleTargets.Player : BattleTargets.Tower;

        public event Action<bool> TauntChanged;
        /// <summary>(현재 게이지, 최대치)</summary>
        public event Action<float, float> GaugeChanged;

        public void Setup(EnemyController owner, EnemyData data)
        {
            max = Mathf.Max(1f, data.aggroMax);
            multiplier = data.aggroMultiplier;
        }

        public void ResetModule()
        {
            Gauge = 0f;
            lastGainTime = float.NegativeInfinity;
            rollTimer = rollInterval;
            SetTaunted(false, force: true);
            GaugeChanged?.Invoke(Gauge, max);
        }

        /// <summary>어그로 추가. amount는 플레이어 배율이 곱해진 값, 적 배율은 여기서 곱한다.</summary>
        public void AddAggro(float amount)
        {
            if (amount <= 0f) return;
            Gauge = Mathf.Min(max, Gauge + amount * multiplier);
            lastGainTime = Time.time;
            GaugeChanged?.Invoke(Gauge, max);
            Roll();
            rollTimer = rollInterval;
        }

        /// <summary>게이지 0 + 타워로 복귀(보스 분노의 포효·어그로 떨치기).</summary>
        public void ClearAggro()
        {
            Gauge = 0f;
            GaugeChanged?.Invoke(Gauge, max);
            SetTaunted(false);
        }

        public void Tick(float dt)
        {
            if (Gauge > 0f && Time.time - lastGainTime >= DecayDelay)
            {
                Gauge = Mathf.Max(0f, Gauge - DecayPerSecond * dt);
                GaugeChanged?.Invoke(Gauge, max);
                if (Gauge <= 0f) SetTaunted(false);
            }

            rollTimer -= dt;
            if (rollTimer <= 0f)
            {
                Roll();
                rollTimer = rollInterval;
            }
        }

        void Roll()
        {
            bool taunt;
            if (Gauge <= 0f) taunt = false;
            else if (Gauge >= max) taunt = true;
            else taunt = UnityEngine.Random.value < Ratio;
            SetTaunted(taunt);
        }

        void SetTaunted(bool value, bool force = false)
        {
            if (!force && IsTaunted == value) return;
            IsTaunted = value;
            if (value) tauntedSince = Time.time;
            TauntChanged?.Invoke(value);
        }
    }
}