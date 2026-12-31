using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using MysteryHunt.UI;
using System.Collections.Generic;
using UnityEngine;

namespace MysteryHunt.App
{
    /// <summary>Lo que se eligió para una partida con bots.</summary>
    public sealed class RoundSetup
    {
        public string MapId;
        public int LocalRole;
        public float Minutes;
        public int Players = 8;
    }

    /// <summary>Une una ronda con la pantalla del jugador local: avisos, sonidos, espectador y resultado.</summary>
    public sealed class RoundSession : MonoBehaviour
    {
        private const float HearingRange = 11f;
        private const float FinalSeconds = 45f;

        /// <summary>Botón principal al terminar.</summary>
        public string ReplayText = "Jugar otra vez";

        private IRoundHost director;
        private RoundPanel panel;
        private GameHud hud;
        private ThirdPersonCamera rig;
        private GameSounds sounds;
        private MapView map;
        private bool spectating;
        private int watched;
        private float spectateDelay;
        private bool skipStep;
        private readonly MatchResult result = new MatchResult();
        private readonly HashSet<int> explained = new HashSet<int>();

        private Round Round { get { return director.Round; } }
        private RoundPlayer Local { get { return Round.Players[director.Local]; } }

        public static RoundSession Create(IRoundHost director, RoundPanel panel, GameHud hud, ThirdPersonCamera rig, GameSounds sounds, MapView map)
        {
            RoundSession session = new GameObject("Sesion").AddComponent<RoundSession>();
            session.director = director;
            session.panel = panel;
            session.hud = hud;
            session.rig = rig;
            session.sounds = sounds;
            session.map = map;
            director.Happened += session.OnHappened;
            director.Discovered += session.OnDiscovered;
            panel.SpectateRequested += session.Spectate;
            NameTags.Create(hud, director, rig);
            panel.ShowRole(session.Local.Role);
            return session;
        }

        private void Update()
        {
            panel.SetTime(Round.TimeLeft, Round.AliveCount());
            ShowInvisible();
            if (Round.Phase == RoundPhase.Ended)
            {
                MusicPlayer.Play(MusicPlayer.Menu);
                return;
            }
            // En línea se juega sin música para que la voz se entienda; con bots queda muy baja.
            if (OnlineLink.Current != null) MusicPlayer.Play(MusicPlayer.Silence);
            else MusicPlayer.Play(Round.Phase == RoundPhase.Playing && Round.TimeLeft <= FinalSeconds ? MusicPlayer.Final : MusicPlayer.Round);
            if (Round.Phase == RoundPhase.Playing) panel.HideRole();

            Vector3 at = rig.Target.transform.position;
            ZoneDefinition zone = map.FindZone(at);
            hud.SetZone(zone != null ? zone.nombre : "");
            hud.SetTitle(spectating ? "Espectador" : Role.Name(Local.Role));
            hud.SetGoal(GoalText(), false);

            if (Local.Alive)
            {
                RefreshAction();
                hud.SetPotion(Local.Potion);
                hud.SetEffect(Local.Effect, Local.EffectLeft);
                return;
            }
            if (!spectating)
            {
                spectateDelay -= Time.deltaTime;
                if (spectateDelay <= 0f) BeginSpectating();
            }
            else if (!Round.Players[watched].Alive) Spectate(1);
        }

        // Los demás no lo ven; él mismo y los espectadores lo ven como fantasma.
        private void ShowInvisible()
        {
            for (int i = 0; i < director.Avatars.Count; i++)
            {
                bool invisible = Round.Phase == RoundPhase.Playing && Round.Players[i].Alive && Round.Players[i].Invisible;
                bool mayLook = i == director.Local || !Local.Alive;
                director.Avatars[i].View.SetVanished(invisible && !mayLook);
                director.Avatars[i].View.SetGhost(invisible && mayLook);
            }
        }

        private static string Explain(int kind)
        {
            if (kind == Potion.Speed) return "Corres más rápido y no te cansas por 30 segundos.";
            if (kind == Potion.Invisible) return "Nadie te ve por 30 segundos. Si atacas o lanzas la red, se acaba.";
            if (kind == Potion.Shield) return "Detiene un golpe o una red durante 30 segundos.";
            return "Ves dónde están los demás a través de las paredes por 30 segundos.";
        }

