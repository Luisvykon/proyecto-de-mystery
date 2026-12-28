using System;
using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Lleva una ronda sobre el mapa: une las reglas (Round) con los personajes y los bots.
    /// Corre después de los personajes en cada tick. En la Fase 4 esta parte vivirá en el servidor.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class RoundDirector : MonoBehaviour, IBotWorld
    {
        public const int LocalPlayer = 0;

        private const float ToolSeconds = 1.4f;
        private const float StunSeconds = 2.5f;

        private static readonly string[] BotNames = { "Ramona", "Nacho", "Inés", "Beto", "Olga", "Chuy", "Tere", "Paco", "Lola", "Memo", "Nora" };

        private readonly List<PlayerAvatar> avatars = new List<PlayerAvatar>();
        private readonly List<BotBrain> brains = new List<BotBrain>();
        private MapView map;
        private NavGraph nav;
        private DoorInteractable[] doors;
        private Interactable[] targets;
        private GameObject netOnFloor;

        public Round Round { get; private set; }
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
            int spawnCount = map.Definition.spawns.Length;
            for (int i = 1; i < playerCount; i++)
            {
                OutfitDefinition outfit = character.outfits[i % character.outfits.Length];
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

            for (int i = 0; i < avatars.Count; i++) Wire(i);
            Sync();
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
            }
        }

        private void FixedUpdate()
        {
            if (Round == null) return;
            Sync();
            Round.Tick(Time.fixedDeltaTime);

            // Un suceso puede provocar otro; la lista se recorre por índice y se vacía al final.
            for (int i = 0; i < Round.Events.Count; i++) Apply(Round.Events[i]);
            Round.Events.Clear();
        }

        private void Apply(RoundEvent e)
        {
            Vector3 at = new Vector3(e.X, e.Y, e.Z);
            foreach (BotBrain brain in brains)
            {
                if (brain != null) brain.Notify(e);
            }

            switch (e.Type)
            {
                case RoundEventType.Started:
                    foreach (PlayerAvatar avatar in avatars) avatar.Frozen = false;
                    break;
                case RoundEventType.Eliminated:
                    avatars[e.Actor].ShowTool(true, ToolSeconds);
                    avatars[e.Target].Remove();
                    RoundProps.Puff(at + Vector3.up, "D9583F");
                    RoundProps.ChalkMark(at);
                    break;
                case RoundEventType.Captured:
                    ThrowNet(e.Actor, at + Vector3.up);
                    avatars[e.Target].Frozen = true;
                    RoundProps.Cage(at);
                    break;
                case RoundEventType.WrongTarget:
                    ThrowNet(e.Actor, at + Vector3.up);
                    avatars[e.Target].Stun(StunSeconds);
                    Destroy(RoundProps.Cage(at), StunSeconds);
                    break;
                case RoundEventType.Missed:
                    if (Round.Players[e.Actor].HasNet)
                        ThrowNet(e.Actor, at + Vector3.up + Quaternion.Euler(0f, avatars[e.Actor].LookYaw, 0f) * Vector3.forward * 9f);
                    else avatars[e.Actor].ShowTool(true, ToolSeconds);
                    break;
                case RoundEventType.NetDropped: DropNet(at); break;
                case RoundEventType.NetPicked: if (netOnFloor != null) Destroy(netOnFloor); break;
                case RoundEventType.Ended:
                    foreach (PlayerAvatar avatar in avatars) avatar.Frozen = true;
                    break;
            }
            if (Happened != null) Happened(e);
        }

        private void ThrowNet(int actor, Vector3 to)
        {
            PlayerAvatar avatar = avatars[actor];
            avatar.ShowTool(false, ToolSeconds);
            Vector3 from = avatar.transform.position + Vector3.up * 1.2f;
            RaycastHit hit;
            if (Physics.Linecast(from, to, out hit, WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point;
            RoundProps.Flight(from, to);
        }

        private void DropNet(Vector3 floor)
        {
            netOnFloor = new GameObject("RedEnElPiso");
            netOnFloor.transform.position = floor + Vector3.up * 0.9f;
            RoundProps.NetLauncher(netOnFloor.transform, 1.3f);
            netOnFloor.AddComponent<SlowSpin>();
        }

        private static int WorldMask { get { return ~(1 << PlayerAvatar.CharacterLayer); } }

        // ---------- lo que preguntan los bots y las reglas ----------

        public bool CanSee(int from, int to)
        {
            Vector3 a = avatars[from].transform.position + Vector3.up * 1.35f;
            Vector3 b = avatars[to].transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(a, b, WorldMask, QueryTriggerInteraction.Ignore);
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
            int index = ZoneRules.Find(map.Definition.zones, x, y, z);
            return index < 0 ? "la mansión" : map.Definition.zones[index].nombre;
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
