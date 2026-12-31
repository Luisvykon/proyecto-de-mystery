using System.Collections.Generic;

namespace MysteryHunt.Core
{
    /// <summary>Lo que se cuenta de cada jugador. El orden no cambia: así se guarda en el teléfono; lo nuevo va al final.</summary>
    public static class Stat
    {
        public const int Played = 0;
        public const int Won = 1;
        public const int Clues = 2;
        public const int Potions = 3;
        /// <summary>Terminar en pie siendo inocente o sheriff.</summary>
        public const int Survived = 4;
        public const int Eliminated = 5;
        public const int Captured = 6;
        public const int KillerWins = 7;
        public const int Online = 8;
        public const int Count = 9;
        /// <summary>Estos dos no se guardan: salen del perfil.</summary>
        public const int Level = 100;
        public const int Bought = 101;
    }

    /// <summary>El avance de una persona. Se guarda completo en su teléfono.</summary>
    [System.Serializable]
    public sealed class ProfileData
    {
        public int coins;
        public int xp;
        public int[] stats = new int[Stat.Count];
        /// <summary>Artículos comprados, por su id. Los gratuitos no se anotan.</summary>
        public List<string> owned = new List<string>();
        public List<string> achievements = new List<string>();
        public string head = "";
        public string back = "";
        /// <summary>Día de las misiones, como 20261231.</summary>
        public int day;
        public int[] missionProgress = new int[Progress.MissionsPerDay];
        public bool[] missionDone = new bool[Progress.MissionsPerDay];
    }

    /// <summary>Una partida terminada, vista por quien juega en este teléfono.</summary>
    public sealed class MatchResult
    {
        public bool Won;
        public bool Survived;
        public bool Killer;
        public bool Online;
        public int Clues;
        public int Potions;
        public int Eliminated;
        public int Captured;

        public int Of(int stat)
        {
            switch (stat)
            {
                case Stat.Played: return 1;
                case Stat.Won: return Won ? 1 : 0;
                case Stat.Clues: return Clues;
                case Stat.Potions: return Potions;
                case Stat.Survived: return Survived ? 1 : 0;
                case Stat.Eliminated: return Eliminated;
                case Stat.Captured: return Captured;
                case Stat.KillerWins: return Won && Killer ? 1 : 0;
                case Stat.Online: return Online ? 1 : 0;
            }
            return 0;
        }
    }

    /// <summary>Lo que dejó una partida, para mostrarlo al final.</summary>
    public sealed class RewardReport
    {
        public int Coins;
        public int Xp;
        public int NewLevel;
        public List<string> Notes = new List<string>();
    }

    /// <summary>Una meta con premio: misión del día o logro.</summary>
    public sealed class GoalDefinition
    {
        public readonly string Id;
        public readonly string Text;
        public readonly int Stat;
        public readonly int Target;
        public readonly int Coins;

        public GoalDefinition(string id, string text, int stat, int target, int coins)
        {
            Id = id;
            Text = text;
            Stat = stat;
            Target = target;
            Coins = coins;
        }
    }

    /// <summary>
    /// Monedas, niveles, misiones y logros. Las monedas solo se ganan jugando, los precios están a la vista y nada
    /// de lo que se compra da ventaja en la partida: no hay dinero real, premios al azar ni cajas sorpresa.
    /// </summary>
    public static class Progress
    {
        public const int MissionsPerDay = 3;
        public const int CoinsPerLevel = 50;

        public static readonly GoalDefinition[] Missions =
        {
            new GoalDefinition("juega2", "Termina 2 partidas", Stat.Played, 2, 40),
            new GoalDefinition("rastros5", "Investiga 5 rastros", Stat.Clues, 5, 40),
            new GoalDefinition("gana1", "Gana una partida", Stat.Won, 1, 50),
            new GoalDefinition("pocion3", "Toma 3 pociones", Stat.Potions, 3, 40),
            new GoalDefinition("enpie1", "Termina en pie sin ser el asesino", Stat.Survived, 1, 50),
            new GoalDefinition("juega3", "Termina 3 partidas", Stat.Played, 3, 60),
            new GoalDefinition("rastros8", "Investiga 8 rastros", Stat.Clues, 8, 60),
            new GoalDefinition("gana2", "Gana 2 partidas", Stat.Won, 2, 80),
            new GoalDefinition("pocion5", "Toma 5 pociones", Stat.Potions, 5, 60)
        };

        public static readonly GoalDefinition[] Achievements =
        {
            new GoalDefinition("primera", "Termina tu primera partida", Stat.Played, 1, 50),
            new GoalDefinition("diez", "Termina 10 partidas", Stat.Played, 10, 100),
            new GoalDefinition("cincuenta", "Termina 50 partidas", Stat.Played, 50, 300),
            new GoalDefinition("gana", "Gana 5 partidas", Stat.Won, 5, 100),
            new GoalDefinition("gana25", "Gana 25 partidas", Stat.Won, 25, 300),
            new GoalDefinition("rastros", "Investiga 20 rastros", Stat.Clues, 20, 80),
            new GoalDefinition("rastros100", "Investiga 100 rastros", Stat.Clues, 100, 250),
            new GoalDefinition("pociones", "Toma 15 pociones", Stat.Potions, 15, 80),
            new GoalDefinition("enpie", "Termina en pie 10 veces", Stat.Survived, 10, 150),
            new GoalDefinition("red", "Atrapa al asesino", Stat.Captured, 1, 80),
            new GoalDefinition("red5", "Atrapa al asesino 5 veces", Stat.Captured, 5, 200),
            new GoalDefinition("asesino", "Gana siendo el asesino", Stat.KillerWins, 1, 80),
            new GoalDefinition("familia", "Juega en línea", Stat.Online, 1, 80),
            new GoalDefinition("familia10", "Juega en línea 10 veces", Stat.Online, 10, 200),
            new GoalDefinition("nivel5", "Llega al nivel 5", Stat.Level, 5, 150),
            new GoalDefinition("estreno", "Compra algo en la tienda", Stat.Bought, 1, 50)
        };

