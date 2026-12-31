using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using NUnit.Framework;

namespace MysteryHunt.Tests
{
    public sealed class RoundTests
    {
        private const float Dt = 0.02f;
        private static readonly string[] Names = { "a", "b", "c", "d", "e", "f", "g", "h" };

        private static bool Clear(int from, int to) { return true; }
        private static bool Blocked(int from, int to) { return false; }

        /// <summary>Ronda ya empezada, con todos lejos entre sí.</summary>
        private static Round Playing(int localRole, uint seed)
        {
            Round round = new Round(new RoundConfig(), Names, 11, localRole, new Rng(seed));
            for (int i = 0; i < Names.Length; i++) round.Players[i].X = i * 50f;
            Advance(round, round.Config.RevealSeconds + round.Config.GraceSeconds + 0.5f);
            Assert.AreEqual(RoundPhase.Playing, round.Phase);
            return round;
        }

        private static void Advance(Round round, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) round.Tick(Dt);
        }

        private static int Find(Round round, int role)
        {
            for (int i = 0; i < round.Players.Count; i++) if (round.Players[i].Role == role) return i;
            return -1;
        }

        private static void PlaceInFront(Round round, int who, int of, float distance)
        {
            round.Players[of].Facing = 0f;
            round.Players[who].X = round.Players[of].X;
            round.Players[who].Z = round.Players[of].Z + distance;
        }

        [Test]
        public void OneKillerAndOneSheriffAlways()
        {
            int[] killers = new int[Names.Length];
            for (uint seed = 1; seed <= 400; seed++)
            {
                int forced = (int)(seed % 4);
                Round round = new Round(new RoundConfig(), Names, 11, forced, new Rng(seed * 7919u));
                int killer = 0;
                int sheriff = 0;
                foreach (RoundPlayer p in round.Players)
                {
                    if (p.Role == Role.Killer) killer++;
                    if (p.Role == Role.Sheriff) sheriff++;
                    Assert.AreEqual(p.Role == Role.Sheriff, p.HasNet);
                }
                Assert.AreEqual(1, killer);
                Assert.AreEqual(1, sheriff);
                if (forced != Role.None) Assert.AreEqual(forced, round.Players[0].Role);
                else killers[round.KillerIndex()]++;
            }
            foreach (int count in killers) Assert.Greater(count, 0, "A todos les puede tocar ser el asesino");
        }

        [Test]
        public void KillerNeedsRangeSightAndCooldown()
        {
            Round round = Playing(Role.Killer, 3);
            PlaceInFront(round, 2, 0, 1.5f);
            Assert.AreEqual(-1, round.AttackTarget(0, 0f, Blocked), "No atraviesa paredes");
            round.Players[2].Hidden = true;
            Assert.AreEqual(-1, round.AttackTarget(0, 0f, Clear), "No alcanza a quien está escondido");
            round.Players[2].Hidden = false;
            Assert.IsTrue(round.Act(0, 0f, Clear));
            Assert.IsFalse(round.Players[2].Alive);
            PlaceInFront(round, 3, 0, 1.5f);
            Assert.IsFalse(round.Act(0, 0f, Clear), "Debe esperar entre ataques");
            Assert.IsTrue(round.Players[3].Alive);
        }

        [Test]
        public void NobodyIsAttackedDuringGrace()
        {
            Round round = new Round(new RoundConfig(), Names, 11, Role.Killer, new Rng(3));
            PlaceInFront(round, 2, 0, 1f);
            Assert.IsFalse(round.Act(0, 0f, Clear));
            Advance(round, round.Config.RevealSeconds + 1f);
            Assert.IsFalse(round.Act(0, 0f, Clear));
            Assert.IsTrue(round.Players[2].Alive);
        }

