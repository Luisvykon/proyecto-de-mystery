using System;
using System.Collections;
using MysteryHunt.Gameplay;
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
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(900f, 90f));
            title.text = "Mystery Hunt";

            Text hint = UiKit.CreateText("Ayuda", safe, 28, UiKit.Mustard, TextAnchor.MiddleCenter);
            UiKit.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(900f, 40f));
            hint.text = "Elige cómo jugar";

            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                PanelButton button = PanelButton.Create(names[i], safe, 32, i == names.Length - 1 ? UiKit.Mustard : UiKit.Mint, UiKit.Ink);
                UiKit.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -212f - i * 96f), new Vector2(560f, 84f));
                button.Clicked += delegate { chosen(index); };
            }

            PanelButton music = PanelButton.Create("", safe, 25, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(music.Rect, Vector2.one, new Vector2(-24f, -24f), new Vector2(210f, 66f));
            music.SetText(MusicText());
            music.Clicked += delegate
            {
                MusicPlayer.SetEnabled(!MusicPlayer.Enabled);
                music.SetText(MusicText());
            };

            PanelButton steps = PanelButton.Create("", safe, 25, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(steps.Rect, Vector2.one, new Vector2(-24f, -100f), new Vector2(210f, 66f));
            steps.SetText(StepChoice.Label);
            AudioSource sample = picker.gameObject.AddComponent<AudioSource>();
            sample.playOnAwake = false;
            steps.Clicked += delegate
            {
                StepChoice.Next();
                steps.SetText(StepChoice.Label);
                picker.StopAllCoroutines();
                if (StepChoice.Folder.Length > 0) picker.StartCoroutine(PlaySample(sample));
            };
            return picker;
        }

        // Cuatro pasos de muestra, al ritmo del juego.
        private static IEnumerator PlaySample(AudioSource sample)
        {
            for (int i = 0; i < 4; i++)
            {
                sample.PlayOneShot(Resources.Load<AudioClip>("Pasos/" + StepChoice.Folder + i), 0.8f);
                yield return new WaitForSecondsRealtime(0.47f);
            }
        }

        private static string MusicText()
        {
            return MusicPlayer.Enabled ? "Música: sí" : "Música: no";
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
