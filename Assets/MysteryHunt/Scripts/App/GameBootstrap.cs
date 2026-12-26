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
        [SerializeField] private string characterId = "cazador";
        [SerializeField] private string outfitId = "detective";

        private readonly TrainingGoals goals = new TrainingGoals();
        private PlayerAvatar player;
        private GameHud hud;
        private GameSounds sounds;
        private MapView map;
        private ExplorationGoals exploration;
        private ThirdPersonCamera rig;

        private void Start()
        {
            if (string.IsNullOrEmpty(mapId)) ShowPicker();
            else Begin(GameContent.LoadMap(mapId));
        }

        private void ShowPicker()
        {
            MapDefinition[] maps = new MapDefinition[availableMaps.Length];
            string[] names = new string[availableMaps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = GameContent.LoadMap(availableMaps[i]);
                names[i] = maps[i].nombre;
            }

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
                Destroy(backdrop);
                Begin(maps[index]);
            });
        }

        // Recargar la escena limpia todo el mapa anterior y vuelve a mostrar el selector.
        private static void ReturnToPicker()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void Begin(MapDefinition mapDefinition)
        {
            CharacterDefinition character = GameContent.LoadCharacter(characterId);
            map = MapView.Create(mapDefinition);

            SpawnDefinition spawn = mapDefinition.spawns[Random.Range(0, mapDefinition.spawns.Length)];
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
            if (mapDefinition.metas == "exploracion") StartExploration();
            hud.SetGoal(exploration != null ? exploration.Text() : goals.Text(), false);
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
            if (player != null && player.View.FootstepThisFrame) sounds.PlayStep(player.State.Running);
        }
    }
}
