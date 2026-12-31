using System;
using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Partida en línea en este teléfono. El servidor decide todo; aquí se adelanta el movimiento propio para que
    /// responda al instante y se corrige con lo que dice el servidor. Los demás se dibujan entre dos posiciones reales.
    /// </summary>
    public sealed class OnlineMatch : MonoBehaviour, IRoundHost, ICommandSource
    {
        private const float TickSeconds = 0.02f;
        /// <summary>Ticks que cubre cada mensaje: unos 17 por segundo.</summary>
        private const int TicksPerMessage = 3;
        private const float RenderDelay = 0.13f;
        private const float TeleportDistance = 2f;
        private const int HistorySize = 128;

        private readonly List<PlayerAvatar> avatars = new List<PlayerAvatar>();
        private readonly NetClock clock = new NetClock();
        private readonly Vector3[] history = new Vector3[HistorySize];
        private readonly int[] historySequence = new int[HistorySize];
        private NetTrack[] tracks;
        private Interactable[] items;
        private OnlineLink link;
        private MapView map;
        private RoundStage stage;
        private ICommandSource input;
        private PlayerCommand held;
        private int sequence;
        private int subTick;

        public Round Round { get; private set; }
        public int Local { get; private set; }
        public IList<PlayerAvatar> Avatars { get { return avatars; } }
        public string Status { get { return link != null && link.Reconnecting ? "Reconectando..." : ""; } }

        public event Action<RoundEvent> Happened;
        public event Action<int> Discovered;
        /// <summary>Texto de un rastro y si es la primera vez que se investiga.</summary>
        public event Action<Interactable, bool> ClueRead;
        /// <summary>El escondite que se quiso usar ya tiene a alguien.</summary>
        public event Action SpotTaken;
        public event Action<Interactable> ItemChanged;
        public event Action Closed;

        /// <summary>Se crea antes que los personajes porque es la fuente de comandos del jugador local.</summary>
        public static OnlineMatch Create(OnlineLink link, ICommandSource input)
        {
            OnlineMatch match = new GameObject("PartidaEnLinea").AddComponent<OnlineMatch>();
            match.link = link;
            match.input = input;
            return match;
        }

        public static string OutfitOf(NetMessage start, int player, CharacterDefinition character)
        {
            int index = start.outfits != null && player < start.outfits.Length ? start.outfits[player] : player;
            return character.outfits[index % character.outfits.Length].id;
        }

        public static string GearOf(NetMessage start, int player)
        {
            return start.gear != null && player < start.gear.Length ? start.gear[player] : "";
        }

        public static SpawnDefinition SpawnOf(NetMessage start, int player)
        {
            int at = player * NetMessage.Stride;
            return new SpawnDefinition { pos = new[] { start.p[at], start.p[at + 1], start.p[at + 2] }, yaw = start.p[at + 3], outfit = "" };
        }

        public void Begin(NetMessage start, MapView mapView, PlayerAvatar local, CharacterDefinition character)
        {
            map = mapView;
            Local = start.you;
            items = new List<Interactable>(map.Interactables).ToArray();
            Physics.IgnoreLayerCollision(PlayerAvatar.CharacterLayer, PlayerAvatar.CharacterLayer, true);

            // Copia de la ronda para la pantalla. Los roles ajenos no se conocen hasta el final.
            Round = new Round(new RoundConfig(), start.names, start.cn, Role.None, new Rng(1));
            Round.CluesNeeded = start.cn;
            foreach (RoundPlayer player in Round.Players)
            {
                player.Role = Role.None;
                player.HasNet = false;
            }

            tracks = new NetTrack[start.names.Length];
            for (int i = 0; i < start.names.Length; i++)
            {
                tracks[i] = new NetTrack();
                PlayerAvatar avatar = local;
                if (i != Local)
                {
                    CharacterView body = CharacterView.Create("Cuerpo_" + i, character, OutfitOf(start, i, character), GearOf(start, i));
                    body.SetShadows(false);
                    avatar = PlayerAvatar.Create("Jugador_" + i, body, map, SpawnOf(start, i), null);
                    avatar.BecomePuppet();
                }
                avatar.Frozen = true;
                avatars.Add(avatar);
            }
            local.Online = true;
            local.Ticked += OnLocalTicked;
            stage = new RoundStage(avatars);
            Resync(start);
            link.Received += OnReceived;
        }

        // Al empezar y al volver de un corte: lo que ya había pasado se aplica sin efectos.
        private void Resync(NetMessage start)
        {
            sequence = Mathf.Max(sequence, start.sec);
            Round.Players[Local].Role = start.role;
            avatars[Local].Killer = start.role == Role.Killer;
            for (int i = 0; i < start.alives.Length; i++)
            {
                if (start.alives[i] || !Round.Players[i].Alive) continue;
                Round.Players[i].Alive = false;
                avatars[i].Remove();
            }
            Round.NetOnFloor = start.net != null && start.net.Length == 3;
            if (Round.NetOnFloor) stage.DropNet(new Vector3(start.net[0], start.net[1], start.net[2]));
        }

        // ---------- comandos ----------

        public PlayerCommand Next(int tick)
        {
            if (subTick == 0)
            {
                held = input.Next(tick);
                sequence++;
                link.SendCommand(sequence, TicksPerMessage, held);
                return held;
            }
            // Un toque vale por un solo tick, aquí y en el servidor.
            held.Jump = false;
            held.Interact = false;
            held.Celebrate = false;
            held.Act = false;
            held.Drink = false;
            return held;
        }

        private void OnLocalTicked(float dt)
        {
            subTick = (subTick + 1) % TicksPerMessage;
            if (subTick != 0) return;
            history[sequence % HistorySize] = avatars[Local].transform.position;
            historySequence[sequence % HistorySize] = sequence;
        }

        // ---------- mensajes ----------

        private void OnReceived(NetMessage m)
        {
            switch (m.t)
            {
                case "s": Snapshot(m); break;
                case "mundo": World(m); break;
                case "e": Event(m); break;
                case "inicio": if (Round.Phase != RoundPhase.Ended) Resync(m); break;
                case "leido":
                    if (m.fresh && Round.Players[Local].Role != Role.Killer) Round.Players[Local].Clues++;
                    if (ClueRead != null) ClueRead(items[m.item], m.fresh); break;
                case "ocupado": if (SpotTaken != null) SpotTaken(); break;
                case "descubierto": if (Discovered != null) Discovered(Local); break;
                case "fin": Finish(m); break;
            }
        }

        private void Snapshot(NetMessage m)
        {
            if (Round.Phase == RoundPhase.Ended) return;
            Round.Phase = m.ph;
            Round.TimeLeft = m.tl;
            Round.Elapsed = m.el;
            Round.CluesFound = m.cf;
            Round.CaseSolved = m.cs;

            float time = m.tick * TickSeconds;
            clock.Observe(Time.unscaledTime, time);
            for (int i = 0; i < avatars.Count; i++)
            {
                int at = i * NetMessage.Stride;
                int flags = (int)m.p[at + 6];
                RoundPlayer player = Round.Players[i];
                player.Hidden = (flags & NetMessage.FlagHidden) != 0;
                if (i != Local)
                {
                    player.Effect = (flags & NetMessage.FlagInvisible) != 0 ? Potion.Invisible : Potion.None;
                    player.EffectLeft = 1f;
                }
                avatars[i].Frozen = m.ph != RoundPhase.Playing;
                if (i == Local) continue;
                NetSample sample = new NetSample();
                sample.Time = time;
                sample.X = m.p[at];
                sample.Y = m.p[at + 1];
                sample.Z = m.p[at + 2];
                sample.Yaw = m.p[at + 3];
                sample.VelX = m.p[at + 4];
                sample.VelZ = m.p[at + 5];
                sample.Flags = flags;
                tracks[i].Add(sample);
            }
            ApplySelf(m);
        }

        private void ApplySelf(NetMessage m)
        {
            RoundPlayer me = Round.Players[Local];
            me.Role = m.role;
            me.HasNet = m.hasNet;
            me.LostNet = m.lost;
            me.Cooldown = m.me[5];
            me.SearchCooldown = m.me[6];
            PlayerAvatar avatar = avatars[Local];
            avatar.Killer = m.role == Role.Killer;
            if (m.me.Length > 10)
            {
                me.Potion = (int)m.me[8];
                me.Effect = (int)m.me[9];
                me.EffectLeft = m.me[10];
                avatar.State.Boost = Round.BoostOf(Local);
            }
            if (!me.Alive || !avatar.enabled) return;

            if (m.me[7] > 0f) avatar.Stun(m.me[7]);
            avatar.ShowInvestigation(m.me[3], m.me[4]);
            if (m.hide >= 0)
            {
                if (!avatar.Hiding.Hidden) ForgetHistory();
                avatar.HideIn((HideInteractable)items[m.hide]);
                return;
            }
            if (avatar.Hiding.Hidden)
            {
                avatar.LeaveHiding();
                ForgetHistory();
                return;
            }
            Reconcile(avatar, m.ack, new Vector3(m.me[0], m.me[1], m.me[2]));
        }

        // Entrar o salir de un escondite mueve de golpe: lo anterior ya no sirve para comparar.
        private void ForgetHistory()
        {
            Array.Clear(historySequence, 0, historySequence.Length);
        }

        /// <summary>Compara dónde dijo el servidor que quedó un comando con dónde se había adelantado este teléfono.</summary>
        private void Reconcile(PlayerAvatar avatar, int ack, Vector3 server)
        {
            int slot = ack % HistorySize;
            if (ack <= 0 || historySequence[slot] != ack) return;
            Vector3 error = server - history[slot];
            float size = error.magnitude;
            if (size < 0.04f) return;
            Vector3 shift = size > TeleportDistance ? error : error * 0.25f;
            avatar.Shift(shift, size > TeleportDistance);
            for (int i = 0; i < HistorySize; i++)
            {
                if (historySequence[i] >= ack) history[i] += shift;
            }
        }

        private void ShowPotions(float[] pots)
        {
            if (pots == null) return;
            Round.Potions.Clear();
            for (int i = 0; i + 3 < pots.Length; i += 4)
                Round.Potions.Add(new PotionSpot { Kind = (int)pots[i], X = pots[i + 1], Y = pots[i + 2], Z = pots[i + 3] });
            stage.ShowPotions(Round.Potions);
        }

        private void World(NetMessage m)
        {
            ShowPotions(m.pots);
            HashSet<int> on = new HashSet<int>(m.doors);
            on.UnionWith(m.lamps);
            on.UnionWith(m.done);
            for (int i = 0; i < items.Length; i++)
            {
                bool changed = false;
                DoorInteractable door = items[i] as DoorInteractable;
                LampInteractable lamp = items[i] as LampInteractable;
                InspectInteractable inspect = items[i] as InspectInteractable;
                if (door != null) changed = door.SetOpen(on.Contains(i));
                else if (lamp != null) changed = lamp.SetOn(on.Contains(i));
                else if (inspect != null && !inspect.Done && on.Contains(i)) inspect.MarkDone();
                if (changed && ItemChanged != null) ItemChanged(items[i]);
            }
        }

        private void Event(NetMessage m)
        {
            RoundEvent e = new RoundEvent();
            e.Type = m.type;
            e.Actor = m.actor;
            e.Target = m.target;
            e.X = m.x;
            e.Y = m.y;
            e.Z = m.z;
            e.Yaw = m.yaw;
            e.Net = m.usedNet;
            e.Kind = m.kind;

            switch (e.Type)
            {
                case RoundEventType.Eliminated:
                    if (!Round.Players[e.Target].Alive) return;
                    Round.Players[e.Target].Alive = false;
                    break;
                case RoundEventType.Captured: Round.Players[e.Target].Alive = false; break;
                case RoundEventType.NetDropped: Round.NetOnFloor = true; break;
                case RoundEventType.NetPicked: Round.NetOnFloor = false; break;
            }
            Raise(e);
        }

        private void Raise(RoundEvent e)
        {
            stage.Apply(e);
            if (Happened != null) Happened(e);
        }

        private void Finish(NetMessage m)
        {
            Round.Phase = RoundPhase.Ended;
            Round.Winner = m.winner;
            Round.Reason = m.text;
            Round.CluesFound = m.cf;
            for (int i = 0; i < Round.Players.Count; i++)
            {
                Round.Players[i].Role = m.roles[i];
                Round.Players[i].Alive = m.alives[i];
            }
            Raise(new RoundEvent { Type = RoundEventType.Ended, Actor = -1, Target = -1 });
        }

        // ---------- los demás ----------

        private void Update()
        {
            if (Round == null || Round.Phase == RoundPhase.Ended) return;
            float time = clock.ServerTime(Time.unscaledTime) - RenderDelay;
            for (int i = 0; i < avatars.Count; i++)
            {
                NetSample sample;
                if (i == Local || !Round.Players[i].Alive || !tracks[i].Read(time, out sample)) continue;
                avatars[i].Follow(sample);
            }
        }

        public bool CanSee(int from, int to)
        {
            return RoundStage.CanSee(avatars[from], avatars[to]);
        }

        public string ZoneName(float x, float y, float z)
        {
            return map.ZoneName(x, y, z);
        }

        private void OnDestroy()
        {
            if (link != null) link.Received -= OnReceived;
            if (Closed != null) Closed();
        }
    }
}
