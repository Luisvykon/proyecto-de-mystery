using System.IO;
using MysteryHunt.App;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MysteryHunt.EditorTools
{
    /// <summary>
    /// Deja el proyecto listo sin pasos manuales: URP, materiales base, escena y ajustes de Android.
    /// Corre solo la primera vez que se abre el proyecto y se puede repetir desde el menú; no borra nada.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/MysteryHunt/Escenas/Juego.unity";
        public const string ApplicationId = "com.mysteryhunt.juego";

        private const string SettingsFolder = "Assets/MysteryHunt/Ajustes";
        private const string MaterialFolder = "Assets/MysteryHunt/Resources/Materiales";
        private const string PipelinePath = SettingsFolder + "/URP_Movil.asset";
        private const string RendererPath = SettingsFolder + "/URP_Movil_Renderer.asset";

        [InitializeOnLoadMethod]
        private static void SetupOnFirstOpen()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += RunFirstTime;
        }

        private static void RunFirstTime()
        {
            if (File.Exists(ScenePath)) return;
            Run();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Mystery Hunt/Configurar proyecto", priority = 0)]
        public static void Run()
        {
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            ConfigurePlayer();
            ConfigurePipeline();
            CreateMaterial(MaterialFolder + "/Base.mat", false);
            CreateMaterial(MaterialFolder + "/Emisivo.mat", true);
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Mystery Hunt: proyecto configurado. Abre la escena Juego y presiona Play.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Mystery Hunt";
            PlayerSettings.productName = "Mystery Hunt";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            // 32 bits incluido: muchos teléfonos económicos todavía lo usan.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // Android 8.0 o posterior.
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // Partidas en línea. El permiso del micrófono lo agrega Unity al detectar que se usa.
            PlayerSettings.Android.forceInternetPermission = true;
        }

        private static void ConfigurePipeline()
        {
            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                UniversalRendererData renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = false;
                pipeline.msaaSampleCount = 2;
                pipeline.renderScale = 0.9f;
                pipeline.shadowDistance = 30f;
                pipeline.shadowCascadeCount = 1;
                pipeline.maxAdditionalLightsCount = 6;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
        }

        private static void CreateMaterial(string path, bool emissive)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) throw new System.InvalidOperationException("No se encontró el shader Simple Lit de URP. Revisa el paquete Universal RP.");

            Material material = new Material(shader);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                material.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(material, path);
        }

        private static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // La niebla debe existir en la escena para que Unity incluya sus shaders en el APK.
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.ambientMode = AmbientMode.Flat;
                new GameObject("Juego").AddComponent<GameBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
