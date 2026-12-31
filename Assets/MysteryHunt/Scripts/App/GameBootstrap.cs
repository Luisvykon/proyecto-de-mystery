using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using MysteryHunt.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MysteryHunt.App
{
    /// <summary>
    /// Único punto de arranque: une mapa, personaje, cámara, controles y sonidos.
    /// Las demás clases no se buscan entre sí, así que cada una se puede reemplazar por separado.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        // Vacío: se elige en pantalla. Con un nombre, la partida abre directo en ese mapa.
        [SerializeField] private string mapId = "";
        [SerializeField] private string[] availableMaps = { "patio", "mansion" };
        [SerializeField] private string roundMapId = "mansion";
        [SerializeField] private string characterId = "cazador";

        // Sobrevive a recargar la escena: así funciona Jugar otra vez.
        private static RoundSetup pendingRound;

        private readonly TrainingGoals goals = new TrainingGoals();
        private PlayerAvatar player;
        private GameHud hud;
        private GameSounds sounds;
        private MapView map;
        private ExplorationGoals exploration;
        private ThirdPersonCamera rig;
        private RoundSession round;
        private float airborne;
        private bool skipStep;

        private void Start()
        {
            if (OnlineLink.Current != null)
            {
                if (OnlineLink.Current.PendingStart != null) BeginOnline(OnlineLink.Current);
                else ShowOnline();
            }
            else if (pendingRound != null)
            {
                RoundSetup setup = pendingRound;
                pendingRound = null;
                Begin(GameContent.LoadMap(setup.MapId), setup);
            }
            else if (string.IsNullOrEmpty(mapId)) ShowPicker();
            else Begin(GameContent.LoadMap(mapId), null);
        }

        private void ShowPicker()
        {
            MapDefinition[] maps = new MapDefinition[availableMaps.Length];
            string[] names = new string[availableMaps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = GameContent.LoadMap(availableMaps[i]);
                names[i] = maps[i].metas == "exploracion" ? "Explorar: " + maps[i].nombre : maps[i].nombre;
            }

            CharacterDefinition character = GameContent.LoadCharacter(characterId);
            // Se conserva mientras no empiece una partida: ahí está quien escucha la música.
            GameObject backdrop = CreateBackdrop();
            MusicPlayer.Play(MusicPlayer.Menu);

            MainMenu menu = MainMenu.Create(character, names);
            menu.MapChosen += delegate (int index)
            {
                menu.Close();
                Destroy(backdrop);
                Begin(maps[index], null);
            };
            menu.BotsChosen += delegate
            {
                menu.Close();
                ShowMatchSetup(backdrop);
            };
            menu.OnlineChosen += delegate
            {
                menu.Close();
                Destroy(backdrop);
                ShowOnline();
            };
            menu.OutfitChosen += delegate
            {
                menu.Close();
                OutfitScreen.Create(character, false, delegate { ReturnToPicker(); });
            };
            menu.ShopChosen += delegate
            {
                menu.Close();
                OutfitScreen.Create(character, true, delegate { ReturnToPicker(); });
            };
            menu.ProfileChosen += delegate (int tab)
            {
                menu.Close();
                ProfileScreen.Create(tab, ReturnToPicker);
            };
        }

        private static GameObject CreateBackdrop()
        {
            GameObject backdrop = new GameObject("CamaraMenu");
            Camera lens = backdrop.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = UiKit.Ink;
            lens.cullingMask = 0;
            // La voz de la sala necesita quien escuche, aunque todavía no haya partida.
            backdrop.AddComponent<AudioListener>();
            return backdrop;
        }

        // ---------- en línea ----------

        private void ShowOnline()
        {
            CreateBackdrop();
            MusicPlayer.Play(MusicPlayer.Menu);
            OnlineScreen.Create(GameContent.LoadCharacter(characterId), ReturnToPicker, ReturnToPicker);
        }

        private void BeginOnline(OnlineLink link)
        {
            NetMessage start = link.TakeStart();
            CharacterDefinition character = GameContent.LoadCharacter(characterId);
            MapDefinition definition = GameContent.LoadMap(roundMapId);
            OnlineMatch match = null;
            string outfitId = OnlineMatch.OutfitOf(start, start.you, character);
            BuildScene(definition, character, OnlineMatch.SpawnOf(start, start.you), outfitId, OnlineMatch.GearOf(start, start.you), delegate (GameHud screen)
            {
                match = OnlineMatch.Create(link, screen);
                return match;
            });
            match.Begin(start, map, player, character);

            RoundPanel panel = RoundPanel.Create(hud);
            VoicePanel.Create(link, new Vector2(16f, 330f));
            round = RoundSession.Create(match, panel, hud, rig, sounds, map);
            round.ReplayText = "Volver a la sala";
            panel.ReplayRequested += ReturnToPicker;
            panel.MapsRequested += LeaveOnline;
            hud.MapsRequested += LeaveOnline;
            WireScene();

            match.ClueRead += delegate (Interactable item, bool fresh)
            {
                if (fresh) sounds.PlayClue();
                hud.ShowNote(map.ZoneName(player.transform.position.x, player.transform.position.y, player.transform.position.z), item.Definition.text);
            };
            match.SpotTaken += delegate { hud.ShowNote("Ocupado", "Ya hay alguien escondido ahí."); };
            match.ItemChanged += delegate (Interactable item)
            {
                if (Vector3.Distance(item.Center, rig.Target.transform.position) < 7f) sounds.PlayUse();
            };
            // Si el anfitrión empieza otra ronda mientras se ve el resultado, se entra directo.
            // Si la sala se cierra, la pantalla en línea explica por qué.
            System.Action check = null;
            check = delegate
            {
                bool over = match.Round.Phase == RoundPhase.Ended;
                // La ronda terminó mientras no había conexión.
                bool missedEnd = !over && link.Room != null && !link.Room.playing;
                if (link.Error == null && !missedEnd && !(over && link.PendingStart != null)) return;
                link.RoomChanged -= check;
                link.Ready = false;
                ReturnToPicker();
            };
            link.RoomChanged += check;
            match.Closed += delegate { link.RoomChanged -= check; };
            match.Happened += delegate (RoundEvent e) { if (e.Type == RoundEventType.Ended) link.Ready = false; };
        }

        private static void LeaveOnline()
        {
            if (OnlineLink.Current != null) OnlineLink.Current.Leave();
            ReturnToPicker();
        }

        private void ShowMatchSetup(GameObject backdrop)
        {
            MatchSetupScreen screen = null;
            bool started = false;
            screen = MatchSetupScreen.Create(delegate (int role, float minutes)
            {
                if (started) return;
                started = true;
                screen.Close();
                Destroy(backdrop);
                RoundSetup setup = new RoundSetup { MapId = roundMapId, LocalRole = role, Minutes = minutes };
                Begin(GameContent.LoadMap(setup.MapId), setup);
            }, ReturnToPicker);
        }

        private void StartRound(RoundSetup setup, CharacterDefinition character, int localSpawn)
        {
            RoundConfig config = RoundConfig.ForLevel(LevelChoice.Level);
            config.PlaySeconds = RoundConfig.ClampMinutes(setup.Minutes) * 60f;
            RoundDirector director = RoundDirector.Create(map, player, localSpawn, character, config, setup.LocalRole, setup.Players);
            RoundPanel panel = RoundPanel.Create(hud);
            panel.MapsRequested += ReturnToPicker;
            panel.ReplayRequested += delegate
            {
                pendingRound = setup;
                ReturnToPicker();
            };
            round = RoundSession.Create(director, panel, hud, rig, sounds, map);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPending()
        {
            pendingRound = null;
        }

        // Recargar la escena limpia todo el mapa anterior y vuelve a mostrar el selector.
        private static void ReturnToPicker()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Begin(MapDefinition mapDefinition, RoundSetup setup)
        {
            CharacterDefinition character = GameContent.LoadCharacter(characterId);
            int spawnIndex = Random.Range(0, mapDefinition.spawns.Length);
            BuildScene(mapDefinition, character, mapDefinition.spawns[spawnIndex], character.outfits[OutfitChoice.Index(character)].id, ProfileStore.Gear, delegate (GameHud screen) { return screen; });

            goals.CluesTotal = map.ClueCount;
            hud.MapsRequested += ReturnToPicker;
            if (setup != null) StartRound(setup, character, spawnIndex);
            else if (mapDefinition.metas == "exploracion") StartExploration();
            if (round == null) MusicPlayer.Play(exploration != null ? MusicPlayer.Round : MusicPlayer.Menu);
            if (round == null) hud.SetGoal(exploration != null ? exploration.Text() : goals.Text(), false);
            WireScene();
        }

        /// <summary>Mapa, personaje, cámara y pantalla. commands dice quién maneja al personaje a partir del HUD.</summary>
        private void BuildScene(MapDefinition mapDefinition, CharacterDefinition character, SpawnDefinition spawn, string outfitId, string gear, System.Func<GameHud, ICommandSource> commands)
        {
            map = MapView.Create(mapDefinition);
            hud = GameHud.Create();
            CharacterView body = CharacterView.Create("Cuerpo_Jugador", character, outfitId, gear);
            player = PlayerAvatar.Create("Jugador", body, map, spawn, commands(hud));

            int mannequins = mapDefinition.mannequins != null ? mapDefinition.mannequins.Length : 0;
            for (int i = 0; i < mannequins; i++)
                Mannequin.Create(character, mapDefinition.mannequins[i], 2f + i * 3f);

            rig = CreateCamera(mapDefinition);
            rig.Follow(player, spawn.yaw);

            QualityTuner quality = gameObject.AddComponent<QualityTuner>();
            quality.Apply(map.Moon);
            sounds = gameObject.AddComponent<GameSounds>();

            hud.Bind(player, rig, quality);
        }

        private void WireScene()
        {
            player.Ticked += OnPlayerTicked;
            player.Used += OnPlayerUsed;
            player.HidingChanged += OnHidingChanged;
        }

        private void StartExploration()
        {
            exploration = new ExplorationGoals();
            foreach (Interactable item in map.Interactables)
            {
                if (item is InspectInteractable) exploration.Register(item.Definition.zone);
            }
            hud.SetTitle(map.Definition.nombre);
        }

        private static ThirdPersonCamera CreateCamera(MapDefinition map)
        {
            GameObject go = new GameObject("Camara");
            go.tag = "MainCamera";
            Camera lens = go.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = GameContent.ToColor(map.sky);
            lens.fieldOfView = 58f;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 80f;
            go.AddComponent<AudioListener>();
            return go.AddComponent<ThirdPersonCamera>();
        }

        private void OnPlayerTicked(float dt)
        {
            if (player.State.JumpedThisTick) sounds.PlayJump();
            // Un escalón también cuenta como aterrizaje; solo suena si de verdad hubo salto o caída.
            if (player.State.LandedThisTick && airborne > 0.25f) sounds.PlayLand();
            airborne = player.State.Grounded ? 0f : airborne + dt;
            if (round != null) return;

            if (exploration != null)
            {
                TickExploration();
                return;
            }

            bool completed = goals.Tick(player.State, dt);
            if (completed) sounds.PlayGoal();
            hud.SetGoal(goals.Text(), completed);
        }

        private void TickExploration()
        {
            ZoneDefinition zone = map.FindZone(player.transform.position);
            if (zone != null && !zone.outside) exploration.Entered = true;

            string label = zone != null ? zone.nombre : "";
            int pending = zone != null ? exploration.PendingIn(zone.id) : 0;
            if (pending > 0) label += pending == 1 ? "\nQueda 1 rastro" : "\nQuedan " + pending + " rastros";
            hud.SetZone(label);

            bool completed = exploration.Tick();
            if (completed) sounds.PlayGoal();
            hud.SetGoal(exploration.Text(), completed);
        }

        private void OnHidingChanged(HideInteractable spot, bool hidden)
        {
            sounds.PlayHide();
            if (!hidden) return;
            hud.ShowNote("Escondido", spot.Definition.text + ". Desliza el dedo para vigilar. Toca Salir para volver.");
            if (exploration != null) exploration.HidOnce = true;
            // La vista arranca hacia afuera del escondite; el jugador puede girarla.
            rig.Orbit.Yaw = spot.Definition.yaw;
        }

        private void OnPlayerUsed(Interactable item)
        {
            InspectInteractable inspect = item as InspectInteractable;
            if (inspect != null)
            {
                if (!inspect.Done)
                {
                    if (exploration != null) exploration.Investigated(inspect.Definition.zone);
                    sounds.PlayClue();
                }
                ZoneDefinition zone = map.FindZone(player.transform.position);
                hud.ShowNote(zone != null ? zone.nombre : "Hallazgo", inspect.Definition.text);
                return;
            }

            if (item is ClueInteractable)
            {
                goals.CluesFound++;
                sounds.PlayClue();
                return;
            }

            DoorInteractable door = item as DoorInteractable;
            if (door != null && door.IsOpen) goals.DoorOpened = true;
            sounds.PlayUse();
        }

        private void LateUpdate()
        {
            if (player == null || !player.enabled || !player.View.FootstepThisFrame) return;
            // Suena uno de cada dos: las piernas dan más de cuatro pasos por segundo y todos juntos cansan.
            skipStep = !skipStep;
            if (!skipStep) sounds.PlayStep(player.State.Running);
        }
    }
}
