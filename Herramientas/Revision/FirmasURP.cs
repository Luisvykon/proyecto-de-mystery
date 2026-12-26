// Declaraciones mínimas de URP, solo para revisar el código sin abrir Unity. No forman parte del juego.
namespace UnityEngine.Rendering.Universal
{
    public abstract class ScriptableRendererData : ScriptableObject { }
    public class UniversalRendererData : ScriptableRendererData { }
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public bool supportsHDR { get; set; }
        public int msaaSampleCount { get; set; }
        public float renderScale { get; set; }
        public float shadowDistance { get; set; }
        public int shadowCascadeCount { get; set; }
        public int maxAdditionalLightsCount { get; set; }
        public static UniversalRenderPipelineAsset Create(ScriptableRendererData data = null) { return null; }
        protected override RenderPipeline CreatePipeline() { return null; }
    }
}
