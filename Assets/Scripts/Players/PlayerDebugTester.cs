using System.Collections.Generic;
using KnightTower.Enemies;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KnightTower.Players
{
    // 기능 테스트용. 숫자키로 피해·회복·경험치·도발을, T·N으로 적 기절·다음 웨이브를 실행하고 피격 결과를 찍는다
    public class PlayerDebugTester : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private WaveManager _waves;
        [SerializeField] private float _damageAmount = 50f;
        [SerializeField] private float _healAmount = 50f;
        [SerializeField] private float _experienceAmount = 40f;
        [SerializeField] private float _tauntRadius = 3f;
        [SerializeField] private float _tauntAggro = 100f;
        [SerializeField] private float _stunAllDuration = 2f;

        private readonly List<EnemyController> _buffer = new List<EnemyController>();

        private void Start()
        {
            PlayerModel model = _player.Model;
            model.Health.HpChanged += HandleHealthChanged;
            model.Health.Died += HandleDied;
            model.Experience.Changed += HandleExperienceChanged;
            model.Experience.LeveledUp += HandleLeveledUp;
            _player.DamageReceiver.Processed += HandleDamageProcessed;
        }

        private void OnDestroy()
        {
            if (_player == null || _player.Model == null)
            {
                return;
            }

            PlayerModel model = _player.Model;
            model.Health.HpChanged -= HandleHealthChanged;
            model.Health.Died -= HandleDied;
            model.Experience.Changed -= HandleExperienceChanged;
            model.Experience.LeveledUp -= HandleLeveledUp;
            _player.DamageReceiver.Processed -= HandleDamageProcessed;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _player.Damageable.TakeDamage(DamageInfo.FromEnemy(gameObject, _damageAmount));
            }

            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                _player.Model.Health.Heal(_healAmount);
            }

            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                _player.AddExperience(_experienceAmount);
            }

            if (keyboard.digit4Key.wasPressedThisFrame)
            {
                TauntNearby();
            }

            if (keyboard.tKey.wasPressedThisFrame)
            {
                StunAll();
            }

            if (keyboard.nKey.wasPressedThisFrame && _waves != null)
            {
                _waves.StartNextWave();
            }
        }

        // 피해 없이 주변 적의 어그로만 올려 적이 플레이어를 노리는지 확인한다
        private void TauntNearby()
        {
            EnemyRegistry.GetInRadius(_player.Position, _tauntRadius, _buffer);

            for (int i = 0; i < _buffer.Count; i++)
            {
                _buffer[i].AddAggro(_tauntAggro * _player.Model.AggroGain);
            }
        }

        private void StunAll()
        {
            IReadOnlyList<EnemyController> alive = EnemyRegistry.Alive;

            for (int i = 0; i < alive.Count; i++)
            {
                alive[i].Status.ApplyStun(_stunAllDuration);
            }
        }

        private void HandleDamageProcessed(float rawAmount, float appliedAmount, float reflectedAmount)
        {
            Debug.Log($"[Player] 피격 {rawAmount} → {appliedAmount} (반사 {reflectedAmount})");
        }

        private void HandleHealthChanged(float current, float max)
        {
            Debug.Log($"[Player] 체력 {current} / {max}");
        }

        private void HandleDied()
        {
            Debug.Log("[Player] 사망");
        }

        private void HandleExperienceChanged(float current, float required)
        {
            Debug.Log($"[Player] 경험치 {current} / {required}");
        }

        private void HandleLeveledUp(int level)
        {
            Debug.Log($"[Player] 레벨 업 → {level}");
        }
    }
}