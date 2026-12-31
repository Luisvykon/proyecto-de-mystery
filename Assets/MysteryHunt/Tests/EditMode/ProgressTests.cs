using System.Collections.Generic;
using MysteryHunt.Core;
using MysteryHunt.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace MysteryHunt.Tests
{
    public sealed class ProgressTests
    {
        private static MatchResult Match(bool won, int clues)
        {
            return new MatchResult { Won = won, Survived = won, Clues = clues };
        }

        [Test]
        public void LevelsAskForMoreEachTime()
        {
            Assert.AreEqual(1, Progress.LevelOf(0));
            Assert.AreEqual(1, Progress.LevelOf(99));
            Assert.AreEqual(2, Progress.LevelOf(100));
            Assert.AreEqual(2, Progress.LevelOf(239));
            Assert.AreEqual(3, Progress.LevelOf(240));
            Assert.AreEqual(139, Progress.XpInLevel(239));
        }

        [Test]
        public void RewardsAddUpAndAreGivenOnce()
        {
            ProfileData profile = new ProfileData();
            RewardReport first = Progress.Finish(profile, Match(true, 4), 20261231);
            Assert.AreEqual(first.Coins, profile.coins, "Lo que se muestra es lo que se suma");
            Assert.AreEqual(110, profile.xp);
            Assert.AreEqual(2, first.NewLevel);
            Assert.Contains("primera", profile.achievements);
            Assert.AreEqual(4, profile.stats[Stat.Clues]);

            int before = profile.coins;
            RewardReport second = Progress.Finish(profile, Match(false, 0), 20261231);
            Assert.AreEqual(second.Coins, profile.coins - before);
            foreach (string note in second.Notes) StringAssert.DoesNotContain("primera partida", note);

            // Misiones ya cumplidas no se vuelven a pagar el mismo día.
            for (int i = 0; i < 12; i++) Progress.Finish(profile, Match(true, 5), 20261231);
            for (int i = 0; i < Progress.MissionsPerDay; i++) if (Progress.MissionsOf(20261231)[i].Stat != Stat.Potions) Assert.IsTrue(profile.missionDone[i]);
            foreach (string note in Progress.Finish(profile, Match(true, 5), 20261231).Notes) StringAssert.DoesNotContain("Misión", note);
            Assert.AreEqual(profile.achievements.Count, new HashSet<string>(profile.achievements).Count);
        }

        [Test]
        public void MissionsChangeWithTheDay()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int day = 20270101; day <= 20270131; day++)
            {
                GoalDefinition[] today = Progress.MissionsOf(day);
                Assert.AreEqual(3, new HashSet<string> { today[0].Id, today[1].Id, today[2].Id }.Count);
                Assert.AreEqual(today[0].Id, Progress.MissionsOf(day)[0].Id);
                foreach (GoalDefinition goal in today) seen.Add(goal.Id);
            }
            Assert.AreEqual(Progress.Missions.Length, seen.Count, "En un mes salen todas");

            ProfileData profile = new ProfileData();
            Progress.Finish(profile, Match(true, 9), 20270101);
            Progress.StartDay(profile, 20270102);
            Assert.AreEqual(0, profile.missionProgress[0] + profile.missionProgress[1] + profile.missionProgress[2]);
        }

        [Test]
        public void ShopNeverSellsTwiceNorOnCredit()
        {
            ProfileData profile = new ProfileData { coins = 200 };
            Assert.IsNull(Progress.Buy(profile, "capa", 260));
            Assert.AreEqual(200, profile.coins);
            RewardReport report = Progress.Buy(profile, "corona_papel", 120);
            Assert.AreEqual(80 + report.Coins, profile.coins);
            Assert.AreEqual(50, report.Coins, "Logro de la primera compra");
            Assert.IsNull(Progress.Buy(profile, "corona_papel", 120));
            Assert.IsTrue(Progress.Owns(profile, "detective", 0));
        }

        [Test]
        public void OldProfilesAreRepaired()
        {
            ProfileData profile = new ProfileData { stats = new[] { 7 }, owned = null, missionDone = null, coins = -3 };
            Progress.Normalize(profile);
            Assert.AreEqual(Stat.Count, profile.stats.Length);
            Assert.AreEqual(7, profile.stats[0]);
            Assert.AreEqual(0, profile.coins);
            Assert.IsNotNull(profile.owned);
        }

        [Test]
        public void ShopContentIsComplete()
        {
            CharacterDefinition character = GameContent.LoadCharacter("cazador");
            HashSet<string> ids = new HashSet<string>();
            int free = 0;
            bool shopStarted = false;
            foreach (OutfitDefinition outfit in character.outfits)
            {
                Assert.IsTrue(ids.Add(outfit.id), outfit.id);
                if (outfit.precio == 0) free++;
                shopStarted |= outfit.precio > 0;
                Assert.AreEqual(shopStarted, outfit.precio > 0, "Los de la tienda van al final: " + outfit.id);
            }
            Assert.AreEqual(12, free, "Los personajes de antes siguen gratis");
            foreach (AccessoryDefinition item in character.accessories)
            {
                Assert.IsTrue(ids.Add(item.id), item.id);
                if (item.precio == 0) continue;
                Assert.IsTrue(item.lugar == "cabeza" || item.lugar == "espalda", item.id);
                Assert.IsNotEmpty(item.nombre);
                HashSet<string> painted = new HashSet<string>();
                foreach (SlotColor entry in item.colors) painted.Add(entry.slot);
                foreach (PieceDefinition piece in item.pieces) Assert.IsTrue(painted.Contains(piece.slot), item.id + ": " + piece.slot);
            }
        }

        [Test]
        public void ProfileSurvivesBackupCode()
        {
            string saved = PlayerPrefs.GetString("mh_perfil", "");
            try
            {
                ProfileStore.Finish(Match(true, 3));
                int xp = ProfileStore.Current.xp;
                string code = ProfileStore.ToCode();
                StringAssert.StartsWith("Primero copia", ProfileStore.FromCode("hola"));
                StringAssert.StartsWith("Primero copia", ProfileStore.FromCode("MH1.%%%"));
                StringAssert.StartsWith("Listo", ProfileStore.FromCode(" " + code + "\n"));
                Assert.AreEqual(xp, ProfileStore.Current.xp);
                ProfileStore.Finish(Match(true, 3));
                StringAssert.StartsWith("Ese código tiene menos", ProfileStore.FromCode(code));
            }
            finally
            {
                PlayerPrefs.SetString("mh_perfil", saved);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void GearIsWornAndReplacesTheHat()
        {
            CharacterDefinition character = GameContent.LoadCharacter("cazador");
            Assert.AreEqual("sombrero", Worn(character, "detective", ""));
            Assert.AreEqual("corona_papel,capa", Worn(character, "detective", "corona_papel,capa"));
            Assert.AreEqual("capa,sombrero", Worn(character, "detective", ",capa"));
            Assert.AreEqual("sombrero", Worn(character, "detective", "inventado,"));
            Assert.AreEqual("orejas_zorro,mochila", Worn(character, "mensajera", "orejas_zorro,"));
            // Ni dos sombreros a la vez ni un perfil sin nada guardado.
            Assert.AreEqual("corona_papel", Worn(character, "nocturna", "corona_papel,orejas_zorro"));
            Assert.AreEqual("audifonos", Worn(character, "nocturna", null));
        }

        private static string Worn(CharacterDefinition character, string outfit, string gear)
        {
            List<string> ids = new List<string>();
            foreach (AccessoryDefinition item in Wardrobe.Visible(character, System.Array.Find(character.outfits, o => o.id == outfit), gear)) ids.Add(item.id);
            return string.Join(",", ids.ToArray());
        }
    }
}