        [Test]
        public void KillerWinsWhenAloneAndTimeoutSavesTheRest()
        {
            Round round = Playing(Role.Killer, 5);
            for (int i = 1; i < Names.Length; i++)
            {
                PlaceInFront(round, i, 0, 1.2f);
                Assert.IsTrue(round.Act(0, 0f, Clear));
                if (round.Phase == RoundPhase.Playing) Advance(round, round.Config.AttackCooldown + 0.1f);
            }
            Assert.AreEqual(Role.Killer, round.Winner);

            Round slow = Playing(Role.Killer, 5);
            Advance(slow, slow.Config.PlaySeconds);
            Assert.AreEqual(RoundPhase.Ended, slow.Phase);
            Assert.AreEqual(Role.Innocent, slow.Winner);
        }

        [Test]
        public void NetCapturesKillerButCostsTheBadgeWithAnInnocent()
        {
            Round round = Playing(Role.Sheriff, 9);
            int killer = round.KillerIndex();
            PlaceInFront(round, killer, 0, 8f);
            Assert.AreEqual(-1, round.NetTarget(0, 40f, Clear), "Hay que apuntar");
            Assert.IsTrue(round.Act(0, 0f, Clear));
            Assert.AreEqual(Role.Innocent, round.Winner);

            Round mistake = Playing(Role.Sheriff, 9);
            int innocent = Find(mistake, Role.Innocent);
            PlaceInFront(mistake, innocent, 0, 6f);
            mistake.Act(0, 0f, Clear);
            Assert.IsTrue(mistake.Players[innocent].Alive);
            Assert.IsFalse(mistake.Players[0].HasNet);
            Assert.IsTrue(mistake.NetOnFloor);
            Advance(mistake, 1f);
            Assert.IsTrue(mistake.NetOnFloor, "Quien falló no la recupera");
            mistake.Players[innocent].X = mistake.NetX;
            mistake.Players[innocent].Z = mistake.NetZ;
            Advance(mistake, 0.1f);
            Assert.AreEqual(Role.Sheriff, mistake.Players[innocent].Role);
            Assert.IsFalse(mistake.NetOnFloor);
        }

        [Test]
        public void KillerCannotAddCluesAndCaseSolvesOnce()
        {
            Round round = Playing(Role.Killer, 4);
            round.Events.Clear();
            round.AddClue(0);
            Assert.AreEqual(0, round.CluesFound);
            for (int i = 0; i < 11; i++) round.AddClue(1);
            int solved = 0;
            foreach (RoundEvent e in round.Events) if (e.Type == RoundEventType.CaseSolved) solved++;
            Assert.AreEqual(1, solved);
        }

        [Test]
        public void EachLevelIsHarder()
        {
            RoundConfig easy = RoundConfig.ForLevel(RoundConfig.Easy);
            RoundConfig normal = RoundConfig.ForLevel(RoundConfig.Normal);
            RoundConfig hard = RoundConfig.ForLevel(RoundConfig.Hard);
            Assert.Less(easy.CluesNeeded, normal.CluesNeeded);
            Assert.Less(normal.CluesNeeded, hard.CluesNeeded);
            Assert.Less(easy.BotChaseSpeed, normal.BotChaseSpeed);
            Assert.Less(normal.BotChaseSpeed, hard.BotChaseSpeed);
            // Un APK anterior no manda nivel: se queda como estaba.
            Assert.AreEqual(hard.CluesNeeded, RoundConfig.ForLevel(0).CluesNeeded);
        }

