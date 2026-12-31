using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Dificultad elegida en este teléfono. Empieza en Fácil y se recuerda.</summary>
    public static class LevelChoice
    {
        public static readonly string[] Names = { "Fácil", "Normal", "Difícil" };
        private const string Key = "mh_nivel";

        public static int Level
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(Key, RoundConfig.Easy), RoundConfig.Easy, RoundConfig.Hard); }
            set
            {
                PlayerPrefs.SetInt(Key, value);
                PlayerPrefs.Save();
            }
        }

        public static string Name { get { return Names[Level - 1]; } }
    }
}
