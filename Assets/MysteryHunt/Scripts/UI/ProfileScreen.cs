using System;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Perfil, misiones del día y logros. Los premios se entregan solos al terminar la partida.</summary>
    public sealed class ProfileScreen : MonoBehaviour
    {
        public const int ProfileTab = 0;
        public const int MissionsTab = 1;
        public const int AchievementsTab = 2;
        private static readonly string[] TabNames = { "Perfil", "Misiones", "Logros" };
        private static readonly string[] StatNames = { "Partidas", "Victorias", "Rastros", "Pociones", "Veces en pie", "Eliminados", "Asesinos atrapados", "Victorias de asesino", "Partidas en línea" };

        private readonly PanelButton[] tabs = new PanelButton[3];
        private RectTransform safe;
        private RectTransform page;

        public static ProfileScreen Create(int tab, Action back)
        {
            Transform canvas = UiScreen.CreateCanvas("Perfil");
            ProfileScreen screen = canvas.gameObject.AddComponent<ProfileScreen>();
            screen.safe = UiScreen.CreateSafeArea(canvas);
            for (int i = 0; i < screen.tabs.Length; i++)
            {
                int index = i;
                PanelButton button = PanelButton.Create(TabNames[i], screen.safe, 28, UiKit.Ink, UiKit.Cream);
                UiKit.Place(button.Rect, new Vector2(0.5f, 1f), new Vector2((i - 1) * 256f, -20f), new Vector2(244f, 66f));
                button.Clicked += delegate { screen.Show(index); };
                screen.tabs[i] = button;
            }
            PanelButton exit = PanelButton.Create("Regresar", screen.safe, 26, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(exit.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(260f, 66f));
            exit.Clicked += delegate { back(); };
            screen.Show(tab);
            return screen;
        }

        private void Show(int tab)
        {
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetColor(i == tab ? UiKit.Brick : UiKit.WithAlpha(UiKit.Cream, 0.16f));
            if (page != null) Destroy(page.gameObject);
            page = UiKit.Rect("Pagina", safe);
            UiKit.Stretch(page);
            if (tab == ProfileTab) ShowProfile();
            else if (tab == MissionsTab) ShowMissions();
            else ShowAchievements();
        }

        private Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor, float x, float y, float width, float height)
        {
            Text label = UiKit.CreateText("Texto", parent, size, color, anchor);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, height));
            label.text = text;
            return label;
        }

        /// <summary>Barra de avance; part va de 0 a 1.</summary>
        public static void CreateBar(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float part, Color color)
        {
            Image track = UiKit.CreateImage("Barra", parent, null, UiKit.WithAlpha(UiKit.Cream, 0.18f));
            UiKit.Place(track.rectTransform, anchor, position, size);
            Image fill = UiKit.CreateImage("Avance", track.transform, null, color);
            UiKit.Place(fill.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(size.x * Mathf.Clamp01(part), size.y));
        }

        // ---------- perfil ----------

        private void ShowProfile()
        {
            ProfileData profile = ProfileStore.Current;
            int level = Progress.LevelOf(profile.xp);
            int inside = Progress.XpInLevel(profile.xp);
            int needed = Progress.XpToNext(level);

            Image box = UiKit.CreateImage("Nombre", page, UiKit.Panel, UiKit.Cream);
            box.raycastTarget = true;
            UiKit.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(-290f, -108f), new Vector2(500f, 76f));
            Text typed = FieldText(box.transform, UiKit.Ink);
            typed.supportRichText = false;
            Text empty = FieldText(box.transform, UiKit.WithAlpha(UiKit.Ink, 0.45f));
            empty.text = "Escribe tu nombre";
            InputField field = box.gameObject.AddComponent<InputField>();
            field.textComponent = typed;
            field.placeholder = empty;
            field.characterLimit = 12;
            field.text = ProfileStore.PlayerName;
            field.onEndEdit.AddListener(delegate (string value) { ProfileStore.PlayerName = value.Trim(); });

            Label(page, "Nivel " + level + "   ·   " + profile.coins + " monedas", 34, UiKit.Mustard, TextAnchor.MiddleCenter, 290f, -108f, 540f, 44f);
            CreateBar(page, new Vector2(0.5f, 1f), new Vector2(290f, -158f), new Vector2(500f, 12f), inside / (float)needed, UiKit.Mint);
            Label(page, "Faltan " + (needed - inside) + " de experiencia para el nivel " + (level + 1), 21, UiKit.Cream, TextAnchor.MiddleCenter, 290f, -174f, 540f, 30f);

            for (int i = 0; i < Stat.Count; i++)
            {
                Image cell = UiKit.CreateImage("Dato" + i, page, UiKit.Panel, UiKit.WithAlpha(UiKit.Cream, 0.1f));
                UiKit.Place(cell.rectTransform, new Vector2(0.5f, 1f), new Vector2((i % 3 - 1) * 376f, -222f - i / 3 * 80f), new Vector2(364f, 72f));
                Text name = UiKit.CreateText("Nombre", cell.transform, 23, UiKit.Cream, TextAnchor.MiddleLeft);
                UiKit.Stretch(name.rectTransform);
                name.rectTransform.offsetMin = new Vector2(22f, 0f);
                name.text = StatNames[i];
                Text value = UiKit.CreateText("Valor", cell.transform, 32, UiKit.Mint, TextAnchor.MiddleRight);
                UiKit.Stretch(value.rectTransform);
                value.rectTransform.offsetMax = new Vector2(-22f, 0f);
                value.text = profile.stats[i].ToString();
            }

            Text note = Label(page, "Si desinstalas el juego se borra tu avance. Copia tu código y guárdalo para recuperarlo.", 21, UiKit.Mustard, TextAnchor.MiddleCenter, 0f, -470f, 1120f, 34f);
            PanelButton copy = PanelButton.Create("Copiar mi código", page, 26, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(copy.Rect, new Vector2(0.5f, 1f), new Vector2(-190f, -514f), new Vector2(364f, 70f));
            copy.Clicked += delegate
            {
                GUIUtility.systemCopyBuffer = ProfileStore.ToCode();
                note.text = "Código copiado. Pégalo en un mensaje para ti o en tus notas.";
            };
            PanelButton paste = PanelButton.Create("Recuperar con código", page, 26, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(paste.Rect, new Vector2(0.5f, 1f), new Vector2(190f, -514f), new Vector2(364f, 70f));
            paste.Clicked += delegate
            {
                int before = ProfileStore.Current.xp;
                string outcome = ProfileStore.FromCode(GUIUtility.systemCopyBuffer);
                if (ProfileStore.Current.xp != before) Show(ProfileTab);
                else note.text = outcome;
            };
        }

        private static Text FieldText(Transform parent, Color color)
        {
            Text text = UiKit.CreateText("Texto", parent, 32, color, TextAnchor.MiddleCenter);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(20f, 8f);
            text.rectTransform.offsetMax = new Vector2(-20f, -8f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        // ---------- metas ----------

        private void Goal(GoalDefinition goal, int progress, bool done, float x, float y, float width, float height, int size)
        {
            Image row = UiKit.CreateImage("Meta", page, UiKit.Panel, UiKit.WithAlpha(done ? UiKit.Mint : UiKit.Cream, done ? 0.24f : 0.1f));
            UiKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(width, height));
            Text text = UiKit.CreateText("Texto", row.transform, size, UiKit.Cream, TextAnchor.MiddleLeft);
            UiKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(24f, 8f);
            text.text = goal.Text;
            Text prize = UiKit.CreateText("Premio", row.transform, size, done ? UiKit.Mint : UiKit.Mustard, TextAnchor.MiddleRight);
            UiKit.Stretch(prize.rectTransform);
            prize.rectTransform.offsetMin = new Vector2(0f, 8f);
            prize.rectTransform.offsetMax = new Vector2(-24f, 0f);
            prize.text = done ? "Listo +" + goal.Coins : Mathf.Min(progress, goal.Target) + "/" + goal.Target + "   +" + goal.Coins;
            CreateBar(row.transform, new Vector2(0f, 0f), new Vector2(24f, 8f), new Vector2(width - 48f, 6f), done ? 1f : progress / (float)goal.Target, UiKit.Mint);
        }

        private void ShowMissions()
        {
            ProfileData profile = ProfileStore.Current;
            GoalDefinition[] today = Progress.MissionsOf(profile.day);
            Label(page, "Tres misiones nuevas cada día, iguales para toda la familia", 25, UiKit.Mustard, TextAnchor.MiddleCenter, 0f, -112f, 1000f, 36f);
            for (int i = 0; i < today.Length; i++) Goal(today[i], profile.missionProgress[i], profile.missionDone[i], 0f, -172f - i * 116f, 860f, 100f, 30);
            Label(page, "El premio, en monedas del juego, se suma solo al terminar la partida", 22, UiKit.WithAlpha(UiKit.Cream, 0.75f), TextAnchor.MiddleCenter, 0f, -534f, 1000f, 34f);
        }

        private void ShowAchievements()
        {
            ProfileData profile = ProfileStore.Current;
            for (int i = 0; i < Progress.Achievements.Length; i++)
            {
                GoalDefinition goal = Progress.Achievements[i];
                Goal(goal, Progress.Value(profile, goal.Stat), profile.achievements.Contains(goal.Id), i % 2 == 0 ? -298f : 298f, -100f - i / 2 * 65f, 584f, 59f, 22);
            }
        }
    }
}
