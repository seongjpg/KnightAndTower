using System.Collections;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 패턴 1. 내려찍기 — 보스 앞 원형 범위 예고(1초 동안 차오름) 후 타격. 기사는 피하거나 방패로 버틴다.
    /// 범위 안의 타워도 맞는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Boss/Slam", fileName = "Boss_Slam")]
    public class SlamPattern : BossPattern
    {
        [Tooltip("타겟이 이 거리(몸 가장자리 기준) 안에 있을 때만 사용")] public float triggerDistance = 2.5f;
        [Tooltip("판정·예고 범위. 기본: 보스 앞 1.5타일 지점 중심, 반경 2 원")] public AttackShape shape = AttackShape.Circle(2f, 1.5f);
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

            // 위치·방향 고정
            Vector2 origin = boss.Position;
            Vector2 dir = boss.Movement.Facing;

            var tele = ctx.ShowTelegraph(shape, origin, dir);
            yield return FillTelegraph(tele, telegraphTime);
            ctx.ClearTelegraphs();

            AttackFx.PlayStrike(shape, origin, dir, Team.Enemy, TelegraphStyle.Strong);
            PlayImpact(boss);
            float dmg = boss.Data.attack * damageMultiplier;
            CombatQuery.ForEachAllyInShape(shape, origin, dir,
                t => t.Damageable?.TakeDamage(DamageInfo.FromEnemy(boss.gameObject, dmg)));
            if (boss.View != null) boss.View.PlayAttack();

            yield return new WaitForSeconds(recoverTime);
        }
    }
}
