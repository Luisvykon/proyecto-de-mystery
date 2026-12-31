using System;
using System.Collections;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Menú principal: el personaje propio en 3D, el avance y todas las opciones del juego.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const float Width = 560f;
        private const float Half = 274f;

        private RectTransform safe;
        private CharacterStage stage;
        private bool used;

        public event Action OnlineChosen;
        public event Action BotsChosen;
        /// <summary>Recibe el lugar del mapa en la lista.</summary>
        public event Action<int> MapChosen;
        public event Action OutfitChosen;
        public event Action ShopChosen;
        /// <summary>Recibe la sección de la pantalla de perfil.</summary>
        public event Action<int> ProfileChosen;

        public static MainMenu Create(CharacterDefinition character, string[] maps)
        {
            Transform canvas = UiScreen.CreateCanvas("MenuPrincipal");
            MainMenu menu = canvas.gameObject.AddComponent<MainMenu>();
            menu.stage = CharacterStage.Create(character, character.outfits[OutfitChoice.Index(character)].id, ProfileStore.Gear);
            menu.safe = UiScreen.CreateSafeArea(canvas);
            menu.BuildCard();
            menu.BuildOptions(maps);
            menu.BuildSound();
            return menu;
        }

        private void BuildCard()
        {
            ProfileData profile = ProfileStore.Current;
            int level = Progress.LevelOf(profile.xp);
            Image card = UiKit.CreateImage("Tarjeta", safe, UiKit.Panel, UiKit.WithAlpha(UiKit.Cream, 0.12f));
            UiKit.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(440f, 108f));
            Text name = UiKit.CreateText("Nombre", card.transform, 32, UiKit.Cream, TextAnchor.MiddleLeft);
            UiKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -10f), new Vector2(392f, 42f));
            name.text = ProfileStore.PlayerName.Length > 0 ? ProfileStore.PlayerName : "Detective sin nombre";
            Text detail = UiKit.CreateText("Avance", card.transform, 24, UiKit.Mustard, TextAnchor.MiddleLeft);
            UiKit.Place(detail.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -52f), new Vector2(392f, 32f));
            detail.text = "Nivel " + level + "  ·  " + profile.coins + " monedas";
            ProfileScreen.CreateBar(card.transform, new Vector2(0f, 0f), new Vector2(24f, 12f), new Vector2(392f, 8f), Progress.XpInLevel(profile.xp) / (float)Progress.XpToNext(level), UiKit.Mint);
        }

        private void BuildOptions(string[] maps)
        {
            Text title = UiKit.CreateText("Titulo", safe, 50, UiKit.Cream, TextAnchor.MiddleCenter);
            UiKit.Place(title.rectTransform, Vector2.one, new Vector2(-32f, -14f), new Vector2(Width, 64f));
            title.text = "Mystery Hunt";

            Option("Jugar en familia (en línea)", 0f, -88f, Width, 82f, 31, UiKit.Mint, UiKit.Ink, delegate { OnlineChosen(); });
            Option("Partida con bots", 0f, -180f, Width, 82f, 31, UiKit.Mint, UiKit.Ink, delegate { BotsChosen(); });
            Color soft = UiKit.WithAlpha(UiKit.Cream, 0.16f);
            float y = -272f;
            for (int i = 0; i < maps.Length; i++)
            {
                int index = i;
                Option(maps[i], 0f, y, Width, 62f, 25, soft, UiKit.Cream, delegate { MapChosen(index); });
                y -= 70f;
            }

            ProfileData profile = ProfileStore.Current;
            int done = 0;
            foreach (bool one in profile.missionDone) if (one) done++;
            Option("Guardarropa", -Width + Half, y, Half, 70f, 27, UiKit.Mustard, UiKit.Ink, delegate { OutfitChosen(); });
            Option("Tienda", 0f, y, Half, 70f, 27, UiKit.Mustard, UiKit.Ink, delegate { ShopChosen(); });
            y -= 78f;
            Option("Misiones " + done + "/" + Progress.MissionsPerDay, -Width + Half, y, Half, 70f, 27, UiKit.Mustard, UiKit.Ink, delegate { ProfileChosen(ProfileScreen.MissionsTab); });
            Option("Perfil y logros", 0f, y, Half, 70f, 27, UiKit.Mustard, UiKit.Ink, delegate { ProfileChosen(ProfileScreen.ProfileTab); });
        }

        private void Option(string text, float x, float y, float width, float height, int size, Color face, Color ink, Action chosen)
        {
            PanelButton button = PanelButton.Create(text, safe, size, face, ink);
            UiKit.Place(button.Rect, Vector2.one, new Vector2(x - 32f, y), new Vector2(width, height));
            // Dos dedos a la vez no abren dos pantallas.
            button.Clicked += delegate
            {
                if (used) return;
                used = true;
                chosen();
            };
        }

        private void BuildSound()
        {
            PanelButton music = PanelButton.Create("", safe, 24, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(music.Rect, new Vector2(1f, 0f), new Vector2(-32f - Width + Half, 22f), new Vector2(Half, 62f));
            music.SetText(MusicText());
            music.Clicked += delegate
            {
                MusicPlayer.SetEnabled(!MusicPlayer.Enabled);
                music.SetText(MusicText());
            };

            PanelButton steps = PanelButton.Create("", safe, 24, UiKit.WithAlpha(UiKit.Cream, 0.16f), UiKit.Cream);
            UiKit.Place(steps.Rect, new Vector2(1f, 0f), new Vector2(-32f, 22f), new Vector2(Half, 62f));
            steps.SetText(StepChoice.Label);
            AudioSource sample = gameObject.AddComponent<AudioSource>();
            sample.playOnAwake = false;
            steps.Clicked += delegate
            {
                StepChoice.Next();
                steps.SetText(StepChoice.Label);
                StopAllCoroutines();
                if (StepChoice.Folder.Length > 0) StartCoroutine(PlaySample(sample));
            };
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
            stage.Close();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
