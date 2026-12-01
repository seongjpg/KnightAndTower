using UnityEngine;
using UnityEngine.Serialization;

namespace KnightTower.Data
{
    // 플레이어 스킬과 돌진 수치. 피해 비율은 공격력 대비, 거리는 유닛 단위
    [CreateAssetMenu(fileName = "PlayerSkillData", menuName = "Knight and Tower/Player Skill Data")]
    public class PlayerSkillData : ScriptableObject
    {
        [Header("기본 공격")]
        [SerializeField] private float _basicDamageRate = 1f;
        [SerializeField] private float _basicRange = 1.7f;
        [SerializeField] private float _basicHalfAngle = 57f;
        [SerializeField] private float _basicCooldown = 0.3f;
        [SerializeField] private float _basicAggro = 30f;

        [Header("방패 들기")]
        [SerializeField] private float _shieldDamageTakenRate = 0.5f;
        [SerializeField] private float _shieldMaxDuration = 5f;
        [SerializeField] private float _shieldCooldown = 3f;
        [SerializeField] private float _shieldTauntRadius = 3f;
        [SerializeField] private float _shieldTauntAggro = 100f;

        [Header("찍기")]
        [SerializeField] private float _slamRadius = 2f;
        [SerializeField] private float _slamDamageRate = 1.5f;
        [SerializeField] private float _slamStunDuration = 1f;
        [SerializeField] private float _slamStunRadius = 0.9f;
        [SerializeField] private float _slamCooldown = 6f;
        [SerializeField] private float _slamAggro = 50f;

        [Header("강화 찍기")]
        [SerializeField] private float _enhancedSlamDamageRate = 3f;
        [SerializeField] private float _enhancedSlamStunDuration = 1.5f;

        [Header("랜스 어택")]
        [SerializeField] private float _lanceLength = 4f;
        [SerializeField] private float _lanceWidth = 1f;
        [SerializeField] private float _lanceDamageRate = 1.5f;
        [SerializeField] private float _lanceCooldown = 8f;
        [SerializeField] private float _lanceAggro = 50f;

        [Header("강화 랜스 어택")]
        [SerializeField] private float _enhancedLanceLength = 6f;
        [SerializeField] private float _enhancedLanceWidth = 1.25f;
        [SerializeField] private float _enhancedLanceDamageRate = 2.5f;

        [Header("돌진 (Space)")]
        [SerializeField] private float _chargeCooldown = 3f;
        [FormerlySerializedAs("_passiveIdleReleaseTime")]
        [SerializeField] private float _chargeIdleReleaseTime = 2f;
        [FormerlySerializedAs("_passiveSpeedRate")]
        [SerializeField] private float _chargeSpeedRate = 1.5f;
        [FormerlySerializedAs("_passivePushRadius")]
        [SerializeField] private float _chargePushRadius = 1.5f;
        [FormerlySerializedAs("_passivePushDamageRate")]
        [SerializeField] private float _chargePushDamageRate = 0.5f;
        [FormerlySerializedAs("_passivePushAggro")]
        [SerializeField] private float _chargePushAggro = 30f;
        [FormerlySerializedAs("_passivePushKnockback")]
        [SerializeField] private float _chargePushKnockback = 7.5f;
        [FormerlySerializedAs("_passivePushInterval")]
        [SerializeField] private float _chargePushInterval = 1f;
        //[SerializeField] private float _passiveChargeTime = 2f;
        //[SerializeField] private float _passiveTurnRate = 2.2f;

        public float BasicDamageRate => _basicDamageRate;
        public float BasicRange => _basicRange;
        public float BasicHalfAngle => _basicHalfAngle;
        public float BasicCooldown => _basicCooldown;
        public float BasicAggro => _basicAggro;

        public float ShieldDamageTakenRate => _shieldDamageTakenRate;
        public float ShieldMaxDuration => _shieldMaxDuration;
        public float ShieldCooldown => _shieldCooldown;
        public float ShieldTauntRadius => _shieldTauntRadius;
        public float ShieldTauntAggro => _shieldTauntAggro;

        public float SlamRadius => _slamRadius;
        public float SlamDamageRate => _slamDamageRate;
        public float SlamStunDuration => _slamStunDuration;
        public float SlamStunRadius => _slamStunRadius;
        public float SlamCooldown => _slamCooldown;
        public float SlamAggro => _slamAggro;
        public float EnhancedSlamDamageRate => _enhancedSlamDamageRate;
        public float EnhancedSlamStunDuration => _enhancedSlamStunDuration;

        public float LanceLength => _lanceLength;
        public float LanceWidth => _lanceWidth;
        public float LanceDamageRate => _lanceDamageRate;
        public float LanceCooldown => _lanceCooldown;
        public float LanceAggro => _lanceAggro;
        public float EnhancedLanceLength => _enhancedLanceLength;
        public float EnhancedLanceWidth => _enhancedLanceWidth;
        public float EnhancedLanceDamageRate => _enhancedLanceDamageRate;

        public float ChargeCooldown => _chargeCooldown;
        public float ChargeIdleReleaseTime => _chargeIdleReleaseTime;
        public float ChargeSpeedRate => _chargeSpeedRate;
        public float ChargePushRadius => _chargePushRadius;
        public float ChargePushDamageRate => _chargePushDamageRate;
        public float ChargePushAggro => _chargePushAggro;
        public float ChargePushKnockback => _chargePushKnockback;
        public float ChargePushInterval => _chargePushInterval;
        //public float PassiveChargeTime => _passiveChargeTime;
        //public float PassiveTurnRate => _passiveTurnRate;
    }
}