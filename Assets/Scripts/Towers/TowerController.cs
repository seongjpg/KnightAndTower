using System;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Towers.Skills;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 본체. 적의 타겟으로 등록되고(피격 판정은 사각 벽 기준), 자동 공격·접촉 피해·특수능력·벽 판정을 돌리며, 피격·파괴를 뷰에 전달한다
    [RequireComponent(typeof(Health), typeof(BoxCollider2D))]
    public class TowerController : MonoBehaviour, ITargetable, ISurfaceTarget
    {
        [SerializeField] private TowerData _data;
        [SerializeField] private TowerView _view;
        [SerializeField] private TowerArrow _arrowPrefab;
        [SerializeField] private TowerSkill _startingSkill;

        private Health _health;
        private TowerModel _model;
        private TowerDamageReceiver _damageReceiver;
        private TowerAutoAttack _autoAttack;
        private TowerContactAttack _contactAttack;
        private TowerSkillSlot _skillSlot;
        private TowerWall _wall;

        public event Action Destroyed;

        public TowerModel Model => _model;
        public TowerAutoAttack AutoAttack => _autoAttack;
        public TowerDamageReceiver DamageReceiver => _damageReceiver;
        public TowerSkillSlot SkillSlot => _skillSlot;
        public Vector2 Position => _model != null ? _model.Position : (Vector2)transform.position;
        public float Radius => _model.BodyRadius;
        public bool IsAlive => _model != null && !_model.IsDead;
        public TargetKind Kind => TargetKind.Tower;
        public IDamageable Damageable => _damageReceiver;
        public float DestroyPresentationDuration => _view.DestroyDuration;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _model = new TowerModel(_data, _health, transform.position);
            _damageReceiver = new TowerDamageReceiver(_health);
            _autoAttack = new TowerAutoAttack(_model, _data, _arrowPrefab, gameObject);
            _contactAttack = new TowerContactAttack(_model, _data, gameObject);
            _model.SetSkill(_startingSkill);
            _view.ApplySkin(_data.BodySprite, _data.BodyWidth, _data.DustSprite, _data.DustSize);
            _view.ApplyCrossbowSkin(_data);
            TowerSkillContext skillContext = new TowerSkillContext(_model, _view, _autoAttack, gameObject);
            _skillSlot = new TowerSkillSlot(_model, skillContext);
            _wall = new TowerWall(transform.position, _data.WallSize);
            BoxCollider2D wallCollider = GetComponent<BoxCollider2D>();
            wallCollider.offset = Vector2.zero;
            wallCollider.size = _data.WallSize;
        }

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _health.Died += HandleDied;
            _autoAttack.Fired += HandleArrowFired;
            BattleTargets.RegisterTower(this);
        }

        private void OnDisable()
        {
            _health.Damaged -= HandleDamaged;
            _health.Died -= HandleDied;
            _autoAttack.Fired -= HandleArrowFired;
            BattleTargets.Unregister(this);
        }

        private void OnDestroy()
        {
            _model.Release();
        }

        private void Update()
        {
            if (_model.IsDead)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            UpdateCrossbows(deltaTime);

            _contactAttack.Tick(deltaTime);
            _skillSlot.Tick(deltaTime);
        }

        // 적이 이번 프레임 이동을 마친 뒤 벽 밖으로 밀어낸다
        private void LateUpdate()
        {
            _wall.PushOutEnemies();
        }

        // 적의 사거리·명중 판정은 몸 반경 원이 아니라 사각 벽(TowerData.WallSize) 표면까지의 거리로 잰다
        public Vector2 ClosestPoint(Vector2 point)
        {
            return _wall != null ? _wall.ClosestPoint(point) : Position;
        }

        public bool ApplyUpgrade(UpgradeData upgrade)
        {
            return _model.ApplyUpgrade(upgrade);
        }

        // 웨이브 클리어 시 호출한다. 회복 비율은 TowerData에서 정한다
        public void RecoverOnWaveClear()
        {
            _model.RecoverByMaxHealthRatio(_data.WaveClearHealRatio);
        }

        public void BeginSkillAim()
        {
            _skillSlot.BeginAim();
        }

        public void UpdateSkillAim(Vector2 aimPoint)
        {
            _skillSlot.UpdateAim(aimPoint);
        }

        public void ReleaseSkill(Vector2 aimPoint)
        {
            _skillSlot.Release(aimPoint);
        }

        public void CancelSkillAim()
        {
            _skillSlot.CancelAim();
        }

        // 석궁마다 화살이 나갈 위치를 넘기고 공격한 뒤, 각자 맡은 적을 조준한다
        private void UpdateCrossbows(float deltaTime)
        {
            int count = _autoAttack.LauncherCount;

            for (int i = 0; i < count; i++)
            {
                _autoAttack.SetLaunchOrigin(i, _view.GetCrossbowMuzzle(i));
            }

            _autoAttack.Tick(deltaTime);

            for (int i = 0; i < count; i++)
            {
                EnemyController target = _autoAttack.GetTarget(i);

                if (target != null)
                {
                    _view.AimCrossbow(i, target.Position);
                }
            }
        }

        // 화살이 나가는 순간 석궁 발사 애니메이션을 재생한다
        private void HandleArrowFired()
        {
            _view.PlayCrossbowFire();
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
            _skillSlot.Shutdown();
            _view.PlayDestroyed();
            Debug.Log("[Tower] 파괴");
            Destroyed?.Invoke();
        }
    }
}