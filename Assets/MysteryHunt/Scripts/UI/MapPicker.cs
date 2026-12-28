using System;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Pantalla para elegir mapa. El menú completo llega en la Fase 5.</summary>
    public sealed class MapPicker : MonoBehaviour
    {
        public static MapPicker Create(string[] names, Action<int> chosen)
        {
            Transform canvas = UiScreen.CreateCanvas("SelectorMapa");
            MapPicker picker = canvas.gameObject.AddComponent<MapPicker>();
            RectTransform safe = UiScreen.CreateSafeArea(canvas);

            Text title = UiKit.CreateText("Titulo", safe, 64, UiKit.Cream, TextAnchor.MiddleCenter);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 90f));
            title.text = "Mystery Hunt";

            Text hint = UiKit.CreateText("Ayuda", safe, 28, UiKit.Mustard, TextAnchor.MiddleCenter);
            UiKit.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -164f), new Vector2(900f, 40f));
            hint.text = "Elige cómo jugar";

            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                PanelButton button = PanelButton.Create(names[i], safe, 32, UiKit.Mint, UiKit.Ink);
                UiKit.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -236f - i * 108f), new Vector2(560f, 94f));
                button.Clicked += delegate { chosen(index); };
            }
            return picker;
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
