namespace MysteryHunt.Core
{
    /// <summary>Todo lo que manda el servidor, en una sola forma para leerlo con JsonUtility. Cada tipo (t) usa solo algunos campos.</summary>
    [System.Serializable]
    public sealed class NetMessage
    {
        public const int Version = 1;
        /// <summary>Números por jugador en p: x, y, z, giro, velocidad x, velocidad z y banderas.</summary>
        public const int Stride = 7;
        public const int FlagAlive = 1;
        public const int FlagHidden = 2;
        public const int FlagGrounded = 4;
        public const int FlagRunning = 8;
        public const int FlagCelebrate = 16;
        public const int FlagInteract = 32;
        /// <summary>Tomó la poción de invisible: su posición llega en ceros.</summary>
        public const int FlagInvisible = 64;

        /// <summary>sala, inicio, mundo, s (foto del juego), e (suceso), leido, ocupado, descubierto, fin o error.</summary>
        public string t;
        public string text;

        // sala
        public string code;
        public int you;
        public int host;
        public string[] names;
        public bool[] on;
        public bool playing;

        // inicio
        public int role;
        public int cn;
        public float[] p;
        public bool[] alives;
        /// <summary>Personaje de cada jugador, en el orden de los atuendos del JSON.</summary>
        public int[] outfits;
        /// <summary>Lo que cada jugador lleva puesto además, como "corona,capa". Un servidor anterior no lo manda.</summary>
        public string[] gear;
        public float[] net;
        public int sec;

        // mundo: índices de los objetos del mapa que están abiertos, encendidos o investigados
        public int[] doors;
        public int[] lamps;
        public int[] done;
        /// <summary>Pociones en el piso, de cuatro en cuatro: tipo (0 si no hay), x, y, z.</summary>
        public float[] pots;

        // foto
        public int tick;
        public int ph;
        public float tl;
        public float el;
        public int cf;
        public bool cs;
        public int ack;
        public bool hasNet;
        public bool lost;
        public int hide;
        /// <summary>Lo propio: x, y, z, avance y total de la investigación, esperas de acción y de revisar, aturdimiento, poción guardada, poción en efecto y lo que le queda.</summary>
        public float[] me;

        // suceso
        public int type;
        public int actor;
        public int target;
        public float x;
        public float y;
        public float z;
        public float yaw;
        public bool usedNet;
        public int kind;

        // leido
        public int item;
        public bool fresh;

        // fin
        public int winner;
        public int[] roles;
    }
}
