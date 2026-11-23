using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KnightTower.Testing
{
    /// <summary>
    /// [테스트용] 0번 웨이브에서 원하는 몬스터를 마우스 위치에 소환한다.
    ///  - Shift+1~4: 슬롯 1~4 몬스터 소환(기본: 고블린, 늑대, 해골 궁수, 오크 방패병)
    ///  - Shift+0: 언제든 0번 웨이브로(필드의 적을 치움). N으로 1웨이브, B로 보스 웨이브
    /// 씬에 직접 붙이지 않아도 에디터/개발 빌드에서는 WaveManager에 자동으로 붙는다.
    /// WaveManager의 Start From Wave를 0으로 두면 처음부터 0번 웨이브로 시작한다.
    /// </summary>
    public class DebugMonsterSpawner : MonoBehaviour
    {
        static readonly string[] DefaultIds = { "Goblin", "Wolf", "SkeletonArcher", "OrcShield" };

        [Tooltip("Shift+1~4에 대응. 비어 있으면 기본 몬스터로 채운다")]
        [SerializeField] EnemyData[] slots = new EnemyData[4];
        [Tooltip("켜면 0번 웨이브에서만 소환(일반 웨이브의 남은 적 수가 꼬이지 않게)")]
        [SerializeField] bool onlyInDebugWave = true;
        [Tooltip("켜면 마우스 위치, 끄면 맵 가장자리 무작위 위치에 소환")]
        [SerializeField] bool spawnAtMouse = true;

        WaveManager waves;
        EnemySpawner spawner;

        void Awake()
        {
            waves = GetComponent<WaveManager>();
#if UNITY_2023_1_OR_NEWER
            if (waves == null) waves = FindFirstObjectByType<WaveManager>();
            spawner = FindFirstObjectByType<EnemySpawner>();
#else
            if (waves == null) waves = FindObjectOfType<WaveManager>();
            spawner = FindObjectOfType<EnemySpawner>();
#endif
            FillEmptySlots();
        }

        void Update()
        {
            if (GamePause.IsPaused) return;

            if (DebugInput.DebugWaveZeroPressed && waves != null)
            {
                waves.EnterDebugWave();
                return;
            }

            int slot = DebugInput.DebugSpawnSlot();
            if (slot < 0) return;

            if (onlyInDebugWave && waves != null && !waves.IsDebugWave)
            {
                Debug.Log("[Debug] 몬스터 소환은 0번 웨이브에서만 됩니다. Shift+0으로 0번 웨이브에 들어가세요.");
                return;
            }

            var data = slot < slots.Length ? slots[slot] : null;
            if (data == null)
            {
                Debug.LogWarning($"[Debug] Shift+{slot + 1} 슬롯에 몬스터가 없습니다(DebugMonsterSpawner의 Slots).");
                return;
            }

            Vector2 pos = spawnAtMouse || spawner == null ? DebugInput.MouseWorld() : spawner.RandomEdgePoint();
            var enemy = EnemySpawner.SpawnEnemy(data, pos);
            if (enemy != null) Debug.Log($"[Debug] {data.displayName} 소환 ({pos.x:0.0}, {pos.y:0.0})");
        }

        void FillEmptySlots()
        {
            if (slots == null || slots.Length < 4)
            {
                var resized = new EnemyData[4];
                if (slots != null) for (int i = 0; i < slots.Length; i++) resized[i] = slots[i];
                slots = resized;
            }

            // 1) 에디터: 기본 데이터 에셋을 이름으로 찾는다
#if UNITY_EDITOR
            for (int i = 0; i < DefaultIds.Length; i++)
            {
                if (slots[i] != null) continue;
                slots[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/KnightTower/Data/Enemies/{DefaultIds[i]}.asset");
            }
#endif
            // 2) 그래도 비었으면 웨이브 데이터에 나오는 일반 몬스터 순서대로
            if (waves == null || waves.Waves == null) return;
            var found = new List<EnemyData>();
            foreach (var w in waves.Waves)
            {
                if (w == null) continue;
                foreach (var e in w.entries)
                    if (e != null && e.enemy != null && !e.enemy.isBoss && !found.Contains(e.enemy)) found.Add(e.enemy);
            }
            int next = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) continue;
                while (next < found.Count && System.Array.IndexOf(slots, found[next]) >= 0) next++;
                if (next < found.Count) slots[i] = found[next++];
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 씬에 따로 배치하지 않아도 WaveManager가 있는 씬이면 자동으로 붙는다(릴리스 빌드에는 안 붙음)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoAttach()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        static void Attach()
        {
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<DebugMonsterSpawner>() != null) return;
            var manager = FindFirstObjectByType<WaveManager>();
#else
            if (FindObjectOfType<DebugMonsterSpawner>() != null) return;
            var manager = FindObjectOfType<WaveManager>();
#endif
            if (manager != null) manager.gameObject.AddComponent<DebugMonsterSpawner>();
        }
#endif
    }
}
