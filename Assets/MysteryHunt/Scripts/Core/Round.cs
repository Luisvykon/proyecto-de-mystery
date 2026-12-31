using System.Collections.Generic;

namespace MysteryHunt.Core
{
    public static class Role
    {
        public const int None = 0;
        public const int Innocent = 1;
        public const int Sheriff = 2;
        public const int Killer = 3;

        public static string Name(int role)
        {
            if (role == Role.Killer) return "Asesino";
            if (role == Role.Sheriff) return "Sheriff";
            return "Inocente";
        }
    }

    public static class RoundPhase
    {
        public const int Reveal = 0;
        public const int Playing = 1;
        public const int Ended = 2;
    }

    public static class RoundEventType
    {
        public const int Started = 0;
        public const int Eliminated = 1;
        public const int Captured = 2;
        public const int Missed = 3;
        public const int WrongTarget = 4;
        public const int NetDropped = 5;
        public const int NetPicked = 6;
        public const int CaseSolved = 7;
        public const int Hint = 8;
        public const int Ended = 9;
    }

    /// <summary>Algo que pasó en la ronda. Sonidos, avisos y bots reaccionan a esto; no deciden nada.</summary>
    public sealed class RoundEvent
    {
        public int Type;
        public int Actor;
        public int Target;
        public float X;
        public float Y;
        public float Z;
        /// <summary>Hacia dónde se lanzó, si falló.</summary>
        public float Yaw;
        /// <summary>Verdadero si fue la red y no un ataque.</summary>
        public bool Net;
    }

    [System.Serializable]
    public sealed class RoundConfig
    {
        public float RevealSeconds = 7f;
        public float PlaySeconds = 240f;
        /// <summary>Tiempo sin ataques al empezar, para que todos se dispersen.</summary>
        public float GraceSeconds = 15f;
        public float AttackRange = 1.9f;
        public float AttackCone = 75f;
        public float AttackCooldown = 8f;
        public float NetRange = 13f;
        /// <summary>Qué tan lejos de la línea de tiro puede estar el cuerpo atrapado.</summary>
        public float NetWidth = 0.75f;
        public float NetCooldown = 5f;
        public float SearchCooldown = 2f;
        public float PickRange = 1.1f;
        /// <summary>Rastros que completan el expediente.</summary>
        public int CluesNeeded = 10;
        /// <summary>En una ronda, investigar toma este múltiplo del tiempo del mapa: da oportunidad al asesino.</summary>
        public float ClueTimeScale = 2.5f;
        public float HintSeconds = 18f;

        // Habilidad de los bots. Estos valores son los del nivel Difícil.
        /// <summary>Segundos que el asesino bot deja pasar al empezar.</summary>
        public float BotGraceSeconds = 13f;
        /// <summary>Descanso del asesino bot después de eliminar a alguien, antes de buscar a otro.</summary>
        public float BotRestSeconds = 0f;
        public float BotChaseRange = 13f;
        public float BotChaseSeconds = 22f;
        /// <summary>Fracción de la velocidad de carrera al perseguir. Con menos de 1, correr sirve para escapar.</summary>
        public float BotChaseSpeed = 1f;
        /// <summary>Segundos que tarda en golpear cuando ya te alcanzó.</summary>
        public float BotReactionSeconds = 0f;
        public float BotAimError = 9f;
        public float BotAimSeconds = 0.9f;
        /// <summary>Probabilidad de deducir quién es el asesino con una pista.</summary>
        public float BotInstinct = 0.6f;
        public float BotCourage = 0.6f;

        public const int Easy = 1;
        public const int Normal = 2;
        public const int Hard = 3;

        /// <summary>Reglas por nivel. Un número desconocido, como el de una versión anterior, es Difícil.</summary>
        public static RoundConfig ForLevel(int level)
        {
            RoundConfig c = new RoundConfig();
            if (level == RoundConfig.Easy)
            {
                c.CluesNeeded = 6;
                c.ClueTimeScale = 1.5f;
                c.NetWidth = 1.3f;
                c.AttackCooldown = 6f;
                c.BotGraceSeconds = 30f;
                c.BotRestSeconds = 20f;
                c.BotChaseRange = 9f;
                c.BotChaseSeconds = 9f;
                c.BotChaseSpeed = 0.72f;
                c.BotReactionSeconds = 0.8f;
                c.BotAimError = 22f;
                c.BotAimSeconds = 1.8f;
                c.BotInstinct = 0.25f;
                c.BotCourage = 0.35f;
            }
            if (level == RoundConfig.Normal)
            {
                c.CluesNeeded = 8;
                c.ClueTimeScale = 2f;
                c.NetWidth = 1f;
                c.BotGraceSeconds = 21f;
                c.BotRestSeconds = 13f;
                c.BotChaseRange = 11f;
                c.BotChaseSeconds = 15f;
                c.BotChaseSpeed = 0.86f;
                c.BotReactionSeconds = 0.35f;
                c.BotAimError = 14f;
                c.BotAimSeconds = 1.3f;
                c.BotInstinct = 0.4f;
                c.BotCourage = 0.5f;
            }
            return c;
        }

