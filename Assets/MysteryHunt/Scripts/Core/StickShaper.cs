namespace MysteryHunt.Core
{
    /// <summary>Convierte el arrastre del dedo en una palanca con zona muerta y longitud máxima 1.</summary>
    public sealed class StickShaper
    {
        public float X;
        public float Y;

        public void Set(float dx, float dy, float radius, float deadZone)
        {
            float len = Mathx.Sqrt(dx * dx + dy * dy);
            float amount = radius <= 0f ? 0f : Mathx.InverseLerp(deadZone, 1f, len / radius);
            if (amount <= 0f || len <= 0f)
            {
                this.X = 0f;
                this.Y = 0f;
                return;
            }
            this.X = dx / len * amount;
            this.Y = dy / len * amount;
        }
    }
}
