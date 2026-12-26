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
    }

    [System.Serializable]
    public sealed class AccessoryDefinition
    {
        public string id;
        public PieceDefinition[] pieces;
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
        /// <summary>door, lamp o clue.</summary>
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
    }
}
