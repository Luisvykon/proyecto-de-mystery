using MysteryHunt.Core;
using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Cámara en tercera persona: órbita con el dedo, hombro derecho y acercamiento ante paredes.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        private const float ProbeRadius = 0.2f;
        private const float HideDistance = 1.1f;

        private PlayerAvatar target;

        public CameraOrbit Orbit { get; private set; }
        public PlayerAvatar Target { get { return target; } }

        public void Follow(PlayerAvatar avatar, float yaw)
        {
            // Al cambiar de personaje, el anterior vuelve a dibujarse.
            if (target != null) target.View.SetVisible(true);
            target = avatar;
            Orbit = new CameraOrbit();
            Orbit.Yaw = yaw;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Orbit.UpdateAxes();
            Vector3 forward = new Vector3(Orbit.DirX, Orbit.DirY, Orbit.DirZ);
            Vector3 right = new Vector3(Orbit.RightX, 0f, Orbit.RightZ);
            Vector3 pivot = target.View.transform.position + Vector3.up * Orbit.PivotHeight;
            Vector3 offset = right * Orbit.Shoulder - forward * Orbit.MaxDistance;
            float length = offset.magnitude;
            Vector3 direction = offset / length;

            float free = length;
            RaycastHit hit;
            int mask = ~(1 << PlayerAvatar.CharacterLayer);
            if (Physics.SphereCast(pivot, ProbeRadius, direction, out hit, length, mask, QueryTriggerInteraction.Ignore))
                free = hit.distance;

            Orbit.Resolve(free / length * Orbit.MaxDistance, Time.deltaTime);
            float distance = Orbit.Distance / Orbit.MaxDistance * length;
            transform.SetPositionAndRotation(pivot + direction * distance, Quaternion.Euler(Orbit.Pitch, Orbit.Yaw, 0f));
            target.View.SetVisible(Orbit.Distance > HideDistance);
        }
    }
}
