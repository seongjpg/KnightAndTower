using System;
using UnityEngine;

namespace KnightTower
{
    public enum ShapeType { Circle, Sector, Line, Single }

    /// <summary>공격하는 쪽. 예고·이펙트 색이 갈린다(적 빨강, 아군 파랑).</summary>
    public enum Team { Ally, Enemy }

    /// <summary>예고 표시 강도. 잡몹은 옅게 해서 화면이 덮이지 않게 한다.</summary>
    public enum TelegraphStyle { Strong, Faint, None }

    /// <summary>
    /// 공격 범위 하나. 예고 표시(AttackVisual)와 피해 판정(Contains)이 같은 값을 읽으므로
    /// 화면에 보이는 범위 = 실제로 맞는 범위.
    /// 기준: origin = 공격자 위치, dir = 공격 방향. 거리 단위는 타일.
    /// </summary>
    [Serializable]
    public struct AttackShape
    {
        public ShapeType type;
        [Tooltip("원·부채꼴 반경")] public float radius;
        [Tooltip("부채꼴 전체 각도(도)")] public float angle;
        [Tooltip("직선 길이")] public float length;
        [Tooltip("직선 폭")] public float width;
        [Tooltip("공격자에서 방향 쪽으로 밀어낸 거리(원의 중심, 부채꼴 꼭짓점, 직선 시작점)")] public float forwardOffset;

        public static AttackShape Circle(float radius, float forwardOffset = 0f) =>
            new AttackShape { type = ShapeType.Circle, radius = radius, angle = 360f, forwardOffset = forwardOffset };

        public static AttackShape Sector(float radius, float angle, float forwardOffset = 0f) =>
            new AttackShape { type = ShapeType.Sector, radius = radius, angle = angle, forwardOffset = forwardOffset };

        public static AttackShape Line(float length, float width, float forwardOffset = 0f) =>
            new AttackShape { type = ShapeType.Line, length = length, width = width, forwardOffset = forwardOffset };

        /// <summary>단일 대상(타워 화살 등). 범위 판정 없이 지정한 대상만 맞는다.</summary>
        public static AttackShape Single(float markRadius = 0.4f) =>
            new AttackShape { type = ShapeType.Single, radius = markRadius };

        /// <summary>도형의 기준점(원 중심 / 부채꼴 꼭짓점 / 직선 시작점).</summary>
        public Vector2 Anchor(Vector2 origin, Vector2 dir) => origin + Normalize(dir) * forwardOffset;

        /// <summary>반경 targetRadius인 대상이 범위에 걸치는가.</summary>
        public bool Contains(Vector2 origin, Vector2 dir, Vector2 point, float targetRadius)
        {
            dir = Normalize(dir);
            Vector2 d = point - (origin + dir * forwardOffset);
            float dist = d.magnitude;

            switch (type)
            {
                case ShapeType.Circle:
                    return dist <= radius + targetRadius;

                case ShapeType.Sector:
                    {
                        if (dist > radius + targetRadius) return false;
                        if (dist <= targetRadius + 0.01f) return true; // 꼭짓점에 겹쳐 있음
                                                                       // 대상 몸 반경만큼 각도 여유
                        float tolerance = Mathf.Asin(Mathf.Clamp01(targetRadius / dist)) * Mathf.Rad2Deg;
                        return Vector2.Angle(dir, d) <= angle * 0.5f + tolerance;
                    }

                case ShapeType.Line:
                    {
                        float along = Vector2.Dot(d, dir);
                        float side = Mathf.Abs(d.x * dir.y - d.y * dir.x);
                        return along >= -targetRadius && along <= length + targetRadius && side <= width * 0.5f + targetRadius;
                    }

                default:
                    return false;
            }
        }

        static Vector2 Normalize(Vector2 dir) => dir.sqrMagnitude > 0.000001f ? dir.normalized : Vector2.right;
    }

    /// <summary>적의 공격이 아군(타워·기사) 중 누구에게 맞는지 찾는다.</summary>
    public static class CombatQuery
    {
        public static void ForEachAllyInShape(AttackShape shape, Vector2 origin, Vector2 dir, Action<ITargetable> action)
        {
            TryHit(BattleTargets.Tower, shape, origin, dir, action);
            TryHit(BattleTargets.Player, shape, origin, dir, action);
        }

        static void TryHit(ITargetable t, AttackShape shape, Vector2 origin, Vector2 dir, Action<ITargetable> action)
        {
            if (!BattleTargets.IsValid(t)) return;
            if (t is ISurfaceTarget)
            {
                // 사각 벽 대상: 범위 기준점에서 가장 가까운 벽 위의 점 또는 중심이 범위 안이면 맞는다
                Vector2 near = BattleTargets.ClosestPoint(t, shape.Anchor(origin, dir));
                if (shape.Contains(origin, dir, near, 0f) || shape.Contains(origin, dir, t.Position, 0f)) action(t);
                return;
            }
            if (shape.Contains(origin, dir, t.Position, t.Radius)) action(t);
        }
    }
}