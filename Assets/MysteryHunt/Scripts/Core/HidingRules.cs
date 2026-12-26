namespace MysteryHunt.Core
{
    [System.Serializable]
    public sealed class HidingState
    {
        public bool Hidden;
        public float Elapsed;
    }

    /// <summary>Reglas de los escondites: quien se esconde no se mueve ni usa otros objetos hasta salir.</summary>
    public static class HidingRules
    {
        /// <summary>Evita entrar y salir con un doble toque.</summary>
        public const float MinSeconds = 0.4f;

        public static void Enter(HidingState s)
        {
            s.Hidden = true;
            s.Elapsed = 0f;
        }

        /// <summary>Avanza un tick. Devuelve verdadero cuando el jugador sale del escondite.</summary>
        public static bool Tick(HidingState s, bool wantsOut, float dt)
        {
            if (!s.Hidden) return false;
            s.Elapsed += dt;
            if (!wantsOut || s.Elapsed < HidingRules.MinSeconds) return false;
            s.Hidden = false;
            return true;
        }

        /// <summary>Lo que queda de un comando mientras el jugador está escondido: solo mirar.</summary>
        public static PlayerCommand Restrict(PlayerCommand cmd)
        {
            PlayerCommand limited = new PlayerCommand();
            limited.Tick = cmd.Tick;
            limited.LookYaw = cmd.LookYaw;
            return limited;
        }
    }
}
