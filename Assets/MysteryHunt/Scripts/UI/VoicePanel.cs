using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Botón Hablar y aviso de a quién se oye. Vive en su propio lienzo para seguir a la mano en el resultado.</summary>
    public sealed class VoicePanel : MonoBehaviour
    {
        private OnlineLink link;
        private TouchButton talk;
        private Text heard;
        private float hintLeft;

        public static VoicePanel Create(OnlineLink link, Vector2 position)
        {
            Transform canvas = UiScreen.CreateCanvas("Voz");
            canvas.GetComponent<Canvas>().sortingOrder = 10;
            RectTransform safe = UiScreen.CreateSafeArea(canvas);
            VoicePanel panel = canvas.gameObject.AddComponent<VoicePanel>();
            panel.link = link;

            panel.talk = TouchButton.Create("Hablar", safe, Vector2.zero, 100f, 20, UiKit.WithAlpha(UiKit.Ink, 0.85f), UiKit.Cream);
            UiKit.Place((RectTransform)panel.talk.transform, Vector2.zero, position, Vector2.one * 100f);
            panel.talk.Pressed += panel.OnPressed;
            panel.talk.Released += delegate { if (panel.link != null) panel.link.Voice.End(); };

            panel.heard = UiKit.CreateText("SeOye", safe, 22, UiKit.Mint, TextAnchor.LowerLeft);
            UiKit.Place(panel.heard.rectTransform, Vector2.zero, position + new Vector2(4f, 108f), new Vector2(360f, 60f));
            return panel;
        }

        private void OnPressed()
        {
            if (link != null && !link.Voice.Begin()) hintLeft = 4f;
        }

        private void Update()
        {
            if (link == null) return;
            hintLeft -= Time.unscaledDeltaTime;
            string names = link.Voice.Heard();
            string text = "";
            if (link.Voice.Talking) text = "Te están oyendo";
            else if (hintLeft > 0f) text = "Permite el micrófono y vuelve a presionar";
            else if (names.Length > 0) text = "Habla " + names;
            if (heard.text != text) heard.text = text;
        }
    }
}
