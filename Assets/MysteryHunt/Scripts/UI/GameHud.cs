using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MysteryHunt.UI
{
    /// <summary>Controles e información en pantalla durante la partida. También es la fuente de comandos del jugador local.</summary>
    public sealed class GameHud : MonoBehaviour, ICommandSource
    {
        private VirtualStick stick;
        private LookPad look;
        private TouchButton runButton;
        private TouchButton useButton;
        private RectTransform goalPanel;
        private Text goalText;
        private Text fpsText;
        private CanvasGroup staminaGroup;
        private Image staminaFill;

        private PlayerAvatar player;
        private ThirdPersonCamera view;
        private QualityTuner quality;

        private bool runActive;
        private bool jumpQueued;
        private bool useQueued;
        private bool celebrateQueued;
        private float goalPulse;
        private int shownFps = -1;

        public static GameHud Create()
        {
            CreateEventSystem();

            GameObject go = new GameObject("Interfaz");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            go.AddComponent<GraphicRaycaster>();

            GameHud hud = go.AddComponent<GameHud>();
            hud.look = LookPad.Create(go.transform);
            RectTransform safe = UiKit.Rect("AreaSegura", go.transform);
            UiKit.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            hud.stick = VirtualStick.Create(safe);
            hud.BuildButtons(safe);
            hud.BuildGoal(safe);
            hud.BuildStamina(safe);
            hud.BuildFps(safe);
            return hud;
        }

        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("Eventos");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildButtons(Transform parent)
        {
            Color dark = UiKit.WithAlpha(UiKit.Ink, 0.8f);
            TouchButton jump = TouchButton.Create("Saltar", parent, new Vector2(-38f, 58f), 156f, 28, dark, UiKit.Cream);
            jump.Pressed += delegate { jumpQueued = true; };

            runButton = TouchButton.Create("Correr", parent, new Vector2(-214f, 44f), 124f, 24, dark, UiKit.Cream);
            runButton.Pressed += delegate
            {
                runActive = !runActive;
                runButton.SetActiveState(runActive);
            };

            useButton = TouchButton.Create("Usar", parent, new Vector2(-168f, 196f), 134f, 24, UiKit.Mint, UiKit.Ink);
            useButton.Pressed += delegate { useQueued = true; };
            useButton.SetVisible(false);

            TouchButton celebrate = TouchButton.Create("Celebrar", parent, new Vector2(-24f, 238f), 124f, 21, dark, UiKit.Cream);
            celebrate.Pressed += delegate { celebrateQueued = true; };
        }

        private void BuildGoal(Transform parent)
        {
            Image panel = UiKit.CreateImage("Meta", parent, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.85f));
            goalPanel = panel.rectTransform;
            UiKit.Place(goalPanel, new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(480f, 104f));

            Text title = UiKit.CreateText("Titulo", goalPanel, 22, UiKit.Mustard, TextAnchor.UpperLeft);
            UiKit.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(24f, 12f);
            title.rectTransform.offsetMax = new Vector2(-24f, -14f);
            title.text = "Entrenamiento";

            goalText = UiKit.CreateText("Texto", goalPanel, 25, UiKit.Cream, TextAnchor.UpperLeft);
            UiKit.Stretch(goalText.rectTransform);
            goalText.rectTransform.offsetMin = new Vector2(24f, 8f);
            goalText.rectTransform.offsetMax = new Vector2(-16f, -46f);
        }

        private void BuildStamina(Transform parent)
        {
            Image back = UiKit.CreateImage("Resistencia", parent, null, UiKit.WithAlpha(UiKit.Ink, 0.8f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(330f, 16f));
            staminaGroup = back.gameObject.AddComponent<CanvasGroup>();
            staminaGroup.alpha = 0f;
            staminaGroup.blocksRaycasts = false;

            staminaFill = UiKit.CreateImage("Nivel", back.transform, null, UiKit.Mint);
            UiKit.Stretch(staminaFill.rectTransform);
        }

        private void BuildFps(Transform parent)
        {
            fpsText = UiKit.CreateText("FPS", parent, 20, UiKit.WithAlpha(UiKit.Cream, 0.8f), TextAnchor.UpperRight);
            UiKit.Place(fpsText.rectTransform, Vector2.one, new Vector2(-28f, -24f), new Vector2(160f, 30f));
            // Solo en versiones de prueba (Development Build) y en el editor.
            fpsText.gameObject.SetActive(Debug.isDebugBuild);
        }

        public void Bind(PlayerAvatar avatar, ThirdPersonCamera cameraRig, QualityTuner tuner)
        {
            player = avatar;
            view = cameraRig;
            quality = tuner;
        }

        public void SetGoal(string text, bool completed)
        {
            if (goalText.text != text) goalText.text = text;
            if (completed) goalPulse = 1f;
        }

        public PlayerCommand Next(int tick)
        {
            Vector2 move = stick.Value;
            if (move == Vector2.zero) move = KeyboardInput.Move;

            PlayerCommand command = new PlayerCommand();
            command.Tick = tick;
            command.MoveX = move.x;
            command.MoveY = move.y;
            command.LookYaw = view != null ? view.Orbit.Yaw : 0f;
            command.Run = runActive || KeyboardInput.Run;
            command.Jump = jumpQueued;
            command.Interact = useQueued;
            command.Celebrate = celebrateQueued;

            // Un toque vale por un solo tick, aunque el teléfono dibuje más lento que la física.
            jumpQueued = false;
            useQueued = false;
            celebrateQueued = false;
            return command;
        }

        private void Update()
        {
            if (KeyboardInput.Jump) jumpQueued = true;
            if (KeyboardInput.Interact) useQueued = true;
            if (KeyboardInput.Celebrate) celebrateQueued = true;
            if (player == null) return;

            Vector2 turn = look.Consume();
            view.Orbit.Look(turn.x, turn.y);

            Interactable reachable = player.Reachable;
            useButton.SetVisible(reachable != null);
            if (reachable != null) useButton.SetText(reachable.Prompt);

            UpdateStamina();

            goalPulse = Mathf.MoveTowards(goalPulse, 0f, Time.deltaTime * 4f);
            goalPanel.localScale = Vector3.one * (1f + goalPulse * 0.06f);

            int fps = Mathf.RoundToInt(quality.Fps);
            if (fps != shownFps)
            {
                shownFps = fps;
                fpsText.text = fps + " FPS";
            }
        }

        private void UpdateStamina()
        {
            float level = player.State.Stamina / player.Config.StaminaSeconds;
            staminaFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(level), 1f);
            staminaFill.color = player.State.Exhausted ? UiKit.Brick : UiKit.Mint;
            staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, level < 0.999f ? 1f : 0f, Time.deltaTime * 4f);
        }
    }
}
