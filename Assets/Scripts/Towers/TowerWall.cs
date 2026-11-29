using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 사각 벽. 벽에 겹친 적을 몸 반경만큼 바깥으로 밀어낸다. 기사는 타워의 BoxCollider2D가 물리로 막는다
    public class TowerWall
    {
        private readonly Vector2 _center;
        private readonly Vector2 _halfSize;

        public TowerWall(Vector2 center, Vector2 size)
        {
            _center = center;
            _halfSize = size * 0.5f;
        }

        public void PushOutEnemies()
        {
            IReadOnlyList<EnemyController> enemies = EnemyRegistry.Alive;

            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyController enemy = enemies[i];
                Vector2 position = enemy.Position;

                if (TryPushOut(position, enemy.Radius, out Vector2 resolved))
                {
                    enemy.transform.position = resolved;
                }
            }
        }

        // 벽 위(안쪽 포함)에서 주어진 점에 가장 가까운 점. 점이 벽 안이면 그 점 그대로
        public Vector2 ClosestPoint(Vector2 point)
        {
            Vector2 local = point - _center;
            return _center + new Vector2(Mathf.Clamp(local.x, -_halfSize.x, _halfSize.x), Mathf.Clamp(local.y, -_halfSize.y, _halfSize.y));
        }

        // 원(중심·반경)이 벽과 겹치면 벽 밖으로 밀어낸 위치를 돌려준다. 중심이 벽 안이면 가장 얕은 축으로 뺀다
        public bool TryPushOut(Vector2 position, float radius, out Vector2 resolved)
        {
            Vector2 local = position - _center;
            float absX = Mathf.Abs(local.x);
            float absY = Mathf.Abs(local.y);

            if (absX <= _halfSize.x && absY <= _halfSize.y)
            {
                if (_halfSize.x - absX < _halfSize.y - absY)
                {
                    local.x = (local.x < 0f ? -1f : 1f) * (_halfSize.x + radius);
                }
                else
                {
                    local.y = (local.y < 0f ? -1f : 1f) * (_halfSize.y + radius);
                }

                resolved = _center + local;
                return true;
            }

            Vector2 closest = new Vector2(Mathf.Clamp(local.x, -_halfSize.x, _halfSize.x), Mathf.Clamp(local.y, -_halfSize.y, _halfSize.y));
            Vector2 offset = local - closest;
            float sqrDistance = offset.sqrMagnitude;

            if (sqrDistance >= radius * radius)
            {
                resolved = position;
                return false;
            }

            resolved = _center + closest + offset / Mathf.Sqrt(sqrDistance) * radius;
            return true;
        }
    }
}