using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

namespace KnightTower
{
    /// <summary>프리팹별 오브젝트 풀. 적, 화살, 텔레그래프 모두 이걸 쓴다.</summary>
    public static class PrefabPool
    {
        static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
        static Transform root;

        public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            if (!pools.TryGetValue(prefab, out var pool))
            {
                pool = new ObjectPool<GameObject>(
                    createFunc: () =>
                    {
                        var go = Object.Instantiate(prefab, Root);
                        go.SetActive(false);
                        var tag = go.GetComponent<PooledObject>();
                        if (tag == null) tag = go.AddComponent<PooledObject>();
                        tag.Prefab = prefab;
                        return go;
                    },
                    actionOnGet: null,
                    actionOnRelease: go => go.SetActive(false),
                    actionOnDestroy: go => { if (go != null) Object.Destroy(go); },
                    collectionCheck: false,
                    defaultCapacity: 32,
                    maxSize: 512);
                pools[prefab] = pool;
            }

            var obj = pool.Get();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        /// <summary>풀에서 나온 오브젝트면 반환, 아니면 Destroy.</summary>
        public static void Release(GameObject go)
        {
            if (go == null) return;
            var tag = go.GetComponent<PooledObject>();
            if (tag != null && tag.Prefab != null && pools.TryGetValue(tag.Prefab, out var pool))
            {
                if (!go.activeSelf) return; // 이중 반환 방지
                pool.Release(go);
            }
            else
            {
                Object.Destroy(go);
            }
        }

        static Transform Root
        {
            get
            {
                if (root == null) root = new GameObject("[PrefabPool]").transform;
                return root;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            pools.Clear();
            root = null;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        static void OnSceneUnloaded(Scene _)
        {
            pools.Clear();
            root = null;
        }
    }
}
