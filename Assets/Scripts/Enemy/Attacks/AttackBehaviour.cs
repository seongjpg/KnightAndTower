using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 공격 방식(교체형). 상태가 없는 에셋이라 여러 적이 같은 에셋을 공유한다.
    /// 쿨타임·사거리는 EnemyData가, "어떻게 때리는가"만 여기서 정한다.
    /// </summary>
    public abstract class AttackBehaviour : ScriptableObject
    {
        [Tooltip("EnemyData.attack에 곱하는 계수")]
        public float damageMultiplier = 1f;

        public abstract void Execute(EnemyController self, ITargetable target);

        protected float Damage(EnemyController self) => self.Data.attack * damageMultiplier;
    }
}
