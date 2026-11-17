using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KnightTower.Testing
{
    /// <summary>[테스트용] 구/신 입력 시스템 어느 쪽이든 동작하는 최소 입력 래퍼.</summary>
    public static class DebugInput
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
            float y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
            return new Vector2(x, y);
        }
        public static bool AttackPressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool ShieldHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool SlamPressed => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        public static bool LancePressed => Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame;
        public static bool StunAllPressed => Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
        public static bool NextWavePressed => Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
        public static bool BossWavePressed => Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
        public static bool HurtBossPressed => Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        public static Vector2 MouseScreen => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        public static Vector2 Move()
        {
            float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            float y = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            return new Vector2(x, y);
        }
        public static bool AttackPressed => Input.GetMouseButtonDown(0);
        public static bool ShieldHeld => Input.GetMouseButton(1);
        public static bool SlamPressed => Input.GetKeyDown(KeyCode.E);
        public static bool LancePressed => Input.GetKeyDown(KeyCode.LeftShift);
        public static bool StunAllPressed => Input.GetKeyDown(KeyCode.T);
        public static bool NextWavePressed => Input.GetKeyDown(KeyCode.N);
        public static bool BossWavePressed => Input.GetKeyDown(KeyCode.B);
        public static bool HurtBossPressed => Input.GetKeyDown(KeyCode.J);
        public static Vector2 MouseScreen => Input.mousePosition;
#endif

        public static Vector2 MouseWorld()
        {
            var cam = Camera.main;
            if (cam == null) return Vector2.zero;
            Vector3 p = MouseScreen;
            p.z = -cam.transform.position.z;
            return cam.ScreenToWorldPoint(p);
        }
    }
}
