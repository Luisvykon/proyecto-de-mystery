using System;
using System.Text;
using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>El perfil guardado en este teléfono. No hay cuenta ni sale de aquí, salvo que la persona copie su código.</summary>
    public static class ProfileStore
    {
        private const string Key = "mh_perfil";
        private const string DamagedKey = "mh_perfil_danado";
        private const string NameKey = "mh_nombre";
        private const string CodePrefix = "MH1.";

        private static ProfileData current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent()
        {
            current = null;
        }

        public static ProfileData Current
        {
            get
            {
                if (current == null) current = Load();
                Progress.StartDay(current, Today);
                return current;
            }
        }

        public static string PlayerName
        {
            get { return PlayerPrefs.GetString(NameKey, ""); }
            set
            {
                PlayerPrefs.SetString(NameKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Lo que se lleva puesto además del personaje, separado por coma. Así viaja también en línea.</summary>
        public static string Gear { get { return Current.head + "," + Current.back; } }

        private static int Today
        {
            get
            {
                DateTime now = DateTime.Now;
                return now.Year * 10000 + now.Month * 100 + now.Day;
            }
        }

        private static ProfileData Load()
        {
            string saved = PlayerPrefs.GetString(Key, "");
            ProfileData profile = saved.Length > 0 ? Parse(saved) : null;
            // Si no se puede leer, se aparta en vez de perderlo.
            if (profile == null && saved.Length > 0) PlayerPrefs.SetString(DamagedKey, saved);
            return profile ?? new ProfileData();
        }

        private static ProfileData Parse(string json)
        {
            try
            {
                ProfileData profile = JsonUtility.FromJson<ProfileData>(json);
                if (profile != null) Progress.Normalize(profile);
                return profile;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public static RewardReport Finish(MatchResult result)
        {
            RewardReport report = Progress.Finish(Current, result, Today);
            Save();
            return report;
        }

        public static RewardReport Buy(string id, int price)
        {
            RewardReport report = Progress.Buy(Current, id, price);
            if (report != null) Save();
            return report;
        }

        // ---------- respaldo ----------

        /// <summary>Todo el avance en un texto, para pasarlo a otro teléfono o recuperarlo al reinstalar.</summary>
        public static string ToCode()
        {
            return CodePrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(Current)));
        }

        /// <summary>Recupera un código. Nunca cambia un avance mayor por uno menor. Devuelve lo que pasó, para mostrarlo.</summary>
        public static string FromCode(string code)
        {
            code = (code ?? "").Trim();
            ProfileData found = null;
            if (code.StartsWith(CodePrefix, StringComparison.Ordinal))
            {
                try
                {
                    found = Parse(Encoding.UTF8.GetString(Convert.FromBase64String(code.Substring(CodePrefix.Length))));
                }
                catch (FormatException)
                {
                    found = null;
                }
            }
            if (found == null) return "Primero copia el código completo y vuelve a tocar aquí.";
            if (found.xp < Current.xp) return "Ese código tiene menos avance que este teléfono. No cambié nada.";
            foreach (string id in Current.owned)
            {
                if (!found.owned.Contains(id)) found.owned.Add(id);
            }
            current = found;
            Save();
            return "Listo: avance recuperado.";
        }
    }
}
