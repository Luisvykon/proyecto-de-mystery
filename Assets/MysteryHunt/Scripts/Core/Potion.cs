namespace MysteryHunt.Core
{
    /// <summary>Pociones de la casa: se recogen al pasar, se guarda una y se toma cuando conviene.</summary>
    public static class Potion
    {
        public const int None = 0;
        public const int Speed = 1;
        public const int Invisible = 2;
        public const int Shield = 3;
        public const int Sight = 4;
        public const int Kinds = 4;

        public const float Seconds = 30f;
        /// <summary>Pociones en el piso al mismo tiempo.</summary>
        public const int OnFloor = 6;
        /// <summary>Cuánto tarda en aparecer otra, en otro lugar.</summary>
        public const float RespawnSeconds = 20f;
        /// <summary>Exacto en 32 y 64 bits: el teléfono y el servidor calculan igual.</summary>
        public const float SpeedBoost = 1.25f;
        public const float PickRange = 1.1f;

        public static string Name(int kind)
        {
            if (kind == Potion.Speed) return "Velocidad";
            if (kind == Potion.Invisible) return "Invisible";
            if (kind == Potion.Shield) return "Escudo";
            if (kind == Potion.Sight) return "Vista";
            return "";
        }
    }

    /// <summary>Una poción en el piso. Con Kind en None, el lugar espera a la siguiente.</summary>
    public sealed class PotionSpot
    {
        public int Kind;
        public float X;
        public float Y;
        public float Z;
        public float WaitLeft;
    }
}
