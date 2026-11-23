using System;

namespace KnightTower.Towers
{
    // 타워가 받는 피해의 입구. 지금은 그대로 Health에 넘기며, 피해 관련 기믹이 생기면 여기서 처리한다
    public class TowerDamageReceiver : IDamageable
    {
        private readonly Health _health;

        public event Action<DamageInfo> Received;

        public TowerDamageReceiver(Health health)
        {
            _health = health;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_health.IsDead)
            {
                return;
            }

            _health.TakeDamage(info);
            Received?.Invoke(info);
        }
    }
}