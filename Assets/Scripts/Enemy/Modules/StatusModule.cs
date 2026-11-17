using System;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>상태이상(기절)과 CC 면역 판정.</summary>
    public class StatusModule : MonoBehaviour, IEnemyModule
    {
        bool immuneStun;
        bool immuneKnockback;
        float stunRemaining;

        public bool IsStunned => stunRemaining > 0f;
        public float StunRemaining => stunRemaining;
        public bool CanBeKnockedBack => !immuneKnockback;

        public event Action<bool> StunChanged;

        public void Setup(EnemyController owner, EnemyData data)
        {
            immuneStun = data.immuneStun;
            immuneKnockback = data.immuneKnockback;
        }

        public void ResetModule()
        {
            bool was = IsStunned;
            stunRemaining = 0f;
            if (was) StunChanged?.Invoke(false);
        }

        /// <summary>기절. 겹치면 남은 시간 중 긴 쪽(합산하지 않음).</summary>
        public void ApplyStun(float seconds)
        {
            if (immuneStun || seconds <= 0f) return;
            bool was = IsStunned;
            stunRemaining = Mathf.Max(stunRemaining, seconds);
            if (!was) StunChanged?.Invoke(true);
        }

        public void Tick(float dt)
        {
            if (stunRemaining <= 0f) return;
            stunRemaining -= dt;
            if (stunRemaining <= 0f)
            {
                stunRemaining = 0f;
                StunChanged?.Invoke(false);
            }
        }
    }
}
