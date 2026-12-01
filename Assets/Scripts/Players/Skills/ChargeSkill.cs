using System;
using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 돌진. Space로 켜고 끄며, 켜져 있는 동안 이동 속도가 오르고 닿는 적을 밀친다. 이동 입력이 일정 시간 없으면 풀리고, 풀리면 쿨타임이 돈다
    public class ChargeSkill : PlayerSkill
    {
        private readonly Dictionary<EnemyController, float> _nextPushTime = new Dictionary<EnemyController, float>();
        private float _idleTime;
        private float _clock;

        public event Action Activated;
        public event Action Deactivated;

        public ChargeSkill(PlayerSkillContext context) : base(context)
        {
        }

        public bool IsActive { get; private set; }

        // 쿨타임 중이거나 이미 켜져 있으면 false
        public bool TryActivate()
        {
            if (IsActive || !IsReady)
            {
                return false;
            }

            IsActive = true;
            _idleTime = 0f;
            Activated?.Invoke();
            return true;
        }

        // Space 재입력, 방패 들기, 찍기, 미입력, 사망 시 돌진을 끄고 쿨타임을 시작한다
        public void Cancel()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            _nextPushTime.Clear();
            StartCooldown(Context.Data.ChargeCooldown);
            Deactivated?.Invoke();
        }

        // 꺼져 있으면 쿨타임만, 켜져 있으면 미입력 해제와 밀치기를 처리한다
        public void Tick(Vector2 moveInput, float deltaTime)
        {
            _clock += deltaTime;

            if (!IsActive)
            {
                base.Tick(deltaTime);
                return;
            }

            if (moveInput.sqrMagnitude > Mathf.Epsilon)
            {
                _idleTime = 0f;
            }
            else
            {
                _idleTime += deltaTime;

                if (_idleTime >= Context.Data.ChargeIdleReleaseTime)
                {
                    Cancel();
                    return;
                }
            }

            PushNearby();
        }

        // 같은 적은 밀치기 간격마다 한 번만 맞는다
        private void PushNearby()
        {
            Vector2 center = Context.Model.Position;
            List<EnemyController> buffer = Context.EnemyBuffer;
            EnemyRegistry.GetInRadius(center, Context.Data.ChargePushRadius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                EnemyController enemy = buffer[i];

                if (_nextPushTime.TryGetValue(enemy, out float nextTime) && _clock < nextTime)
                {
                    continue;
                }

                _nextPushTime[enemy] = _clock + Context.Data.ChargePushInterval;
                Vector2 away = enemy.Position - center;
                Vector2 knockback = away.sqrMagnitude > Mathf.Epsilon ? away.normalized * Context.Data.ChargePushKnockback : Vector2.zero;
                Context.HitEnemy(enemy, Context.Data.ChargePushDamageRate, Context.Data.ChargePushAggro, 0f, knockback);
            }

            buffer.Clear();
        }
    }
}