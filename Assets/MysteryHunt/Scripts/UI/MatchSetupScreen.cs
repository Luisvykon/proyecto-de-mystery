using System;
using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Prepara una partida con bots: rol para practicar y duración.</summary>
    public sealed class MatchSetupScreen : MonoBehaviour
    {
        private static readonly int[] Roles = { Role.None, Role.Innocent, Role.Sheriff, Role.Killer };
        private static readonly string[] RoleNames = { "Al azar", "Inocente", "Sheriff", "Asesino" };
        private static readonly string[] MinuteNames = { "3 min", "4 min", "5 min" };

        private int role = 0;
        private int minutes = 1;

        /// <summary>start recibe el rol elegido (Role.None es al azar) y los minutos.</summary>
        public static MatchSetupScreen Create(Action<int, float> start, Action back)
        {
            Transform canvas = UiScreen.CreateCanvas("PrepararPartida");
            MatchSetupScreen screen = canvas.gameObject.AddComponent<MatchSetupScreen>();
            RectTransform safe = UiScreen.CreateSafeArea(canvas);

            Label(safe, "Partida con bots", 52, UiKit.Cream, -46f);
            Label(safe, "Tu rol", 26, UiKit.Mustard, -140f);
            screen.BuildRow(safe, RoleNames, 230f, -182f, 0, delegate (int i) { screen.role = i; });
            Label(safe, "Duración", 26, UiKit.Mustard, -304f);
            screen.BuildRow(safe, MinuteNames, 180f, -346f, 1, delegate (int i) { screen.minutes = i; });

            PanelButton begin = PanelButton.Create("Comenzar", safe, 34, UiKit.Mint, UiKit.Ink);
            UiKit.Place(begin.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -486f), new Vector2(420f, 96f));
            begin.Clicked += delegate { start(Roles[screen.role], 3f + screen.minutes); };

            PanelButton cancel = PanelButton.Create("Regresar", safe, 26, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(cancel.Rect, new Vector2(0.5f, 1f), new Vector2(0f, -602f), new Vector2(260f, 70f));
            cancel.Clicked += delegate { back(); };
            return screen;
        }

        private static void Label(Transform parent, string text, int size, Color color, float y)
        {
            Text label = UiKit.CreateText("Texto_" + text, parent, size, color, TextAnchor.MiddleCenter);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(900f, size + 14f));
            label.text = text;
        }

        private void BuildRow(Transform parent, string[] names, float width, float y, int selected, Action<int> chosen)
        {
            PanelButton[] row = new PanelButton[names.Length];
            Color off = UiKit.WithAlpha(UiKit.Cream, 0.16f);
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                PanelButton button = PanelButton.Create(names[i], parent, 28, i == selected ? UiKit.Brick : off, UiKit.Cream);
                float x = (i - (names.Length - 1) * 0.5f) * (width + 16f);
                UiKit.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, 84f));
                row[i] = button;
                button.Clicked += delegate
                {
                    chosen(index);
                    for (int k = 0; k < row.Length; k++) row[k].SetColor(k == index ? UiKit.Brick : off);
                };
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
