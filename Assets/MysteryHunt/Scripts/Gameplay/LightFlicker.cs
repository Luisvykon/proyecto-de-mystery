using UnityEngine;

namespace MysteryHunt.Gameplay
{
    /// <summary>Foco viejo: baja y sube de intensidad. No lo apaga, así que el interruptor sigue mandando.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightFlicker : MonoBehaviour
    {
        private Light lamp;
        private float full;
        private float seed;

        private void Start()
        {
            lamp = GetComponent<Light>();
            full = lamp.intensity;
            seed = transform.position.x * 3.1f + transform.position.z;
        }

        private void Update()
        {
            // Cambios suaves y poco profundos: ambiente sin destellos molestos para la vista.
            float wave = Mathf.PerlinNoise(Time.time * 1.7f, seed);
            lamp.intensity = full * Mathf.Lerp(0.6f, 1f, Mathf.SmoothStep(0f, 1f, wave * 1.6f));
        }
    }
}
