using System.Collections;
using KnightTower.Audio;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 보스 패턴 1개 = 에셋 1개. 런타임 상태(쿨타임 등)는 BossPatternModule이 들고 있으므로
    /// 같은 에셋을 여러 보스가 공유해도 된다.
    /// </summary>
    public abstract class BossPattern : ScriptableObject
    {
        public string displayName;
        [Tooltip("사용 후 다시 쓸 수 있기까지(초)")] public float cooldown = 8f;
        [Tooltip("스폰 후 첫 사용까지 대기(초)")] public float initialDelay = 2f;

        [Header("사운드")]
        [Tooltip("패턴 시작(예고) 때 재생")] public SoundCue startSound;
        [Tooltip("타격·돌진 등 실제로 터지는 순간 재생")] public SoundCue impactSound;

        [Header("애니메이션")]
        [Tooltip("패턴 시작 때 보낼 애니메이터 트리거 이름(예: Slam). 비우면 보내지 않는다. 패턴 중에는 Pattern(bool)이 켜진다")] public string animatorTrigger;

        /// <summary>지금 시작할 수 있는가(거리 조건 등). HP 트리거 전용 패턴은 false.</summary>
        public virtual bool CanStart(EnemyController boss, ITargetable target) => true;

        /// <summary>패턴 본체. 기절 등으로 중단되면 코루틴이 그대로 멈추고 ctx가 정리된다.</summary>
        public abstract IEnumerator Execute(BossContext ctx);

        protected void PlayImpact(EnemyController boss) => impactSound.PlayAt(boss.Position);

        /// <summary>time초 동안 예고 안쪽을 0→100% 채운다.</summary>
        protected static IEnumerator FillTelegraph(AttackVisual v, float time)
        {
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                if (v != null) v.SetProgress(t / time);
                yield return null;
            }
        }

        protected static float EdgeDistance(EnemyController boss, ITargetable target) =>
            BattleTargets.EdgeDistance(target, boss.Position) - boss.Radius;
    }

    /// <summary>패턴 실행 1회분의 문맥. 텔레그래프를 여기로 띄우면 중단 시 자동 정리된다.</summary>
    public class BossContext
    {
        public readonly EnemyController Boss;
        /// <summary>패턴이 시작된 순간의 어그로 대상</summary>
        public readonly ITargetable Target;
        public readonly BossPatternModule Module;

        readonly List<AttackVisual> telegraphs = new List<AttackVisual>();

        public BossContext(EnemyController boss, ITargetable target, BossPatternModule module)
        {
            Boss = boss;
            Target = target;
            Module = module;
        }

        /// <summary>예고 표시(적 색, 진하게). 패턴이 끝나거나 끊기면 자동 정리.</summary>
        public AttackVisual ShowTelegraph(AttackShape shape, Vector2 origin, Vector2 dir)
        {
            var v = AttackFx.ShowTelegraph(shape, origin, dir, Team.Enemy, TelegraphStyle.Strong);
            if (v != null) telegraphs.Add(v);
            return v;
        }

        public void ClearTelegraphs()
        {
            foreach (var t in telegraphs) AttackFx.Release(t);
            telegraphs.Clear();
        }
    }
}