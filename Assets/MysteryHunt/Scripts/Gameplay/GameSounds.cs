using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Efectos de sonido originales sintetizados al iniciar: no ocupan espacio en el APK.</summary>
    public sealed class GameSounds : MonoBehaviour
    {
        private const int SampleRate = 22050;

        private AudioSource source;
        private readonly AudioClip[] steps = new AudioClip[4];
        private int lastStep;
        private AudioClip jump;
        private AudioClip land;
        private AudioClip use;
        private AudioClip clue;
        private AudioClip goal;
        private AudioClip hide;
        private AudioClip strike;
        private AudioClip net;
        private AudioClip alarm;
        private AudioClip win;
        private AudioClip lose;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            for (int i = 0; i < steps.Length; i++) steps[i] = Footfall("paso" + i, 0.11f, 900f + i * 130f, 21 + i);
            jump = Synth("salto", 0.16f, 240f, 520f, 0.08f, 14f);
            land = Footfall("caida", 0.2f, 700f, 40);
            use = Synth("usar", 0.1f, 380f, 300f, 0.25f, 30f);
            clue = Synth("pista", 0.45f, 660f, 1320f, 0f, 7f);
            hide = Synth("escondite", 0.22f, 190f, 90f, 0.45f, 16f);
            strike = Synth("golpe", 0.32f, 420f, 70f, 0.4f, 11f);
            net = Synth("red", 0.28f, 900f, 260f, 0.35f, 12f);
            alarm = Synth("aviso", 0.7f, 520f, 390f, 0f, 4f);
            win = Synth("victoria", 1.2f, 392f, 1046f, 0f, 2.4f);
            lose = Synth("derrota", 1.2f, 330f, 98f, 0.05f, 2.4f);
            goal = Synth("meta", 0.6f, 440f, 880f, 0f, 5f);
        }

        // Suela sobre alfombra: aire filtrado que entra y sale suave, sin tono grave. Un golpe seco cansa y tapa la música.
        private static AudioClip Footfall(string name, float seconds, float brightness, int seed)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            float[] data = new float[count];
            System.Random random = new System.Random(seed);
            float open = 1f - Mathf.Exp(-2f * Mathf.PI * brightness / SampleRate);
            float close = 1f - Mathf.Exp(-2f * Mathf.PI * 260f / SampleRate);
            float a = 0f, b = 0f, low = 0f, peak = 0.0001f;
            for (int i = 0; i < count; i++)
            {
                float x = (float)i / count;
                a += ((float)random.NextDouble() * 2f - 1f - a) * open;
                b += (a - b) * open;
                low += (b - low) * close;
                data[i] = (b - low) * Mathf.Sin(Mathf.PI * Mathf.Pow(x, 0.45f)) * (1f - x);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            for (int i = 0; i < count; i++) data[i] *= 0.6f / peak;
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip NextStep()
        {
            lastStep = (lastStep + Random.Range(1, steps.Length)) % steps.Length;
            return steps[lastStep];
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

        public void PlayStep(bool running) { source.PlayOneShot(NextStep(), running ? 0.2f : 0.11f); }
        public void PlayJump() { source.PlayOneShot(jump, 0.35f); }
        public void PlayLand() { source.PlayOneShot(land, 0.3f); }
        public void PlayUse() { source.PlayOneShot(use, 0.5f); }
        public void PlayClue() { source.PlayOneShot(clue, 0.5f); }
        public void PlayHide() { source.PlayOneShot(hide, 0.5f); }
        /// <summary>Pasos ajenos: se oyen según la distancia y ayudan a saber si alguien viene.</summary>
        public void PlayDistantStep(bool running, float nearness) { source.PlayOneShot(NextStep(), (running ? 0.4f : 0.22f) * nearness * nearness); }
        public void PlayStrike(float nearness) { source.PlayOneShot(strike, 0.7f * nearness); }
        public void PlayNet(float nearness) { source.PlayOneShot(net, 0.6f * nearness); }
        public void PlayAlarm() { source.PlayOneShot(alarm, 0.4f); }
        public void PlayResult(bool won) { source.PlayOneShot(won ? win : lose, 0.55f); }
        public void PlayGoal() { source.PlayOneShot(goal, 0.4f); }
    }
}
