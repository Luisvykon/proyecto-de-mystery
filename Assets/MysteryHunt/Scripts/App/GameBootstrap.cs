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
        [SerializeField] private string outfitId = "detective";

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

        private void Start()
        {
            if (pendingRound != null)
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
            string[] names = new string[availableMaps.Length + 1];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = GameContent.LoadMap(availableMaps[i]);
                names[i] = maps[i].metas == "exploracion" ? "Explorar: " + maps[i].nombre : maps[i].nombre;
            }
            names[maps.Length] = "Partida con bots";

            GameObject backdrop = new GameObject("CamaraMenu");
            Camera lens = backdrop.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = UiKit.Ink;
            lens.cullingMask = 0;

            MapPicker picker = null;
            bool started = false;
            picker = MapPicker.Create(names, delegate (int index)
            {
                if (started) return;
                started = true;
                picker.Close();
                if (index < maps.Length)
                {
                    Destroy(backdrop);
                    Begin(maps[index], null);
                }
                else ShowMatchSetup(backdrop);
            });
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
            RoundConfig config = new RoundConfig();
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
            map = MapView.Create(mapDefinition);

            int spawnIndex = Random.Range(0, mapDefinition.spawns.Length);
            SpawnDefinition spawn = mapDefinition.spawns[spawnIndex];
            hud = GameHud.Create();
            CharacterView body = CharacterView.Create("Cuerpo_Jugador", character, outfitId);
            player = PlayerAvatar.Create("Jugador", body, map, spawn, hud);

            int mannequins = mapDefinition.mannequins != null ? mapDefinition.mannequins.Length : 0;
            for (int i = 0; i < mannequins; i++)
                Mannequin.Create(character, mapDefinition.mannequins[i], 2f + i * 3f);

            rig = CreateCamera(mapDefinition);
            rig.Follow(player, spawn.yaw);

            QualityTuner quality = gameObject.AddComponent<QualityTuner>();
            quality.Apply(map.Moon);
            sounds = gameObject.AddComponent<GameSounds>();

            goals.CluesTotal = map.ClueCount;
            hud.Bind(player, rig, quality);
            hud.MapsRequested += ReturnToPicker;
            if (setup != null) StartRound(setup, character, spawnIndex);
            else if (mapDefinition.metas == "exploracion") StartExploration();
            if (round == null) hud.SetGoal(exploration != null ? exploration.Text() : goals.Text(), false);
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
            if (player.State.LandedThisTick) sounds.PlayLand();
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
            if (player != null && player.enabled && player.View.FootstepThisFrame) sounds.PlayStep(player.State.Running);
        }
    }
}
