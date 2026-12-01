using System;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players;
using KnightTower.Towers;
using UnityEngine;

namespace KnightTower.Core
{
    // 인게임 진행 관리(유일한 싱글톤). 웨이브 준비·진행, 레벨업·웨이브 보상 강화 중 일시정지(GamePause), 승패 판정·처치 수 집계·보스 추적, 재시작·타이틀 이동·종료(SceneLoader)를 맡고 UI가 요청하면 표시 정보를 만들어 준다
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private WaveManager _waveManager;
        [SerializeField] private UpgradeManager _upgradeManager;
        [SerializeField] private PlayerController _player;
        [SerializeField] private TowerController _tower;
        [SerializeField] private float _readyDuration = 5f;
        [SerializeField] private float _resultDelayAfterTowerSink = 0.3f;

        private int _pendingLevelUps;
        private bool _hasPendingWaveReward;
        private bool _isWaitingNextWave;
        private float _readyTimer;
        private float _resultTimer = -1f;
        private int _killCount;
        private EnemyController _boss;
        private readonly object _offerPauseOwner = new object();
        private readonly object _resultPauseOwner = new object();

        public static GameManager Instance { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action<bool> GameEnded;

        public GameState State { get; private set; } = GameState.Title;
        public bool IsVictory { get; private set; }
        public GameEndReason EndReason { get; private set; }
        public int KillCount => _killCount;
        public WaveManager WaveManager => _waveManager;
        public UpgradeManager UpgradeManager => _upgradeManager;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[GameManager] 씬에 GameManager가 둘 이상 있어 나중 것을 제거합니다.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GamePause.Clear();
            Time.timeScale = 1f;
        }

        // 플레이어·타워 모델은 각자 Awake에서 만들어지므로 구독은 Start에서 한다
        private void Start()
        {
            _waveManager.WaveStarted += HandleWaveStarted;
            _waveManager.WaveCleared += HandleWaveCleared;
            _waveManager.Victory += HandleVictory;
            _upgradeManager.OfferResolved += HandleOfferResolved;
            _player.Model.Experience.LeveledUp += HandleLeveledUp;
            _player.Died += HandlePlayerDied;
            _tower.Destroyed += HandleTowerDestroyed;
            EnemyEvents.Died += HandleEnemyDied;
            EnemyEvents.Spawned += HandleEnemySpawned;

            if (_waveManager.InWave)
            {
                SetState(GameState.Playing);
                return;
            }

            _isWaitingNextWave = true;
            EnterReady();
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
            GamePause.Pop(_offerPauseOwner);
            GamePause.Pop(_resultPauseOwner);
            _waveManager.WaveStarted -= HandleWaveStarted;
            _waveManager.WaveCleared -= HandleWaveCleared;
            _waveManager.Victory -= HandleVictory;
            _upgradeManager.OfferResolved -= HandleOfferResolved;
            _player.Died -= HandlePlayerDied;
            _tower.Destroyed -= HandleTowerDestroyed;
            EnemyEvents.Died -= HandleEnemyDied;
            EnemyEvents.Spawned -= HandleEnemySpawned;

            if (_player.Model != null)
            {
                _player.Model.Experience.LeveledUp -= HandleLeveledUp;
            }
        }

        private void Update()
        {
            if (_resultTimer >= 0f)
            {
                TickResultDelay();
                return;
            }

            if (State != GameState.Ready)
            {
                return;
            }

            _readyTimer -= Time.deltaTime;

            if (_readyTimer <= 0f)
            {
                _waveManager.StartNextWave();
            }
        }

