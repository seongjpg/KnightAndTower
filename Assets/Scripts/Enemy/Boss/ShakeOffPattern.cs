using System.Collections;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 패턴 4. 어그로 떨치기 — 기사를 일정 시간 연속으로 노리면(도발 상태 유지) 발동.
    /// 보스 주변 원형 예고가 차오르는 동안 제자리에서 버티고, 다 차면 보스 어그로만 0으로 초기화해 타워로 돌아선다.
    /// 예고 중 기절하면 끊기므로 기사가 찍기로 막을 수 있다. 피해는 없다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Boss/ShakeOff", fileName = "Boss_ShakeOff")]
    public class ShakeOffPattern : BossPattern
    {
        [Tooltip("도발 상태가 이 시간(초) 이상 끊기지 않고 이어지면 사용")] public float requiredTauntTime = 5f;
        [Tooltip("예고 시간(초). 이 동안 기절시키면 끊긴다")] public float telegraphTime = 1f;
        [Tooltip("예고 표시 반경(타일). 판정 없이 보여주기만 한다")] public float telegraphRadius = 2.5f;
        [Tooltip("초기화 뒤 경직(초)")] public float recoverTime = 0.5f;

        public override bool CanStart(EnemyController boss, ITargetable target) =>
            boss.Aggro.TauntedDuration >= requiredTauntTime;

        public override IEnumerator Execute(BossContext ctx)
        {
            var boss = ctx.Boss;
            boss.Movement.Stop();

            Vector2 origin = boss.Position;
            var shape = AttackShape.Circle(telegraphRadius);
            var tele = ctx.ShowTelegraph(shape, origin, Vector2.right);
            yield return FillTelegraph(tele, telegraphTime);
            ctx.ClearTelegraphs();

            boss.Aggro.ClearAggro();
            PlayImpact(boss);
            AttackFx.PlayStrike(shape, origin, Vector2.right, Team.Enemy, TelegraphStyle.Strong);
            if (boss.View != null) boss.View.PlayAttack();

            yield return new WaitForSeconds(recoverTime);
        }
    }
}