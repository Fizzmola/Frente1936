using UnityEditor;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Ajustes de importación de los FBX de la galería (Assets/Resources/Galeria): animación Legacy para que el
    /// juego reproduzca y mezcle los clips por nombre, jerarquía completa para que las rutas de los clips
    /// (Fusilero_Rig/…, Fusil, Peine…) coincidan con las de los soldados, y colisiones en edificios y atrezo.
    /// </summary>
    public sealed class GaleriaImportador : AssetPostprocessor
    {
        private const string Carpeta = "Assets/Resources/Galeria";

        private void OnPreprocessModel()
        {
            string ruta = assetPath.Replace('\\', '/');
            if (!ruta.StartsWith(Carpeta + "/")) return;
            ModelImporter mi = assetImporter as ModelImporter;
            if (mi == null) return;
            bool clip = ruta.Contains("/Clips/");
            mi.preserveHierarchy = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.animationType = clip ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            mi.importAnimation = clip;
            mi.addCollider = ruta.Contains("/Edificios/");
        }

        [MenuItem("Frente 1936/Galería/Reimportar modelos")]
        public static void Reimportar()
        {
            AssetDatabase.ImportAsset(Carpeta, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("Frente 1936: galería reimportada. Pulsa Play y entra en Campo de entrenamiento › Galería de modelos.");
        }

        /// <summary>Si los FBX se importaron antes de que existiera este script, los vuelve a importar una vez.</summary>
        [InitializeOnLoadMethod]
        private static void Comprobar()
        {
            EditorApplication.delayCall += () =>
            {
                ModelImporter mi = AssetImporter.GetAtPath(Carpeta + "/Clips/Reposo_Fusil.fbx") as ModelImporter;
                if (mi == null || mi.animationType == ModelImporterAnimationType.Legacy) return;
                Debug.LogWarning("Frente 1936: los clips de la galería no son Legacy; se reimporta la carpeta.");
                Reimportar();
            };
        }
    }
}
