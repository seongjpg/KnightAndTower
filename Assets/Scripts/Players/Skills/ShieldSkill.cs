using System;
using System.Collections.Generic;
using KnightTower.Enemies;

namespace KnightTower.Players.Skills
{
    // 방패 들기. 드는 순간 주변 도발, 해제되면 쿨타임 시작. 피해 감소는 PlayerDamageReceiver가 IsActive를 보고 적용한다
    public class ShieldSkill : PlayerSkill
    {
        private float _heldTime;

        public event Action Raised;
        public event Action Lowered;

        public ShieldSkill(PlayerSkillContext context) : base(context)
        {
        }

        public bool IsActive { get; private set; }
        public float RemainingHoldRatio => IsActive ? 1f - _heldTime / Context.Data.ShieldMaxDuration : 0f;

        // 우클릭을 누르고 있는지를 받아 들기·유지·해제를 판정한다
        public void Tick(bool isHeld, float deltaTime)
        {
            if (!IsActive)
            {
                base.Tick(deltaTime);

                if (isHeld && IsReady)
                {
                    Raise();
                }

                return;
            }

            _heldTime += deltaTime;

            if (!isHeld || _heldTime >= Context.Data.ShieldMaxDuration)
            {
                Lower();
            }
        }

        // 다른 스킬을 쓰면 방패가 내려가고 그때부터 쿨타임이 돈다
        public void Cancel()
        {
            if (IsActive)
            {
                Lower();
            }
        }

        private void Raise()
        {
            IsActive = true;
            _heldTime = 0f;
            Taunt();
            Raised?.Invoke();
        }

        private void Lower()
        {
            IsActive = false;
            StartCooldown(Context.Data.ShieldCooldown);
            Lowered?.Invoke();
        }

        private void Taunt()
        {
            List<EnemyController> buffer = Context.EnemyBuffer;
            EnemyRegistry.GetInRadius(Context.Model.Position, Context.Data.ShieldTauntRadius, buffer);
            float aggro = Context.Data.ShieldTauntAggro * Context.Model.AggroGain;

            for (int i = 0; i < buffer.Count; i++)
            {
                buffer[i].AddAggro(aggro);
            }

            buffer.Clear();
        }
    }
}