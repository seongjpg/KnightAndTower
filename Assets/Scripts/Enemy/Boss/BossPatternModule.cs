using System;
using System.Collections;
using System.Collections.Generic;
using KnightTower.Audio;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 보스 전용 모듈. 일반 적 프리팹에 이것만 더 붙이면 보스가 된다.
    /// - HP 트리거 패턴(분노의 포효)은 구간을 넘으면 최우선으로 실행
    /// - 일반 패턴은 쿨타임이 끝났고 CanStart가 참인 것 중 목록 순서대로 1개
    /// - 기절하면 Interrupt()로 즉시 중단(돌진 포함)
    /// </summary>
    public class BossPatternModule : MonoBehaviour, IEnemyModule
    {
        [Serializable]
        public class HpTrigger
        {
            [Range(0f, 1f)] public float hpRatio = 0.5f;
            public BossPattern pattern;
            [NonSerialized] public bool fired;
        }

        [Tooltip("우선순위 순서(위에 있을수록 먼저 검사)")]
        [SerializeField] List<BossPattern> patterns = new List<BossPattern>();
        [SerializeField] List<HpTrigger> hpTriggers = new List<HpTrigger>();
        [Tooltip("패턴이 끝난 뒤 다음 패턴까지 최소 간격(초). 그 사이엔 기본 공격")]
        [SerializeField] float minGapBetweenPatterns = 1.5f;

        EnemyController owner;
        readonly Dictionary<BossPattern, float> readyTime = new Dictionary<BossPattern, float>();
        readonly Queue<BossPattern> pending = new Queue<BossPattern>();
        Coroutine running;
        BossContext context;
        float gapUntil;

        public bool IsRunning => running != null;
        public BossPattern CurrentPattern { get; private set; }

        public event Action<BossPattern> PatternStarted;
        public event Action<BossPattern> PatternEnded;

        void Awake()
        {
            GetComponent<Health>().HpChanged += OnHpChanged;
        }

        public void Setup(EnemyController o, EnemyData data) => owner = o;

        public void ResetModule()
        {
            Interrupt();
            readyTime.Clear();
            foreach (var p in patterns)
                if (p != null) readyTime[p] = Time.time + p.initialDelay;
            foreach (var t in hpTriggers) t.fired = false;
            pending.Clear();
            gapUntil = 0f;
        }

        void OnHpChanged(float current, float max)
        {
            if (max <= 0f || owner == null || !owner.IsAlive) return;
            float ratio = current / max;
            foreach (var t in hpTriggers)
            {
                if (t.fired || t.pattern == null || ratio > t.hpRatio) continue;
                t.fired = true;
                pending.Enqueue(t.pattern);
            }
        }

        /// <summary>시작했으면(또는 이미 실행 중이면) true.</summary>
        public bool TryStartPattern()
        {
            if (IsRunning) return true;

            if (pending.Count > 0)
            {
                Begin(pending.Dequeue(), owner.Aggro.CurrentTarget);
                return true;
            }

            if (Time.time < gapUntil) return false;
            var target = owner.Aggro.CurrentTarget;
            if (!BattleTargets.IsValid(target)) return false;

            foreach (var p in patterns)
            {
                if (p == null) continue;
                if (readyTime.TryGetValue(p, out var t) && Time.time < t) continue;
                if (!p.CanStart(owner, target)) continue;
                Begin(p, target);
                return true;
            }
            return false;
        }

        /// <summary>실행 중인 패턴을 즉시 중단(기절, 사망).</summary>
        public void Interrupt()
        {
            if (running == null) return;
            if (logPatterns && CurrentPattern != null) Debug.Log($"[Boss] {CurrentPattern.displayName} 중단");
            StopCoroutine(running);
            Finish();
        }

        void Begin(BossPattern p, ITargetable target)
        {
            readyTime[p] = Time.time + p.cooldown;
            var ctx = new BossContext(owner, target, this);
            context = ctx;
            CurrentPattern = p;
            running = null;
            var co = StartCoroutine(Run(p, ctx));
            // 첫 yield 전에 끝난 패턴(즉시 yield break)은 이미 Finish됨 → running을 남기지 않는다
            if (context == ctx) running = co;
        }

        [Tooltip("패턴 시작/종료를 콘솔에 출력")]
        [SerializeField] bool logPatterns = true;

        IEnumerator Run(BossPattern p, BossContext ctx)
        {
            if (logPatterns)
            {
                string who = ctx.Target == null ? "없음" : ctx.Target.Kind == TargetKind.Player ? "기사" : "타워";
                Debug.Log($"[Boss] {p.displayName} 시작 (타겟: {who}, HP {owner.Health.Ratio:P0})");
            }
            p.startSound.PlayAt(owner.Position);
            PatternStarted?.Invoke(p);
            yield return p.Execute(ctx);
            Finish();
        }

        void Finish()
        {
            var p = CurrentPattern;
            context?.ClearTelegraphs();
            context = null;
            running = null;
            CurrentPattern = null;
            gapUntil = Time.time + minGapBetweenPatterns;
            if (owner != null) owner.Movement.Stop();
            if (p != null) PatternEnded?.Invoke(p);
        }
    }
}
