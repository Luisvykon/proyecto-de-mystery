using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Pista coleccionable: flota, gira y desaparece al recogerla.</summary>
    public sealed class ClueInteractable : Interactable
    {
        private Vector3 rest;
        private bool taken;

        public override Vector3 Center { get { return rest; } }
        public override bool Available { get { return !taken; } }

        private void Awake()
        {
            rest = transform.position;
        }

        public override bool Use(Vector3 userPosition)
        {
            taken = true;
            gameObject.SetActive(false);
            return true;
        }

        private void Update()
        {
            float t = Time.time;
            transform.position = rest + Vector3.up * (Mathf.Sin(t * 2.4f) * 0.07f);
            transform.rotation = Quaternion.Euler(35f, t * 70f, 45f);
        }
    }
}
