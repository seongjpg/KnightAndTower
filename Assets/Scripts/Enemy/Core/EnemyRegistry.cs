using System;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>살아있는 적 목록. 타워 타게팅, 범위 스킬, 웨이브 카운트가 여기서 찾는다.</summary>
    public static class EnemyRegistry
    {
        static readonly List<EnemyController> alive = new List<EnemyController>();
        public static IReadOnlyList<EnemyController> Alive => alive;
        public static int Count => alive.Count;

        internal static void Add(EnemyController e) { if (!alive.Contains(e)) alive.Add(e); }
        internal static void Remove(EnemyController e) => alive.Remove(e);

        /// <summary>pos에서 가장 가까운 적(타워 기본 타게팅). 없으면 null.</summary>
        public static EnemyController GetClosest(Vector2 pos)
        {
            EnemyController best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < alive.Count; i++)
            {
                float d = (alive[i].Position - pos).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = alive[i]; }
            }
            return best;
        }

        /// <summary>원 안의 적(몸 반경 포함)을 results에 담는다.</summary>
        public static void GetInRadius(Vector2 center, float radius, List<EnemyController> results)
        {
            results.Clear();
            for (int i = 0; i < alive.Count; i++)
            {
                var e = alive[i];
                if (Vector2.Distance(center, e.Position) <= radius + e.Radius) results.Add(e);
            }
        }

        /// <summary>공격 범위 안의 적(몸 반경 포함)을 results에 담는다. 예고 표시와 같은 판정.</summary>
        public static void GetInShape(AttackShape shape, Vector2 origin, Vector2 dir, List<EnemyController> results)
        {
            results.Clear();
            for (int i = 0; i < alive.Count; i++)
            {
                var e = alive[i];
                if (shape.Contains(origin, dir, e.Position, e.Radius)) results.Add(e);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => alive.Clear();
    }

    /// <summary>외부 시스템(경험치, 재화, 웨이브, UI)과의 연결 지점.</summary>
    public static class EnemyEvents
    {
        public static event Action<EnemyController> Spawned;
        public static event Action<EnemyController> Died;
        /// <summary>(적, 도발 여부) — 확률 판정 결과 타겟이 플레이어로 바뀌면 true</summary>
        public static event Action<EnemyController, bool> TauntChanged;

        internal static void RaiseSpawned(EnemyController e) => Spawned?.Invoke(e);
        internal static void RaiseDied(EnemyController e) => Died?.Invoke(e);
        internal static void RaiseTauntChanged(EnemyController e, bool taunted) => TauntChanged?.Invoke(e, taunted);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Spawned = null; Died = null; TauntChanged = null; }
    }

    /// <summary>적 프리팹의 각 모듈이 구현. Controller가 Init 때 일괄 호출한다.</summary>
    public interface IEnemyModule
    {
        void Setup(EnemyController owner, EnemyData data);
        void ResetModule();
    }
}
