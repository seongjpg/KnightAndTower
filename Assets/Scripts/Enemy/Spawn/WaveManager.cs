using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>
    /// 웨이브 진행. 적 이벤트만 세서 종료를 판정한다(적은 웨이브를 모른다).
    /// 웨이브 종료 후 강화 UI가 생기면 autoAdvance를 끄고 UI에서 StartNextWave()를 부르면 된다.
    /// </summary>
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] EnemySpawner spawner;
        [SerializeField] List<WaveData> waves = new List<WaveData>();
        [SerializeField] bool startOnPlay = true;
        [Tooltip("웨이브 클리어 후 자동으로 다음 웨이브(테스트용)")]
        [SerializeField] bool autoAdvance = true;
        [SerializeField] float delayBetweenWaves = 3f;

        /// <summary>1부터 시작. 0이면 시작 전</summary>
        public int CurrentWave { get; private set; }
        public int WaveCount => waves.Count;
        public bool InWave { get; private set; }
        /// <summary>남은 적 = 아직 안 나온 수 + 살아있는 수(UI 상단 표시용)</summary>
        public int RemainingEnemies => (spawner != null ? spawner.PendingCount : 0) + EnemyRegistry.Count;

        public event Action<int> WaveStarted;
        public event Action<int> WaveCleared;
        /// <summary>마지막 웨이브의 보스 처치 = 승리</summary>
        public event Action Victory;

        void OnEnable() => EnemyEvents.Died += OnEnemyDied;
        void OnDisable() => EnemyEvents.Died -= OnEnemyDied;

        void Start()
        {
#if UNITY_2023_1_OR_NEWER
            if (spawner == null) spawner = FindFirstObjectByType<EnemySpawner>();
#else
            if (spawner == null) spawner = FindObjectOfType<EnemySpawner>();
#endif
            if (startOnPlay) StartNextWave();
        }

        public void StartNextWave()
        {
            if (InWave || CurrentWave >= waves.Count) return;
            CurrentWave++;
            InWave = true;
            spawner.StartWave(waves[CurrentWave - 1]);
            WaveStarted?.Invoke(CurrentWave);
            Debug.Log($"[Wave] {CurrentWave} 시작 ({waves[CurrentWave - 1].TotalCount}마리)");
        }

        void OnEnemyDied(EnemyController enemy)
        {
            if (!InWave) return;

            if (enemy.Data.isBoss && CurrentWave == waves.Count)
            {
                InWave = false;
                spawner.StopSpawning();
                Debug.Log("[Wave] 보스 처치 — 승리");
                Victory?.Invoke();
                return;
            }

            if (!spawner.IsSpawning && EnemyRegistry.Count == 0)
            {
                InWave = false;
                Debug.Log($"[Wave] {CurrentWave} 클리어");
                WaveCleared?.Invoke(CurrentWave);
                if (autoAdvance && CurrentWave < waves.Count) StartCoroutine(AdvanceAfterDelay());
            }
        }

        IEnumerator AdvanceAfterDelay()
        {
            yield return new WaitForSeconds(delayBetweenWaves);
            StartNextWave();
        }
    }
}
