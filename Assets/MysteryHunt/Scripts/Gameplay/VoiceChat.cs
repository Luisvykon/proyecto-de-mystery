using System.Collections.Generic;
using MysteryHunt.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Voz de la sala. El micrófono solo se enciende mientras se mantiene presionado Hablar; nada se guarda.
    /// </summary>
    public sealed class VoiceChat : MonoBehaviour
    {
        private const int MicSeconds = 2;

        private readonly Dictionary<int, VoiceSpeaker> speakers = new Dictionary<int, VoiceSpeaker>();
        private readonly float[] frame = new float[VoiceCodec.FrameSamples];
        private OnlineLink link;
        private AudioClip microphone;
        private float[] raw;
        private int readAt;
        private int codecIndex;

        public bool Talking { get { return microphone != null; } }

        public void Bind(OnlineLink owner)
        {
            link = owner;
        }

        /// <summary>Empieza a hablar. Devuelve falso si falta el permiso o el teléfono no tiene micrófono.</summary>
        public bool Begin()
        {
            if (Talking) return true;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                return false;
            }
#endif
            if (Microphone.devices.Length == 0) return false;
            microphone = Microphone.Start(null, true, MicSeconds, VoiceCodec.SampleRate);
            if (microphone == null) return false;
            // Algunos teléfonos graban a otra velocidad; cada paquete toma lo que dura una décima de segundo.
            raw = new float[Mathf.CeilToInt(microphone.frequency * (float)VoiceCodec.FrameSamples / VoiceCodec.SampleRate) * microphone.channels];
            readAt = 0;
            codecIndex = 0;
            return true;
        }

        public void End()
        {
            if (!Talking) return;
            Microphone.End(null);
            Destroy(microphone);
            microphone = null;
        }

        private void Update()
        {
            if (!Talking) return;
            int length = microphone.samples;
            int step = raw.Length / microphone.channels;
            int ready = (Microphone.GetPosition(null) - readAt + length) % length;
            while (ready >= step)
            {
                microphone.GetData(raw, readAt);
                readAt = (readAt + step) % length;
                ready -= step;
                for (int i = 0; i < frame.Length; i++)
                {
                    float at = (float)i * step / frame.Length;
                    int a = Mathf.Min((int)at, step - 1);
                    int b = Mathf.Min(a + 1, step - 1);
                    frame[i] = Mathf.Lerp(raw[a * microphone.channels], raw[b * microphone.channels], at - a);
                }
                link.SendVoice(VoiceCodec.Encode(frame, ref codecIndex));
            }
        }

        /// <summary>Paquete del servidor: el primer byte dice quién habla.</summary>
        public void Receive(byte[] packet)
        {
            if (packet.Length < 2 || !VoiceCodec.Decode(packet, 1, frame)) return;
            VoiceSpeaker speaker;
            if (!speakers.TryGetValue(packet[0], out speaker))
            {
                speaker = gameObject.AddComponent<VoiceSpeaker>();
                speakers[packet[0]] = speaker;
            }
            speaker.Push(frame);
        }

        public bool AnyoneTalking
        {
            get
            {
                foreach (KeyValuePair<int, VoiceSpeaker> entry in speakers)
                {
                    if (entry.Value.Active) return true;
                }
                return false;
            }
        }

        /// <summary>Nombres de quienes se están oyendo, o vacío.</summary>
        public string Heard()
        {
            string names = "";
            foreach (KeyValuePair<int, VoiceSpeaker> entry in speakers)
            {
                if (entry.Value.Active) names += (names.Length > 0 ? ", " : "") + link.PlayerName(entry.Key);
            }
            return names;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) End();
        }

        private void OnDestroy()
        {
            End();
        }
    }

    /// <summary>Reproduce la voz de una persona con una pequeña reserva para que no se corte.</summary>
    public sealed class VoiceSpeaker : MonoBehaviour
    {
        private const int Capacity = VoiceCodec.SampleRate * 2;
        private const int StartAfter = VoiceCodec.FrameSamples * 2;
        private const int MaxDelay = VoiceCodec.SampleRate;

        private static readonly float[] Silence = new float[VoiceCodec.FrameSamples * 2];

        private AudioSource source;
        private AudioClip clip;
        private long written;
        private long played;
        private int lastPosition;
        private float idle;

        public bool Active { get; private set; }

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = true;
            clip = AudioClip.Create("voz", Capacity, 1, VoiceCodec.SampleRate, false);
            source.clip = clip;
        }

        public void Push(float[] samples)
        {
            if (!Active)
            {
                Active = true;
                written = 0;
                played = 0;
                lastPosition = 0;
            }
            idle = 0f;
            if (written - played > MaxDelay) return;
            clip.SetData(samples, (int)(written % Capacity));
            written += VoiceCodec.FrameSamples;
            // Silencio por delante: si se tarda el siguiente paquete no se repite lo anterior.
            clip.SetData(Silence, (int)(written % Capacity));
            if (!source.isPlaying && written >= StartAfter)
            {
                source.timeSamples = 0;
                source.Play();
            }
        }

        private void Update()
        {
            if (!Active) return;
            idle += Time.unscaledDeltaTime;
            if (source.isPlaying)
            {
                int position = source.timeSamples;
                played += (position - lastPosition + Capacity) % Capacity;
                lastPosition = position;
            }
            // Terminó de hablar, o fue tan breve que nunca juntó reserva.
            if (played < written && idle < 1f) return;
            source.Stop();
            Active = false;
        }

        private void OnDestroy()
        {
            if (clip != null) Destroy(clip);
        }
    }
}
