using System;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players.Skills;
using UnityEngine;

namespace KnightTower.Players
{
    // 플레이어가 받는 피해의 입구. 방패·철벽 감소를 합연산으로 적용한 뒤 Health에 넘기고, 근접 피해를 반사한다
    public class PlayerDamageReceiver : IDamageable
    {
        private readonly PlayerModel _model;
        private readonly Health _health;
        private readonly ShieldSkill _shield;
        private readonly PlayerSkillData _skillData;
        private readonly GameObject _owner;

        public event Action<float, float, float> Processed;

        public PlayerDamageReceiver(PlayerModel model, Health health, ShieldSkill shield, PlayerSkillData skillData, GameObject owner)
        {
            _model = model;
            _health = health;
            _shield = shield;
            _skillData = skillData;
            _owner = owner;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_health.IsDead)
            {
                return;
            }

            EnemyController attacker = FindAttacker(info);
            bool isAttackerTaunted = attacker != null && attacker.Aggro.IsTaunted;
            float reduction = (_shield.IsActive ? 1f - _skillData.ShieldDamageTakenRate : 0f) + _model.GetDamageReduction(isAttackerTaunted);
            float rawAmount = info.Amount;
            info.Amount = rawAmount * Mathf.Max(0f, 1f - reduction);
            _health.TakeDamage(info);

            float reflected = TryReflect(attacker, info.Amount);
            Processed?.Invoke(rawAmount, info.Amount, reflected);
        }

        private static EnemyController FindAttacker(DamageInfo info)
        {
            if (info.SourceKind != TargetKind.Enemy || info.Source == null)
            {
                return null;
            }

            return info.Source.GetComponent<EnemyController>();
        }

        // 원거리 공격(RangedAttack)을 쓰는 적이 아니면 근접으로 본다. 보스 패턴도 근접이다
        private static bool IsMelee(EnemyController attacker)
        {
            return attacker.Data != null && !(attacker.Data.attackBehaviour is RangedAttack);
        }

        private float TryReflect(EnemyController attacker, float appliedAmount)
        {
            float rate = _model.MeleeReflectRate;

            if (attacker == null || !attacker.IsAlive || rate <= 0f || appliedAmount <= 0f || !IsMelee(attacker))
            {
                return 0f;
            }

            float reflected = appliedAmount * rate;
            attacker.Health.TakeDamage(DamageInfo.FromPlayer(_owner, reflected, 0f));
            return reflected;
        }
    }
}