        [Test]
        public void PotionsArePickedDrunkAndEnd()
        {
            Round round = new Round(new RoundConfig(), Names, 11, Role.Killer, new Rng(3));
            round.PlacePotions(new NavGraph(GameContent.LoadRoutes("mansion")), new Rng(9));
            Assert.AreEqual(Potion.OnFloor, round.Potions.Count);
            for (int i = 0; i < round.Players.Count; i++) round.Players[i].X = 500f + i * 20f;
            while (round.Phase == RoundPhase.Reveal) round.Tick(0.1f);

            RoundPlayer me = round.Players[0];
            PotionSpot spot = round.Potions[0];
            Assert.AreEqual(Potion.Speed, spot.Kind);
            me.X = spot.X;
            me.Y = spot.Y;
            me.Z = spot.Z;
            round.Tick(0.02f);
            Assert.AreEqual(Potion.Speed, me.Potion);
            Assert.AreEqual(Potion.None, spot.Kind);
            Assert.AreEqual(1f, round.BoostOf(0), "Guardada todavía no hace nada");
            me.X = 500f;
            Assert.IsTrue(round.Drink(0));
            Assert.IsFalse(round.Drink(0));
            Assert.Greater(round.BoostOf(0), 1f);
            for (float t = 0f; t < 29f; t += 0.1f) round.Tick(0.1f);
            Assert.Greater(round.BoostOf(0), 1f);
            for (float t = 0f; t < 2f; t += 0.1f) round.Tick(0.1f);
            Assert.AreEqual(1f, round.BoostOf(0));

            // Un escudo detiene un golpe, y atacar termina lo invisible.
            RoundPlayer other = round.Players[1];
            me.Potion = Potion.Invisible;
            other.Potion = Potion.Shield;
            Assert.IsTrue(round.Drink(0));
            Assert.IsTrue(round.Drink(1));
            Assert.IsTrue(me.Invisible);
            other.X = me.X;
            other.Y = me.Y;
            other.Z = me.Z + 1f;
            Assert.IsTrue(round.Act(0, 0f, delegate { return true; }));
            Assert.IsTrue(other.Alive);
            Assert.IsFalse(me.Invisible);
            while (me.Cooldown > 0f) round.Tick(0.1f);
            Assert.IsTrue(round.Act(0, 0f, delegate { return true; }));
            Assert.IsFalse(other.Alive);
        }

        [Test]
        public void MinutesStayBetweenThreeAndFive()
        {
            Assert.AreEqual(3f, RoundConfig.ClampMinutes(1f));
            Assert.AreEqual(4f, RoundConfig.ClampMinutes(4f));
            Assert.AreEqual(5f, RoundConfig.ClampMinutes(60f));
        }

        [Test]
        public void RoutesConnectTheWholeMansion()
        {
            MapDefinition map = GameContent.LoadMap("mansion");
            NavGraph nav = new NavGraph(GameContent.LoadRoutes("mansion"));
            HashSet<string> ids = new HashSet<string>();
            foreach (InteractableDefinition item in map.interactables) ids.Add(item.id);
            foreach (string door in nav.Data.doors) Assert.IsTrue(ids.Contains(door), door);

            List<int> path = new List<int>();
            foreach (RouteTarget target in nav.Data.targets)
            {
                Assert.IsTrue(ids.Contains(target.id), target.id);
                Assert.IsTrue(nav.FindPath(0, target.node, -1, path), target.id);
                Assert.AreEqual(target.node, path[path.Count - 1]);
            }
            int needed = 0;
            foreach (InteractableDefinition item in map.interactables) if (item.type == "hide" || item.type == "inspect") needed++;
            Assert.AreEqual(needed, nav.Data.targets.Length, "Corre Herramientas/Mapas/rutas.py");
        }

        [Test]
        public void BotsFinishWholeMatches()
        {
            MapDefinition map = GameContent.LoadMap("mansion");
            RouteDefinition routes = GameContent.LoadRoutes("mansion");
            for (uint seed = 1; seed <= 4; seed++)
            {
                BotArena arena = new BotArena(map, routes, seed * 7919u);
                arena.Run();
                Assert.AreEqual(RoundPhase.Ended, arena.Round.Phase);
                Assert.Greater(arena.Round.CluesFound, 0, "Los bots investigan");
            }
        }

