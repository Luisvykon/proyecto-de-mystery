using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Cómo suenan los pasos en este teléfono: alfombra, madera o sin sonido.</summary>
    public static class StepChoice
    {
        public static readonly string[] Folders = { "alfombra", "madera", "" };
        private static readonly string[] Labels = { "Pasos: alfombra", "Pasos: madera", "Pasos: no" };
        private const string Key = "mh_pasos";

        private static int Index { get { return Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Folders.Length - 1); } }
        public static string Folder { get { return Folders[Index]; } }
        public static string Label { get { return Labels[Index]; } }

        public static void Next()
        {
            PlayerPrefs.SetInt(Key, (Index + 1) % Folders.Length);
            PlayerPrefs.Save();
        }
    }
}
