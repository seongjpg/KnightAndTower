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
        [Tooltip("플레이 시 시작할 웨이브(1부터). 보스만 테스트하려면 마지막 웨이브 번호.\n0이면 디버그용 0번 웨이브: 자동 스폰 없이 Shift+1~4로 몬스터를 직접 소환")]
        [SerializeField] int startFromWave = 1;
        [Tooltip("웨이브 클리어 후 자동으로 다음 웨이브(테스트용)")]
        [SerializeField] bool autoAdvance = true;
        [SerializeField] float delayBetweenWaves = 3f;

        /// <summary>1부터 시작. 0이면 시작 전</summary>
        public int CurrentWave { get; private set; }
        /// <summary>디버그용 0번 웨이브(자동 스폰 없음, 클리어 판정 없음)</summary>
        public bool IsDebugWave { get; private set; }
        public IReadOnlyList<WaveData> Waves => waves;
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
            if (startFromWave <= 0)
            {
                EnterDebugWave();
                return;
            }
            CurrentWave = Mathf.Clamp(startFromWave, 1, Mathf.Max(1, waves.Count)) - 1;
            if (startOnPlay) StartNextWave();
        }

        /// <summary>(테스트) 남은 적을 조용히 치우고 지정 웨이브(1부터)를 바로 시작.</summary>
        public void JumpToWave(int wave)
        {
            if (wave <= 0)
            {
                EnterDebugWave();
                return;
            }
            if (waves.Count == 0) return;
            ClearField();
            CurrentWave = Mathf.Clamp(wave, 1, waves.Count) - 1;
            StartNextWave();
        }

        /// <summary>(테스트) 남은 적을 치우고 0번 웨이브로. 자동 스폰도 클리어 판정도 없다. N으로 1웨이브, B로 보스.</summary>
        public void EnterDebugWave()
        {
            ClearField();
            CurrentWave = 0;
            IsDebugWave = true;
            WaveStarted?.Invoke(0);
            Debug.Log("[Wave] 0번 웨이브(디버그) — Shift+1~4로 몬스터 소환, N 다음 웨이브, B 보스");
        }

        void ClearField()
        {
            StopAllCoroutines();
            if (spawner != null) spawner.StopSpawning();
            for (int i = EnemyRegistry.Count - 1; i >= 0; i--) EnemyRegistry.Alive[i].DespawnSilently();
            InWave = false;
            IsDebugWave = false;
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
