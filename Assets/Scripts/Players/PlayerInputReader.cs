using UnityEngine;
using UnityEngine.InputSystem;

namespace KnightTower.Players
{
    // Input System 액션을 코드로 만들고 이동·조준 입력값을 읽는다
    public class PlayerInputReader
    {
        private readonly InputAction _move;
        private readonly InputAction _pointer;

        public PlayerInputReader()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _pointer = new InputAction("Pointer", InputActionType.Value, "<Pointer>/position");
        }

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 PointerScreenPosition => _pointer.ReadValue<Vector2>();

        public void Enable()
        {
            _move.Enable();
            _pointer.Enable();
        }

        public void Disable()
        {
            _move.Disable();
            _pointer.Disable();
        }

        public void Dispose()
        {
            _move.Dispose();
            _pointer.Dispose();
        }
    }
}