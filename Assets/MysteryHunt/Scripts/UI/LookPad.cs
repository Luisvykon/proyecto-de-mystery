using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Zona libre de la pantalla para girar la cámara arrastrando.</summary>
    public sealed class LookPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const int NoPointer = int.MinValue;
        private const float DegreesPerScreenHeight = 190f;

        private int pointer = NoPointer;
        private Vector2 pending;

        /// <summary>Multiplicador del jugador; la pantalla de Configuración (Fase 5) lo cambiará.</summary>
        public float Sensitivity = 1f;

        public static LookPad Create(Transform parent)
        {
            RectTransform rect = UiKit.Rect("GiroCamara", parent);
            UiKit.Stretch(rect);
            Image touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;
            return rect.gameObject.AddComponent<LookPad>();
        }

        /// <summary>Grados acumulados desde la última lectura.</summary>
        public Vector2 Consume()
        {
            Vector2 value = pending;
            pending = Vector2.zero;
            return value;
        }

        public void OnInitializePotentialDrag(PointerEventData data)
        {
            data.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer == NoPointer) pointer = data.pointerId;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer) return;
            // En proporción a la pantalla: se siente igual en un teléfono chico y en una tableta.
            float scale = DegreesPerScreenHeight / Mathf.Min(Screen.width, Screen.height) * Sensitivity;
            pending += new Vector2(data.delta.x, -data.delta.y * 0.7f) * scale;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointer) pointer = NoPointer;
        }

        private void OnDisable()
        {
            pointer = NoPointer;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) pointer = NoPointer;
        }
    }
}
