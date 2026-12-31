using System;
using MysteryHunt.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Información de la ronda sobre el HUD: rol, cronómetro, mira, espectador y resultado.</summary>
    public sealed class RoundPanel : MonoBehaviour
    {
        private Text timer;
        private Text alive;
        private GameObject card;
        private GameObject crosshair;
        private GameObject spectator;
        private Text spectatorName;
        private Transform root;
        private int shownSeconds = -1;
        private int shownAlive = -1;

        public event Action ReplayRequested;
        public event Action MapsRequested;
        /// <summary>El espectador pidió al jugador anterior (-1) o siguiente (1).</summary>
        public event Action<int> SpectateRequested;

        public static RoundPanel Create(GameHud hud)
        {
            RoundPanel panel = hud.gameObject.AddComponent<RoundPanel>();
            panel.root = hud.SafeArea;
            hud.MakeRoomForTimer();
            panel.BuildTimer();
            panel.BuildCrosshair();
            panel.BuildSpectator();
            return panel;
        }

        public static Color RoleColor(int role)
        {
            return role == Role.Killer ? UiKit.Brick : (role == Role.Sheriff ? UiKit.Mustard : UiKit.Mint);
        }

        private void BuildTimer()
        {
            Image back = UiKit.CreateImage("Cronometro", root, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.85f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(70f, -20f), new Vector2(300f, 56f));
            timer = UiKit.CreateText("Tiempo", back.transform, 32, UiKit.Cream, TextAnchor.MiddleLeft);
            UiKit.Stretch(timer.rectTransform);
            timer.rectTransform.offsetMin = new Vector2(26f, 0f);
            alive = UiKit.CreateText("EnPie", back.transform, 22, UiKit.Mint, TextAnchor.MiddleRight);
            UiKit.Stretch(alive.rectTransform);
            alive.rectTransform.offsetMax = new Vector2(-26f, 0f);
        }

        private void BuildCrosshair()
        {
            Image dot = UiKit.CreateImage("Mira", root, UiKit.Ring, UiKit.WithAlpha(UiKit.Cream, 0.85f));
            UiKit.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
            Image center = UiKit.CreateImage("Centro", dot.transform, UiKit.Disc, UiKit.Mustard);
            UiKit.Place(center.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));
            crosshair = dot.gameObject;
            crosshair.SetActive(false);
        }

        private void BuildSpectator()
        {
            Image back = UiKit.CreateImage("Espectador", root, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.88f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(400f, 92f));
            spectator = back.gameObject;
            Text title = UiKit.CreateText("Titulo", back.transform, 20, UiKit.Mustard, TextAnchor.UpperCenter);
            UiKit.Stretch(title.rectTransform);
            title.rectTransform.offsetMax = new Vector2(0f, -10f);
            title.text = "Modo espectador";
            spectatorName = UiKit.CreateText("Nombre", back.transform, 28, UiKit.Cream, TextAnchor.LowerCenter);
            UiKit.Stretch(spectatorName.rectTransform);
            spectatorName.rectTransform.offsetMin = new Vector2(0f, 12f);
            BuildSpectatorButton(back.transform, "Anterior", new Vector2(0f, 0.5f), -178f, -1);
            BuildSpectatorButton(back.transform, "Siguiente", new Vector2(1f, 0.5f), 178f, 1);
            spectator.SetActive(false);
        }

        private void BuildSpectatorButton(Transform parent, string text, Vector2 anchor, float x, int direction)
        {
            PanelButton button = PanelButton.Create(text, parent, 25, UiKit.Mint, UiKit.Ink);
            UiKit.Place(button.Rect, anchor, new Vector2(x, 0f), new Vector2(164f, 92f));
            button.Clicked += delegate { if (SpectateRequested != null) SpectateRequested(direction); };
        }

        public void ShowRole(int role)
        {
            Image back = UiKit.CreateImage("TarjetaRol", root, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.95f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(680f, 280f));
            card = back.gameObject;

            Text hint = UiKit.CreateText("Ayuda", back.transform, 26, UiKit.Cream, TextAnchor.UpperCenter);
            UiKit.Stretch(hint.rectTransform);
            hint.rectTransform.offsetMax = new Vector2(0f, -26f);
            hint.text = "Tu rol secreto";
            Text name = UiKit.CreateText("Rol", back.transform, 66, RoleColor(role), TextAnchor.UpperCenter);
            UiKit.Stretch(name.rectTransform);
            name.rectTransform.offsetMax = new Vector2(0f, -58f);
            name.text = Role.Name(role);
            Text detail = UiKit.CreateText("Detalle", back.transform, 26, UiKit.Cream, TextAnchor.LowerCenter);
            UiKit.Stretch(detail.rectTransform);
            detail.rectTransform.offsetMin = new Vector2(40f, 30f);
            detail.rectTransform.offsetMax = new Vector2(-40f, 0f);
            detail.text = Describe(role);
        }

        private static string Describe(int role)
        {
            if (role == Role.Killer) return "Elimina a todos antes de que acabe el tiempo. Finge investigar y revisa los escondites.";
            if (role == Role.Sheriff) return "Tienes la única red. Descubre al asesino y atrápalo. Si fallas con un inocente, pierdes la placa.";
            return "Investiga los rastros para completar el expediente. Escóndete, y cuida en quién confías.";
        }

        public void HideRole()
        {
            if (card != null) Destroy(card);
        }

        public void SetTime(float seconds, int playersAlive)
        {
            int whole = Mathf.CeilToInt(seconds);
            if (whole != shownSeconds)
            {
                shownSeconds = whole;
                timer.text = whole / 60 + ":" + (whole % 60).ToString("00");
                timer.color = whole <= 30 ? UiKit.Brick : UiKit.Cream;
            }
            if (playersAlive == shownAlive) return;
            shownAlive = playersAlive;
            alive.text = playersAlive + " en pie";
        }

        public void SetCrosshair(bool value)
        {
            if (crosshair.activeSelf != value) crosshair.SetActive(value);
        }

        public void ShowSpectator(string playerName)
        {
            spectator.SetActive(true);
            spectatorName.text = playerName;
        }

        public void ShowResult(Round round, int localIndex, bool won, string replayText, RewardReport reward)
        {
            SetCrosshair(false);
            spectator.SetActive(false);
            HideRole();

            // Cubre toda la pantalla y detiene los toques de la partida.
            Image dim = UiKit.CreateImage("Resultado", root.parent, null, UiKit.WithAlpha(UiKit.Ink, 0.93f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            RectTransform safe = UiScreen.CreateSafeArea(dim.transform);

            AddLine(safe, won ? "Victoria" : "Derrota", 58, won ? UiKit.Mint : UiKit.Brick, -34f, 72f);
            AddLine(safe, round.Winner == Role.Killer ? "Gana el asesino" : "Ganan los inocentes", 30, UiKit.Cream, -108f, 40f);
            AddLine(safe, round.Reason, 23, UiKit.Mustard, -150f, 34f);

            for (int i = 0; i < round.Players.Count; i++)
            {
                RoundPlayer p = round.Players[i];
                Image row = UiKit.CreateImage("Jugador" + i, safe, UiKit.Panel, UiKit.WithAlpha(UiKit.Cream, i == localIndex ? 0.2f : 0.08f));
                float x = i % 2 == 0 ? -268f : 268f;
                UiKit.Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, -200f - i / 2 * 74f), new Vector2(520f, 66f));
                AddCell(row.transform, p.Name, UiKit.Cream, TextAnchor.MiddleLeft);
                AddCell(row.transform, Role.Name(p.Role), RoleColor(p.Role), TextAnchor.MiddleCenter);
                string state = p.Role == Role.Killer ? (p.Alive ? "Libre" : "Atrapado") : (p.Alive ? "En pie" : "Eliminado");
                AddCell(row.transform, state, UiKit.WithAlpha(UiKit.Cream, 0.75f), TextAnchor.MiddleRight);
            }

            string earned = "+" + reward.Coins + " monedas   ·   +" + reward.Xp + " de experiencia";
            if (reward.NewLevel > 0) earned += "   ·   ¡Subiste al nivel " + reward.NewLevel + "!";
            AddLine(safe, earned, 27, UiKit.Mustard, -502f, 36f);
            // Caben dos avisos; si hay más, se ven en Perfil y logros.
            string notes = string.Join("   ", reward.Notes.GetRange(0, Mathf.Min(2, reward.Notes.Count)).ToArray());
            if (reward.Notes.Count > 2) notes += "   y " + (reward.Notes.Count - 2) + " más";
            AddLine(safe, notes, 20, UiKit.Mint, -540f, 30f);

            AddButton(safe, replayText, UiKit.Mint, UiKit.Ink, -170f, delegate { if (ReplayRequested != null) ReplayRequested(); });
            AddButton(safe, "Salir", UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream, 170f, delegate { if (MapsRequested != null) MapsRequested(); });
        }

        private static void AddLine(Transform parent, string text, int size, Color color, float y, float height)
        {
            Text line = UiKit.CreateText("Linea", parent, size, color, TextAnchor.MiddleCenter);
            UiKit.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1100f, height));
            line.text = text;
        }

        private static void AddCell(Transform parent, string text, Color color, TextAnchor anchor)
        {
            Text cell = UiKit.CreateText("Dato", parent, 25, color, anchor);
            UiKit.Stretch(cell.rectTransform);
            cell.rectTransform.offsetMin = new Vector2(24f, 0f);
            cell.rectTransform.offsetMax = new Vector2(-24f, 0f);
            cell.text = text;
        }

        private static void AddButton(Transform parent, string text, Color face, Color ink, float x, Action clicked)
        {
            PanelButton button = PanelButton.Create(text, parent, 30, face, ink);
            UiKit.Place(button.Rect, new Vector2(0.5f, 0f), new Vector2(x, 34f), new Vector2(320f, 88f));
            button.Clicked += delegate { clicked(); };
        }
    }
}
