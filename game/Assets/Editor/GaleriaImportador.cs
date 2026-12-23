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

        /// <summary>Subir este número hace que Unity vuelva a importar los modelos con los ajustes nuevos.</summary>
        public override uint GetVersion() { return 3; }

        private void OnPreprocessModel()
        {
            string ruta = assetPath.Replace('\\', '/');
            if (!ruta.StartsWith(Carpeta + "/")) return;
            ModelImporter mi = assetImporter as ModelImporter;
            if (mi == null) return;
            bool clip = ruta.Contains("/Clips/");
            // Los soldados llevan mallas con pesos de hueso: con «None» Unity tira el skinning y el cuerpo se queda
            // en pose T aunque el rig se anime. Legacy conserva el SkinnedMeshRenderer (sin clips propios).
            bool soldado = ruta.Contains("/Soldados/");
            mi.preserveHierarchy = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.animationType = clip || soldado ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            mi.importAnimation = clip;
            mi.addCollider = ruta.Contains("/Edificios/");
            // Los edificios se leen en el juego para quitar las hojas de puerta (se entra por el hueco).
            if (ruta.Contains("/Edificios/")) mi.isReadable = true;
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
                ModelImporter ms = AssetImporter.GetAtPath(Carpeta + "/Soldados/Fusilero.fbx") as ModelImporter;
                bool bien = (mi == null || mi.animationType == ModelImporterAnimationType.Legacy)
                    && (ms == null || ms.animationType == ModelImporterAnimationType.Legacy);
                if (bien) return;
                Debug.LogWarning("Frente 1936: clips o soldados de la galería con importación antigua; se reimporta la carpeta.");
                Reimportar();
            };
        }
    }
}
