using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Efectos de sonido originales sintetizados al iniciar: no ocupan espacio en el APK.</summary>
    public sealed class GameSounds : MonoBehaviour
    {
        private const int SampleRate = 22050;

        private AudioSource source;
        private AudioClip step;
        private AudioClip jump;
        private AudioClip land;
        private AudioClip use;
        private AudioClip clue;
        private AudioClip goal;
        private AudioClip hide;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            step = Synth("paso", 0.07f, 150f, 80f, 0.75f, 45f);
            jump = Synth("salto", 0.16f, 240f, 520f, 0.08f, 14f);
            land = Synth("caida", 0.14f, 120f, 50f, 0.6f, 26f);
            use = Synth("usar", 0.1f, 380f, 300f, 0.25f, 30f);
            clue = Synth("pista", 0.45f, 660f, 1320f, 0f, 7f);
            hide = Synth("escondite", 0.22f, 190f, 90f, 0.45f, 16f);
            goal = Synth("meta", 0.6f, 440f, 880f, 0f, 5f);
        }

        private static AudioClip Synth(string name, float seconds, float fromHz, float toHz, float noise, float decay)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[count];
            System.Random random = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                phase += Mathf.Lerp(fromHz, toHz, t / seconds) / SampleRate;
                float tone = Mathf.Sin(phase * 2f * Mathf.PI);
                float grain = (float)random.NextDouble() * 2f - 1f;
                float attack = Mathf.Clamp01(t * 300f);
                data[i] = Mathf.Lerp(tone, grain, noise) * attack * Mathf.Exp(-t * decay) * 0.6f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void PlayStep(bool running) { source.PlayOneShot(step, running ? 0.45f : 0.28f); }
        public void PlayJump() { source.PlayOneShot(jump, 0.35f); }
        public void PlayLand() { source.PlayOneShot(land, 0.5f); }
        public void PlayUse() { source.PlayOneShot(use, 0.5f); }
        public void PlayClue() { source.PlayOneShot(clue, 0.5f); }
        public void PlayHide() { source.PlayOneShot(hide, 0.5f); }
        public void PlayGoal() { source.PlayOneShot(goal, 0.4f); }
    }
}
