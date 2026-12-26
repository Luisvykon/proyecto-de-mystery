namespace MysteryHunt.Core
{
    /// <summary>Decide qué objeto puede usar un jugador. El servidor aplicará esta misma regla en la Fase 4.</summary>
    public static class InteractionRules
    {
        public const float Radius = 1.9f;

        /// <summary>Puntuación del objeto (menor es mejor) o -1 si no se alcanza. dx, dy, dz van del jugador al objeto.</summary>
        public static float Score(float dx, float dy, float dz, float facingYaw)
        {
            if (Mathx.Abs(dy) > 1.9f) return -1f;
            float dist = Mathx.Sqrt(dx * dx + dz * dz);
            if (dist > InteractionRules.Radius) return -1f;
            if (dist < 0.6f) return dist;
            float angle = Mathx.Abs(Mathx.DeltaAngle(facingYaw, Mathx.Atan2(dx, dz) * Mathx.RadToDeg));
            if (angle > 110f) return -1f;
            return dist + angle * 0.01f;
        }

        /// <summary>Una puerta no se cierra encima de alguien: evita que quede atrapado en el marco.</summary>
        public static bool DoorCanClose(float dx, float dz)
        {
            return dx * dx + dz * dz > 1.05f * 1.05f;
        }
    }
}
