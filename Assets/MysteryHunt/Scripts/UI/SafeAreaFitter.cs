using UnityEngine;

namespace MysteryHunt.UI
{
    /// <summary>Mantiene los controles fuera de la cámara frontal y de los bordes curvos.</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private Rect applied;
        private Vector2Int screen;

        private void Update()
        {
            Rect safe = Screen.safeArea;
            if (safe == applied && screen.x == Screen.width && screen.y == Screen.height) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            applied = safe;
            screen = new Vector2Int(Screen.width, Screen.height);
            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