        private string GoalText()
        {
            if (director.Status.Length > 0) return director.Status;
            string clues = Round.CaseSolved ? "Expediente listo" : "Rastros: " + Round.CluesFound + " de " + Round.CluesNeeded;
            if (!Local.Alive || spectating) return clues;
            if (Local.Role == Role.Killer) return "Elimina a todos. " + clues;
            if (Local.Role == Role.Sheriff) return "Atrapa al asesino. " + clues;
            return Round.NetOnFloor && !Local.LostNet ? "Hay una red en el piso. Tómala" : clues;
        }

        private void RefreshAction()
        {
            bool killer = Local.Role == Role.Killer;
            if (Round.Phase != RoundPhase.Playing || (!killer && !Local.HasNet))
            {
                hud.SetAction("", false);
                panel.SetCrosshair(false);
                return;
            }
            bool ready = killer ? Round.CanAttack(director.Local) : Round.CanThrowNet(director.Local);
            float wait = Local.Cooldown;
            if (killer) wait = Mathf.Max(wait, Round.Config.GraceSeconds - Round.Elapsed);
            string text = killer ? "Atacar" : "Lanzar red";
            hud.SetAction(ready || Local.Hidden ? text : Mathf.CeilToInt(wait) + " s", ready);
            panel.SetCrosshair(!killer && !Local.Hidden);
        }

        // ---------- sucesos ----------

        private float Nearness(RoundEvent e)
        {
            float distance = Vector3.Distance(rig.Target.transform.position, new Vector3(e.X, e.Y, e.Z));
            return Mathf.Clamp01(1.15f - distance / 18f);
        }

        private void OnHappened(RoundEvent e)
        {
            string place = director.ZoneName(e.X, e.Y, e.Z);
            if (e.Actor == director.Local) Count(e.Type);
            switch (e.Type)
            {
                case RoundEventType.Started:
                    panel.HideRole();
                    sounds.PlayAlarm();
                    break;
                case RoundEventType.Eliminated:
                    sounds.PlayStrike(Mathf.Max(0.12f, Nearness(e)));
                    if (e.Target == director.Local)
                    {
                        spectateDelay = 1.2f;
                        hud.SetSpectating();
                        panel.SetCrosshair(false);
                        hud.ShowNote("Te eliminaron", (e.Actor >= 0 ? "Fue " + Round.Players[e.Actor].Name + ". " : "") + "Tu equipo todavía puede ganar: síguelo como espectador.");
                    }
                    else if (e.Actor != director.Local) hud.ShowNote("Alguien cayó", "Quedan " + Round.AliveCount() + " en pie. Busca la marca de gis.");
                    break;
                case RoundEventType.Missed:
                    if (e.Net) sounds.PlayNet(Nearness(e));
                    else sounds.PlayStrike(Nearness(e) * 0.5f);
                    break;
                case RoundEventType.Captured: sounds.PlayNet(1f); break;
                case RoundEventType.WrongTarget:
                    sounds.PlayNet(Nearness(e));
                    if (e.Actor == director.Local) hud.ShowNote("Era inocente", "Atrapaste a " + Round.Players[e.Target].Name + ". Perdiste la placa y no puedes volver a tomar la red.");
                    else if (e.Target == director.Local) hud.ShowNote("Te confundieron", "La red te soltará en un momento.");
                    break;
                case RoundEventType.NetDropped:
                    hud.ShowNote("La red quedó en el piso", "Está en: " + place + ". Quien la tome será el nuevo sheriff.");
                    break;
                case RoundEventType.NetPicked:
                    if (e.Actor == director.Local) hud.ShowNote("Ahora eres el sheriff", "Tienes la red. Apunta con la mira y toca Lanzar red.");
                    else hud.ShowNote("Hay un nuevo sheriff", "Alguien recogió la red.");
                    break;
                case RoundEventType.CaseSolved: sounds.PlayGoal(); break;
                case RoundEventType.PotionPicked:
                    if (e.Actor != director.Local) break;
                    sounds.PlayClue();
                    // La explicación sale una vez por tipo; después basta con el botón.
                    if (explained.Add(e.Kind)) hud.ShowNote("Poción: " + Potion.Name(e.Kind), Explain(e.Kind) + " Guárdala y toca Tomar cuando la necesites.");
                    break;
                case RoundEventType.PotionDrunk: sounds.PlayPotion(e.Actor == director.Local ? 1f : Nearness(e) * 0.6f); break;
                case RoundEventType.PotionEnded: if (e.Actor == director.Local) sounds.PlayUse(); break;
                case RoundEventType.ShieldBroke:
                    sounds.PlayStrike(Nearness(e));
                    if (e.Target == director.Local) hud.ShowNote("Tu escudo te salvó", e.Net ? "Detuvo una red. Ya se gastó." : (e.Actor >= 0 ? Round.Players[e.Actor].Name + " te atacó. " : "") + "Ya se gastó. ¡Corre!");
                    else if (e.Actor == director.Local) hud.ShowNote("Tenía escudo", "Esta vez no le pasó nada.");
                    break;
                case RoundEventType.Hint:
                    sounds.PlayAlarm();
                    hud.ShowNote("Expediente completo", Local.Role == Role.Killer && Local.Alive
                        ? "Todos saben que estás en: " + place + ". Muévete."
                        : "Los rastros señalan que el asesino está en: " + place + ".");
                    break;
                case RoundEventType.Ended:
                    bool killerSide = Local.Role == Role.Killer;
                    bool won = killerSide == (Round.Winner == Role.Killer);
                    hud.SetSpectating();
                    sounds.PlayResult(won);
                    panel.ShowResult(Round, director.Local, won, ReplayText, ProfileStore.Finish(Summary(won)));
                    break;
            }
        }

