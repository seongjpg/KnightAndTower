using System.Collections;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 패턴 3. 분노의 포효 — HP 트리거 전용(50%, 25%).
    /// 어그로 초기화 + 소환 → 다시 핑퐁 시작. 효과는 시작 즉시 적용되고 이후는 포효 모션 시간.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Boss/Roar", fileName = "Boss_Roar")]
    public class RoarPattern : BossPattern
    {
        public EnemyData summon;
        public int summonCount = 8;
        [Tooltip("보스 주변 소환 반경(타일)")] public float summonRadius = 2.5f;
        [Tooltip("살아있는 모든 적의 어그로도 초기화할지(끄면 보스만)")] public bool resetAllEnemies = true;
        [Tooltip("포효 모션 시간(초)")] public float duration = 1.5f;

        public override bool CanStart(EnemyController boss, ITargetable target) => false; // HP 트리거로만 실행

        public override IEnumerator Execute(BossContext ctx)
        {
            var boss = ctx.Boss;
            boss.Movement.Stop();

            if (resetAllEnemies)
            {
                var list = EnemyRegistry.Alive;
                for (int i = 0; i < list.Count; i++) list[i].Aggro.ClearAggro();
            }
            else
            {
                boss.Aggro.ClearAggro();
            }

            if (summon != null && summonCount > 0)
                EnemySpawner.SpawnAround(summon, boss.Position, summonCount, summonRadius);

            PlayImpact(boss);
            AttackFx.PlayStrike(AttackShape.Circle(summonRadius + 1f), boss.Position, Vector2.right, Team.Enemy, TelegraphStyle.Strong);
            if (boss.View != null) boss.View.PlayAttack();
            yield return new WaitForSeconds(duration);
        }
    }
}
