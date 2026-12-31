namespace MysteryHunt.Core
{
    // Contenido del juego como datos: agregar un mapa, un personaje o una prenda es agregar un JSON.
    // Vectores como arreglos [x, y, z]; colores en hexadecimal RRGGBB.

    [System.Serializable]
    public sealed class PieceDefinition
    {
        public int joint;
        /// <summary>"box" (caja redondeada) o "cyl" (cilindro).</summary>
        public string shape;
        /// <summary>Zona de color: piel, ropa, acento, pantalon, zapatos, pelo, ojos.</summary>
        public string slot;
        public float[] pos;
        /// <summary>Caja: ancho, alto, fondo. Cilindro: radio inferior, alto, radio superior.</summary>
        public float[] size;
        public float[] rot;
        public float radius;
    }

    [System.Serializable]
    public sealed class JointDefinition
    {
        public string name;
        public int parent;
        public float[] pos;
    }

    [System.Serializable]
    public sealed class SlotColor
    {
        public string slot;
        /// <summary>Vacío: ese atuendo no lleva la parte.</summary>
        public string color;
    }

    [System.Serializable]
    public sealed class OutfitDefinition
    {
        public string id;
        public string nombre;
        public SlotColor[] colors;
        /// <summary>Accesorios visibles con este atuendo.</summary>
        public string[] accessories;
        /// <summary>Personaje de una persona de la familia: los bots nunca lo usan. Van al final de la lista.</summary>
        public bool familia;
        /// <summary>Estatura visible (0 = normal). No cambia alcance, velocidad ni choques.</summary>
        public float escala;
        /// <summary>Monedas del juego que cuesta; 0 es gratis. Los de la tienda van después de los de la familia.</summary>
        public int precio;
    }

    [System.Serializable]
    public sealed class AccessoryDefinition
    {
        public string id;
        public PieceDefinition[] pieces;
        /// <summary>cabeza o espalda: solo se lleva uno por lugar. Vacío si es parte fija del personaje.</summary>
        public string lugar;
        /// <summary>Solo los de la tienda: nombre, precio en monedas del juego y colores propios.</summary>
        public string nombre;
        public int precio;
        public SlotColor[] colors;
    }

    [System.Serializable]
    public sealed class CharacterDefinition
    {
        public string id;
        public JointDefinition[] joints;
        public PieceDefinition[] pieces;
        public AccessoryDefinition[] accessories;
        public OutfitDefinition[] outfits;
    }

    [System.Serializable]
    public sealed class MaterialDefinition
    {
        public string id;
        public string color;
        /// <summary>liso, losa, tabla o ladrillo.</summary>
        public string pattern;
        public float emission;
    }

    [System.Serializable]
    public sealed class BlockDefinition
    {
        public string mat;
        public string shape;
        public float[] pos;
        public float[] size;
        public float[] rot;
        public float radius;
        public bool solid;
        /// <summary>Solo colisión, sin dibujo.</summary>
        public bool hidden;
    }

    [System.Serializable]
    public sealed class LightDefinition
    {
        public string id;
        public float[] pos;
        public string color;
        public float range;
        public float intensity;
        public bool on;
        /// <summary>Parpadea como un foco viejo.</summary>
        public bool flicker;
    }

    [System.Serializable]
    public sealed class SpawnDefinition
    {
        public float[] pos;
        public float yaw;
        /// <summary>Atuendo del maniquí; vacío para un punto de aparición de jugador.</summary>
        public string outfit;
    }

    [System.Serializable]
    public sealed class InteractableDefinition
    {
        public string id;
        /// <summary>door, lamp, clue, hide (escondite) o inspect (lugar para investigar).</summary>
        public string type;
        public string prompt;
        public string promptAlt;
        public float[] pos;
        public float[] size;
        public string mat;
        /// <summary>Puerta: grados que gira al abrir, desde su bisagra.</summary>
        public float openYaw;
        /// <summary>Interruptor: luz que controla.</summary>
        public string light;
        /// <summary>Puerta: giro cuando está cerrada. Escondite: hacia dónde se mira desde adentro.</summary>
        public float yaw;
        /// <summary>Zona desde la que se puede usar; vacía si se usa desde cualquier lado.</summary>
        public string zone;
        /// <summary>Escondite: dónde queda el jugador mientras está oculto.</summary>
        public float[] inside;
        /// <summary>Lugar para investigar: lo que se descubre y cuánto tarda.</summary>
        public string text;
        public float seconds;
    }

    [System.Serializable]
    public sealed class ZoneDefinition
    {
        public string id;
        public string nombre;
        public float[] pos;
        public float[] size;
        /// <summary>Verdadero para el exterior: jardín, patios.</summary>
        public bool outside;
    }

    [System.Serializable]
    public sealed class MapDefinition
    {
        public string id;
        public string nombre;
        public string sky;
        public string ambient;
        public float fogDensity;
        public string moonColor;
        public float moonIntensity;
        public float[] moonAngles;
        public MaterialDefinition[] materials;
        public BlockDefinition[] blocks;
        public LightDefinition[] lights;
        public SpawnDefinition[] spawns;
        public SpawnDefinition[] mannequins;
        public InteractableDefinition[] interactables;
        /// <summary>Habitaciones y áreas con nombre. Un mapa sin zonas (el patio) lo omite.</summary>
        public ZoneDefinition[] zones;
        /// <summary>Lado de los bloques en que se agrupa la geometría; 0 usa el valor normal.</summary>
        public float chunkSize;
        /// <summary>Alto de cada piso, para agrupar por piso; 0 si el mapa tiene uno solo.</summary>
        public float floorHeight;
        /// <summary>entrenamiento (o vacío) o exploracion.</summary>
        public string metas;
    }
}
