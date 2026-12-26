using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MysteryHunt.EditorTools
{
    /// <summary>Genera el APK desde el menú o desde la nube con -executeMethod.</summary>
    public static class BuildAndroid
    {
        private const string DefaultPath = "build/Android/MysteryHunt.apk";

        [MenuItem("Mystery Hunt/Generar APK de prueba", priority = 20)]
        public static void BuildFromMenu()
        {
            if (Build(DefaultPath)) EditorUtility.RevealInFinder(DefaultPath);
        }

        /// <summary>Punto de entrada para la compilación automática.</summary>
        public static void BuildFromCommandLine()
        {
            string path = Argument("-customBuildPath");
            bool ok = false;
            try
            {
                ok = Build(string.IsNullOrEmpty(path) ? DefaultPath : path);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Build(string path)
        {
            ProjectSetup.Run();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new[] { ProjectSetup.ScenePath };
            options.locationPathName = path;
            options.target = BuildTarget.Android;
            options.targetGroup = BuildTargetGroup.Android;
            options.options = BuildOptions.Development | BuildOptions.CompressWithLz4;

            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            bool ok = summary.result == BuildResult.Succeeded;
            string message = "Mystery Hunt: APK " + summary.result + ", " + summary.totalErrors + " errores, "
                + (summary.totalSize / (1024 * 1024)) + " MB, " + path;
            if (ok) Debug.Log(message);
            else Debug.LogError(message);
            return ok;
        }

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
