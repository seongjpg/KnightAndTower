using KnightTower.Towers.Skills;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 특수능력 슬롯. 쿨타임, 조준 상태, 발동을 관리한다. 입력은 PlayerController가 넘겨준다
    public class TowerSkillSlot
    {
        private readonly TowerModel _model;
        private readonly TowerSkillContext _context;

        public TowerSkillSlot(TowerModel model, TowerSkillContext context)
        {
            _model = model;
            _context = context;
        }

        public float CooldownRemaining { get; private set; }
        public bool IsReady => CooldownRemaining <= 0f;
        public bool IsAiming { get; private set; }

        public void Tick(float deltaTime)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - deltaTime);
            }

            _context.Tick(deltaTime);
        }

        // 쿨타임 중이거나 특수능력이 없으면 조준을 시작하지 않는다
        public void BeginAim()
        {
            if (_model.IsDead || _model.Skill == null || !IsReady)
            {
                return;
            }

            IsAiming = true;
        }

        public void UpdateAim(Vector2 aimPoint)
        {
            if (IsAiming)
            {
                _model.Skill.ShowAim(_context, aimPoint);
            }
        }

        public void Release(Vector2 aimPoint)
        {
            if (!IsAiming)
            {
                return;
            }

            IsAiming = false;
            _context.View.HideAim();

            if (_model.Skill.Fire(_context, aimPoint, _model.SkillDamageMultiplier))
            {
                CooldownRemaining = _model.Skill.Cooldown;
            }
        }

        public void CancelAim()
        {
            IsAiming = false;
            _context.View.HideAim();
        }

        // 타워가 파괴되면 조준과 지속 중인 레이저를 모두 멈춘다
        public void Shutdown()
        {
            CancelAim();
            _context.StopBeam();
        }
    }
}