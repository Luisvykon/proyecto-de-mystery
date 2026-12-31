using System;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MysteryHunt.UI
{
    /// <summary>Controles e información en pantalla durante la partida. También es la fuente de comandos del jugador local.</summary>
    public sealed class GameHud : MonoBehaviour, ICommandSource
    {
        private VirtualStick stick;
        private LookPad look;
        private TouchButton runButton;
        private TouchButton useButton;
        private TouchButton jumpButton;
        private TouchButton celebrateButton;
        private TouchButton actButton;
        private TouchButton potionButton;
        private int potion;
        private GameObject effectPanel;
        private RectTransform effectFill;
        private Image effectColor;
        private Text effectText;
        private Text goalTitle;
        private Text zoneText;
        private CanvasGroup shade;
        private GameObject progressPanel;
        private RectTransform progressFill;
        private GameObject notePanel;
        private Text noteTitle;
        private Text noteText;
        private float noteLeft;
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
        private bool actQueued;
        private bool drinkQueued;
        private bool canCelebrate = true;
        private bool actVisible;
        private bool actReady;
        private bool spectating;
        private float goalPulse;
        private int shownFps = -1;

        /// <summary>El jugador pidió volver a la pantalla de mapas.</summary>
        public event Action MapsRequested;

        /// <summary>Área sin muescas ni bordes redondeados, para que otras pantallas agreguen lo suyo.</summary>
        public RectTransform SafeArea { get; private set; }

        public static GameHud Create()
        {
            Transform canvas = UiScreen.CreateCanvas("Interfaz");
            GameHud hud = canvas.gameObject.AddComponent<GameHud>();
            hud.look = LookPad.Create(canvas);
            hud.shade = hud.BuildShade(canvas);
            RectTransform safe = UiScreen.CreateSafeArea(canvas);
            hud.SafeArea = safe;
            hud.stick = VirtualStick.Create(safe);
            hud.BuildButtons(safe);
            hud.BuildGoal(safe);
            hud.BuildStamina(safe);
            hud.BuildEffect(safe);
            hud.BuildFps(safe);
            hud.BuildZone(safe);
            hud.BuildInvestigation(safe);
            hud.BuildNote(safe);
            hud.BuildMapsButton(safe);
            return hud;
        }

        private void BuildButtons(Transform parent)
        {
            Color dark = UiKit.WithAlpha(UiKit.Ink, 0.8f);
            TouchButton jump = TouchButton.Create("Saltar", parent, new Vector2(-38f, 58f), 156f, 28, dark, UiKit.Cream);
            jumpButton = jump;
            jump.Pressed += delegate { jumpQueued = true; };

            runButton = TouchButton.Create("Correr", parent, new Vector2(-214f, 44f), 124f, 24, dark, UiKit.Cream);
            runButton.Pressed += delegate
            {
                runActive = !runActive;
                runButton.SetActiveState(runActive);
            };

            useButton = TouchButton.Create("Usar", parent, new Vector2(-168f, 196f), 134f, 22, UiKit.Mint, UiKit.Ink);
            useButton.Pressed += delegate { useQueued = true; };
            useButton.SetVisible(false);

            TouchButton celebrate = TouchButton.Create("Celebrar", parent, new Vector2(-24f, 238f), 124f, 21, dark, UiKit.Cream);
            celebrateButton = celebrate;
            celebrate.Pressed += delegate { celebrateQueued = true; };

            actButton = TouchButton.Create("Accion", parent, new Vector2(-20f, 234f), 138f, 23, UiKit.Brick, UiKit.Cream);
            actButton.Pressed += delegate { if (actReady) actQueued = true; };
            actButton.SetVisible(false);

            potionButton = TouchButton.Create("Tomar", parent, new Vector2(-316f, 184f), 122f, 20, UiKit.Mustard, UiKit.Ink);
            potionButton.Pressed += delegate { drinkQueued = true; };
            potionButton.SetVisible(false);
        }

        // Poción en efecto: cuál es y cuánto le queda.
        private void BuildEffect(Transform parent)
        {
            Image back = UiKit.CreateImage("Efecto", parent, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.85f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(300f, 62f));
            effectPanel = back.gameObject;
            effectText = UiKit.CreateText("Texto", back.transform, 24, UiKit.Cream, TextAnchor.UpperCenter);
            UiKit.Stretch(effectText.rectTransform);
            effectText.rectTransform.offsetMax = new Vector2(0f, -7f);
            Image track = UiKit.CreateImage("Barra", back.transform, null, UiKit.WithAlpha(UiKit.Cream, 0.2f));
            UiKit.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(256f, 10f));
            effectColor = UiKit.CreateImage("Nivel", track.transform, null, UiKit.Mint);
            effectFill = effectColor.rectTransform;
            UiKit.Stretch(effectFill);
            effectPanel.SetActive(false);
        }

        private static Color PotionColor(int kind)
        {
            Color color;
            ColorUtility.TryParseHtmlString("#" + RoundProps.PotionColor(kind), out color);
            return color;
        }

        /// <summary>Poción guardada; con Potion.None desaparece el botón.</summary>
        public void SetPotion(int kind)
        {
            potion = kind;
            if (kind == Potion.None) return;
            potionButton.SetText("Tomar\n" + Potion.Name(kind));
            potionButton.SetFace(PotionColor(kind));
        }

        public void SetEffect(int kind, float left)
        {
            bool show = kind != Potion.None && left > 0f && !spectating;
            if (effectPanel.activeSelf != show) effectPanel.SetActive(show);
            if (!show) return;
            string text = Potion.Name(kind) + " · " + Mathf.CeilToInt(left) + " s";
            if (effectText.text != text) effectText.text = text;
            effectColor.color = PotionColor(kind);
            effectFill.anchorMax = new Vector2(Mathf.Clamp01(left / Potion.Seconds), 1f);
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
            goalTitle = title;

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

        // Oscurece los bordes de la pantalla mientras el jugador está escondido.
        private CanvasGroup BuildShade(Transform parent)
        {
            RectTransform root = UiKit.Rect("SombraEscondite", parent);
            UiKit.Stretch(root);
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            Color dark = UiKit.WithAlpha(Color.black, 0.72f);
            Image left = UiKit.CreateImage("Izquierda", root, null, dark);
            left.rectTransform.anchorMin = Vector2.zero;
            left.rectTransform.anchorMax = new Vector2(0.2f, 1f);
            Image right = UiKit.CreateImage("Derecha", root, null, dark);
            right.rectTransform.anchorMin = new Vector2(0.8f, 0f);
            right.rectTransform.anchorMax = Vector2.one;
            left.rectTransform.sizeDelta = Vector2.zero;
            right.rectTransform.sizeDelta = Vector2.zero;
            left.rectTransform.anchoredPosition = Vector2.zero;
            right.rectTransform.anchoredPosition = Vector2.zero;
            return group;
        }

        private void BuildZone(Transform parent)
        {
            zoneText = UiKit.CreateText("Zona", parent, 26, UiKit.Cream, TextAnchor.UpperCenter);
            UiKit.Place(zoneText.rectTransform, new Vector2(0.5f, 1f), new Vector2(70f, -34f), new Vector2(400f, 40f));
        }

        private void BuildInvestigation(Transform parent)
        {
            Image back = UiKit.CreateImage("Investigando", parent, UiKit.Panel, UiKit.WithAlpha(UiKit.Ink, 0.88f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(360f, 84f));
            progressPanel = back.gameObject;

            Text label = UiKit.CreateText("Texto", back.transform, 24, UiKit.Cream, TextAnchor.UpperCenter);
            UiKit.Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(0f, -10f);
            label.text = "Investigando. No te muevas";

            Image track = UiKit.CreateImage("Barra", back.transform, null, UiKit.WithAlpha(UiKit.Cream, 0.2f));
            UiKit.Place(track.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(312f, 14f));
            progressFill = UiKit.CreateImage("Nivel", track.transform, null, UiKit.Mint).rectTransform;
            UiKit.Stretch(progressFill);
            progressPanel.SetActive(false);
        }

        private void BuildNote(Transform parent)
        {
            Image back = UiKit.CreateImage("Nota", parent, UiKit.Panel, UiKit.WithAlpha(UiKit.Cream, 0.96f));
            UiKit.Place(back.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(640f, 170f));
            notePanel = back.gameObject;

            noteTitle = UiKit.CreateText("Titulo", back.transform, 24, UiKit.Brick, TextAnchor.UpperLeft);
            UiKit.Stretch(noteTitle.rectTransform);
            noteTitle.rectTransform.offsetMin = new Vector2(28f, 12f);
            noteTitle.rectTransform.offsetMax = new Vector2(-28f, -16f);

            noteText = UiKit.CreateText("Texto", back.transform, 26, UiKit.Ink, TextAnchor.UpperLeft);
            UiKit.Stretch(noteText.rectTransform);
            noteText.rectTransform.offsetMin = new Vector2(28f, 10f);
            noteText.rectTransform.offsetMax = new Vector2(-28f, -52f);
            notePanel.SetActive(false);
        }

        private void BuildMapsButton(Transform parent)
        {
            PanelButton maps = PanelButton.Create("Mapas", parent, 24, UiKit.WithAlpha(UiKit.Ink, 0.85f), UiKit.Cream);
            UiKit.Place(maps.Rect, Vector2.one, new Vector2(-28f, -62f), new Vector2(140f, 60f));
            maps.Clicked += delegate { if (MapsRequested != null) MapsRequested(); };
        }

        /// <summary>Botón de la acción del rol. Ocupa el lugar de Celebrar; con texto vacío regresa Celebrar.</summary>
        public void SetAction(string text, bool ready)
        {
            actVisible = !string.IsNullOrEmpty(text);
            canCelebrate = !actVisible;
            actReady = ready;
            if (actVisible) actButton.SetText(text);
            actButton.SetDimmed(!ready);
        }

        /// <summary>Quita los controles del personaje y deja solo girar la cámara.</summary>
        public void SetSpectating()
        {
            spectating = true;
            stick.gameObject.SetActive(false);
            staminaGroup.gameObject.SetActive(false);
            progressPanel.SetActive(false);
            shade.alpha = 0f;
            jumpButton.SetVisible(false);
            runButton.SetVisible(false);
            celebrateButton.SetVisible(false);
            useButton.SetVisible(false);
            actButton.SetVisible(false);
            potionButton.SetVisible(false);
            effectPanel.SetActive(false);
        }

        /// <summary>Baja el nombre de la zona para dejar lugar al cronómetro.</summary>
        public void MakeRoomForTimer()
        {
            zoneText.rectTransform.anchoredPosition = new Vector2(70f, -84f);
        }

        public void SetTitle(string text)
        {
            goalTitle.text = text;
        }

        public void SetZone(string text)
        {
            if (zoneText.text != text) zoneText.text = text;
        }

        /// <summary>Muestra lo descubierto el tiempo suficiente para leerlo.</summary>
        public void ShowNote(string title, string text)
        {
            noteTitle.text = title;
            noteText.text = text;
            noteLeft = 3f + text.Length * 0.06f;
            notePanel.SetActive(true);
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
            command.Act = actQueued;
            command.Drink = drinkQueued;

            // Un toque vale por un solo tick, aunque el teléfono dibuje más lento que la física.
            jumpQueued = false;
            useQueued = false;
            celebrateQueued = false;
            actQueued = false;
            drinkQueued = false;
            return command;
        }

        private void Update()
        {
            if (KeyboardInput.Jump) jumpQueued = true;
            if (KeyboardInput.Interact) useQueued = true;
            if (KeyboardInput.Celebrate) celebrateQueued = true;
            if (KeyboardInput.Act && actReady) actQueued = true;
            if (KeyboardInput.Drink) drinkQueued = true;
            if (player == null) return;

            Vector2 turn = look.Consume();
            view.Orbit.Look(turn.x, turn.y);

            if (!spectating)
            {
                Interactable reachable = player.Reachable;
                useButton.SetVisible(reachable != null && !player.Frozen);
                if (reachable != null) useButton.SetText(player.ReachablePrompt);
                UpdateStamina();
                UpdateMystery();
            }
            UpdateNote();

            goalPulse = Mathf.MoveTowards(goalPulse, 0f, Time.deltaTime * 4f);
            goalPanel.localScale = Vector3.one * (1f + goalPulse * 0.06f);

            int fps = Mathf.RoundToInt(quality.Fps);
            if (fps != shownFps)
            {
                shownFps = fps;
                fpsText.text = fps + " FPS";
            }
        }

        private void UpdateMystery()
        {
            bool hidden = player.Hiding.Hidden;
            shade.alpha = Mathf.MoveTowards(shade.alpha, hidden ? 1f : 0f, Time.deltaTime * 4f);
            jumpButton.SetVisible(!hidden);
            runButton.SetVisible(!hidden);
            celebrateButton.SetVisible(!hidden && canCelebrate);
            actButton.SetVisible(!hidden && actVisible);
            potionButton.SetVisible(!hidden && potion != Potion.None && !player.Frozen);

            bool busy = player.Investigation.Active && player.Investigation.Needed > 0f;
            if (progressPanel.activeSelf != busy) progressPanel.SetActive(busy);
            if (busy) progressFill.anchorMax = new Vector2(player.Investigation.Fraction, 1f);
        }

        private void UpdateNote()
        {
            if (!notePanel.activeSelf) return;
            noteLeft -= Time.deltaTime;
            if (noteLeft <= 0f) notePanel.SetActive(false);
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
