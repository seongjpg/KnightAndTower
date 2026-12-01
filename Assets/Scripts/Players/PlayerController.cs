using System;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players.Boons;
using KnightTower.Players.Skills;
using KnightTower.Towers;
using KnightTower.UI;
using UnityEngine;

namespace KnightTower.Players
{
    // 입력을 모델·스킬·돌진·타워 특수능력에 넘기고 Rigidbody2D 이동(타워 벽과 물리 충돌), 뷰 갱신, 적 시스템과의 연결을 맡는다
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(CircleCollider2D))]
    public class PlayerController : MonoBehaviour, ITargetable
    {
        [SerializeField] private PlayerData _data;
        [SerializeField] private PlayerSkillData _skillData;
        [SerializeField] private PlayerBoon _startingBoon;
        [SerializeField] private PlayerView _view;
        [SerializeField] private Camera _camera;
        [SerializeField] private TowerController _tower;

        private Rigidbody2D _rigidbody;
        private Health _health;
        private PlayerInputReader _input;
        private PlayerModel _model;
        private BasicAttackSkill _basicAttack;
        private ShieldSkill _shield;
        private SlamSkill _slam;
        private LanceSkill _lance;
        private ChargeSkill _charge;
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
        public ChargeSkill Charge => _charge;
        public bool IsChargeEnabled => _data.IsChargeEnabled;
        public PlayerDamageReceiver DamageReceiver => _damageReceiver;
        public PlayerSkillData SkillData => _skillData;
        public float LanceCooldown => _model.GetLanceCooldown(_skillData.LanceCooldown);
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
            CircleCollider2D bodyCollider = GetComponent<CircleCollider2D>();
            bodyCollider.offset = Vector2.zero;
            bodyCollider.radius = _model.BodyRadius;

            _model.SetBoon(_startingBoon);
            _view.ApplySkin(_data);

            PlayerSkillContext context = new PlayerSkillContext(_model, _skillData, gameObject);
            _basicAttack = new BasicAttackSkill(context);
            _shield = new ShieldSkill(context);
            _slam = new SlamSkill(context);
            _lance = new LanceSkill(context);
            _charge = new ChargeSkill(context);
            _damageReceiver = new PlayerDamageReceiver(_model, _health, _shield, _skillData, gameObject);
        }

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _health.Died += HandleDied;
            EnemyEvents.Died += HandleEnemyDied;
            _shield.Raised += HandleShieldRaised;
            _shield.Lowered += HandleShieldLowered;
            _charge.Activated += HandleChargeActivated;
            _charge.Deactivated += HandleChargeDeactivated;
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
            _charge.Activated -= HandleChargeActivated;
            _charge.Deactivated -= HandleChargeDeactivated;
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
            _view.SetAim(_model.AimDirection);
            _view.SetMoving(_model.MoveInput.sqrMagnitude > 0.01f ? 1f : 0f);

            _basicAttack.Tick(deltaTime);
            _slam.Tick(deltaTime);
            _lance.Tick(deltaTime);
            _shield.Tick(_input.IsShieldHeld, deltaTime);

            if (_input.WasChargePressed)
            {
                ToggleCharge();
            }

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

            _charge.Tick(_model.MoveInput, deltaTime);
            UpdateTowerSkillInput();
        }

        private void FixedUpdate()
        {
            if (_model.IsDead)
            {
                return;
            }

            float speedRate = _charge.IsActive ? _skillData.ChargeSpeedRate : 1f;
            _rigidbody.velocity = _model.MoveInput * _model.MoveSpeed * speedRate;
        }

        public void AddExperience(float amount)
        {
            _model.Experience.AddExperience(amount);
        }

        public bool ApplyUpgrade(UpgradeData upgrade)
        {
            return _model.ApplyUpgrade(upgrade);
        }

        public void RecoverByMaxHealthRatio(float ratio)
        {
            _model.RecoverByMaxHealthRatio(ratio);
        }

        // 강화 카드 선택·결과 화면처럼 게임이 멈춘 동안 입력을 끊는다. 이동과 타워 조준도 멈춘다
        public void SetControlEnabled(bool isEnabled)
        {
            if (isEnabled)
            {
                if (!_model.IsDead && enabled)
                {
                    _input.Enable();
                }

                return;
            }

            _input.Disable();
            _model.MoveInput = Vector2.zero;
            _rigidbody.velocity = Vector2.zero;

            if (_tower != null)
            {
                _tower.CancelSkillAim();
            }
        }

        // 찍기는 방패를 내리고 돌진을 끈다. 돌진 중이면 강화 찍기
        private void UseSlam()
        {
            if (!_slam.IsReady)
            {
                return;
            }

            bool isEnhanced = _charge.IsActive;
            _shield.Cancel();
            _charge.Cancel();
            _slam.TryUse(isEnhanced);
            _view.ShowSlam(_model.Position, _skillData.SlamRadius, _skillData.SlamStunRadius, isEnhanced);
            Slammed?.Invoke(isEnhanced);
        }

        // 랜스 어택은 방패를 내리지만 돌진은 유지한다. 돌진 중이면 강화 랜스 어택
        private void UseLance()
        {
            if (!_lance.IsReady)
            {
                return;
            }

            bool isEnhanced = _charge.IsActive;
            _shield.Cancel();
            _lance.TryUse(isEnhanced);
            _view.ShowLance(_lance.LastOrigin, _lance.LastDirection, _lance.LastLength, _lance.LastWidth, isEnhanced);
            Lanced?.Invoke(isEnhanced);
        }

        // Space로 돌진을 켜고 끈다. PlayerData에서 꺼 두면 무시하고, 방패를 든 동안에는 켜지지 않는다
        private void ToggleCharge()
        {
            if (!_data.IsChargeEnabled)
            {
                return;
            }

            if (_charge.IsActive)
            {
                _charge.Cancel();
                return;
            }

            if (!_shield.IsActive)
            {
                _charge.TryActivate();
            }
        }

        // Q를 누르면 조준 시작, 누르는 동안 조준 갱신, 떼면 타워 특수능력 발동
        private void UpdateTowerSkillInput()
        {
            if (_tower == null)
            {
                return;
            }

            if (_input.WasTowerSkillPressed)
            {
                _tower.BeginSkillAim();
            }

            if (_input.IsTowerSkillHeld)
            {
                _tower.UpdateSkillAim(_model.AimPoint);
            }

            if (_input.WasTowerSkillReleased)
            {
                _tower.ReleaseSkill(_model.AimPoint);
            }
        }

        // 마우스 위치를 월드 좌표로 바꿔 바라보는 방향을 구한다
        private void UpdateAim()
        {
            Vector3 pointerScreen = _input.PointerScreenPosition;
            pointerScreen.z = -_camera.transform.position.z;
            _model.AimPoint = _camera.ScreenToWorldPoint(pointerScreen);
            Vector2 toPointer = _model.AimPoint - _model.Position;

            if (toPointer.sqrMagnitude > Mathf.Epsilon)
            {
                _model.AimDirection = toPointer.normalized;
            }
        }

        private void HandleShieldRaised()
        {
            _charge.Cancel();
            _view.SetShield(true);
        }

        private void HandleShieldLowered()
        {
            _view.SetShield(false);
        }

        private void HandleChargeActivated()
        {
            _view.SetCharge(true, _skillData.ChargePushRadius);
        }

        private void HandleChargeDeactivated()
        {
            _view.SetCharge(false, 0f);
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
            _charge.Cancel();

            if (_tower != null)
            {
                _tower.CancelSkillAim();
            }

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