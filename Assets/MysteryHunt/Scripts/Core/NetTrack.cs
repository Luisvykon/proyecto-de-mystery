namespace MysteryHunt.Core
{
    /// <summary>Un momento de otro jugador, según el servidor.</summary>
    public struct NetSample
    {
        public float Time;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public float VelX;
        public float VelZ;
        public int Flags;
    }

    /// <summary>
    /// Suaviza a los demás jugadores: guarda las últimas fotos y los dibuja un poco en el pasado,
    /// siempre entre dos posiciones reales. Así no brincan aunque la red varíe.
    /// </summary>
    public sealed class NetTrack
    {
        private const int Size = 16;
        private const float SnapDistance = 3f;

        private readonly NetSample[] samples = new NetSample[NetTrack.Size];
        private int count = 0;

        public void Add(NetSample sample)
        {
            if (this.count > 0 && sample.Time <= this.samples[(this.count - 1) % NetTrack.Size].Time) return;
            this.samples[this.count % NetTrack.Size] = sample;
            this.count++;
        }

        public bool Read(float time, out NetSample result)
        {
            result = new NetSample();
            if (this.count == 0) return false;
            int newest = this.count - 1;
            int oldest = this.count > NetTrack.Size ? this.count - NetTrack.Size : 0;
            NetSample b = this.samples[newest % NetTrack.Size];
            if (time >= b.Time)
            {
                // Sin noticias nuevas: sigue de largo un instante y luego espera.
                float ahead = Mathx.Min(time - b.Time, 0.12f);
                result = b;
                result.X += b.VelX * ahead;
                result.Z += b.VelZ * ahead;
                return true;
            }
            for (int i = newest - 1; i >= oldest; i--)
            {
                NetSample a = this.samples[i % NetTrack.Size];
                if (a.Time <= time)
                {
                    float k = Mathx.InverseLerp(a.Time, b.Time, time);
                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float dz = b.Z - a.Z;
                    result = k < 0.5f ? a : b;
                    // Un salto grande (salir de un escondite) no se arrastra por toda la casa.
                    if (dx * dx + dy * dy + dz * dz > NetTrack.SnapDistance * NetTrack.SnapDistance) return true;
                    result.X = a.X + dx * k;
                    result.Y = a.Y + dy * k;
                    result.Z = a.Z + dz * k;
                    result.Yaw = a.Yaw + Mathx.DeltaAngle(a.Yaw, b.Yaw) * k;
                    return true;
                }
                b = a;
            }
            result = b;
            return true;
        }
    }

    /// <summary>Relaciona el reloj del teléfono con el del servidor a partir de cuándo llegan las fotos.</summary>
    public sealed class NetClock
    {
        private bool ready = false;
        private float offset = 0f;

        public void Observe(float localTime, float serverTime)
        {
            float sample = localTime - serverTime;
            if (!this.ready || Mathx.Abs(sample - this.offset) > 1f) this.offset = sample;
            else if (sample < this.offset) this.offset = this.offset + (sample - this.offset) * 0.3f;
            else this.offset = this.offset + (sample - this.offset) * 0.03f;
            this.ready = true;
        }

        public float ServerTime(float localTime) { return localTime - this.offset; }
    }
}
