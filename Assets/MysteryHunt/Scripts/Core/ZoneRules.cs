namespace MysteryHunt.Core
{
    /// <summary>Dónde está un jugador dentro del mapa. El servidor usará esta misma regla en la Fase 4.</summary>
    public static class ZoneRules
    {
        /// <summary>Índice de la primera zona que contiene el punto (los pies del jugador), o -1.</summary>
        public static int Find(ZoneDefinition[] zones, float x, float y, float z)
        {
            if (zones == null) return -1;
            // Los pies pueden quedar un poco por debajo del piso por el margen de colisión.
            float feet = y + 0.15f;
            for (int i = 0; i < zones.Length; i++)
            {
                ZoneDefinition zone = zones[i];
                if (Mathx.Abs(x - zone.pos[0]) <= zone.size[0] * 0.5f
                    && Mathx.Abs(feet - zone.pos[1]) <= zone.size[1] * 0.5f
                    && Mathx.Abs(z - zone.pos[2]) <= zone.size[2] * 0.5f) return i;
            }
            return -1;
        }

        /// <summary>Un objeto con zona solo se usa desde ella: nadie registra un mueble a través de la pared.</summary>
        public static bool Allows(string itemZone, string playerZone)
        {
            return string.IsNullOrEmpty(itemZone) || itemZone == playerZone;
        }
    }
}
