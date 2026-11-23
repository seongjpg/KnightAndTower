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
        public static bool ShiftHeld => Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        /// <summary>Shift+1~4 → 0~3, 아니면 -1</summary>
        public static int DebugSpawnSlot()
        {
            var k = Keyboard.current;
            if (k == null || !ShiftHeld) return -1;
            if (k.digit1Key.wasPressedThisFrame) return 0;
            if (k.digit2Key.wasPressedThisFrame) return 1;
            if (k.digit3Key.wasPressedThisFrame) return 2;
            if (k.digit4Key.wasPressedThisFrame) return 3;
            return -1;
        }
        public static bool DebugWaveZeroPressed => ShiftHeld && Keyboard.current.digit0Key.wasPressedThisFrame;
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
        public static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static int DebugSpawnSlot()
        {
            if (!ShiftHeld) return -1;
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 3;
            return -1;
        }
        public static bool DebugWaveZeroPressed => ShiftHeld && Input.GetKeyDown(KeyCode.Alpha0);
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
