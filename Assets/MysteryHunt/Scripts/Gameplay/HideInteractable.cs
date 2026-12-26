using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Escondite para un solo jugador. PlayerAvatar decide cuándo se entra y se sale.</summary>
    public sealed class HideInteractable : Interactable
    {
        public bool Occupied { get; private set; }
        public Vector3 Inside { get { return GameContent.ToVector(Definition.inside); } }
        public override bool Available { get { return !Occupied; } }
        public override string Prompt { get { return Occupied ? Definition.promptAlt : Definition.prompt; } }

        public override bool Use(Vector3 userPosition)
        {
            if (Occupied) return false;
            Occupied = true;
            return true;
        }

        public void Release()
        {
            Occupied = false;
        }
    }
}
