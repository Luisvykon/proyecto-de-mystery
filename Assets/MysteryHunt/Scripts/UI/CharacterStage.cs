using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;

namespace MysteryHunt.UI
{
    /// <summary>El personaje en 3D a la izquierda de un menú, con su propia cámara y luz.</summary>
    public sealed class CharacterStage : MonoBehaviour
    {
        private readonly LocomotionConfig config = new LocomotionConfig();
        private LocomotionState state;
        private CharacterView view;
        private float back;
        private float turn;

        public static CharacterStage Create(CharacterDefinition character, string outfitId, string gear)
        {
            CharacterStage stage = new GameObject("Vitrina").AddComponent<CharacterStage>();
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

            stage.view = CharacterView.Create("Personaje", character, outfitId, gear);
            stage.view.transform.SetParent(stage.transform, false);
            stage.state = LocomotionSimulator.Create(stage.config, 180f);
            return stage;
        }

        public void Wear(string outfitId, string gear)
        {
            view.SetOutfit(outfitId, gear);
            state.CelebrateLeft = 1.4f;
        }

        /// <summary>Se pone de espaldas para enseñar lo que lleva atrás.</summary>
        public void ShowBack(bool value)
        {
            back = value ? 180f : 0f;
        }

        private void Update()
        {
            state.CelebrateLeft = Mathf.Max(0f, state.CelebrateLeft - Time.deltaTime);
            turn = Mathf.MoveTowards(turn, back, 360f * Time.deltaTime);
            view.transform.localRotation = Quaternion.Euler(0f, 165f + turn + Mathf.Sin(Time.time * 0.9f) * 50f, 0f);
            view.Animate(state, config, Time.deltaTime);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
