using UnityEngine;

namespace KnightTower.Players.Skills
{
    // 쿨타임을 가진 스킬의 공통 부모
    public abstract class PlayerSkill
    {
        protected PlayerSkill(PlayerSkillContext context)
        {
            Context = context;
        }

        public float CooldownRemaining { get; private set; }
        public float CooldownDuration { get; private set; }
        public bool IsReady => CooldownRemaining <= 0f;

        protected PlayerSkillContext Context { get; }

        public virtual void Tick(float deltaTime)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - deltaTime);
            }
        }

        protected void StartCooldown(float duration)
        {
            CooldownDuration = duration;
            CooldownRemaining = duration;
        }
    }
}