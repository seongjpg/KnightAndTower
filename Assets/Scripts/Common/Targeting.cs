using System;
using UnityEngine;

namespace KnightTower
{
    public enum TargetKind { Tower, Player, Enemy }

    /// <summary>적이 노릴 수 있는 대상(타워, 플레이어). 적 자신도 구현한다(타워 타게팅용).</summary>
    public interface ITargetable
    {
        Vector2 Position { get; }
        /// <summary>몸 반경(타일). 사거리 판정은 "중심 거리 - 반경"으로 한다.</summary>
        float Radius { get; }
        bool IsAlive { get; }
        TargetKind Kind { get; }
        IDamageable Damageable { get; }
    }

    public interface IDamageable
    {
        void TakeDamage(DamageInfo info);
    }

    /// <summary>
    /// 피해 한 번에 실리는 모든 정보. 공격하는 쪽은 이것 하나만 만들어 던지고,
    /// 받는 쪽 모듈(Health/Aggro/Status/Movement)이 필요한 필드만 읽는다.
    /// </summary>
    [Serializable]
    public struct DamageInfo
    {
        public float Amount;
        public GameObject Source;
        public TargetKind SourceKind;
        /// <summary>적에게 쌓을 어그로(플레이어 배율이 이미 곱해진 값). 기본 공격 30, 찍기/랜스 50, 방패 100, 밀치기 30</summary>
        public float AggroAmount;
        public float StunDuration;
        public Vector2 Knockback;

        public static DamageInfo FromEnemy(GameObject source, float amount) => new DamageInfo
        {
            Amount = amount,
            Source = source,
            SourceKind = TargetKind.Enemy,
        };

        public static DamageInfo FromPlayer(GameObject source, float amount, float aggro,
            float stun = 0f, Vector2 knockback = default) => new DamageInfo
            {
                Amount = amount,
                Source = source,
                SourceKind = TargetKind.Player,
                AggroAmount = aggro,
                StunDuration = stun,
                Knockback = knockback,
            };

        public static DamageInfo FromTower(GameObject source, float amount) => new DamageInfo
        {
            Amount = amount,
            Source = source,
            SourceKind = TargetKind.Tower,
        };
    }

    /// <summary>
    /// 씬의 타워/플레이어 참조. 적은 이걸로만 타겟을 찾는다(타워·플레이어 구현과 분리).
    /// </summary>
    public static class BattleTargets
    {
        public static ITargetable Tower { get; private set; }
        public static ITargetable Player { get; private set; }

        public static void RegisterTower(ITargetable t) => Tower = t;
        public static void RegisterPlayer(ITargetable t) => Player = t;

        public static void Unregister(ITargetable t)
        {
            if (ReferenceEquals(Tower, t)) Tower = null;
            if (ReferenceEquals(Player, t)) Player = null;
        }

        public static bool IsValid(ITargetable t) => t != null && !(t is UnityEngine.Object o && o == null) && t.IsAlive;

        // point에서 대상 표면까지의 거리. 원형은 중심 거리 - Radius, ISurfaceTarget(타워 벽)은 가장 가까운 표면 점까지
        public static float EdgeDistance(ITargetable t, Vector2 point)
        {
            if (t is ISurfaceTarget surface) return Vector2.Distance(point, surface.ClosestPoint(point));
            return Vector2.Distance(point, t.Position) - t.Radius;
        }

        // 대상 몸에서 point에 가장 가까운 점. point가 몸 안이면 point 그대로
        public static Vector2 ClosestPoint(ITargetable t, Vector2 point)
        {
            if (t is ISurfaceTarget surface) return surface.ClosestPoint(point);
            Vector2 d = point - t.Position;
            float dist = d.magnitude;
            return dist <= t.Radius ? point : t.Position + d / dist * t.Radius;
        }

        /// <summary>원 안에 들어온 타워/플레이어에게 콜백(보스 범위기 등).</summary>
        public static void ForEachInCircle(Vector2 center, float radius, Action<ITargetable> action)
        {
            TryHit(Tower, center, radius, action);
            TryHit(Player, center, radius, action);
        }

        static void TryHit(ITargetable t, Vector2 center, float radius, Action<ITargetable> action)
        {
            if (!IsValid(t)) return;
            if (EdgeDistance(t, center) <= radius) action(t);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Tower = null; Player = null; }
    }
}