        private void Count(int type)
        {
            if (type == RoundEventType.Eliminated) result.Eliminated++;
            else if (type == RoundEventType.Captured) result.Captured++;
            else if (type == RoundEventType.PotionDrunk) result.Potions++;
        }

        private MatchResult Summary(bool won)
        {
            result.Won = won;
            result.Killer = Local.Role == Role.Killer;
            result.Survived = Local.Alive && !result.Killer;
            result.Clues = Local.Clues;
            result.Online = OnlineLink.Current != null;
            return result;
        }

        private void OnDiscovered(int player)
        {
            if (player != director.Local) return;
            sounds.PlayAlarm();
            hud.ShowNote("Te descubrieron", "El asesino te sacó del escondite. ¡Corre!");
        }

        // ---------- espectador ----------

        private void BeginSpectating()
        {
            spectating = true;
            hud.SetSpectating();
            watched = director.Local;
            Spectate(1);
        }

        private void Spectate(int direction)
        {
            int count = Round.Players.Count;
            for (int i = 1; i <= count; i++)
            {
                int next = ((watched + direction * i) % count + count) % count;
                if (!Round.Players[next].Alive) continue;
                watched = next;
                rig.Follow(director.Avatars[next], director.Avatars[next].State.FacingYaw);
                panel.ShowSpectator(Round.Players[next].Name);
                return;
            }
        }

        private void LateUpdate()
        {
            if (Round.Phase == RoundPhase.Ended) return;
            Vector3 ear = rig.Target.transform.position;
            // Solo se oye a la persona más cercana, y uno de cada dos pasos: basta para saber que alguien viene.
            int nearest = -1;
            float best = HearingRange;
            for (int i = 0; i < director.Avatars.Count; i++)
            {
                if (i == director.Local || !Round.Players[i].Alive || Round.Players[i].Hidden || Round.Players[i].Invisible) continue;
                LocomotionState state = director.Avatars[i].State;
                float distance = Vector3.Distance(ear, director.Avatars[i].transform.position);
                if (distance >= best || state.VelX * state.VelX + state.VelZ * state.VelZ < 0.1f) continue;
                best = distance;
                nearest = i;
            }
            if (nearest < 0 || !director.Avatars[nearest].View.FootstepThisFrame) return;
            skipStep = !skipStep;
            if (!skipStep) sounds.PlayDistantStep(director.Avatars[nearest].State.Running, 1f - best / HearingRange);
        }
    }
}
