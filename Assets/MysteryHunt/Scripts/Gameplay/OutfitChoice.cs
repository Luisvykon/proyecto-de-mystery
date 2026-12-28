using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>El personaje elegido en este teléfono. Vale para todos los modos y se recuerda al cerrar el juego.</summary>
    public static class OutfitChoice
    {
        private const string Key = "mh_atuendo";

        public static int Index(CharacterDefinition character)
        {
            string saved = PlayerPrefs.GetString(Key, "");
            for (int i = 0; i < character.outfits.Length; i++)
            {
                if (character.outfits[i].id == saved) return i;
            }
            return 0;
        }

        /// <summary>Los personajes que pueden usar los bots; los de la familia van después de estos.</summary>
        public static int CountForBots(CharacterDefinition character)
        {
            int count = 0;
            while (count < character.outfits.Length && !character.outfits[count].familia) count++;
            return count;
        }

        public static void Save(CharacterDefinition character, int index)
        {
            PlayerPrefs.SetString(Key, character.outfits[index].id);
            PlayerPrefs.Save();
        }
    }
}
