using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MysteryHunt.UI
{
    /// <summary>Lo que comparten todas las pantallas: lienzo a escala, área segura y sistema de toques.</summary>
    public static class UiScreen
    {
        public static Transform CreateCanvas(string name)
        {
            CreateEventSystem();

            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();
            return go.transform;
        }

        public static RectTransform CreateSafeArea(Transform canvas)
        {
            RectTransform safe = UiKit.Rect("AreaSegura", canvas);
            UiKit.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return safe;
        }

        private static void CreateEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("Eventos");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
