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

        /// <summary>
        /// El juego monta el escenario por código y la escena va vacía: sin esto, la build quitaría
        /// el cielo procedural, la niebla y el dibujo por instancias porque ninguna escena los usa.
        /// </summary>
        private static void KeepRuntimeShaders()
        {
            Object[] graphics = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphics == null || graphics.Length == 0) return;
            SerializedObject file = new SerializedObject(graphics[0]);
            SerializedProperty fog = file.FindProperty("m_FogStripping");
            if (fog != null) fog.intValue = 1;
            foreach (string mode in new[] { "m_FogKeepLinear", "m_FogKeepExp", "m_FogKeepExp2" })
            {
                SerializedProperty keep = file.FindProperty(mode);
                if (keep != null) keep.boolValue = true;
            }
            SerializedProperty instancing = file.FindProperty("m_InstancingStripping");
            if (instancing != null) instancing.intValue = 2;
            SerializedProperty shaders = file.FindProperty("m_AlwaysIncludedShaders");
            Shader sky = Shader.Find("Skybox/Procedural");
            if (shaders != null && sky != null)
            {
                bool present = false;
                for (int i = 0; i < shaders.arraySize; i++)
                {
                    if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == sky) present = true;
                }
                if (!present)
                {
                    shaders.InsertArrayElementAtIndex(shaders.arraySize);
                    shaders.GetArrayElementAtIndex(shaders.arraySize - 1).objectReferenceValue = sky;
                }
            }
            file.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Frente 1936/Compilar para Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), ScenePath);
            }
            KeepRuntimeShaders();
            PlayerSettings.companyName = "Frente 1936";
            PlayerSettings.productName = "Frente 1936";
            PlayerSettings.runInBackground = true;
            // Sin esto, el banco de medidas no puede separar el tiempo de la gráfica del de la CPU.
            PlayerSettings.enableFrameTimingStats = true;
            // Mono no necesita módulos adicionales en Windows. IL2CPP se comparará cuando haya medidas.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // FRENTE_SALIDA construye en otra carpeta: así no se pisa un juego que está abierto.
            string exe = System.Environment.GetEnvironmentVariable("FRENTE_SALIDA");
            if (string.IsNullOrEmpty(exe)) exe = "../build/windows/Frente1936.exe";
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(exe);
            Debug.Log("Build: " + report.summary.result + ", " + report.summary.totalErrors + " errores");
        }
    }
}
