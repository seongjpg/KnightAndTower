using System;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players.Boons;
using KnightTower.Players.Skills;
using KnightTower.UI;
using UnityEngine;

namespace KnightTower.Players
{
    // 입력을 모델과 스킬에 넘기고 Rigidbody2D 이동, 뷰 갱신, 적 시스템과의 연결을 맡는다
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class PlayerController : MonoBehaviour, ITargetable
    {
        [SerializeField] private PlayerData _data;
        [SerializeField] private PlayerSkillData _skillData;
        [SerializeField] private PlayerBoon _startingBoon;
        [SerializeField] private PlayerView _view;
        [SerializeField] private Camera _camera;

        private Rigidbody2D _rigidbody;
        private Health _health;
        private PlayerInputReader _input;
        private PlayerModel _model;
        private BasicAttackSkill _basicAttack;
        private ShieldSkill _shield;
        private SlamSkill _slam;
        private LanceSkill _lance;
        private PassiveSkill _passive;
        private PlayerDamageReceiver _damageReceiver;

        public event Action Died;
        // 사운드 등 표현 계층용 이벤트. 인자는 강화 여부
        public event Action BasicAttacked;
        public event Action<bool> Slammed;
        public event Action<bool> Lanced;

        public PlayerModel Model => _model;
        public BasicAttackSkill BasicAttack => _basicAttack;
        public ShieldSkill Shield => _shield;
        public SlamSkill Slam => _slam;
        public LanceSkill Lance => _lance;
        public PassiveSkill Passive => _passive;
        public PlayerDamageReceiver DamageReceiver => _damageReceiver;
        public Vector2 Position => _rigidbody != null ? _rigidbody.position : (Vector2)transform.position;
        public float Radius => _model.BodyRadius;
        public bool IsAlive => _model != null && !_model.IsDead;
        public TargetKind Kind => TargetKind.Player;
        public IDamageable Damageable => _damageReceiver;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _input = new PlayerInputReader();
            _model = new PlayerModel(_data, _health);
            _model.Position = _rigidbody.position;

            _model.SetBoon(_startingBoon);

            PlayerSkillContext context = new PlayerSkillContext(_model, _skillData, gameObject);
            _basicAttack = new BasicAttackSkill(context);
            _shield = new ShieldSkill(context);
            _slam = new SlamSkill(context);
            _lance = new LanceSkill(context);
            _passive = new PassiveSkill(context);
            _damageReceiver = new PlayerDamageReceiver(_model, _health, _shield, _skillData, gameObject);
        }

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _health.Died += HandleDied;
            EnemyEvents.Died += HandleEnemyDied;
            _shield.Raised += HandleShieldRaised;
            _shield.Lowered += HandleShieldLowered;
            _passive.Activated += HandlePassiveActivated;
            _passive.Deactivated += HandlePassiveDeactivated;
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
            _shield.Raised -= HandleShieldRaised;
            _shield.Lowered -= HandleShieldLowered;
            _passive.Activated -= HandlePassiveActivated;
            _passive.Deactivated -= HandlePassiveDeactivated;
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

            // 일시정지(설정창 등) 중에는 입력을 받지 않는다
            if (GamePause.IsPaused)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _model.Position = _rigidbody.position;
            _model.MoveInput = _input.Move;
            UpdateAim();
            _view.SetFacing(_model.AimDirection.x);

            _basicAttack.Tick(deltaTime);
            _slam.Tick(deltaTime);
            _lance.Tick(deltaTime);
            _shield.Tick(_input.IsShieldHeld, deltaTime);

            if (_input.WasSlamPressed)
            {
                UseSlam();
            }

            if (_input.WasLancePressed)
            {
                UseLance();
            }

            // UI 버튼을 누른 클릭은 공격으로 치지 않는다
            if (_input.IsAttackHeld && !UiFactory.PointerOverUI && _basicAttack.TryUse())
            {
                _view.ShowAttack(_model.Position, _model.AimDirection, _skillData.BasicRange);
                BasicAttacked?.Invoke();
            }

            _passive.Tick(_model.MoveInput, _shield.IsActive, deltaTime);
        }

        private void FixedUpdate()
        {
            if (_model.IsDead)
            {
                return;
            }

            Vector2 target = _model.MoveInput * _model.MoveSpeed;

            if (!_passive.IsActive)
            {
                _rigidbody.velocity = target;
                return;
            }

            float turn = Mathf.Min(1f, _skillData.PassiveTurnRate * Time.fixedDeltaTime);
            _rigidbody.velocity = Vector2.Lerp(_rigidbody.velocity, target * _skillData.PassiveSpeedRate, turn);
        }

        public void AddExperience(float amount)
        {
            _model.Experience.AddExperience(amount);
        }

        public bool ApplyUpgrade(UpgradeData upgrade)
        {
            return _model.ApplyUpgrade(upgrade);
        }

        // 찍기는 방패를 내리고 패시브를 초기화한다. 패시브 중이면 강화 찍기
        private void UseSlam()
        {
            if (!_slam.IsReady)
            {
                return;
            }

            bool isEnhanced = _passive.IsActive;
            _shield.Cancel();
            _passive.Reset();
            _slam.TryUse(isEnhanced);
            _view.ShowSlam(_model.Position, _skillData.SlamRadius, _skillData.SlamStunRadius, isEnhanced);
            Slammed?.Invoke(isEnhanced);
        }

        // 랜스 어택은 방패를 내리지만 패시브는 유지한다. 패시브 중이면 강화 랜스 어택
        private void UseLance()
        {
            if (!_lance.IsReady)
            {
                return;
            }

            bool isEnhanced = _passive.IsActive;
            _shield.Cancel();
            _lance.TryUse(isEnhanced);
            _view.ShowLance(_lance.LastOrigin, _lance.LastDirection, _lance.LastLength, _lance.LastWidth, isEnhanced);
            Lanced?.Invoke(isEnhanced);
        }

        // 마우스 위치를 월드 좌표로 바꿔 바라보는 방향을 구한다
        private void UpdateAim()
        {
            Vector3 pointerScreen = _input.PointerScreenPosition;
            pointerScreen.z = -_camera.transform.position.z;
            Vector2 toPointer = (Vector2)_camera.ScreenToWorldPoint(pointerScreen) - _model.Position;

            if (toPointer.sqrMagnitude > Mathf.Epsilon)
            {
                _model.AimDirection = toPointer.normalized;
            }
        }

        private void HandleShieldRaised()
        {
            _passive.Reset();
            _view.SetShield(true);
        }

        private void HandleShieldLowered()
        {
            _view.SetShield(false);
        }

        private void HandlePassiveActivated(Vector2 direction)
        {
            _rigidbody.velocity = direction * _model.MoveSpeed * _skillData.PassiveSpeedRate;
            _view.SetPassive(true, _skillData.PassivePushRadius);
        }

        private void HandlePassiveDeactivated()
        {
            _view.SetPassive(false, 0f);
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
            _shield.Cancel();
            _passive.Reset();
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