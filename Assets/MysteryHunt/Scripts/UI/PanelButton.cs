using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Botón rectangular de menú. Responde al soltar, para poder arrepentirse arrastrando fuera.</summary>
    public sealed class PanelButton : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Image face;
        private Color normal;
        private Text label;

        public event Action Clicked;

        public static PanelButton Create(string text, Transform parent, int fontSize, Color faceColor, Color textColor)
        {
            Image image = UiKit.CreateImage("Boton_" + text, parent, UiKit.Panel, faceColor);
            image.raycastTarget = true;
            PanelButton button = image.gameObject.AddComponent<PanelButton>();
            button.face = image;
            button.normal = faceColor;
            Text label = button.label = UiKit.CreateText("Texto", image.transform, fontSize, textColor, TextAnchor.MiddleCenter);
            UiKit.Stretch(label.rectTransform);
            label.text = text;
            return button;
        }

        /// <summary>Marca la opción elegida de un grupo.</summary>
        public void SetColor(Color color)
        {
            normal = color;
            face.color = color;
        }

        public void SetText(string text)
        {
            label.text = text;
        }

        public RectTransform Rect { get { return face.rectTransform; } }

        public void OnPointerClick(PointerEventData data)
        {
            if (Clicked != null) Clicked();
        }

        public void OnPointerDown(PointerEventData data)
        {
            face.color = Color.Lerp(normal, UiKit.Cream, 0.25f);
        }

        public void OnPointerUp(PointerEventData data)
        {
            face.color = normal;
        }
    }
}