        /// <summary>Mansión simplificada: se camina por las rutas, las puertas están abiertas y se ve dentro de cada cuarto.</summary>
        private sealed class BotArena : IBotWorld
        {
            public readonly Round Round;
            private readonly MapDefinition map;
            private readonly NavGraph nav;
            private readonly BotBrain[] brains = new BotBrain[Names.Length];
            private readonly LocomotionState[] states = new LocomotionState[Names.Length];
            private readonly bool[] done;
            private readonly float[] working = new float[Names.Length];
            private readonly LocomotionConfig config = new LocomotionConfig();

            public BotArena(MapDefinition map, RouteDefinition routes, uint seed)
            {
                this.map = map;
                nav = new NavGraph(routes);
                done = new bool[routes.targets.Length];
                Round = new Round(new RoundConfig(), Names, 11, Role.None, new Rng(seed));
                for (int i = 0; i < Names.Length; i++)
                {
                    float[] at = map.spawns[i].pos;
                    Round.Players[i].X = at[0];
                    Round.Players[i].Y = at[1];
                    Round.Players[i].Z = at[2];
                    states[i] = LocomotionSimulator.Create(config, 0f);
                    brains[i] = new BotBrain(i, nav, Round, this, new Rng(seed + (uint)i + 1u));
                }
            }

            public bool CanSee(int from, int to) { return ZoneOf(from) == ZoneOf(to); }
            public bool DoorIsOpen(int door) { return true; }
            public bool TargetUsed(int target) { return done[target]; }

            public int ZoneOf(int player)
            {
                RoundPlayer p = Round.Players[player];
                return ZoneRules.Find(map.zones, p.X, p.Y, p.Z);
            }

            private int TargetNear(RoundPlayer p)
            {
                for (int i = 0; i < nav.Data.targets.Length; i++)
                {
                    float[] at = nav.Data.targets[i].pos;
                    float dx = at[0] - p.X;
                    float dz = at[2] - p.Z;
                    if (dx * dx + dz * dz < 0.25f && Mathx.Abs(at[1] - p.Y) < 1f) return i;
                }
                return -1;
            }

            public void Run()
            {
                BotBody body = new BotBody();
                for (int tick = 0; tick < 20000 && Round.Phase != RoundPhase.Ended; tick++)
                {
                    for (int i = 0; i < Names.Length; i++) if (Round.Players[i].Alive) Step(i, tick, body);
                    Round.Tick(Dt);
                    foreach (RoundEvent e in Round.Events) foreach (BotBrain brain in brains) brain.Notify(e);
                    Round.Events.Clear();
                }
            }

            private void Step(int i, int tick, BotBody body)
            {
                RoundPlayer p = Round.Players[i];
                LocomotionState s = states[i];
                int near = TargetNear(p);
                body.Reachable = near >= 0 ? nav.Data.targets[near].id : "";
                body.Investigating = working[i] > 0f;
                body.Speed = Mathx.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ);
                PlayerCommand cmd = brains[i].Next(tick, body, Dt);

                if (p.Hidden)
                {
                    if (cmd.Interact) p.Hidden = false;
                    return;
                }
                LocomotionSimulator.Step(s, config, cmd, true, false, Dt);
                p.X += s.VelX * Dt;
                p.Z += s.VelZ * Dt;
                p.Y = nav.Y(nav.Nearest(p.X, p.Y, p.Z, -1));
                p.Facing = s.FacingYaw;

                if (working[i] > 0f)
                {
                    working[i] -= Dt;
                    if (working[i] <= 0f && near >= 0 && !done[near] && p.Role != Role.Killer)
                    {
                        done[near] = true;
                        Round.AddClue(i);
                    }
                }
                else if (cmd.Interact && near >= 0)
                {
                    if (nav.Data.targets[near].type == "inspect") working[i] = 2f;
                    else if (p.Role != Role.Killer) p.Hidden = true;
                }
                if (cmd.Act) Round.Act(i, cmd.LookYaw, CanSee);
            }
        }
    }
}
