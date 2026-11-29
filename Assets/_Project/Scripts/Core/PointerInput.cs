using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SquadRush.Core
{
    /// <summary>
    /// Single-pointer (mouse in Editor / primary touch on device) abstraction.
    /// Works with both the new Input System and the legacy Input Manager, so the project
    /// compiles regardless of "Active Input Handling" in Player Settings.
    /// Allocation-free.
    /// </summary>
    public static class PointerInput
    {
        public static bool IsPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Pointer p = Pointer.current;
                return p != null && p.press.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        public static bool WasPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Pointer p = Pointer.current;
                return p != null && p.press.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        /// <summary>Screen-space position in pixels.</summary>
        public static Vector2 Position
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                Pointer p = Pointer.current;
                return p != null ? p.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }
    }
}
