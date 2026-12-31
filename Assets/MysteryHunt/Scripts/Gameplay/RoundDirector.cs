using System;
using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Lleva una ronda sobre el mapa: une las reglas (Round) con los personajes y los bots.
    /// Corre después de los personajes en cada tick. En línea, este trabajo lo hace el servidor (Servidor/src/partida.js).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class RoundDirector : MonoBehaviour, IBotWorld, IRoundHost
    {
        public const int LocalPlayer = 0;

        private static readonly string[] BotNames = { "Ramona", "Nacho", "Inés", "Beto", "Olga", "Chuy", "Tere", "Paco", "Lola", "Memo", "Nora" };

        private readonly List<PlayerAvatar> avatars = new List<PlayerAvatar>();
        private readonly List<BotBrain> brains = new List<BotBrain>();
        private MapView map;
        private NavGraph nav;
        private DoorInteractable[] doors;
        private Interactable[] targets;
        private RoundStage stage;
        private int shownPotions = -1;

        public Round Round { get; private set; }
        public int Local { get { return LocalPlayer; } }
        public string Status { get { return ""; } }
        public IList<PlayerAvatar> Avatars { get { return avatars; } }

        /// <summary>Avisa cada suceso ya aplicado, para sonidos y pantallas.</summary>
        public event Action<RoundEvent> Happened;
        /// <summary>El asesino sacó a un jugador de su escondite.</summary>
        public event Action<int> Discovered;

        public static RoundDirector Create(MapView map, PlayerAvatar local, int localSpawn, CharacterDefinition character, RoundConfig config, int localRole, int playerCount)
        {
            RoundDirector director = new GameObject("Ronda").AddComponent<RoundDirector>();
            director.Build(map, local, localSpawn, character, config, localRole, playerCount);
            return director;
        }

        private void Build(MapView mapView, PlayerAvatar local, int localSpawn, CharacterDefinition character, RoundConfig config, int localRole, int playerCount)
        {
            map = mapView;
            nav = new NavGraph(GameContent.LoadRoutes(map.Definition.id));
            Rng rng = new Rng((uint)Environment.TickCount);
            // Los jugadores se atraviesan entre sí: nadie puede bloquear una puerta con el cuerpo.
            Physics.IgnoreLayerCollision(PlayerAvatar.CharacterLayer, PlayerAvatar.CharacterLayer, true);

            Dictionary<string, Interactable> byId = new Dictionary<string, Interactable>();
            int clues = 0;
            foreach (Interactable item in map.Interactables)
            {
                byId[item.Definition.id] = item;
                if (item is InspectInteractable) clues++;
            }
            doors = new DoorInteractable[nav.Data.doors.Length];
            for (int i = 0; i < doors.Length; i++) doors[i] = (DoorInteractable)byId[nav.Data.doors[i]];
            targets = new Interactable[nav.Data.targets.Length];
            for (int i = 0; i < targets.Length; i++) targets[i] = byId[nav.Data.targets[i].id];

            string[] names = new string[playerCount];
            names[LocalPlayer] = "Tú";
            int firstName = rng.Index(BotNames.Length);
            for (int i = 1; i < playerCount; i++) names[i] = BotNames[(firstName + i) % BotNames.Length];
            Round = new Round(config, names, clues, localRole, rng);

            avatars.Add(local);
            brains.Add(null);
            int localOutfit = OutfitChoice.Index(character);
            int botOutfits = OutfitChoice.CountForBots(character);
            int spawnCount = map.Definition.spawns.Length;
            for (int i = 1; i < playerCount; i++)
            {
                OutfitDefinition outfit = character.outfits[(localOutfit + i) % botOutfits];
                CharacterView body = CharacterView.Create("Cuerpo_" + names[i], character, outfit.id);
                body.SetShadows(false);
                BotDriver driver = new BotDriver();
                SpawnDefinition spawn = map.Definition.spawns[(localSpawn + i) % spawnCount];
                PlayerAvatar bot = PlayerAvatar.Create(names[i], body, map, spawn, driver);
                BotBrain brain = new BotBrain(i, nav, Round, this, new Rng((uint)(rng.Next() * 1000000f) + 7u));
                driver.Bind(bot, brain);
                avatars.Add(bot);
                brains.Add(brain);
            }

            stage = new RoundStage(avatars);
            for (int i = 0; i < avatars.Count; i++) Wire(i);
            Sync();
            Round.PlacePotions(nav, new Rng((uint)(rng.Next() * 1000000f) + 7u));
        }

        private void Wire(int index)
        {
            PlayerAvatar avatar = avatars[index];
            avatar.Frozen = true;
            avatar.ClueTimeScale = Round.Config.ClueTimeScale;
            avatar.Killer = Round.Players[index].Role == Role.Killer;
            avatar.Used += delegate (Interactable item)
            {
                InspectInteractable inspect = item as InspectInteractable;
                if (inspect != null && !inspect.Done) Round.AddClue(index);
            };
            avatar.Acted += delegate (float lookYaw)
            {
                Sync();
                if (Round.Act(index, lookYaw, CanSee)) avatar.State.InteractLeft = 0.5f;
            };
            avatar.Drank += delegate { Round.Drink(index); };
            avatar.Searched += delegate (HideInteractable spot) { Search(index, spot); };
        }

        private void Search(int killer, HideInteractable spot)
        {
            if (!Round.TrySearch(killer)) return;
            avatars[killer].State.InteractLeft = 0.5f;
            for (int i = 0; i < avatars.Count; i++)
            {
                if (avatars[i].HideSpot != spot) continue;
                avatars[i].LeaveHiding();
                if (brains[i] != null) brains[i].ForcedOut(killer);
                RoundProps.Puff(avatars[i].transform.position + Vector3.up, "F2B33D");
                if (Discovered != null) Discovered(i);
            }
        }

        private void Sync()
        {
            for (int i = 0; i < avatars.Count; i++)
            {
                RoundPlayer p = Round.Players[i];
                Vector3 at = avatars[i].transform.position;
                p.X = at.x;
                p.Y = at.y;
                p.Z = at.z;
                p.Facing = avatars[i].State.FacingYaw;
                p.Hidden = avatars[i].Hiding.Hidden;
                avatars[i].State.Boost = Round.BoostOf(i);
            }
        }

        private void FixedUpdate()
        {
            if (Round == null) return;
            Sync();
            Round.Tick(Time.fixedDeltaTime);
            if (shownPotions != Round.PotionVersion)
            {
                shownPotions = Round.PotionVersion;
                stage.ShowPotions(Round.Potions);
            }

            // Un suceso puede provocar otro; la lista se recorre por índice y se vacía al final.
            for (int i = 0; i < Round.Events.Count; i++) Apply(Round.Events[i]);
            Round.Events.Clear();
        }

        private void Apply(RoundEvent e)
        {
            foreach (BotBrain brain in brains)
            {
                if (brain != null) brain.Notify(e);
            }

            stage.Apply(e);
            if (Happened != null) Happened(e);
        }

        // ---------- lo que preguntan los bots y las reglas ----------

        public bool CanSee(int from, int to)
        {
            return RoundStage.CanSee(avatars[from], avatars[to]);
        }

        public bool DoorIsOpen(int door)
        {
            return doors[door].IsOpen;
        }

        public bool TargetUsed(int target)
        {
            InspectInteractable inspect = targets[target] as InspectInteractable;
            return inspect != null ? inspect.Done : !targets[target].Available;
        }

        public int ZoneOf(int player)
        {
            Vector3 at = avatars[player].transform.position;
            return ZoneRules.Find(map.Definition.zones, at.x, at.y, at.z);
        }

        public string ZoneName(float x, float y, float z)
        {
            return map.ZoneName(x, y, z);
        }
    }

    /// <summary>Giro lento para que un objeto caído se note.</summary>
    public sealed class SlowSpin : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(0f, 70f * Time.deltaTime, 0f);
        }
    }
}
