using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 패턴 2. 돌진 — 발동 순간의 어그로 대상 방향으로 방향을 고정하고, 경로 예고 후 직진.
    /// 도발 상태면 기사가 있던 쪽으로 가므로 피할 수 있고, 아니면 타워로 간다.
    /// 기절하면 끊긴다(BossPatternModule.Interrupt).
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Boss/Charge", fileName = "Boss_Charge")]
    public class ChargePattern : BossPattern
    {
        [Tooltip("타겟이 이 거리(몸 가장자리 기준) 이상 떨어져 있을 때만 사용")] public float minDistance = 4f;
        [Tooltip("방향 예고 시간(초)")] public float windup = 0.8f;
        [Tooltip("타일/초")] public float speed = 10f;
        [Tooltip("최대 돌진 거리(타일)")] public float maxDistance = 8f;
        [Tooltip("예고 표시 폭")] public float width = 1.6f;
        [Tooltip("보스 공격력 배율")] public float damageMultiplier = 1.5f;
        [Tooltip("돌진 후 경직(초) — 반격 타이밍")] public float recoverTime = 1f;

        public override bool CanStart(EnemyController boss, ITargetable target) =>
            EdgeDistance(boss, target) >= minDistance;

        public override IEnumerator Execute(BossContext ctx)
        {
            var boss = ctx.Boss;
            if (!BattleTargets.IsValid(ctx.Target)) yield break;

            // 발동 순간 방향 고정
            Vector2 dir = (ctx.Target.Position - boss.Position).normalized;
            boss.Movement.Stop();
            boss.Movement.FaceTowards(boss.Position + dir);

            // 돌진 경로 예고: 앞으로 차오르는 띠
            var path = AttackShape.Line(maxDistance + boss.Radius, width);
            var tele = ctx.ShowTelegraph(path, boss.Position, dir);
            yield return FillTelegraph(tele, windup);
            ctx.ClearTelegraphs();
            AttackFx.PlayStrike(path, boss.Position, dir, Team.Enemy, TelegraphStyle.Strong);
            PlayImpact(boss); // 돌진 출발

            float dmg = boss.Data.attack * damageMultiplier;
            var hit = new HashSet<ITargetable>();
            float traveled = 0f;
            boss.Movement.MoveDirection(dir, speed);

            while (traveled < maxDistance)
            {
                yield return null;
                traveled += speed * Time.deltaTime;

                var player = BattleTargets.Player;
                if (Touching(boss, player) && hit.Add(player))
                    player.Damageable?.TakeDamage(DamageInfo.FromEnemy(boss.gameObject, dmg));

                var tower = BattleTargets.Tower;
                if (Touching(boss, tower))
                {
                    if (hit.Add(tower)) tower.Damageable?.TakeDamage(DamageInfo.FromEnemy(boss.gameObject, dmg));
                    break; // 타워에 부딪히면 멈춤
                }
            }

            boss.Movement.Stop();
            yield return new WaitForSeconds(recoverTime);
        }

        static bool Touching(EnemyController boss, ITargetable t) =>
            BattleTargets.IsValid(t) && Vector2.Distance(boss.Position, t.Position) <= boss.Radius + t.Radius;
    }
}
