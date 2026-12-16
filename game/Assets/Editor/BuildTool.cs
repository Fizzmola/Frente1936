using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>Build de Windows reproducible desde el menú o la línea de comandos.</summary>
    public static class BuildTool
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        /// <summary>El juego usa la entrada clásica. Si el editor creó el proyecto sin ella, la activa.</summary>
        [InitializeOnLoadMethod]
        private static void EnableClassicInput()
        {
            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings == null || settings.Length == 0) return;
            SerializedObject file = new SerializedObject(settings[0]);
            SerializedProperty handler = file.FindProperty("activeInputHandler");
            // 0: clásica, 1: nueva, 2: ambas.
            if (handler == null || handler.intValue != 1) return;
            handler.intValue = 2;
            file.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.LogWarning("Frente 1936: se ha activado la entrada clásica. Cierra y vuelve a abrir Unity una vez.");
        }

        [MenuItem("Frente 1936/Compilar para Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), ScenePath);
            }
            PlayerSettings.companyName = "Frente 1936";
            PlayerSettings.productName = "Frente 1936";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.runInBackground = true;
            // Mono no necesita módulos adicionales en Windows. IL2CPP se comparará cuando haya medidas.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../build/windows/Frente1936.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder("../build/windows/Frente1936.exe");
            Debug.Log("Build: " + report.summary.result + ", " + report.summary.totalErrors + " errores");
        }
    }
}
