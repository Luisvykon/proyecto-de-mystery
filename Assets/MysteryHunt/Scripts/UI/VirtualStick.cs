using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Palanca flotante: aparece donde se apoya el pulgar izquierdo.</summary>
    public sealed class VirtualStick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const float Size = 210f;
        private const float DeadZone = 0.12f;
        private const int NoPointer = int.MinValue;

        private static readonly Vector2 Home = new Vector2(150f, 165f);

        private readonly StickShaper shaper = new StickShaper();
        private RectTransform area;
        private RectTransform ring;
        private RectTransform knob;
        private int pointer = NoPointer;
        private Vector2 origin;

        public Vector2 Value { get { return new Vector2(shaper.X, shaper.Y); } }

        public static VirtualStick Create(Transform parent)
        {
            RectTransform rect = UiKit.Rect("Palanca", parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0.42f, 0.68f);
            rect.pivot = Vector2.zero;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image touch = rect.gameObject.AddComponent<Image>();
            touch.color = Color.clear;

            VirtualStick stick = rect.gameObject.AddComponent<VirtualStick>();
            stick.area = rect;

            Image back = UiKit.CreateImage("Base", rect, UiKit.Disc, UiKit.WithAlpha(UiKit.Ink, 0.5f));
            stick.ring = back.rectTransform;
            UiKit.Place(stick.ring, Vector2.zero, Home, Vector2.one * Size);
            stick.ring.pivot = Vector2.one * 0.5f;
            UiKit.Stretch(UiKit.CreateImage("Aro", stick.ring, UiKit.Ring, UiKit.WithAlpha(UiKit.Cream, 0.5f)).rectTransform);

            stick.knob = UiKit.CreateImage("Perilla", stick.ring, UiKit.Disc, UiKit.Cream).rectTransform;
            UiKit.Place(stick.knob, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 94f);
            return stick;
        }

        public void OnInitializePotentialDrag(PointerEventData data)
        {
            data.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != NoPointer) return;
            Vector2 point;
            if (!ToLocal(data, out point)) return;
            pointer = data.pointerId;
            origin = point;
            ring.anchoredPosition = point;
            shaper.Set(0f, 0f, Size * 0.5f, DeadZone);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer) return;
            Vector2 point;
            if (!ToLocal(data, out point)) return;
            Vector2 delta = point - origin;
            shaper.Set(delta.x, delta.y, Size * 0.5f, DeadZone);
            knob.anchoredPosition = Vector2.ClampMagnitude(delta, Size * 0.5f);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointer) Release();
        }

        private void OnDisable()
        {
            Release();
        }

        // Si llega una llamada o se cambia de app, el personaje no se queda caminando solo.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        private void Release()
        {
            pointer = NoPointer;
            shaper.Set(0f, 0f, Size * 0.5f, DeadZone);
            if (ring != null) ring.anchoredPosition = Home;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        private bool ToLocal(PointerEventData data, out Vector2 point)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out point);
        }
    }
}
