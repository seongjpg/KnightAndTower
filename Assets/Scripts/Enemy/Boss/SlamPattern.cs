using System.Collections;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 패턴 1. 내려찍기 — 1초 예고 후 전방 원형 범위 공격. 기사는 피하거나 방패로 버틴다.
    /// 범위 안의 타워도 맞는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Boss/Slam", fileName = "Boss_Slam")]
    public class SlamPattern : BossPattern
    {
        [Tooltip("타겟이 이 거리(몸 가장자리 기준) 안에 있을 때만 사용")] public float triggerDistance = 2.5f;
        [Tooltip("판정 원의 반경(타일)")] public float radius = 2f;
        [Tooltip("보스 중심에서 판정 원 중심까지 거리")] public float forwardOffset = 1.5f;
        public float telegraphTime = 1f;
        [Tooltip("보스 공격력 배율")] public float damageMultiplier = 2f;
        [Tooltip("내려찍은 뒤 경직(초)")] public float recoverTime = 0.6f;

        public override bool CanStart(EnemyController boss, ITargetable target) =>
            EdgeDistance(boss, target) <= triggerDistance;

        public override IEnumerator Execute(BossContext ctx)
        {
            var boss = ctx.Boss;
            boss.Movement.Stop();
            if (BattleTargets.IsValid(ctx.Target)) boss.Movement.FaceTowards(ctx.Target.Position);
            Vector2 center = boss.Position + boss.Movement.Facing * forwardOffset;

            ctx.ShowCircle(center, radius);
            yield return new WaitForSeconds(telegraphTime);
            ctx.ClearTelegraphs();

            float dmg = boss.Data.attack * damageMultiplier;
            BattleTargets.ForEachInCircle(center, radius,
                t => t.Damageable?.TakeDamage(DamageInfo.FromEnemy(boss.gameObject, dmg)));
            if (boss.View != null) boss.View.PlayAttack();

            yield return new WaitForSeconds(recoverTime);
        }
    }
}
