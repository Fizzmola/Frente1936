using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>Build de Windows reproducible desde el menú o la línea de comandos.</summary>
    public static class BuildTool
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Frente 1936/Compilar para Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), ScenePath);
            }
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../build/windows/Frente1936.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Build: " + report.summary.result + ", " + report.summary.totalErrors + " errores");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
