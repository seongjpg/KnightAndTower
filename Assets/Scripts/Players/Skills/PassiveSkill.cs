//using System;
//using System.Collections.Generic;
//using KnightTower.Enemies;
//using UnityEngine;

//namespace KnightTower.Players.Skills
//{
//    // 패시브. 순수 좌우로 일정 시간 이동하면 발동해 이동 속도가 오르고 닿는 적을 밀친다. 발동 중에는 W·S 단독 수직 이동을 막는다
//    public class PassiveSkill
//    {
//        private readonly PlayerSkillContext _context;
//        private readonly Dictionary<EnemyController, float> _nextPushTime = new Dictionary<EnemyController, float>();
//        private float _chargeTime;
//        private float _chargeDirection;
//        private float _idleTime;
//        private float _clock;

//        public event Action<Vector2> Activated;
//        public event Action Deactivated;

//        public PassiveSkill(PlayerSkillContext context)
//        {
//            _context = context;
//        }

//        public bool IsActive { get; private set; }
//        public float ChargeRatio => IsActive ? 1f : Mathf.Clamp01(_chargeTime / _context.Data.PassiveChargeTime);

//        // 이동 입력과 방패 상태를 받아 충전·발동·해제·밀치기를 처리한다
//        public void Tick(Vector2 moveInput, bool isShieldActive, float deltaTime)
//        {
//            _clock += deltaTime;

//            if (IsActive)
//            {
//                UpdateActive(moveInput, deltaTime);
//            }
//            else
//            {
//                UpdateCharge(moveInput, isShieldActive, deltaTime);
//            }
//        }

//        // 발동 중 W·S 단독 입력은 미입력으로 바꾼다. 미입력이 이어지면 해제 규칙대로 패시브가 풀린다
//        public Vector2 FilterMoveInput(Vector2 moveInput)
//        {
//            bool isPureVertical = Mathf.Approximately(moveInput.x, 0f) && !Mathf.Approximately(moveInput.y, 0f);
//            return IsActive && isPureVertical ? Vector2.zero : moveInput;
//        }

//        // 방패 들기·찍기 사용 시 패시브와 충전을 초기화한다
//        public void Reset()
//        {
//            _chargeTime = 0f;
//            _chargeDirection = 0f;
//            _idleTime = 0f;

//            if (!IsActive)
//            {
//                return;
//            }

//            IsActive = false;
//            _nextPushTime.Clear();
//            Deactivated?.Invoke();
//        }

//        private void UpdateCharge(Vector2 moveInput, bool isShieldActive, float deltaTime)
//        {
//            bool isPureHorizontal = !Mathf.Approximately(moveInput.x, 0f) && Mathf.Approximately(moveInput.y, 0f);

//            if (isShieldActive || !isPureHorizontal)
//            {
//                _chargeTime = 0f;
//                _chargeDirection = 0f;
//                return;
//            }

//            float direction = Mathf.Sign(moveInput.x);

//            if (!Mathf.Approximately(direction, _chargeDirection))
//            {
//                _chargeDirection = direction;
//                _chargeTime = 0f;
//            }

//            _chargeTime += deltaTime;

//            if (_chargeTime >= _context.Data.PassiveChargeTime)
//            {
//                IsActive = true;
//                _idleTime = 0f;
//                Activated?.Invoke(new Vector2(direction, 0f));
//            }
//        }

//        private void UpdateActive(Vector2 moveInput, float deltaTime)
//        {
//            if (moveInput.sqrMagnitude > Mathf.Epsilon)
//            {
//                _idleTime = 0f;
//            }
//            else
//            {
//                _idleTime += deltaTime;

//                if (_idleTime >= _context.Data.PassiveIdleReleaseTime)
//                {
//                    Reset();
//                    return;
//                }
//            }

//            PushNearby();
//        }

//        private void PushNearby()
//        {
//            Vector2 center = _context.Model.Position;
//            List<EnemyController> buffer = _context.EnemyBuffer;
//            EnemyRegistry.GetInRadius(center, _context.Data.PassivePushRadius, buffer);

//            for (int i = 0; i < buffer.Count; i++)
//            {
//                EnemyController enemy = buffer[i];

//                if (_nextPushTime.TryGetValue(enemy, out float nextTime) && _clock < nextTime)
//                {
//                    continue;
//                }

//                _nextPushTime[enemy] = _clock + _context.Data.PassivePushInterval;
//                Vector2 away = enemy.Position - center;
//                Vector2 knockback = away.sqrMagnitude > Mathf.Epsilon ? away.normalized * _context.Data.PassivePushKnockback : Vector2.zero;
//                _context.HitEnemy(enemy, _context.Data.PassivePushDamageRate, _context.Data.PassivePushAggro, 0f, knockback);
//            }

//            buffer.Clear();
//        }
//    }
//}