//using System.Collections.Generic;
//using KnightTower.Enemies;
//using UnityEngine;
//using UnityEngine.InputSystem;

//namespace KnightTower.Players
//{
//    // 기능 테스트용. 숫자키로 피해·회복·경험치·도발을, T·N·B·J로 적 기절·다음 웨이브·보스 웨이브·보스 피해를 실행하고 피격 결과를 찍는다
//    public class PlayerDebugTester : MonoBehaviour
//    {
//        [SerializeField] private PlayerController _player;
//        [SerializeField] private WaveManager _waves;
//        [SerializeField] private float _damageAmount = 50f;
//        [SerializeField] private float _healAmount = 50f;
//        [SerializeField] private float _experienceAmount = 40f;
//        [SerializeField] private float _tauntRadius = 3f;
//        [SerializeField] private float _tauntAggro = 100f;
//        [SerializeField] private float _stunAllDuration = 2f;

//        private readonly List<EnemyController> _buffer = new List<EnemyController>();

//        private void Start()
//        {
//            PlayerModel model = _player.Model;
//            model.Health.HpChanged += HandleHealthChanged;
//            model.Health.Died += HandleDied;
//            model.Experience.Changed += HandleExperienceChanged;
//            model.Experience.LeveledUp += HandleLeveledUp;
//            _player.DamageReceiver.Processed += HandleDamageProcessed;
//        }

//        private void OnDestroy()
//        {
//            if (_player == null || _player.Model == null)
//            {
//                return;
//            }

//            PlayerModel model = _player.Model;
//            model.Health.HpChanged -= HandleHealthChanged;
//            model.Health.Died -= HandleDied;
//            model.Experience.Changed -= HandleExperienceChanged;
//            model.Experience.LeveledUp -= HandleLeveledUp;
//            _player.DamageReceiver.Processed -= HandleDamageProcessed;
//        }

//        private void Update()
//        {
//            Keyboard keyboard = Keyboard.current;

//            if (keyboard == null)
//            {
//                return;
//            }

//            // Shift+숫자는 몬스터 소환(DebugMonsterSpawner)용이라 여기서는 무시
//            bool shift = keyboard.shiftKey.isPressed;

//            if (!shift && keyboard.digit1Key.wasPressedThisFrame)
//            {
//                _player.Damageable.TakeDamage(DamageInfo.FromEnemy(gameObject, _damageAmount));
//            }

//            if (!shift && keyboard.digit2Key.wasPressedThisFrame)
//            {
//                _player.Model.Health.Heal(_healAmount);
//            }

//            if (!shift && keyboard.digit3Key.wasPressedThisFrame)
//            {
//                _player.AddExperience(_experienceAmount);
//            }

//            if (!shift && keyboard.digit4Key.wasPressedThisFrame)
//            {
//                TauntNearby();
//            }

//            if (keyboard.tKey.wasPressedThisFrame)
//            {
//                StunAll();
//            }

//            // 진행 중인 웨이브도 건너뛴다(StartNextWave는 웨이브 중에는 무시됨)
//            if (keyboard.nKey.wasPressedThisFrame && _waves != null)
//            {
//                _waves.SkipToNextWave();
//            }

//            if (keyboard.bKey.wasPressedThisFrame && _waves != null)
//            {
//                _waves.JumpToBossWave();
//            }

//            if (keyboard.jKey.wasPressedThisFrame)
//            {
//                HurtBoss();
//            }
//        }

//        // 보스 최대 체력의 10% 피해. 포효(50%·25%) 확인용이며 어그로는 쌓지 않는다
//        private void HurtBoss()
//        {
//            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

//            for (int i = alive.Count - 1; i >= 0; i--)
//            {
//                EnemyController enemy = alive[i];

//                if (enemy.Data == null || !enemy.Data.isBoss)
//                {
//                    continue;
//                }

//                enemy.Health.TakeDamage(DamageInfo.FromPlayer(gameObject, enemy.Health.MaxHp * 0.1f, 0f));
//                Debug.Log($"[Debug] 보스 HP {enemy.Health.Current:0}/{enemy.Health.MaxHp:0} ({enemy.Health.Ratio:P0})");
//            }
//        }

//        // 피해 없이 주변 적의 어그로만 올려 적이 플레이어를 노리는지 확인한다
//        private void TauntNearby()
//        {
//            EnemyRegistry.GetInRadius(_player.Position, _tauntRadius, _buffer);

//            for (int i = 0; i < _buffer.Count; i++)
//            {
//                _buffer[i].AddAggro(_tauntAggro * _player.Model.AggroGain);
//            }
//        }

//        private void StunAll()
//        {
//            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

//            for (int i = 0; i < alive.Count; i++)
//            {
//                alive[i].Status.ApplyStun(_stunAllDuration);
//            }
//        }

//        private void HandleDamageProcessed(float rawAmount, float appliedAmount, float reflectedAmount)
//        {
//            Debug.Log($"[Player] 피격 {rawAmount} → {appliedAmount} (반사 {reflectedAmount})");
//        }

//        private void HandleHealthChanged(float current, float max)
//        {
//            Debug.Log($"[Player] 체력 {current} / {max}");
//        }

//        private void HandleDied()
//        {
//            Debug.Log("[Player] 사망");
//        }

//        private void HandleExperienceChanged(float current, float required)
//        {
//            Debug.Log($"[Player] 경험치 {current} / {required}");
//        }

//        private void HandleLeveledUp(int level)
//        {
//            Debug.Log($"[Player] 레벨 업 → {level}");
//        }
//    }
//}