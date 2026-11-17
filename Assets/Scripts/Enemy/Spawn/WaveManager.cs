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
        [Tooltip("플레이 시 시작할 웨이브(1부터). 보스만 테스트하려면 마지막 웨이브 번호")]
        [SerializeField] int startFromWave = 1;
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
            CurrentWave = Mathf.Clamp(startFromWave, 1, Mathf.Max(1, waves.Count)) - 1;
            if (startOnPlay) StartNextWave();
        }

        /// <summary>(테스트) 남은 적을 조용히 치우고 지정 웨이브(1부터)를 바로 시작.</summary>
        public void JumpToWave(int wave)
        {
            if (waves.Count == 0) return;
            StopAllCoroutines();
            spawner.StopSpawning();
            for (int i = EnemyRegistry.Count - 1; i >= 0; i--) EnemyRegistry.Alive[i].DespawnSilently();
            InWave = false;
            CurrentWave = Mathf.Clamp(wave, 1, waves.Count) - 1;
            StartNextWave();
        }

        public void JumpToBossWave() => JumpToWave(waves.Count);

        /// <summary>(테스트) 진행 중인 웨이브를 건너뛰고 다음 웨이브 시작. 마지막 웨이브면 무시.</summary>
        public void SkipToNextWave()
        {
            if (CurrentWave >= waves.Count)
            {
                Debug.Log("[Wave] 이미 마지막 웨이브입니다.");
                return;
            }
            JumpToWave(CurrentWave + 1);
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
