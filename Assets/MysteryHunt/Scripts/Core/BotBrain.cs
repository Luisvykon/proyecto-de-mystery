using System.Collections.Generic;

namespace MysteryHunt.Core
{
    /// <summary>Lo que un bot puede preguntar del mundo. Unity lo responde con física; las pruebas, con una simulación.</summary>
    public interface IBotWorld
    {
        bool CanSee(int from, int to);
        bool DoorIsOpen(int door);
        /// <summary>Rastro ya investigado, o escondite ocupado.</summary>
        bool TargetUsed(int target);
        int ZoneOf(int player);
    }

    /// <summary>Estado del cuerpo del bot al empezar el tick.</summary>
    public sealed class BotBody
    {
        /// <summary>Id del objeto a la mano, o vacío.</summary>
        public string Reachable = "";
        public bool Investigating;
        public float Speed;
    }

    /// <summary>
    /// Decide como lo haría un jugador y entrega un PlayerCommand, igual que la pantalla táctil.
    /// Solo sabe lo que ve: no consulta los roles ajenos.
    /// </summary>
    public sealed class BotBrain
    {
        public const int Roam = 0;
        public const int Trace = 1;
        public const int Hide = 2;
        public const int Flee = 3;
        public const int Chase = 4;
        public const int FetchNet = 5;
        public const int Search = 6;

        private const float ThinkSeconds = 0.2f;
        private const float SightRange = 16f;

        public int Mode = BotBrain.Roam;
        /// <summary>Jugador que este bot sabe que es el asesino, o -1.</summary>
        public int Suspect = -1;
        /// <summary>Veces que tuvo que abandonar un camino; sirve para detectar rutas malas en las pruebas.</summary>
        public int GaveUp = 0;

        /// <summary>Qué tan hábil es. Normalmente, la del nivel de la partida.</summary>
        public RoundConfig Skill;

        private int id;
        private NavGraph nav;
        private Round round;
        private IBotWorld world;
        private Rng rng;
        private bool[] visible;

        private List<int> path = new List<int>();
        private int step = 0;
        private int target = -1;
        private int prey = -1;
        private float preyX = 0f;
        private float preyZ = 0f;
        private float preyY = 0f;
        private float preyLost = 0f;
        private float thinkLeft = 0f;
        private float waitLeft;
        private float hideLeft = 0f;
        private float useLeft = 0f;
        private float modeTime = 0f;
        private float aimTime = 0f;
        private float aimError = 0f;
        private float calm = 99f;
        private float yaw = 0f;
        private bool hurry = false;
        private bool brave;
        private float stuckTime = 0f;
        private int stuckCount = 0;
        private float stuckX = 0f;
        private float stuckZ = 0f;
        private float sideLeft = 0f;
        private float sideSign = 1f;
        private float hintLeft = 0f;
        private float restLeft = 0f;
        private float reachTime = 0f;
        private float sipLeft = -1f;
        private int hintZone = -1;

        public BotBrain(int id, NavGraph nav, Round round, IBotWorld world, Rng rng)
        {
            this.id = id;
            this.nav = nav;
            this.round = round;
            this.world = world;
            this.rng = rng;
            this.visible = new bool[round.Players.Count];
            this.Skill = round.Config;
            // No salen todos a la vez: se ven como personas y no se atoran en la entrada.
            this.waitLeft = rng.Range(0.5f, 5f);
            this.brave = rng.Chance(round.Config.BotCourage);
        }

        private RoundPlayer Self { get { return this.round.Players[this.id]; } }

