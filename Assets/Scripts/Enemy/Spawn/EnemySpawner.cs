using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// WaveData를 읽어 맵 가장자리에서 적을 꺼낸다. 웨이브 진행(종료 판정)은 WaveManager 몫.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Tooltip("맵 중심(비우면 이 오브젝트 위치)")]
        [SerializeField] Transform mapCenter;
        [Tooltip("맵 절반 크기(타일). 이 사각형 테두리 바깥에서 스폰")]
        [SerializeField] Vector2 mapHalfSize = new Vector2(12f, 7f);
        [Tooltip("테두리에서 바깥으로 얼마나 떨어져 스폰할지")]
        [SerializeField] float edgeMargin = 1f;

        public bool IsSpawning { get; private set; }
        /// <summary>이번 웨이브에서 아직 나오지 않은 마릿수</summary>
        public int PendingCount { get; private set; }

        Coroutine routine;

        Vector2 Center => mapCenter != null ? (Vector2)mapCenter.position : (Vector2)transform.position;

        public void StartWave(WaveData wave)
        {
            StopSpawning();
            if (wave == null) return;
            routine = StartCoroutine(SpawnRoutine(wave));
        }

        public void StopSpawning()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            IsSpawning = false;
            PendingCount = 0;
        }

        IEnumerator SpawnRoutine(WaveData wave)
        {
            var queue = BuildQueue(wave);
            PendingCount = queue.Count;
            IsSpawning = true;

            int i = 0;
            while (i < queue.Count)
            {
                int n = Mathf.Max(1, wave.spawnPerTick);
                for (int k = 0; k < n && i < queue.Count; k++, i++)
                {
                    SpawnEnemy(queue[i], RandomEdgePoint());
                    PendingCount--;
                }
                if (i < queue.Count) yield return new WaitForSeconds(wave.spawnInterval);
            }

            IsSpawning = false;
            routine = null;
        }

        static List<EnemyData> BuildQueue(WaveData wave)
        {
            var bosses = new List<EnemyData>();
            var normals = new List<EnemyData>();
            foreach (var e in wave.entries)
            {
                if (e == null || e.enemy == null) continue;
                var list = e.enemy.isBoss ? bosses : normals;
                for (int c = 0; c < e.count; c++) list.Add(e.enemy);
            }
            if (wave.shuffle)
            {
                for (int a = normals.Count - 1; a > 0; a--)
                {
                    int b = Random.Range(0, a + 1);
                    (normals[a], normals[b]) = (normals[b], normals[a]);
                }
            }
            bosses.AddRange(normals);
            return bosses;
        }

        /// <summary>맵 테두리 바깥의 무작위 지점.</summary>
        public Vector2 RandomEdgePoint()
        {
            float w = mapHalfSize.x + edgeMargin;
            float h = mapHalfSize.y + edgeMargin;
            float perimeter = 4f * (w + h);
            float r = Random.value * perimeter;
            Vector2 p;
            if (r < 2f * w) p = new Vector2(-w + r, h);                      // 위
            else if ((r -= 2f * w) < 2f * h) p = new Vector2(w, h - r);      // 오른쪽
            else if ((r -= 2f * h) < 2f * w) p = new Vector2(w - r, -h);     // 아래
            else { r -= 2f * w; p = new Vector2(-w, -h + r); }                // 왼쪽
            return Center + p;
        }

        /// <summary>풀에서 적 하나를 꺼내 초기화. 스포너 인스턴스 없이도 쓸 수 있다.</summary>
        public static EnemyController SpawnEnemy(EnemyData data, Vector2 position)
        {
            if (data == null || data.prefab == null)
            {
                Debug.LogError($"EnemyData '{(data ? data.name : "null")}'에 prefab이 없습니다.");
                return null;
            }
            var go = PrefabPool.Get(data.prefab, position, Quaternion.identity);
            var enemy = go.GetComponent<EnemyController>();
            enemy.Init(data);
            return enemy;
        }

        /// <summary>center 주변 원 위에 고르게 count마리 소환(보스 포효).</summary>
        public static void SpawnAround(EnemyData data, Vector2 center, int count, float radius)
        {
            float offset = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = offset + i * Mathf.PI * 2f / count;
                SpawnEnemy(data, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
            Gizmos.DrawWireCube(Center, new Vector3((mapHalfSize.x + edgeMargin) * 2f, (mapHalfSize.y + edgeMargin) * 2f, 0f));
            Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
            Gizmos.DrawWireCube(Center, new Vector3(mapHalfSize.x * 2f, mapHalfSize.y * 2f, 0f));
        }
#endif
    }
}
