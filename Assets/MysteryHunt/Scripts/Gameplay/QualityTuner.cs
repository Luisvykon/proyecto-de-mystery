using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MysteryHunt.Gameplay
{
    /// <summary>
    /// Ajusta la calidad al teléfono: elige un nivel al iniciar y baja la resolución interna del 3D
    /// si no alcanza los FPS. La interfaz siempre se dibuja a resolución completa.
    /// </summary>
    public sealed class QualityTuner : MonoBehaviour
    {
        private const int TargetFps = 60;
        private const float SampleSeconds = 2f;
        private const float MinScale = 0.55f;

        private UniversalRenderPipelineAsset pipeline;
        private float elapsed;
        private int frames;

        public float Fps { get; private set; }

        public void Apply(Light moon)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // En el editor no se toca el recurso de URP: los cambios se guardarían en el proyecto.
            if (Application.isEditor) return;

            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) return;

            bool low = SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount <= 4;
            bool high = SystemInfo.systemMemorySize > 7000;
            pipeline.renderScale = low ? 0.75f : (high ? 1f : 0.9f);
            pipeline.msaaSampleCount = low ? 1 : 2;
            pipeline.shadowDistance = high ? 35f : 24f;
            if (low) moon.shadows = LightShadows.None;
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            frames++;
            if (elapsed < SampleSeconds) return;

            Fps = frames / elapsed;
            elapsed = 0f;
            frames = 0;
            if (pipeline != null && Fps < TargetFps * 0.8f && pipeline.renderScale > MinScale)
                pipeline.renderScale = Mathf.Max(MinScale, pipeline.renderScale - 0.1f);
        }
    }
}