        private float DistanceTo(int other)
        {
            RoundPlayer a = this.Self;
            RoundPlayer b = this.round.Players[other];
            float dx = a.X - b.X;
            float dy = (a.Y - b.Y) * 2f;
            float dz = a.Z - b.Z;
            return Mathx.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>Aviso de algo que pasó. Solo aprende si estaba en posición de verlo.</summary>
        public void Notify(RoundEvent e)
        {
            if (e.Type == RoundEventType.Eliminated && e.Actor == this.id) this.restLeft = this.Skill.BotRestSeconds;
            if (!this.Self.Alive || this.Self.Role == Role.Killer) return;
            bool struck = e.Type == RoundEventType.Eliminated || (e.Type == RoundEventType.ShieldBroke && !e.Net);
            if (struck && this.DistanceTo(e.Actor) < BotBrain.SightRange && this.world.CanSee(this.id, e.Actor))
            {
                this.Suspect = e.Actor;
            }
            if (e.Type == RoundEventType.Hint)
            {
                this.hintZone = this.world.ZoneOf(e.Actor);
                this.hintLeft = 4f;
            }
        }

        /// <summary>Alguien lo sacó de su escondite.</summary>
        public void ForcedOut(int by)
        {
            this.Suspect = by;
            this.StartMode(BotBrain.Flee);
        }

        public PlayerCommand Next(int tick, BotBody body, float dt)
        {
            PlayerCommand cmd = new PlayerCommand();
            cmd.Tick = tick;
            cmd.LookYaw = this.yaw;
            if (this.round.Phase == RoundPhase.Reveal) return cmd;
            this.modeTime += dt;
            this.useLeft -= dt;
            this.hintLeft -= dt;
            this.restLeft -= dt;
            this.waitLeft -= dt;
            this.calm += dt;
            this.preyLost += dt;

            if (this.Self.Hidden)
            {
                this.hideLeft -= dt;
                if (this.hideLeft <= 0f && this.useLeft <= 0f)
                {
                    cmd.Interact = true;
                    this.useLeft = 0.6f;
                    this.StartMode(BotBrain.Roam);
                }
                return cmd;
            }

            this.thinkLeft -= dt;
            if (this.thinkLeft <= 0f)
            {
                this.thinkLeft = BotBrain.ThinkSeconds;
                this.Look();
                this.Think();
            }

            cmd.Drink = this.WantsPotion(dt);
            if (this.Self.HasNet && this.TryNet(ref cmd, dt)) return cmd;
            if (this.Mode == BotBrain.Chase) this.StepChase(ref cmd, body, dt);
            else this.StepGoal(ref cmd, body, dt);
            return cmd;
        }

        /// <summary>Guarda la poción para un apuro; si no llega, se la toma al rato.</summary>
        private bool WantsPotion(float dt)
        {
            RoundPlayer me = this.Self;
            if (me.Potion == Potion.None)
            {
                this.sipLeft = -1f;
                return false;
            }
            if (this.sipLeft < 0f) this.sipLeft = this.rng.Range(12f, 40f);
            this.sipLeft = Mathx.Max(0f, this.sipLeft - dt);
            if (me.EffectLeft > 0f) return false;
            if (me.Role == Role.Killer) return this.Skill.BotKillerPotions && (this.Mode == BotBrain.Chase || this.sipLeft <= 0f);
            return this.Mode == BotBrain.Flee || this.sipLeft <= 0f;
        }

        // ---------- percepción ----------

        private void Look()
        {
            RoundPlayer me = this.Self;
            for (int i = 0; i < this.round.Players.Count; i++)
            {
                RoundPlayer p = this.round.Players[i];
                this.visible[i] = false;
                if (i == this.id || !p.Alive || p.Hidden) continue;
                float dist = this.DistanceTo(i);
                if (dist > BotBrain.SightRange || (p.Invisible && dist > 1.2f)) continue;
                float angle = Mathx.Abs(Mathx.DeltaAngle(me.Facing, Mathx.Atan2(p.X - me.X, p.Z - me.Z) * Mathx.RadToDeg));
                if (dist > 3f && angle > 100f) continue;
                this.visible[i] = this.world.CanSee(this.id, i);
            }
            if (me.Role != Role.Killer && this.Suspect < 0 && this.hintLeft > 0f) this.Deduce();
        }

        // El expediente dice en qué cuarto está el asesino: si ahí se ve a una sola persona, ya sabe quién es.
        private void Deduce()
        {
            int only = -1;
            for (int i = 0; i < this.visible.Length; i++)
            {
                if (!this.visible[i] || this.world.ZoneOf(i) != this.hintZone) continue;
                if (only >= 0) return;
                only = i;
            }
            if (only < 0) return;
            this.hintLeft = 0f;
            if (this.rng.Chance(this.Skill.BotInstinct)) this.Suspect = only;
        }

        // ---------- decisiones ----------

        private void StartMode(int mode)
        {
            this.Mode = mode;
            this.modeTime = 0f;
            this.path.Clear();
            this.step = 0;
            this.target = -1;
            this.stuckCount = 0;
            this.hurry = false;
        }

        private void Think()
        {
            if (this.round.Phase == RoundPhase.Ended) return;
            if (this.Self.Role == Role.Killer) this.ThinkKiller();
            else this.ThinkSurvivor();
        }

        private void ThinkKiller()
        {
            RoundConfig cfg = this.round.Config;
            if (this.round.Phase != RoundPhase.Playing || this.round.Elapsed < this.Skill.BotGraceSeconds) return;

            if (this.Mode == BotBrain.Chase)
            {
                RoundPlayer p = this.round.Players[this.prey];
                if (!p.Alive) this.StartMode(BotBrain.Roam);
                else if (this.visible[this.prey])
                {
                    this.preyLost = 0f;
                    this.preyX = p.X;
                    this.preyY = p.Y;
                    this.preyZ = p.Z;
                    this.RouteToPrey();
                }
                else if (this.preyLost > 3f || this.modeTime > this.Skill.BotChaseSeconds) this.StartMode(BotBrain.Roam);
                return;
            }

            if (this.Self.Cooldown > 1f || this.restLeft > 0f) return;
            // Con poco tiempo deja de importarle que lo vean.
            int allowed = this.round.TimeLeft < 45f ? 9 : (this.round.TimeLeft < cfg.PlaySeconds * 0.5f ? 1 : 0);
            int seen = 0;
            int best = -1;
            float bestDist = this.Skill.BotChaseRange;
            for (int i = 0; i < this.visible.Length; i++)
            {
                if (!this.visible[i]) continue;
                seen++;
                float dist = this.DistanceTo(i);
                if (dist >= bestDist) continue;
                best = i;
                bestDist = dist;
            }
            if (best < 0 || seen - 1 > allowed) return;
            this.StartMode(BotBrain.Chase);
            this.prey = best;
            this.preyLost = 0f;
            RoundPlayer victim = this.round.Players[best];
            this.preyX = victim.X;
            this.preyY = victim.Y;
            this.preyZ = victim.Z;
            this.RouteToPrey();
        }

        private void RouteToPrey()
        {
            int zone = this.world.ZoneOf(this.id);
            this.nav.FindPath(this.nav.Nearest(this.Self.X, this.Self.Y, this.Self.Z, zone), this.nav.Nearest(this.preyX, this.preyY, this.preyZ, -1), -1, this.path);
            this.step = this.path.Count > 1 ? 1 : 0;
        }

        private void ThinkSurvivor()
        {
            bool danger = this.Suspect >= 0 && this.visible[this.Suspect] && this.DistanceTo(this.Suspect) < 11f;
            if (danger) this.calm = 0f;
            if (danger && !this.Self.HasNet && this.Mode != BotBrain.Flee) this.StartMode(BotBrain.Flee);

            if (this.Mode == BotBrain.Flee && this.calm > 2.5f)
            {
                this.StartMode(BotBrain.Hide);
                if (!this.PickTarget("hide", 16f)) this.StartMode(BotBrain.Roam);
                return;
            }

            bool wantsNet = this.round.NetOnFloor && !this.Self.LostNet && this.brave && this.Self.Role == Role.Innocent;
            if (wantsNet && this.Mode != BotBrain.Flee && this.Mode != BotBrain.FetchNet) this.StartMode(BotBrain.FetchNet);
            if (this.Mode == BotBrain.FetchNet && !this.round.NetOnFloor) this.StartMode(BotBrain.Roam);
        }

        /// <summary>Elige rastro o escondite: cerca, con algo de azar.</summary>
        private bool PickTarget(string type, float reach)
        {
            RouteTarget[] list = this.nav.Data.targets;
            int best = -1;
            float bestScore = 1e9f;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].type != type) continue;
                if (this.Self.Role != Role.Killer && this.world.TargetUsed(i)) continue;
                float dx = list[i].pos[0] - this.Self.X;
                float dy = (list[i].pos[1] - this.Self.Y) * 3f;
                float dz = list[i].pos[2] - this.Self.Z;
                float dist = Mathx.Sqrt(dx * dx + dy * dy + dz * dz);
                if (dist > reach) continue;
                float score = dist + this.rng.Range(0f, 14f);
                if (score >= bestScore) continue;
                best = i;
                bestScore = score;
            }
            if (best < 0) return false;
            this.target = best;
            return this.RouteTo(list[best].node, -1);
        }

        private bool RouteTo(int node, int avoid)
        {
            int start = this.nav.Nearest(this.Self.X, this.Self.Y, this.Self.Z, this.world.ZoneOf(this.id));
            bool found = this.nav.FindPath(start, node, avoid, this.path);
            this.step = 0;
            // No regresa al primer punto si ya va camino del segundo.
            if (found && this.path.Count > 1 && this.nav.DoorBetween(this.path[0], this.path[1]) < 0)
            {
                float toSecond = this.PlanarTo(this.nav.X(this.path[1]), this.nav.Z(this.path[1]));
                if (toSecond < this.nav.Distance(this.path[0], this.path[1])) this.step = 1;
            }
            this.hurry = found && this.path.Count > 5 && this.rng.Chance(0.4f);
            return found;
        }

        private void PickGoal()
        {
            if (this.Mode == BotBrain.Flee)
            {
                this.PickEscape();
                return;
            }
            if (this.Mode == BotBrain.FetchNet)
            {
                this.RouteTo(this.nav.Nearest(this.round.NetX, this.round.NetY, this.round.NetZ, -1), -1);
                this.hurry = true;
                return;
            }

            float dice = this.rng.Next();
            if (this.Self.Role == Role.Killer)
            {
                // Disimula entre los rastros y de vez en cuando revisa un escondite.
                this.StartMode(dice < 0.35f && this.round.Elapsed > this.round.Config.GraceSeconds ? BotBrain.Search : BotBrain.Trace);
                if (this.PickTarget(this.Mode == BotBrain.Search ? "hide" : "inspect", 60f)) return;
            }
            else
            {
                if (dice < 0.12f && this.round.Elapsed > 20f)
                {
                    this.StartMode(BotBrain.Hide);
                    if (this.PickTarget("hide", 18f)) return;
                }
                if (dice < 0.62f)
                {
                    this.StartMode(BotBrain.Trace);
                    if (this.PickTarget("inspect", 60f)) return;
                }
            }
            this.StartMode(BotBrain.Roam);
            this.RouteTo(this.rng.Index(this.nav.Count), -1);
        }

        private void PickEscape()
        {
            RoundPlayer threat = this.round.Players[this.Suspect >= 0 ? this.Suspect : this.id];
            int danger = this.nav.Nearest(threat.X, threat.Y, threat.Z, -1);
            int here = this.nav.Nearest(this.Self.X, this.Self.Y, this.Self.Z, this.world.ZoneOf(this.id));
            int best = here;
            float bestScore = -1e9f;
            for (int i = 0; i < 14; i++)
            {
                int node = this.rng.Index(this.nav.Count);
                float away = this.nav.Distance(node, danger);
                float score = away - this.nav.Distance(node, here) * 0.45f;
                if (score <= bestScore) continue;
                best = node;
                bestScore = score;
            }
            this.RouteTo(best, danger);
            this.hurry = true;
        }

        // ---------- movimiento ----------

        private float PlanarTo(float x, float z)
        {
            float dx = x - this.Self.X;
            float dz = z - this.Self.Z;
            return Mathx.Sqrt(dx * dx + dz * dz);
        }

        private void MoveTo(ref PlayerCommand cmd, float x, float z, float amount)
        {
            float dir = Mathx.Atan2(x - this.Self.X, z - this.Self.Z) * Mathx.RadToDeg;
            if (this.sideLeft > 0f) dir += 75f * this.sideSign;
            float delta = Mathx.DeltaAngle(this.yaw, dir) * Mathx.DegToRad;
            cmd.LookYaw = this.yaw;
            cmd.MoveX = Mathx.Sin(delta) * amount;
            cmd.MoveY = Mathx.Cos(delta) * amount;
        }

        private void TurnView(float x, float z, float dt)
        {
            float dir = Mathx.Atan2(x - this.Self.X, z - this.Self.Z) * Mathx.RadToDeg;
            this.yaw = Mathx.MoveTowardsAngle(this.yaw, dir, 420f * dt);
        }

        private void StepGoal(ref PlayerCommand cmd, BotBody body, float dt)
        {
            if (this.waitLeft > 0f && this.Mode != BotBrain.Flee) return;
            if (this.path.Count == 0)
            {
                this.PickGoal();
                if (this.path.Count == 0)
                {
                    this.waitLeft = 0.5f;
                    return;
                }
            }

            if (this.step < this.path.Count)
            {
                this.FollowPath(ref cmd, body, dt);
                return;
            }

            if (this.Mode == BotBrain.FetchNet && this.round.NetOnFloor && this.modeTime < 40f)
            {
                this.TurnView(this.round.NetX, this.round.NetZ, dt);
                this.MoveTo(ref cmd, this.round.NetX, this.round.NetZ, 1f);
                this.CheckStuck(ref cmd, dt);
                return;
            }
            if (this.target >= 0)
            {
                this.UseTarget(ref cmd, body, dt);
                return;
            }
            // Llegó: mira un momento alrededor y piensa en otra cosa.
            if (this.Mode != BotBrain.Flee) this.waitLeft = this.rng.Range(1f, 4f);
            this.path.Clear();
        }

        private void FollowPath(ref PlayerCommand cmd, BotBody body, float dt)
        {
            int node = this.path[this.step];
            float x = this.nav.X(node);
            float z = this.nav.Z(node);
            bool last = this.step == this.path.Count - 1;
            if (this.PlanarTo(x, z) < (last ? 0.3f : 0.45f))
            {
                this.step++;
                this.stuckCount = 0;
                if (this.step >= this.path.Count) return;
                node = this.path[this.step];
                x = this.nav.X(node);
                z = this.nav.Z(node);
            }

            this.OpenDoor(ref cmd, body);
            this.TurnView(x, z, dt);
            this.MoveTo(ref cmd, x, z, 1f);
            cmd.Run = this.hurry || this.Mode == BotBrain.Flee;
            this.CheckStuck(ref cmd, dt);
        }

        /// <summary>Abre la puerta que cruza el tramo actual, si está cerrada y a la mano.</summary>
        private void OpenDoor(ref PlayerCommand cmd, BotBody body)
        {
            if (this.step <= 0 || this.step >= this.path.Count || this.useLeft > 0f) return;
            int door = this.nav.DoorBetween(this.path[this.step - 1], this.path[this.step]);
            if (door < 0 || this.world.DoorIsOpen(door) || body.Reachable != this.nav.Data.doors[door]) return;
            cmd.Interact = true;
            this.useLeft = 0.5f;
        }

        private void UseTarget(ref PlayerCommand cmd, BotBody body, float dt)
        {
            RouteTarget goal = this.nav.Data.targets[this.target];
            if (body.Investigating) return;

            bool done = this.Mode != BotBrain.Search && this.Self.Role != Role.Killer && this.world.TargetUsed(this.target);
            if (done || this.modeTime > 60f)
            {
                this.StartMode(BotBrain.Roam);
                this.waitLeft = this.rng.Range(1.5f, 6f);
                return;
            }

            if (this.PlanarTo(goal.pos[0], goal.pos[2]) > 0.28f && body.Reachable != goal.id)
            {
                this.TurnView(goal.pos[0], goal.pos[2], dt);
                this.MoveTo(ref cmd, goal.pos[0], goal.pos[2], 0.6f);
                this.CheckStuck(ref cmd, dt);
                return;
            }

            if (body.Speed > 0.25f || this.useLeft > 0f) return;
            if (body.Reachable != goal.id)
            {
                // Está en el lugar pero mira hacia otro lado: gira casi sin avanzar.
                this.useLeft = 0f;
                float turn = this.Self.Facing + 60f;
                this.yaw = turn;
                cmd.LookYaw = turn;
                cmd.MoveY = 0.055f;
                return;
            }

            cmd.Interact = true;
            this.useLeft = 0.5f;
            if (this.Mode == BotBrain.Hide) this.hideLeft = this.rng.Range(7f, 16f);
            if (this.Mode == BotBrain.Search || (this.Self.Role == Role.Killer && this.modeTime > 3f && this.rng.Chance(0.5f)))
            {
                this.StartMode(BotBrain.Roam);
                this.waitLeft = 0.6f;
            }
        }

        private void StepChase(ref PlayerCommand cmd, BotBody body, float dt)
        {
            RoundPlayer p = this.round.Players[this.prey];
            float dist = this.PlanarTo(p.X, p.Z);
            bool sees = this.visible[this.prey];
            if (sees && dist < 1.7f && Mathx.Abs(p.Y - this.Self.Y) < 1.2f)
            {
                this.TurnView(p.X, p.Z, dt);
                this.MoveTo(ref cmd, p.X, p.Z, dist > 0.7f ? 1f : 0.06f);
                this.reachTime += dt;
                cmd.Act = this.reachTime >= this.Skill.BotReactionSeconds && this.round.CanAttack(this.id);
                return;
            }
            this.reachTime = 0f;

            float x = this.preyX;
            float z = this.preyZ;
            bool direct = sees && dist < 5f && Mathx.Abs(p.Y - this.Self.Y) < 0.3f && this.stuckCount == 0;
            if (!direct && this.step < this.path.Count)
            {
                int node = this.path[this.step];
                if (this.PlanarTo(this.nav.X(node), this.nav.Z(node)) < 0.45f && this.step < this.path.Count - 1) node = this.path[++this.step];
                x = this.nav.X(node);
                z = this.nav.Z(node);
                this.OpenDoor(ref cmd, body);
            }
            this.TurnView(x, z, dt);
            this.MoveTo(ref cmd, x, z, this.Skill.BotChaseSpeed);
            cmd.Run = true;
            this.CheckStuck(ref cmd, dt);
        }

        /// <summary>Apunta y lanza la red si reconoce al asesino. Tiene tiempo de reacción y error, como una persona.</summary>
        private bool TryNet(ref PlayerCommand cmd, float dt)
        {
            if (this.Suspect < 0 || !this.visible[this.Suspect] || this.DistanceTo(this.Suspect) > 11f)
            {
                this.aimTime = 0f;
                return false;
            }
            if (this.aimTime == 0f) this.aimError = this.rng.Range(-this.Skill.BotAimError, this.Skill.BotAimError);
            this.aimTime += dt;
            RoundPlayer p = this.round.Players[this.Suspect];
            float dir = Mathx.Atan2(p.X - this.Self.X, p.Z - this.Self.Z) * Mathx.RadToDeg + this.aimError;
            this.yaw = Mathx.MoveTowardsAngle(this.yaw, dir, 300f * dt);
            cmd.LookYaw = this.yaw;
            // Retrocede mientras apunta.
            cmd.MoveY = this.DistanceTo(this.Suspect) < 4f ? -1f : 0.055f;
            if (this.aimTime > this.Skill.BotAimSeconds && Mathx.Abs(Mathx.DeltaAngle(this.yaw, dir)) < 2f && this.round.CanThrowNet(this.id))
            {
                cmd.Act = true;
                this.aimTime = 0f;
            }
            return true;
        }

        private void CheckStuck(ref PlayerCommand cmd, float dt)
        {
            this.sideLeft -= dt;
            this.stuckTime += dt;
            if (this.stuckTime < 0.8f) return;
            float moved = this.PlanarTo(this.stuckX, this.stuckZ);
            this.stuckTime = 0f;
            this.stuckX = this.Self.X;
            this.stuckZ = this.Self.Z;
            if (moved > 0.35f) return;

            this.stuckCount++;
            if (this.stuckCount == 2) cmd.Jump = true;
            if (this.stuckCount >= 2)
            {
                this.sideLeft = 0.35f;
                this.sideSign = -this.sideSign;
            }
            if (this.stuckCount < 5) return;
            this.GaveUp++;
            this.StartMode(this.Mode == BotBrain.Flee ? BotBrain.Flee : BotBrain.Roam);
        }
    }
}
