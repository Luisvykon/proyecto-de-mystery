using System;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Elegir personaje, con el modelo real en 3D a la izquierda.</summary>
    public sealed class OutfitScreen : MonoBehaviour
    {
        private CharacterDefinition character;
        private CharacterView view;
        private readonly LocomotionConfig config = new LocomotionConfig();
        private LocomotionState state;
        private GameObject stage;
        private PanelButton[] buttons;
        private Text chosenName;
        private int chosen;

        /// <summary>done recibe el lugar del personaje elegido, ya guardado.</summary>
        public static OutfitScreen Create(CharacterDefinition character, Action<int> done)
        {
            Transform canvas = UiScreen.CreateCanvas("ElegirPersonaje");
            OutfitScreen screen = canvas.gameObject.AddComponent<OutfitScreen>();
            screen.character = character;
            screen.chosen = OutfitChoice.Index(character);
            screen.BuildStage();
            screen.BuildPanel(UiScreen.CreateSafeArea(canvas), done);
            screen.Refresh();
            return screen;
        }

        private void BuildStage()
        {
            stage = new GameObject("Vitrina");
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(112, 122, 150, 255);

            Light lamp = new GameObject("Luz").AddComponent<Light>();
            lamp.transform.SetParent(stage.transform, false);
            lamp.type = LightType.Directional;
            lamp.intensity = 1.1f;
            lamp.color = new Color32(255, 240, 218, 255);
            lamp.transform.rotation = Quaternion.Euler(35f, 25f, 0f);

            Camera lens = new GameObject("CamaraVitrina").AddComponent<Camera>();
            lens.transform.SetParent(stage.transform, false);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = UiKit.Ink;
            lens.fieldOfView = 35f;
            lens.depth = 5f;
            // El personaje queda a la izquierda para dejar libre el lado de los botones.
            lens.transform.localPosition = new Vector3(1.1f, 1.05f, -4.2f);

            view = CharacterView.Create("Personaje", character, character.outfits[chosen].id);
            view.transform.SetParent(stage.transform, false);
            state = LocomotionSimulator.Create(config, 180f);
        }

        private void BuildPanel(Transform safe, Action<int> done)
        {
            Text title = UiKit.CreateText("Titulo", safe, 44, UiKit.Cream, TextAnchor.MiddleCenter);
            UiKit.Place(title.rectTransform, Vector2.one, new Vector2(-40f, -26f), new Vector2(540f, 58f));
            title.text = "Elige tu personaje";

            buttons = new PanelButton[character.outfits.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                PanelButton button = PanelButton.Create(character.outfits[i].nombre, safe, 27, UiKit.Ink, character.outfits[i].familia ? UiKit.Mustard : UiKit.Cream);
                UiKit.Place(button.Rect, Vector2.one, new Vector2(i % 2 == 0 ? -318f : -40f, -100f - i / 2 * 77f), new Vector2(262f, 67f));
                button.Clicked += delegate { Choose(index); };
                buttons[i] = button;
            }

            PanelButton ready = PanelButton.Create("Listo", safe, 32, UiKit.Mint, UiKit.Ink);
            UiKit.Place(ready.Rect, new Vector2(1f, 0f), new Vector2(-40f, 26f), new Vector2(540f, 84f));
            ready.Clicked += delegate
            {
                OutfitChoice.Save(character, chosen);
                Close();
                done(chosen);
            };

            chosenName = UiKit.CreateText("Elegido", safe, 34, UiKit.Mustard, TextAnchor.MiddleLeft);
            UiKit.Place(chosenName.rectTransform, new Vector2(0f, 1f), new Vector2(44f, -34f), new Vector2(420f, 58f));
        }

        private void Choose(int index)
        {
            chosen = index;
            view.SetOutfit(character.outfits[index].id);
            state.CelebrateLeft = 1.4f;
            Refresh();
        }

        private void Refresh()
        {
            chosenName.text = character.outfits[chosen].nombre;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].SetColor(i == chosen ? UiKit.Brick : UiKit.WithAlpha(UiKit.Cream, 0.16f));
        }

        private void Update()
        {
            state.CelebrateLeft = Mathf.Max(0f, state.CelebrateLeft - Time.deltaTime);
            // Se gira de lado a lado para ver la mochila y el sombrero sin dar la espalda.
            view.transform.localRotation = Quaternion.Euler(0f, 165f + Mathf.Sin(Time.time * 0.9f) * 50f, 0f);
            view.Animate(state, config, Time.deltaTime);
        }

        private void Close()
        {
            stage.SetActive(false);
            Destroy(stage);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