        public static float ClampMinutes(float minutes) { return Mathx.Clamp(minutes, 3f, 5f); }
    }

    public sealed class RoundPlayer
    {
        public string Name;
        public int Role;
        public bool Alive = true;
        public bool HasNet;
        /// <summary>Atrapó a un inocente: no puede volver a tomar la red.</summary>
        public bool LostNet;
        public float Cooldown;
        public float SearchCooldown;
        public int Clues;

        // Lo actualiza quien mueve a los personajes, una vez por tick.
        public float X;
        public float Y;
        public float Z;
        public float Facing;
        public bool Hidden;
    }

    /// <summary>Hay línea de vista entre dos jugadores. La responde el mapa.</summary>
    public delegate bool SightCheck(int from, int to);

    /// <summary>
    /// Reglas completas de una ronda, sin Unity. En la Fase 4 esta clase corre solo en el servidor:
    /// los teléfonos no conocerán los roles ajenos ni podrán decidir una eliminación.
    /// </summary>
    public sealed class Round
    {
        public RoundConfig Config;
        public List<RoundPlayer> Players = new List<RoundPlayer>();
        public List<RoundEvent> Events = new List<RoundEvent>();
        public int Phase = RoundPhase.Reveal;
        public float TimeLeft;
        public float Elapsed = 0f;
        public int Winner = Role.None;
        public string Reason = "";
        public int CluesFound = 0;
        public int CluesNeeded;
        public bool CaseSolved = false;
        public bool NetOnFloor = false;
        public float NetX = 0f;
        public float NetY = 0f;
        public float NetZ = 0f;
        private float hintLeft = 0f;

        /// <summary>Reparte los roles. localRole fuerza el del jugador 0 para practicar; Role.None lo deja al azar.</summary>
        public Round(RoundConfig config, string[] names, int cluesInMap, int localRole, Rng rng)
        {
            this.Config = config;
            this.TimeLeft = config.RevealSeconds;
            this.CluesNeeded = cluesInMap < config.CluesNeeded ? cluesInMap : config.CluesNeeded;
            for (int i = 0; i < names.Length; i++)
            {
                RoundPlayer p = new RoundPlayer();
                p.Name = names[i];
                p.Role = Role.Innocent;
                this.Players.Add(p);
            }

            int killer = rng.Index(names.Length);
            if (localRole == Role.Killer) killer = 0;
            else if (localRole != Role.None) killer = 1 + rng.Index(names.Length - 1);
            int sheriff = rng.Index(names.Length);
            if (localRole == Role.Sheriff) sheriff = 0;
            while (sheriff == killer || (localRole == Role.Innocent && sheriff == 0)) sheriff = rng.Index(names.Length);

            this.Players[killer].Role = Role.Killer;
            this.Players[sheriff].Role = Role.Sheriff;
            this.Players[sheriff].HasNet = true;
        }

        public int KillerIndex()
        {
            for (int i = 0; i < this.Players.Count; i++)
            {
                if (this.Players[i].Role == Role.Killer) return i;
            }
            return -1;
        }

