using System;
using KnightTower.Data;
using KnightTower.Enemies;
using UnityEngine;

namespace KnightTower.Players
{
    // 입력을 모델에 반영하고 Rigidbody2D 이동, 뷰 갱신, 적 시스템과의 연결을 맡는다
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class PlayerController : MonoBehaviour, ITargetable
    {
        [SerializeField] private PlayerData _data;
        [SerializeField] private PlayerView _view;
        [SerializeField] private Camera _camera;

        private Rigidbody2D _rigidbody;
        private Health _health;
        private PlayerInputReader _input;
        private PlayerModel _model;

        public event Action Died;

        public PlayerModel Model => _model;
        public Vector2 Position => _rigidbody != null ? _rigidbody.position : (Vector2)transform.position;
        public float Radius => _model.BodyRadius;
        public bool IsAlive => _model != null && !_model.IsDead;
        public TargetKind Kind => TargetKind.Player;
        public IDamageable Damageable => _health;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _input = new PlayerInputReader();
            _model = new PlayerModel(_data, _health);
        }

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _health.Died += HandleDied;
            EnemyEvents.Died += HandleEnemyDied;
            BattleTargets.RegisterPlayer(this);

            if (!_model.IsDead)
            {
                _input.Enable();
            }
        }

        private void OnDisable()
        {
            _health.Damaged -= HandleDamaged;
            _health.Died -= HandleDied;
            EnemyEvents.Died -= HandleEnemyDied;
            BattleTargets.Unregister(this);
            _input.Disable();
        }

        private void OnDestroy()
        {
            _input.Dispose();
            _model.Release();
        }

        private void Update()
        {
            if (_model.IsDead)
            {
                return;
            }

            _model.MoveInput = _input.Move;
            UpdateAim();
            _view.SetFacing(_model.AimDirection.x);
        }

        private void FixedUpdate()
        {
            if (_model.IsDead)
            {
                return;
            }

            _rigidbody.velocity = _model.MoveInput * _model.MoveSpeed;
        }

        public void AddExperience(float amount)
        {
            _model.Experience.AddExperience(amount);
        }

        // 마우스 위치를 월드 좌표로 바꿔 바라보는 방향을 구한다
        private void UpdateAim()
        {
            Vector3 pointerScreen = _input.PointerScreenPosition;
            pointerScreen.z = -_camera.transform.position.z;
            Vector2 toPointer = (Vector2)_camera.ScreenToWorldPoint(pointerScreen) - Position;

            if (toPointer.sqrMagnitude > Mathf.Epsilon)
            {
                _model.AimDirection = toPointer.normalized;
            }
        }

        private void HandleDamaged(DamageInfo info, float applied)
        {
            if (applied > 0f)
            {
                _view.PlayHit();
            }
        }

        private void HandleDied()
        {
            _model.MoveInput = Vector2.zero;
            _rigidbody.velocity = Vector2.zero;
            _input.Disable();
            _view.PlayDeath();
            Died?.Invoke();
        }

        // 적이 죽으면 그 적의 경험치를 받는다. 처치 주체(타워·플레이어)는 따지지 않는다
        private void HandleEnemyDied(EnemyController enemy)
        {
            if (_model.IsDead || enemy.Data == null)
            {
                return;
            }

            AddExperience(enemy.Data.exp);
        }
    }
}