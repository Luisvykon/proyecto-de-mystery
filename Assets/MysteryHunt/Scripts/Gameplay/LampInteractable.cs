using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Interruptor que enciende o apaga una luz del mapa.</summary>
    public sealed class LampInteractable : Interactable
    {
        private Light lamp;

        public override string Prompt
        {
            get { return lamp != null && lamp.enabled ? Definition.promptAlt : Definition.prompt; }
        }

        public void Bind(Light target)
        {
            lamp = target;
        }

        public override bool Use(Vector3 userPosition)
        {
            if (lamp == null) return false;
            lamp.enabled = !lamp.enabled;
            return true;
        }
    }
}
