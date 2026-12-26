namespace MysteryHunt.Core
{
    /// <summary>Articulaciones del personaje. El orden coincide con los huesos del archivo JSON.</summary>
    public static class BodyJoint
    {
        public const int Hips = 0;
        public const int Torso = 1;
        public const int Head = 2;
        public const int ArmL = 3;
        public const int ForearmL = 4;
        public const int ArmR = 5;
        public const int ForearmR = 6;
        public const int LegL = 7;
        public const int ShinL = 8;
        public const int LegR = 9;
        public const int ShinR = 10;
        public const int Count = 11;
    }

    /// <summary>
    /// Animación por código: caminar, correr, saltar, caer, aterrizar, usar, celebrar y reposo.
    /// No necesita clips ni Animator, así que doce personajes cuestan muy poco en un teléfono modesto.
    /// </summary>
    public sealed class CharacterPoser
    {
        /// <summary>Ángulos X, Y, Z en grados por articulación.</summary>
        public float[] Angles = new float[33];
        public float HipsOffset;
        /// <summary>Verdadero en el cuadro en que un pie toca el suelo (para el sonido de pasos).</summary>
        public bool Footstep;

        private float[] target = new float[33];
        private float phase = 0f;
        private float time = 0f;
        private float landLeft = 0f;
        private float hipsTarget = 0f;
        private int lastHalf = 0;

        private void Set(int joint, float x, float y, float z)
        {
            this.target[joint * 3] = x;
            this.target[joint * 3 + 1] = y;
            this.target[joint * 3 + 2] = z;
        }

        public void NotifyLanded() { this.landLeft = 0.22f; }

        public void Tick(LocomotionState s, LocomotionConfig cfg, float dt)
        {
            this.time += dt;
            this.landLeft = Mathx.Max(0f, this.landLeft - dt);
            this.Footstep = false;

            float speed = Mathx.Sqrt(s.VelX * s.VelX + s.VelZ * s.VelZ);
            float walk = Mathx.Clamp01(speed / cfg.WalkSpeed);
            float run = Mathx.InverseLerp(cfg.WalkSpeed, cfg.RunSpeed, speed);

            if (s.CelebrateLeft > 0f) this.PoseCelebrate();
            else if (!s.Grounded) this.PoseAir(s.VelY);
            else this.PoseGround(speed, walk, run, dt);

            if (s.InteractLeft > 0f)
            {
                this.Set(BodyJoint.ArmR, -82f, -8f, 0f);
                this.Set(BodyJoint.ForearmR, -12f, 0f, 0f);
            }

            float blend = Mathx.Damp(s.Grounded && walk > 0.1f ? 28f : 15f, dt);
            for (int i = 0; i < this.Angles.Length; i++)
            {
                this.Angles[i] += (this.target[i] - this.Angles[i]) * blend;
            }
            this.HipsOffset += (this.hipsTarget - this.HipsOffset) * blend;
        }

        private void PoseGround(float speed, float walk, float run, float dt)
        {
            float stride = Mathx.Lerp(1.7f, 2.9f, run);
            this.phase += speed * dt / stride * 2f * Mathx.Pi;
            if (this.phase > 2f * Mathx.Pi) this.phase -= 2f * Mathx.Pi;

            int half = this.phase > Mathx.Pi ? 1 : 0;
            if (half != this.lastHalf)
            {
                this.lastHalf = half;
                this.Footstep = walk > 0.25f;
            }

            float sin = Mathx.Sin(this.phase);
            float cos = Mathx.Cos(this.phase);
            float leg = 30f * walk + 18f * run;
            float arm = 26f * walk + 24f * run;
            float knee = 34f * walk + 44f * run;
            float breathe = Mathx.Sin(this.time * 1.9f);
            float idle = 1f - walk;

            this.Set(BodyJoint.Hips, 0f, sin * 6f * walk, 0f);
            this.Set(BodyJoint.Torso, 3f * walk + 9f * run + breathe * 1.2f * idle, -sin * 9f * walk, 0f);
            this.Set(BodyJoint.Head, -2f * walk - 6f * run + breathe * 0.8f * idle, Mathx.Sin(this.time * 0.55f) * 9f * idle, 0f);

            this.Set(BodyJoint.LegL, -sin * leg, 0f, 0f);
            this.Set(BodyJoint.LegR, sin * leg, 0f, 0f);
            this.Set(BodyJoint.ShinL, 4f * walk + Mathx.Max(0f, cos) * knee, 0f, 0f);
            this.Set(BodyJoint.ShinR, 4f * walk + Mathx.Max(0f, -cos) * knee, 0f, 0f);

            this.Set(BodyJoint.ArmL, sin * arm, 0f, -7f - breathe * 1.5f * idle);
            this.Set(BodyJoint.ArmR, -sin * arm, 0f, 7f + breathe * 1.5f * idle);
            this.Set(BodyJoint.ForearmL, -10f - 14f * walk - 52f * run, 0f, 0f);
            this.Set(BodyJoint.ForearmR, -10f - 14f * walk - 52f * run, 0f, 0f);

            float squash = this.landLeft / 0.22f;
            this.hipsTarget = -Mathx.Abs(sin) * (0.035f * walk + 0.03f * run) + breathe * 0.006f * idle - squash * 0.12f;
            if (squash > 0f && walk < 0.3f)
            {
                this.Set(BodyJoint.LegL, -34f * squash, 0f, 0f);
                this.Set(BodyJoint.LegR, -34f * squash, 0f, 0f);
                this.Set(BodyJoint.ShinL, 62f * squash, 0f, 0f);
                this.Set(BodyJoint.ShinR, 62f * squash, 0f, 0f);
            }
        }

        private void PoseAir(float velY)
        {
            float up = Mathx.InverseLerp(-5f, 5f, velY);
            this.Set(BodyJoint.Hips, 0f, 0f, 0f);
            this.Set(BodyJoint.Torso, Mathx.Lerp(10f, -4f, up), 0f, 0f);
            this.Set(BodyJoint.Head, Mathx.Lerp(8f, -8f, up), 0f, 0f);
            this.Set(BodyJoint.LegL, Mathx.Lerp(-22f, -48f, up), 0f, 0f);
            this.Set(BodyJoint.LegR, Mathx.Lerp(-8f, 16f, up), 0f, 0f);
            this.Set(BodyJoint.ShinL, Mathx.Lerp(26f, 66f, up), 0f, 0f);
            this.Set(BodyJoint.ShinR, Mathx.Lerp(18f, 34f, up), 0f, 0f);
            this.Set(BodyJoint.ArmL, -20f, 0f, Mathx.Lerp(-72f, -38f, up));
            this.Set(BodyJoint.ArmR, -20f, 0f, Mathx.Lerp(72f, 38f, up));
            this.Set(BodyJoint.ForearmL, -30f, 0f, 0f);
            this.Set(BodyJoint.ForearmR, -30f, 0f, 0f);
            this.hipsTarget = 0f;
        }

        private void PoseCelebrate()
        {
            float t = this.time * 9f;
            float hop = Mathx.Abs(Mathx.Sin(t * 0.5f));
            float sway = Mathx.Sin(t * 0.5f);
            this.Set(BodyJoint.Hips, 0f, sway * 16f, sway * 4f);
            this.Set(BodyJoint.Torso, -5f, -sway * 8f, -sway * 7f);
            this.Set(BodyJoint.Head, -10f, 0f, sway * 9f);
            this.Set(BodyJoint.ArmL, 0f, 0f, -150f + Mathx.Sin(t) * 16f);
            this.Set(BodyJoint.ArmR, 0f, 0f, 150f + Mathx.Sin(t) * 16f);
            this.Set(BodyJoint.ForearmL, -14f, 0f, 0f);
            this.Set(BodyJoint.ForearmR, -14f, 0f, 0f);
            this.Set(BodyJoint.LegL, -26f * hop, 0f, -6f);
            this.Set(BodyJoint.LegR, -26f * hop, 0f, 6f);
            this.Set(BodyJoint.ShinL, 48f * hop, 0f, 0f);
            this.Set(BodyJoint.ShinR, 48f * hop, 0f, 0f);
            this.hipsTarget = hop * 0.2f;
        }
    }
}
