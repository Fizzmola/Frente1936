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
        public override uint GetVersion() { return 17; }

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
            // Y las escopetas basculantes, para separar los cañones y poder abrirlas.
            if (ruta.Contains("/Edificios/") || ruta.Contains("/Armas/escopeta_")) mi.isReadable = true;
        }

        /// <summary>Soldados, armas y equipo salen de Blender con pocos polígonos y sin coordenadas de textura.</summary>
        private void OnPostprocessModel(GameObject modelo)
        {
            string ruta = assetPath.Replace('\\', '/');
            bool soldado = ruta.StartsWith(Carpeta + "/Soldados/");
            if (!soldado && !ruta.StartsWith(Carpeta + "/Armas/") && !ruta.StartsWith(Carpeta + "/Piezas/") && !ruta.StartsWith(Carpeta + "/EnMano/")) return;
            System.Collections.Generic.HashSet<Mesh> hechas = new System.Collections.Generic.HashSet<Mesh>();
            foreach (SkinnedMeshRenderer s in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (s.sharedMesh == null || !hechas.Add(s.sharedMesh)) continue;
                int piel = 0, pelo = 0, tipo = 0;
                Material[] ms = s.sharedMaterials;
                for (int k = ms.Length - 1; k >= 0; k--)
                {
                    string n = ms[k] != null ? ms[k].name : "";
                    if (n.StartsWith("Soldado_Pelo")) pelo = k;
                    if (!n.StartsWith("Soldado_Piel")) continue;
                    piel = k;
                    tipo = n.Contains("Morena") ? 1 : n.Contains("Clara") ? 2 : 0;
                }
                if (soldado)
                {
                    Mesh lejos = MallaFina.Sencilla(s.sharedMesh, s.transform.localToWorldMatrix, 62f, true);
                    context.AddObjectToAsset(lejos.name, lejos);
                }
                MallaFina.Refinar(s.sharedMesh, s.transform.localToWorldMatrix, s.name.EndsWith("_Prenda") ? 78f : 62f, soldado, s.name, tipo, piel, pelo);
            }
            // Las armas y piezas se cuelgan sin la conversión de ejes del FBX: su malla ya está en metros.
            foreach (MeshFilter f in modelo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f == null || f.sharedMesh == null || f.name.EndsWith("_bajo") || !hechas.Add(f.sharedMesh)) continue;
                Transform bajo = f.transform.parent != null ? f.transform.parent.Find(f.name + "_bajo") : null;
                if (bajo != null)
                {
                    // tools/armas/fabricar.py: el modelo ya viene fino y con su versión de lejos dentro.
                    Mesh pareja = MallaFina.Pareja(bajo.GetComponent<MeshFilter>().sharedMesh, bajo.GetComponent<MeshRenderer>().sharedMaterials, f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials);
                    context.AddObjectToAsset(pareja.name, pareja);
                    MallaFina.Vestir(f.sharedMesh);
                    Object.DestroyImmediate(bajo.gameObject);
                    continue;
                }
                if (!soldado)
                {
                    Mesh lejos = MallaFina.Sencilla(f.sharedMesh, Matrix4x4.identity, 48f, false);
                    context.AddObjectToAsset(lejos.name, lejos);
                }
                MallaFina.Refinar(f.sharedMesh, soldado ? f.transform.localToWorldMatrix : Matrix4x4.identity, soldado ? 62f : 48f, soldado);
            }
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