        public PlayerHudInfo GetPlayerInfo()
        {
            PlayerModel model = _player.Model;
            PlayerSkillData skillData = _player.SkillData;

            return new PlayerHudInfo
            {
                Level = model.Experience.Level,
                CurrentExperience = model.Experience.Current,
                RequiredExperience = model.Experience.Required,
                CurrentHealth = model.Health.Current,
                MaxHealth = model.Health.MaxHp,
                BasicAttack = new CooldownInfo(skillData.BasicCooldown, _player.BasicAttack.CooldownRemaining),
                Shield = new CooldownInfo(skillData.ShieldCooldown, _player.Shield.CooldownRemaining),
                Slam = new CooldownInfo(skillData.SlamCooldown, _player.Slam.CooldownRemaining),
                Lance = new CooldownInfo(_player.LanceCooldown, _player.Lance.CooldownRemaining),
                Charge = new CooldownInfo(skillData.ChargeCooldown, _player.Charge.CooldownRemaining),
                IsChargeEnabled = _player.IsChargeEnabled,
                Boon = model.Boon,
                BoonLevel = model.BoonLevel,
                MaxBoonLevel = model.MaxBoonLevel,
                MaxHealthLevel = GetStatLevel(model.Stats, StatType.MaxHealth),
                MoveSpeedLevel = GetStatLevel(model.Stats, StatType.MoveSpeed),
                AggroGainLevel = GetStatLevel(model.Stats, StatType.AggroGain),
                AttackPowerLevel = GetStatLevel(model.Stats, StatType.AttackPower)
            };
        }

        public TowerHudInfo GetTowerInfo()
        {
            TowerModel model = _tower.Model;
            float skillCooldown = model.Skill != null ? model.Skill.Cooldown : 0f;

            return new TowerHudInfo
            {
                CurrentHealth = model.Health.Current,
                MaxHealth = model.Health.MaxHp,
                Skill = model.Skill,
                SkillLevel = model.SkillLevel,
                MaxSkillLevel = model.MaxSkillLevel,
                SkillCooldown = new CooldownInfo(skillCooldown, _tower.SkillSlot.CooldownRemaining),
                MaxHealthLevel = GetStatLevel(model.Stats, StatType.MaxHealth),
                AttackPowerLevel = GetStatLevel(model.Stats, StatType.AttackPower),
                AttackSpeedLevel = GetStatLevel(model.Stats, StatType.AttackSpeed)
            };
        }

        public BossHudInfo GetBossInfo()
        {
            if (_boss == null || !_boss.IsAlive)
            {
                return default;
            }

            return new BossHudInfo
            {
                IsActive = true,
                Name = _boss.Data.DisplayName,
                CurrentHealth = _boss.Health.Current,
                MaxHealth = _boss.Health.MaxHp
            };
        }

        public WaveHudInfo GetWaveInfo()
        {
            int currentWave = _waveManager.CurrentWave;

            return new WaveHudInfo
            {
                CurrentWave = currentWave,
                NextWave = Mathf.Min(currentWave + 1, _waveManager.WaveCount),
                TotalWaves = _waveManager.WaveCount,
                RemainingEnemies = _waveManager.RemainingEnemies,
                ReadyRemaining = State == GameState.Ready ? Mathf.Max(0f, _readyTimer) : 0f
            };
        }

        public ResultInfo GetResultInfo()
        {
            return new ResultInfo
            {
                IsVictory = IsVictory,
                Reason = EndReason,
                ReachedWave = IsVictory ? _waveManager.WaveCount : Mathf.Max(0, _waveManager.CurrentWave),
                TotalWaves = _waveManager.WaveCount,
                KillCount = _killCount
            };
        }

        public void RestartGame()
        {
            SceneLoader.ReloadActiveScene();
        }

        public void GoToTitle()
        {
            SceneLoader.LoadTitle();
        }

        public void QuitGame()
        {
            SceneLoader.Quit();
        }

        private void HandleWaveStarted(int wave)
        {
            _isWaitingNextWave = false;

            if (State == GameState.Ready)
            {
                SetState(GameState.Playing);
            }
        }

        // 웨이브 클리어: 타워 회복 후 보상 카드를 제시하고, 고르면 다음 웨이브를 준비한다
        private void HandleWaveCleared(int wave)
        {
            if (State == GameState.Result)
            {
                return;
            }

            _tower.RecoverOnWaveClear();

            if (wave >= _waveManager.WaveCount)
            {
                return;
            }

            _isWaitingNextWave = true;
            _hasPendingWaveReward = true;
            ProcessPendingOffers();
        }

