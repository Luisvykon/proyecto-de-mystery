// Declaraciones mínimas del Input System, solo para revisar el código sin abrir Unity. No forman parte del juego.
namespace UnityEngine.InputSystem
{
    public class KeyControl { public bool isPressed { get; } public bool wasPressedThisFrame { get; } }
    public class Keyboard
    {
        public static Keyboard current { get; }
        public KeyControl wKey { get; } public KeyControl aKey { get; } public KeyControl sKey { get; } public KeyControl dKey { get; }
        public KeyControl eKey { get; } public KeyControl cKey { get; } public KeyControl fKey { get; } public KeyControl qKey { get; } public KeyControl leftShiftKey { get; } public KeyControl spaceKey { get; }
    }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule
    {
        public void AssignDefaultActions() { }
        public override void Process() { }
    }
}
