namespace MysteryHunt.Core
{
    /// <summary>Matemática en float sin depender de Unity: la usan igual el cliente y un servidor dedicado.</summary>
    public static class Mathx
    {
        public const float Pi = 3.14159265f;
        public const float DegToRad = 0.0174532925f;
        public const float RadToDeg = 57.2957795f;

        public static float Sin(float v) { return (float)System.Math.Sin(v); }
        public static float Cos(float v) { return (float)System.Math.Cos(v); }
        public static float Tan(float v) { return (float)System.Math.Tan(v); }
        public static float Atan2(float y, float x) { return (float)System.Math.Atan2(y, x); }
        public static float Sqrt(float v) { return (float)System.Math.Sqrt(v); }
        public static float Exp(float v) { return (float)System.Math.Exp(v); }
        public static float Abs(float v) { return v < 0f ? -v : v; }
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }

        public static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public static float Clamp01(float v) { return Mathx.Clamp(v, 0f, 1f); }

        public static float Lerp(float a, float b, float t) { return a + (b - a) * Mathx.Clamp01(t); }

        public static float InverseLerp(float a, float b, float v)
        {
            return a == b ? 0f : Mathx.Clamp01((v - a) / (b - a));
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Mathx.Abs(target - current) <= maxDelta) return target;
            return target > current ? current + maxDelta : current - maxDelta;
        }

        /// <summary>Diferencia angular más corta, entre -180 y 180.</summary>
        public static float DeltaAngle(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }

        public static float MoveTowardsAngle(float current, float target, float maxDelta)
        {
            float d = Mathx.DeltaAngle(current, target);
            if (Mathx.Abs(d) <= maxDelta) return target;
            return d > 0f ? current + maxDelta : current - maxDelta;
        }

        /// <summary>Factor de suavizado independiente de los FPS.</summary>
        public static float Damp(float rate, float dt) { return 1f - Mathx.Exp(-rate * dt); }
    }
}
