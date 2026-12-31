namespace MysteryHunt.Core
{
    [System.Serializable]
    public sealed class LocomotionConfig
    {
        public float WalkSpeed = 3.6f;
        public float RunSpeed = 6.2f;
        public float Acceleration = 30f;
        public float Deceleration = 38f;
        public float AirControl = 0.4f;
        public float Gravity = 22f;
        public float JumpHeight = 1.2f;
        public float MaxFallSpeed = 24f;
        public float TurnSpeed = 720f;
        /// <summary>Margen para saltar justo después de dejar un borde.</summary>
        public float CoyoteTime = 0.1f;
        /// <summary>Margen para aceptar un salto pulsado justo antes de caer al suelo.</summary>
        public float JumpBuffer = 0.12f;
        public float StaminaSeconds = 5f;
        public float StaminaRegen = 0.9f;
        public float StaminaRegenDelay = 0.7f;
        /// <summary>Si se agota, no se puede volver a correr hasta recuperar esta cantidad.</summary>
        public float StaminaRecover = 1.5f;
        public float CelebrateSeconds = 2.4f;
        public float InteractSeconds = 0.35f;
    }

    [System.Serializable]
    public sealed class LocomotionState
    {
        public float VelX;
        public float VelY;
        public float VelZ;
        public float FacingYaw;
        public float Stamina;
        public float StaminaDelay;
        public float CoyoteLeft;
        public float JumpBufferLeft;
        public float CelebrateLeft;
        public float InteractLeft;
        /// <summary>Multiplica la velocidad. Con más de 1 tampoco se cansa.</summary>
        public float Boost = 1f;
        public bool Exhausted;
        public bool Running;
        public bool Grounded;
        public bool JumpedThisTick;
        public bool LandedThisTick;
    }

    /// <summary>Reglas de movimiento por tick. No conoce a Unity: recibe si hay suelo y devuelve velocidades.</summary>
    public static class LocomotionSimulator
    {
        public static LocomotionState Create(LocomotionConfig cfg, float yaw)
        {
            LocomotionState s = new LocomotionState();
            s.Stamina = cfg.StaminaSeconds;
            s.FacingYaw = yaw;
            s.Grounded = true;
            return s;
        }

        public static void Step(LocomotionState s, LocomotionConfig cfg, PlayerCommand cmd, bool grounded, bool hitCeiling, float dt)
        {
            s.JumpedThisTick = false;
            s.LandedThisTick = grounded && !s.Grounded && s.VelY <= 0f;
            s.Grounded = grounded;

            // La red puede traer cualquier número: la palanca nunca supera longitud 1.
            float mx = Mathx.Clamp(cmd.MoveX, -1f, 1f);
            float my = Mathx.Clamp(cmd.MoveY, -1f, 1f);
            float len = Mathx.Sqrt(mx * mx + my * my);
            if (len > 1f)
            {
                mx /= len;
                my /= len;
                len = 1f;
            }
            bool moving = len > 0.05f;

            LocomotionSimulator.StepStamina(s, cfg, cmd.Run && moving, dt);

            // Dirección en el mundo a partir del giro de la cámara.
            float yawRad = cmd.LookYaw * Mathx.DegToRad;
            float sin = Mathx.Sin(yawRad);
            float cos = Mathx.Cos(yawRad);
            float speed = (s.Running ? cfg.RunSpeed : cfg.WalkSpeed) * s.Boost;
            float targetX = moving ? (mx * cos + my * sin) * speed : 0f;
            float targetZ = moving ? (my * cos - mx * sin) * speed : 0f;

            float rate = moving ? cfg.Acceleration : cfg.Deceleration;
            if (!grounded) rate *= cfg.AirControl;
            float dx = targetX - s.VelX;
            float dz = targetZ - s.VelZ;
            float diff = Mathx.Sqrt(dx * dx + dz * dz);
            float step = rate * dt;
            if (diff <= step || diff < 0.0001f)
            {
                s.VelX = targetX;
                s.VelZ = targetZ;
            }
            else
            {
                s.VelX += dx / diff * step;
                s.VelZ += dz / diff * step;
            }

            if (moving)
            {
                float targetYaw = Mathx.Atan2(targetX, targetZ) * Mathx.RadToDeg;
                s.FacingYaw = Mathx.MoveTowardsAngle(s.FacingYaw, targetYaw, cfg.TurnSpeed * dt);
            }

            LocomotionSimulator.StepVertical(s, cfg, cmd.Jump, grounded, hitCeiling, dt);
            LocomotionSimulator.StepActions(s, cfg, cmd, moving, dt);
        }

        private static void StepStamina(LocomotionState s, LocomotionConfig cfg, bool wantsRun, float dt)
        {
            if (s.Boost > 1f)
            {
                s.Running = wantsRun;
                s.Stamina = cfg.StaminaSeconds;
                s.Exhausted = false;
                return;
            }
            s.Running = wantsRun && !s.Exhausted && s.Stamina > 0f;
            if (s.Running)
            {
                s.Stamina = Mathx.Max(0f, s.Stamina - dt);
                s.StaminaDelay = cfg.StaminaRegenDelay;
                if (s.Stamina <= 0f) s.Exhausted = true;
                return;
            }

            s.StaminaDelay = Mathx.Max(0f, s.StaminaDelay - dt);
            if (s.StaminaDelay <= 0f) s.Stamina = Mathx.Min(cfg.StaminaSeconds, s.Stamina + cfg.StaminaRegen * dt);
            if (s.Stamina >= cfg.StaminaRecover) s.Exhausted = false;
        }

        private static void StepVertical(LocomotionState s, LocomotionConfig cfg, bool jump, bool grounded, bool hitCeiling, float dt)
        {
            s.CoyoteLeft = grounded ? cfg.CoyoteTime : Mathx.Max(0f, s.CoyoteLeft - dt);
            s.JumpBufferLeft = jump ? cfg.JumpBuffer : Mathx.Max(0f, s.JumpBufferLeft - dt);

            if (hitCeiling && s.VelY > 0f) s.VelY = 0f;

            if (s.JumpBufferLeft > 0f && s.CoyoteLeft > 0f)
            {
                s.VelY = Mathx.Sqrt(2f * cfg.Gravity * cfg.JumpHeight);
                s.JumpBufferLeft = 0f;
                s.CoyoteLeft = 0f;
                s.CelebrateLeft = 0f;
                s.JumpedThisTick = true;
            }
            else if (grounded && s.VelY <= 0f)
            {
                // Empuje leve hacia abajo: mantiene el contacto en escalones.
                s.VelY = -2f;
            }
            else
            {
                s.VelY = Mathx.Max(-cfg.MaxFallSpeed, s.VelY - cfg.Gravity * dt);
            }
        }

        private static void StepActions(LocomotionState s, LocomotionConfig cfg, PlayerCommand cmd, bool moving, float dt)
        {
            s.InteractLeft = cmd.Interact ? cfg.InteractSeconds : Mathx.Max(0f, s.InteractLeft - dt);
            s.CelebrateLeft = Mathx.Max(0f, s.CelebrateLeft - dt);
            if (moving || !s.Grounded) s.CelebrateLeft = 0f;
            else if (cmd.Celebrate) s.CelebrateLeft = cfg.CelebrateSeconds;
        }
    }
}
