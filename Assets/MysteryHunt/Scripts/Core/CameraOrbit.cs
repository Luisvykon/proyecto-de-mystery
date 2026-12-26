namespace MysteryHunt.Core
{
    /// <summary>Órbita de la cámara en tercera persona. Unity solo aporta la distancia libre de obstáculos.</summary>
    [System.Serializable]
    public sealed class CameraOrbit
    {
        public float Yaw = 0f;
        public float Pitch = 14f;
        public float MinPitch = -25f;
        public float MaxPitch = 65f;
        public float MaxDistance = 4.6f;
        public float MinDistance = 0.5f;
        public float PivotHeight = 1.45f;
        public float Shoulder = 0.45f;
        public float ReturnRate = 6f;
        public float Distance = 4.6f;

        public float DirX;
        public float DirY;
        public float DirZ;
        public float RightX;
        public float RightZ;

        public void Look(float yawDelta, float pitchDelta)
        {
            this.Yaw = (this.Yaw + yawDelta) % 360f;
            this.Pitch = Mathx.Clamp(this.Pitch + pitchDelta, this.MinPitch, this.MaxPitch);
        }

        /// <summary>Recalcula hacia dónde mira la cámara.</summary>
        public void UpdateAxes()
        {
            float y = this.Yaw * Mathx.DegToRad;
            float p = this.Pitch * Mathx.DegToRad;
            this.DirX = Mathx.Sin(y) * Mathx.Cos(p);
            this.DirY = -Mathx.Sin(p);
            this.DirZ = Mathx.Cos(y) * Mathx.Cos(p);
            this.RightX = Mathx.Cos(y);
            this.RightZ = -Mathx.Sin(y);
        }

        /// <summary>Se acerca de golpe ante una pared (para no atravesarla) y se aleja con suavidad.</summary>
        public void Resolve(float freeDistance, float dt)
        {
            float target = Mathx.Clamp(freeDistance, this.MinDistance, this.MaxDistance);
            if (target < this.Distance) this.Distance = target;
            else this.Distance = Mathx.Lerp(this.Distance, target, Mathx.Damp(this.ReturnRate, dt));
        }
    }
}
