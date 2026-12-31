using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Botón redondo que responde al tocar, no al soltar: menos retraso para saltar.</summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Image face;
        private Text label;
        private Color normalFace;
        private Color normalText;
        private bool pressed;
        private bool active;
        private bool dimmed;

        public event Action Pressed;
        public event Action Released;

        public static TouchButton Create(string text, Transform parent, Vector2 position, float size, int fontSize, Color faceColor, Color textColor)
        {
            Image image = UiKit.CreateImage("Boton_" + text, parent, UiKit.Disc, faceColor);
            image.raycastTarget = true;
            UiKit.Place(image.rectTransform, new Vector2(1f, 0f), position, Vector2.one * size);

            TouchButton button = image.gameObject.AddComponent<TouchButton>();
            button.face = image;
            button.normalFace = faceColor;
            button.normalText = textColor;
            button.label = UiKit.CreateText("Texto", image.transform, fontSize, textColor, TextAnchor.MiddleCenter);
            UiKit.Stretch(button.label.rectTransform);
            button.label.rectTransform.offsetMin = Vector2.one * 10f;
            button.label.rectTransform.offsetMax = Vector2.one * -10f;
            button.SetText(text);
            return button;
        }

        public void SetText(string text)
        {
            if (label.text != text) label.text = text;
        }

        public void SetFace(Color color)
        {
            if (normalFace == color) return;
            normalFace = color;
            Refresh();
        }

        public void SetActiveState(bool value)
        {
            active = value;
            Refresh();
        }

        /// <summary>Atenuado mientras la acción no está lista.</summary>
        public void SetDimmed(bool value)
        {
            if (dimmed == value) return;
            dimmed = value;
            Refresh();
        }

        public void SetVisible(bool value)
        {
            if (gameObject.activeSelf != value) gameObject.SetActive(value);
        }

        public void OnPointerDown(PointerEventData data)
        {
            pressed = true;
            Refresh();
            if (Pressed != null) Pressed();
        }

        public void OnPointerUp(PointerEventData data)
        {
            Release();
            Refresh();
        }

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            if (Released != null) Released();
        }

        private void OnDisable()
        {
            Release();
            if (face != null) Refresh();
        }

        private void Refresh()
        {
            bool lit = pressed || active;
            face.color = dimmed ? UiKit.WithAlpha(UiKit.Ink, 0.6f) : (lit ? UiKit.Mustard : normalFace);
            label.color = lit && !dimmed ? UiKit.Ink : normalText;
        }
    }
}