        /// <summary>Repara un perfil de una versión anterior o incompleto, sin perder lo que trae.</summary>
        public static void Normalize(ProfileData profile)
        {
            if (profile.stats == null) profile.stats = new int[0];
            if (profile.stats.Length < Stat.Count) System.Array.Resize(ref profile.stats, Stat.Count);
            if (profile.owned == null) profile.owned = new List<string>();
            if (profile.achievements == null) profile.achievements = new List<string>();
            if (profile.head == null) profile.head = "";
            if (profile.back == null) profile.back = "";
            if (profile.missionProgress == null || profile.missionProgress.Length != MissionsPerDay) profile.missionProgress = new int[MissionsPerDay];
            if (profile.missionDone == null || profile.missionDone.Length != MissionsPerDay) profile.missionDone = new bool[MissionsPerDay];
            if (profile.coins < 0) profile.coins = 0;
            if (profile.xp < 0) profile.xp = 0;
        }

        // ---------- niveles ----------

        /// <summary>Experiencia para pasar de este nivel al siguiente: cada uno pide un poco más.</summary>
        public static int XpToNext(int level) { return 100 + (level - 1) * 40; }

        public static int LevelOf(int xp)
        {
            int level = 1;
            while (xp >= XpToNext(level))
            {
                xp -= XpToNext(level);
                level++;
            }
            return level;
        }

        /// <summary>Experiencia acumulada dentro del nivel actual.</summary>
        public static int XpInLevel(int xp)
        {
            int level = 1;
            while (xp >= XpToNext(level))
            {
                xp -= XpToNext(level);
                level++;
            }
            return xp;
        }

        // ---------- misiones ----------

        /// <summary>Las tres misiones de un día. Son las mismas para toda la familia.</summary>
        public static GoalDefinition[] MissionsOf(int day)
        {
            // La lista va en grupos de tres; de cada grupo sale una, así nunca se repiten.
            GoalDefinition[] today = new GoalDefinition[MissionsPerDay];
            int group = Missions.Length / MissionsPerDay;
            Rng rng = new Rng((uint)day * 2654435761u + 1u);
            for (int i = 0; i < MissionsPerDay; i++) today[i] = Missions[i * group + rng.Index(group)];
            return today;
        }

        public static void StartDay(ProfileData profile, int day)
        {
            if (profile.day == day) return;
            profile.day = day;
            profile.missionProgress = new int[MissionsPerDay];
            profile.missionDone = new bool[MissionsPerDay];
        }

        // ---------- partidas ----------

        public static RewardReport Finish(ProfileData profile, MatchResult result, int day)
        {
            RewardReport report = new RewardReport();
            int before = LevelOf(profile.xp);
            StartDay(profile, day);
            for (int i = 0; i < Stat.Count; i++) profile.stats[i] += result.Of(i);

            report.Coins = 20 + (result.Won ? 25 : 0) + (result.Survived ? 10 : 0) + result.Clues * 3 + (result.Online ? 10 : 0);
            report.Xp = 40 + (result.Won ? 40 : 0) + (result.Survived ? 10 : 0) + result.Clues * 5 + result.Captured * 20 + result.Eliminated * 5;
            profile.xp += report.Xp;

            GoalDefinition[] today = MissionsOf(day);
            for (int i = 0; i < today.Length; i++)
            {
                if (profile.missionDone[i]) continue;
                profile.missionProgress[i] += result.Of(today[i].Stat);
                if (profile.missionProgress[i] < today[i].Target) continue;
                profile.missionProgress[i] = today[i].Target;
                profile.missionDone[i] = true;
                report.Coins += today[i].Coins;
                report.Notes.Add("Misión: " + today[i].Text + " (+" + today[i].Coins + ")");
            }

            int after = LevelOf(profile.xp);
            if (after > before)
            {
                report.NewLevel = after;
                report.Coins += (after - before) * CoinsPerLevel;
            }
            profile.coins += report.Coins;
            ClaimAchievements(profile, report);
            return report;
        }

        public static int Value(ProfileData profile, int stat)
        {
            if (stat == Stat.Level) return LevelOf(profile.xp);
            if (stat == Stat.Bought) return profile.owned.Count;
            return profile.stats[stat];
        }

        private static void ClaimAchievements(ProfileData profile, RewardReport report)
        {
            foreach (GoalDefinition goal in Achievements)
            {
                if (profile.achievements.Contains(goal.Id) || Value(profile, goal.Stat) < goal.Target) continue;
                profile.achievements.Add(goal.Id);
                profile.coins += goal.Coins;
                report.Coins += goal.Coins;
                report.Notes.Add("Logro: " + goal.Text + " (+" + goal.Coins + ")");
            }
        }

        // ---------- tienda ----------

        public static bool Owns(ProfileData profile, string id, int price) { return price <= 0 || profile.owned.Contains(id); }

        /// <summary>Compra si alcanza y no se tenía. Devuelve null si no se compró; si no, lo que se ganó de paso.</summary>
        public static RewardReport Buy(ProfileData profile, string id, int price)
        {
            if (Owns(profile, id, price) || profile.coins < price) return null;
            profile.coins -= price;
            profile.owned.Add(id);
            RewardReport report = new RewardReport();
            ClaimAchievements(profile, report);
            return report;
        }
    }
}
