using UnityEngine;
using UnityEngine.InputSystem;

namespace KnightTower.Players
{
    // Input System 액션을 코드로 만들고 이동·조준·스킬·돌진·타워 특수능력 입력을 읽는다
    public class PlayerInputReader
    {
        private readonly InputAction _move;
        private readonly InputAction _pointer;
        private readonly InputAction _attack;
        private readonly InputAction _shield;
        private readonly InputAction _slam;
        private readonly InputAction _lance;
        private readonly InputAction _charge;
        private readonly InputAction _towerSkill;

        public PlayerInputReader()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _pointer = new InputAction("Pointer", InputActionType.Value, "<Pointer>/position");
            _attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            _shield = new InputAction("Shield", InputActionType.Button, "<Mouse>/rightButton");
            _slam = new InputAction("Slam", InputActionType.Button, "<Keyboard>/e");
            _lance = new InputAction("Lance", InputActionType.Button, "<Keyboard>/shift");
            _charge = new InputAction("Charge", InputActionType.Button, "<Keyboard>/space");
            _towerSkill = new InputAction("TowerSkill", InputActionType.Button, "<Keyboard>/q");
        }

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 PointerScreenPosition => _pointer.ReadValue<Vector2>();
        public bool IsAttackHeld => _attack.IsPressed();
        public bool IsShieldHeld => _shield.IsPressed();
        public bool WasSlamPressed => _slam.WasPressedThisFrame();
        public bool WasLancePressed => _lance.WasPressedThisFrame();
        public bool WasChargePressed => _charge.WasPressedThisFrame();
        public bool WasTowerSkillPressed => _towerSkill.WasPressedThisFrame();
        public bool IsTowerSkillHeld => _towerSkill.IsPressed();
        public bool WasTowerSkillReleased => _towerSkill.WasReleasedThisFrame();

        public void Enable()
        {
            _move.Enable();
            _pointer.Enable();
            _attack.Enable();
            _shield.Enable();
            _slam.Enable();
            _lance.Enable();
            _charge.Enable();
            _towerSkill.Enable();
        }

        public void Disable()
        {
            _move.Disable();
            _pointer.Disable();
            _attack.Disable();
            _shield.Disable();
            _slam.Disable();
            _lance.Disable();
            _charge.Disable();
            _towerSkill.Disable();
        }

        public void Dispose()
        {
            _move.Dispose();
            _pointer.Dispose();
            _attack.Dispose();
            _shield.Dispose();
            _slam.Dispose();
            _lance.Dispose();
            _charge.Dispose();
            _towerSkill.Dispose();
        }
    }
}