        private void HandleLeveledUp(int level)
        {
            _pendingLevelUps++;
            ProcessPendingOffers();
        }

        private void HandleOfferResolved()
        {
            ProcessPendingOffers();
        }

        // 쌓인 레벨업 카드부터, 다음으로 웨이브 보상 카드를 하나씩 제시한다. 남은 것이 없으면 게임을 다시 진행한다
        private void ProcessPendingOffers()
        {
            if (State == GameState.Result || _upgradeManager.IsOffering)
            {
                return;
            }

            while (_pendingLevelUps > 0)
            {
                _pendingLevelUps--;

                if (_upgradeManager.PresentOffers(UpgradeOfferKind.LevelUp))
                {
                    Pause();
                    return;
                }
            }

            if (_hasPendingWaveReward)
            {
                _hasPendingWaveReward = false;

                if (_upgradeManager.PresentOffers(UpgradeOfferKind.WaveReward))
                {
                    Pause();
                    return;
                }
            }

            Resume();
        }

        private void Pause()
        {
            GamePause.Push(_offerPauseOwner);
            _player.SetControlEnabled(false);
            SetState(GameState.Paused);
        }

        private void Resume()
        {
            if (State == GameState.Paused)
            {
                GamePause.Pop(_offerPauseOwner);
                _player.SetControlEnabled(true);
            }

            if (_isWaitingNextWave)
            {
                EnterReady();
            }
            else
            {
                SetState(GameState.Playing);
            }
        }

        private void EnterReady()
        {
            if (State == GameState.Ready && _readyTimer > 0f)
            {
                return;
            }

            _readyTimer = _readyDuration;
            SetState(GameState.Ready);
        }

        private void HandleEnemySpawned(EnemyController enemy)
        {
            if (enemy.Data != null && enemy.Data.isBoss)
            {
                _boss = enemy;
            }
        }

        private void HandleEnemyDied(EnemyController enemy)
        {
            if (enemy == _boss)
            {
                _boss = null;
            }

            if (State != GameState.Result)
            {
                _killCount++;
            }
        }

        private void HandleVictory()
        {
            EndGame(GameEndReason.BossDefeated);
        }

        private void HandlePlayerDied()
        {
            EndGame(GameEndReason.PlayerDied);
        }

        // 타워가 땅속으로 꺼지는 연출을 보여 준 뒤 결과 화면을 띄운다
        private void HandleTowerDestroyed()
        {
            EndGame(GameEndReason.TowerDestroyed, _tower.DestroyPresentationDuration + _resultDelayAfterTowerSink);
        }

        // 승패는 바로 확정하고 입력을 끊는다. 지연이 있으면 그동안 게임은 흐르고, 끝나면 일시정지와 결과 화면을 띄운다
        private void EndGame(GameEndReason reason, float resultDelay = 0f)
        {
            if (State == GameState.Result)
            {
                return;
            }

            IsVictory = reason == GameEndReason.BossDefeated;
            EndReason = reason;
            _player.SetControlEnabled(false);
            SetState(GameState.Result);

            if (resultDelay > 0f)
            {
                _resultTimer = resultDelay;
                return;
            }

            ShowResult();
        }

        private void TickResultDelay()
        {
            _resultTimer -= Time.deltaTime;

            if (_resultTimer < 0f)
            {
                ShowResult();
            }
        }

        private void ShowResult()
        {
            _resultTimer = -1f;
            GamePause.Push(_resultPauseOwner);
            GameEnded?.Invoke(IsVictory);
        }

        private void SetState(GameState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }

        private static int GetStatLevel(StatSet stats, StatType type)
        {
            Stat stat = stats.Get(type);
            return stat != null ? stat.UpgradeCount : 0;
        }
    }
}