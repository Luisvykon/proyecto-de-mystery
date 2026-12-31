namespace MysteryHunt.Core
{
    /// <summary>
    /// Todo lo que un jugador puede pedir en un tick. Es el ÚNICO dato que mueve a un personaje:
    /// hoy lo produce la pantalla táctil; después lo producirán los bots y la red, sin tocar el personaje.
    /// </summary>
    [System.Serializable]
    public struct PlayerCommand
    {
        public int Tick;
        /// <summary>Palanca relativa a la cámara, de -1 a 1.</summary>
        public float MoveX;
        public float MoveY;
        /// <summary>Giro horizontal de la cámara, en grados.</summary>
        public float LookYaw;
        public bool Run;
        public bool Jump;
        public bool Interact;
        public bool Celebrate;
        /// <summary>Acción del rol: atacar o lanzar la red.</summary>
        public bool Act;
        /// <summary>Tomarse la poción guardada.</summary>
        public bool Drink;
    }
}
