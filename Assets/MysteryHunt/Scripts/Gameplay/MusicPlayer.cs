using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Música de fondo. Sigue sonando al cambiar de pantalla, cruza suavemente entre piezas
    /// y baja sola cuando alguien habla. Las piezas salen de Herramientas/Musica/componer.py.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const string Menu = "menu";
        public const string Round = "ronda";
        public const string Final = "final";
        public const string Silence = "";

        private const string Key = "mh_musica";
        private const float MenuLevel = 0.5f;
        // Durante el juego queda muy por debajo de pasos y avisos.
        private const float PlayLevel = 0.14f;
        private const float FadeSeconds = 1.6f;

        private static MusicPlayer current;

        private readonly AudioSource[] decks = new AudioSource[2];
        private readonly float[] fades = new float[2];
        private readonly float[] levels = new float[2];
        private int active;
        private string playing = "";
        private float duck = 1f;

        public static bool Enabled { get { return PlayerPrefs.GetInt(Key, 1) == 1; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent()
        {
            current = null;
        }

        public static void SetEnabled(bool value)
        {
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Cambia de pieza. Si ya es la que suena, no hace nada.</summary>
        public static void Play(string track)
        {
            if (current == null)
            {
                GameObject go = new GameObject("Musica");
                DontDestroyOnLoad(go);
                current = go.AddComponent<MusicPlayer>();
            }
            current.Switch(track);
        }

        private void Awake()
        {
            for (int i = 0; i < decks.Length; i++)
            {
                AudioSource deck = gameObject.AddComponent<AudioSource>();
                deck.playOnAwake = false;
                deck.loop = true;
                deck.spatialBlend = 0f;
                deck.volume = 0f;
                deck.priority = 0;
                decks[i] = deck;
            }
        }

        private void Switch(string track)
        {
            if (track == playing) return;
            if (track == Silence)
            {
                playing = Silence;
                return;
            }
            AudioClip clip = Resources.Load<AudioClip>("Musica/" + track);
            if (clip == null)
            {
                Debug.LogWarning("Falta la pieza de música: " + track);
                return;
            }
            playing = track;
            active = 1 - active;
            fades[active] = 0f;
            levels[active] = track == Menu ? MenuLevel : PlayLevel;
            decks[active].clip = clip;
            decks[active].Play();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            duck = Mathf.MoveTowards(duck, DuckTarget(), dt * 3f);
            float master = Enabled ? duck : 0f;
            for (int i = 0; i < decks.Length; i++)
            {
                fades[i] = Mathf.MoveTowards(fades[i], i == active && playing != Silence ? 1f : 0f, dt / FadeSeconds);
                decks[i].volume = Mathf.Sin(fades[i] * Mathf.PI * 0.5f) * levels[i] * master;
                if ((i != active || playing == Silence) && fades[i] <= 0f && decks[i].isPlaying) decks[i].Stop();
            }
        }

        // Casi en silencio mientras se habla, para que la música no entre al micrófono.
        private static float DuckTarget()
        {
            OnlineLink link = OnlineLink.Current;
            if (link == null || link.Voice == null) return 1f;
            if (link.Voice.Talking) return 0.08f;
            return link.Voice.AnyoneTalking ? 0.3f : 1f;
        }
    }
}
