using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MysteryHunt.UI
{
    /// <summary>Teclado para probar en la computadora: WASD, Mayús, Espacio, E y C. Funciona con cualquiera de los dos sistemas de entrada de Unity.</summary>
    public static class KeyboardInput
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move
        {
            get
            {
                Keyboard k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
                return new Vector2(x, y);
            }
        }

        public static bool Run { get { return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed; } }
        public static bool Jump { get { return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame; } }
        public static bool Interact { get { return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame; } }
        public static bool Celebrate { get { return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame; } }
        public static bool Act { get { return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame; } }
        public static bool Drink { get { return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame; } }
#else
        public static Vector2 Move
        {
            get
            {
                float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                return new Vector2(x, y);
            }
        }

        public static bool Run { get { return Input.GetKey(KeyCode.LeftShift); } }
        public static bool Jump { get { return Input.GetKeyDown(KeyCode.Space); } }
        public static bool Interact { get { return Input.GetKeyDown(KeyCode.E); } }
        public static bool Celebrate { get { return Input.GetKeyDown(KeyCode.C); } }
        public static bool Act { get { return Input.GetKeyDown(KeyCode.F); } }
        public static bool Drink { get { return Input.GetKeyDown(KeyCode.Q); } }
#endif
    }
}
