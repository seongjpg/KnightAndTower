using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>예고 시작 때 고정된 공격 정보. 타격 순간 이 값으로 판정한다.</summary>
    public struct AttackContext
    {
        public EnemyController Self;
        /// <summary>예고를 시작할 때 노리던 대상(투사체 방향 계산용)</summary>
        public ITargetable Target;
        public Vector2 Origin;
        public Vector2 Direction;
        public AttackShape Shape;
    }

    /// <summary>
    /// 공격 방식(교체형). 상태가 없는 에셋이라 여러 적이 같은 에셋을 공유한다.
    /// 쿨타임·사거리·범위·예고 시간은 EnemyData가, "타격 순간 무엇을 하는가"만 여기서 정한다.
    /// </summary>
    public abstract class AttackBehaviour : ScriptableObject
    {
        [Tooltip("EnemyData.attack에 곱하는 계수")]
        public float damageMultiplier = 1f;

        /// <summary>타격 순간 범위 이펙트(휘두르기 등)를 재생할지. 원거리는 투사체가 모션이라 false.</summary>
        public virtual bool PlaysStrikeFx => true;

        /// <summary>
        /// 대상 한 명만 노리는 공격인가. 참이면 예고가 바닥 범위 대신 대상 발밑 표식으로 뜨고 대상을 따라간다.
        /// </summary>
        public virtual bool IsSingleTarget(EnemyController self) => false;

        /// <summary>예고가 끝나는 순간 호출.</summary>
        public abstract void Strike(EnemyController self, AttackContext ctx);

        protected float Damage(EnemyController self) => self.Data.attack * damageMultiplier;
    }
}
