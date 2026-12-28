using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Puerta con bisagra. El origen del objeto es la bisagra.</summary>
    public sealed class DoorInteractable : Interactable
    {
        private const float DegreesPerSecond = 260f;

        private Collider leaf;
        private Vector3 center;
        private float angle;

        public bool IsOpen { get; private set; }
        public override Vector3 Center { get { return center; } }
        public override string Prompt { get { return IsOpen ? Definition.promptAlt : Definition.prompt; } }

        public void Bind(Collider leafCollider, float width)
        {
            leaf = leafCollider;
            center = transform.position + transform.right * (width * 0.5f);
        }

        public override bool Use(Vector3 userPosition)
        {
            Vector3 toUser = userPosition - center;
            if (IsOpen && !InteractionRules.DoorCanClose(toUser.x, toUser.z)) return false;
            return SetOpen(!IsOpen);
        }

        /// <summary>Devuelve verdadero si cambió.</summary>
        public bool SetOpen(bool value)
        {
            if (IsOpen == value) return false;
            IsOpen = value;
            leaf.enabled = !IsOpen;
            return true;
        }

        private void Update()
        {
            float target = IsOpen ? Definition.openYaw : 0f;
            if (Mathf.Approximately(angle, target)) return;
            angle = Mathf.MoveTowards(angle, target, DegreesPerSecond * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, Definition.yaw + angle, 0f);
        }
    }
}
