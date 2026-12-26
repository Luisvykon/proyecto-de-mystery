namespace MysteryHunt.Core
{
    /// <summary>Registrar un lugar toma tiempo: hay que quedarse quieto y cerca hasta terminar.</summary>
    [System.Serializable]
    public sealed class InvestigationState
    {
        /// <summary>Margen para soltar la palanca después de tocar Investigar.</summary>
        public const float MoveGrace = 0.3f;

        public bool Active;
        public float Elapsed;
        public float Needed;
        public float Moving;

        public float Fraction
        {
            get { return this.Needed <= 0f ? 1f : Mathx.Clamp01(this.Elapsed / this.Needed); }
        }

        public void Begin(float seconds)
        {
            this.Active = true;
            this.Elapsed = 0f;
            this.Moving = 0f;
            this.Needed = Mathx.Max(0f, seconds);
        }

        public void Cancel()
        {
            this.Active = false;
            this.Elapsed = 0f;
        }

        /// <summary>Avanza un tick. Devuelve verdadero al terminar.</summary>
        public bool Tick(bool still, bool inReach, float dt)
        {
            if (!this.Active) return false;
            this.Moving = still ? 0f : this.Moving + dt;
            if (!inReach || this.Moving > InvestigationState.MoveGrace)
            {
                this.Cancel();
                return false;
            }
            this.Elapsed += dt;
            if (this.Elapsed < this.Needed) return false;
            this.Active = false;
            return true;
        }
    }
}
