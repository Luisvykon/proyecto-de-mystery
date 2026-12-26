using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Objeto del mapa que un jugador puede usar.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public InteractableDefinition Definition { get; private set; }

        public virtual Vector3 Center { get { return transform.position; } }
        public virtual bool Available { get { return true; } }
        public virtual string Prompt { get { return Definition.prompt; } }

        public void Setup(InteractableDefinition definition)
        {
            Definition = definition;
        }

        /// <summary>Devuelve falso si no se pudo usar (por ejemplo, una puerta con alguien en el marco).</summary>
        public abstract bool Use(Vector3 userPosition);
    }
}
