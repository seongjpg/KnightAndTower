using System.Collections;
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

        /// <summary>지금 시작할 수 있는가(거리 조건 등). HP 트리거 전용 패턴은 false.</summary>
        public virtual bool CanStart(EnemyController boss, ITargetable target) => true;

        /// <summary>패턴 본체. 기절 등으로 중단되면 코루틴이 그대로 멈추고 ctx가 정리된다.</summary>
        public abstract IEnumerator Execute(BossContext ctx);

        protected static float EdgeDistance(EnemyController boss, ITargetable target) =>
            Vector2.Distance(boss.Position, target.Position) - boss.Radius - target.Radius;
    }

    /// <summary>패턴 실행 1회분의 문맥. 텔레그래프를 여기로 띄우면 중단 시 자동 정리된다.</summary>
    public class BossContext
    {
        public readonly EnemyController Boss;
        /// <summary>패턴이 시작된 순간의 어그로 대상</summary>
        public readonly ITargetable Target;
        public readonly BossPatternModule Module;

        readonly List<GameObject> telegraphs = new List<GameObject>();

        public BossContext(EnemyController boss, ITargetable target, BossPatternModule module)
        {
            Boss = boss;
            Target = target;
            Module = module;
        }

        /// <summary>원형 예고 표시(지름 1짜리 원 스프라이트 기준).</summary>
        public GameObject ShowCircle(Vector2 center, float radius)
        {
            var prefab = Module.TelegraphCircle;
            if (prefab == null) return null;
            var go = PrefabPool.Get(prefab, center, Quaternion.identity);
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            telegraphs.Add(go);
            return go;
        }

        /// <summary>직선 예고 표시(1x1 사각 스프라이트 기준). from에서 dir 방향으로 length만큼.</summary>
        public GameObject ShowRect(Vector2 from, Vector2 dir, float length, float width)
        {
            var prefab = Module.TelegraphRect;
            if (prefab == null) return null;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var go = PrefabPool.Get(prefab, from + dir.normalized * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
            go.transform.localScale = new Vector3(length, width, 1f);
            telegraphs.Add(go);
            return go;
        }

        public void ClearTelegraphs()
        {
            foreach (var t in telegraphs) PrefabPool.Release(t);
            telegraphs.Clear();
        }
    }
}
