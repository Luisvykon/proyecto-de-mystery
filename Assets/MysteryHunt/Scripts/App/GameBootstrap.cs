using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using MysteryHunt.UI;
using UnityEngine;

namespace MysteryHunt.App
{
    /// <summary>
    /// Único punto de arranque: une mapa, personaje, cámara, controles y sonidos.
    /// Las demás clases no se buscan entre sí, así que cada una se puede reemplazar por separado.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private string mapId = "patio";
        [SerializeField] private string characterId = "cazador";
        [SerializeField] private string outfitId = "detective";

        private readonly TrainingGoals goals = new TrainingGoals();
        private PlayerAvatar player;
        private GameHud hud;
        private GameSounds sounds;

        private void Start()
        {
            MapDefinition mapDefinition = GameContent.LoadMap(mapId);
            CharacterDefinition character = GameContent.LoadCharacter(characterId);
            MapView map = MapView.Create(mapDefinition);

            SpawnDefinition spawn = mapDefinition.spawns[Random.Range(0, mapDefinition.spawns.Length)];
            hud = GameHud.Create();
            CharacterView body = CharacterView.Create("Cuerpo_Jugador", character, outfitId);
            player = PlayerAvatar.Create("Jugador", body, map, spawn, hud);

            for (int i = 0; i < mapDefinition.mannequins.Length; i++)
                Mannequin.Create(character, mapDefinition.mannequins[i], 2f + i * 3f);

            ThirdPersonCamera rig = CreateCamera(mapDefinition);
            rig.Follow(player, spawn.yaw);

            QualityTuner quality = gameObject.AddComponent<QualityTuner>();
            quality.Apply(map.Moon);
            sounds = gameObject.AddComponent<GameSounds>();

            goals.CluesTotal = map.ClueCount;
            hud.Bind(player, rig, quality);
            hud.SetGoal(goals.Text(), false);
            player.Ticked += OnPlayerTicked;
            player.Used += OnPlayerUsed;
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

            bool completed = goals.Tick(player.State, dt);
            if (completed) sounds.PlayGoal();
            hud.SetGoal(goals.Text(), completed);
        }

        private void OnPlayerUsed(Interactable item)
        {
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