        /// <summary>Jugadores en pie, sin decir cuántos son de cada bando.</summary>
        public int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < this.Players.Count; i++)
            {
                if (this.Players[i].Alive) n++;
            }
            return n;
        }

        public bool CanAttack(int id)
        {
            RoundPlayer p = this.Players[id];
            return this.Phase == RoundPhase.Playing && p.Alive && !p.Hidden && p.Role == Role.Killer
                && p.Cooldown <= 0f && this.Elapsed >= this.Config.GraceSeconds;
        }

        public bool CanThrowNet(int id)
        {
            RoundPlayer p = this.Players[id];
            return this.Phase == RoundPhase.Playing && p.Alive && !p.Hidden && p.HasNet && p.Cooldown <= 0f;
        }

        public void Tick(float dt)
        {
            if (this.Phase == RoundPhase.Ended) return;
            this.TimeLeft = Mathx.Max(0f, this.TimeLeft - dt);

            if (this.Phase == RoundPhase.Reveal)
            {
                if (this.TimeLeft > 0f) return;
                this.Phase = RoundPhase.Playing;
                this.TimeLeft = this.Config.PlaySeconds;
                this.Emit(RoundEventType.Started, -1, -1);
                return;
            }

            this.Elapsed += dt;
            for (int i = 0; i < this.Players.Count; i++)
            {
                RoundPlayer p = this.Players[i];
                p.Cooldown = Mathx.Max(0f, p.Cooldown - dt);
                p.SearchCooldown = Mathx.Max(0f, p.SearchCooldown - dt);
            }
            this.TickNet();
            this.TickHint(dt);
            if (this.TimeLeft <= 0f) this.Finish(Role.Innocent, "Se acabó el tiempo y el asesino no terminó su plan");
        }

        private void TickNet()
        {
            if (!this.NetOnFloor) return;
            for (int i = 0; i < this.Players.Count; i++)
            {
                RoundPlayer p = this.Players[i];
                if (!p.Alive || p.Hidden || p.Role != Role.Innocent || p.LostNet) continue;
                float dx = p.X - this.NetX;
                float dz = p.Z - this.NetZ;
                if (Mathx.Abs(p.Y - this.NetY) > 1.2f || dx * dx + dz * dz > this.Config.PickRange * this.Config.PickRange) continue;
                this.NetOnFloor = false;
                p.HasNet = true;
                p.Role = Role.Sheriff;
                p.Cooldown = 1f;
                this.Emit(RoundEventType.NetPicked, i, -1);
                return;
            }
        }

        private void TickHint(float dt)
        {
            if (!this.CaseSolved) return;
            this.hintLeft -= dt;
            if (this.hintLeft > 0f) return;
            this.hintLeft = this.Config.HintSeconds;
            this.Emit(RoundEventType.Hint, this.KillerIndex(), -1);
        }

        /// <summary>Acción del rol: el asesino ataca y el sheriff lanza la red. Devuelve verdadero si se realizó, acierte o no.</summary>
        public bool Act(int id, float lookYaw, SightCheck sight)
        {
            if (this.CanAttack(id)) return this.Attack(id, lookYaw, sight);
            if (this.CanThrowNet(id)) return this.ThrowNet(id, lookYaw, sight);
            return false;
        }

        private bool Attack(int id, float lookYaw, SightCheck sight)
        {
            RoundPlayer self = this.Players[id];
            int target = this.AttackTarget(id, lookYaw, sight);
            if (target < 0)
            {
                self.Cooldown = 1f;
                this.Emit(RoundEventType.Missed, id, -1);
                return true;
            }
            self.Cooldown = this.Config.AttackCooldown;
            this.Eliminate(id, target);
            return true;
        }

        /// <summary>A quién alcanzaría el asesino en este momento, o -1.</summary>
        public int AttackTarget(int id, float lookYaw, SightCheck sight)
        {
            RoundPlayer self = this.Players[id];
            int best = -1;
            float bestDist = this.Config.AttackRange;
            for (int i = 0; i < this.Players.Count; i++)
            {
                RoundPlayer p = this.Players[i];
                if (i == id || !p.Alive || p.Hidden || Mathx.Abs(p.Y - self.Y) > 1.4f) continue;
                float dx = p.X - self.X;
                float dz = p.Z - self.Z;
                float dist = Mathx.Sqrt(dx * dx + dz * dz);
                if (dist > bestDist) continue;
                float yaw = Mathx.Atan2(dx, dz) * Mathx.RadToDeg;
                float angle = Mathx.Min(Mathx.Abs(Mathx.DeltaAngle(self.Facing, yaw)), Mathx.Abs(Mathx.DeltaAngle(lookYaw, yaw)));
                if (dist > 0.5f && angle > this.Config.AttackCone) continue;
                if (!sight(id, i)) continue;
                best = i;
                bestDist = dist;
            }
            return best;
        }

        private void Eliminate(int killer, int target)
        {
            RoundPlayer victim = this.Players[target];
            victim.Alive = false;
            this.Emit(RoundEventType.Eliminated, killer, target);
            if (victim.HasNet) this.DropNet(target);

            for (int i = 0; i < this.Players.Count; i++)
            {
                if (this.Players[i].Alive && this.Players[i].Role != Role.Killer) return;
            }
            this.Finish(Role.Killer, "El asesino eliminó a todos");
        }

        private bool ThrowNet(int id, float lookYaw, SightCheck sight)
        {
            RoundPlayer self = this.Players[id];
            self.Cooldown = this.Config.NetCooldown;
            int target = this.NetTarget(id, lookYaw, sight);
            if (target < 0)
            {
                this.Emit(RoundEventType.Missed, id, -1);
                RoundEvent miss = this.Events[this.Events.Count - 1];
                miss.Yaw = lookYaw;
                miss.Net = true;
                return true;
            }
            if (this.Players[target].Role == Role.Killer)
            {
                this.Players[target].Alive = false;
                this.Emit(RoundEventType.Captured, id, target);
                this.Finish(Role.Innocent, this.Players[id].Name + " atrapó al asesino");
                return true;
            }
            // Atrapar a un inocente no lo elimina, pero cuesta la placa.
            this.Emit(RoundEventType.WrongTarget, id, target);
            self.LostNet = true;
            self.Role = Role.Innocent;
            this.DropNet(id);
            return true;
        }

        /// <summary>El primer cuerpo que toca la red en esa dirección, o -1.</summary>
        public int NetTarget(int id, float lookYaw, SightCheck sight)
        {
            RoundPlayer self = this.Players[id];
            float dirX = Mathx.Sin(lookYaw * Mathx.DegToRad);
            float dirZ = Mathx.Cos(lookYaw * Mathx.DegToRad);
            int best = -1;
            float bestDist = this.Config.NetRange;
            for (int i = 0; i < this.Players.Count; i++)
            {
                RoundPlayer p = this.Players[i];
                if (i == id || !p.Alive || p.Hidden || Mathx.Abs(p.Y - self.Y) > 2.2f) continue;
                float dx = p.X - self.X;
                float dz = p.Z - self.Z;
                float along = dx * dirX + dz * dirZ;
                float side = Mathx.Abs(dx * dirZ - dz * dirX);
                if (along <= 0f || along > bestDist || side > this.Config.NetWidth) continue;
                if (!sight(id, i)) continue;
                best = i;
                bestDist = along;
            }
            return best;
        }

        private void DropNet(int from)
        {
            RoundPlayer p = this.Players[from];
            p.HasNet = false;
            this.NetOnFloor = true;
            this.NetX = p.X;
            this.NetY = p.Y;
            this.NetZ = p.Z;
            this.Emit(RoundEventType.NetDropped, from, -1);
        }

        /// <summary>El asesino revisa un escondite. Devuelve falso si aún no puede.</summary>
        public bool TrySearch(int id)
        {
            RoundPlayer p = this.Players[id];
            if (this.Phase != RoundPhase.Playing || p.Role != Role.Killer || p.SearchCooldown > 0f) return false;
            p.SearchCooldown = this.Config.SearchCooldown;
            // Quien sale a la fuerza tiene un instante para escapar.
            p.Cooldown = Mathx.Max(p.Cooldown, 1f);
            return true;
        }

        /// <summary>Un jugador terminó de investigar un rastro nuevo.</summary>
        public void AddClue(int id)
        {
            if (this.Phase != RoundPhase.Playing || this.Players[id].Role == Role.Killer) return;
            this.Players[id].Clues++;
            this.CluesFound++;
            if (this.CaseSolved || this.CluesFound < this.CluesNeeded) return;
            this.CaseSolved = true;
            this.Emit(RoundEventType.CaseSolved, id, -1);
        }

        private void Finish(int winner, string reason)
        {
            this.Phase = RoundPhase.Ended;
            this.Winner = winner;
            this.Reason = reason;
            this.Emit(RoundEventType.Ended, -1, -1);
        }

        private void Emit(int type, int actor, int target)
        {
            RoundEvent e = new RoundEvent();
            e.Type = type;
            e.Actor = actor;
            e.Target = target;
            int at = target >= 0 ? target : actor;
            if (at >= 0)
            {
                e.X = this.Players[at].X;
                e.Y = this.Players[at].Y;
                e.Z = this.Players[at].Z;
            }
            this.Events.Add(e);
        }
    }
}
