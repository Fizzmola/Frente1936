using Frente.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// P0-09: escena de prueba para comprobar escala y pivote de un FBX exportado desde Blender.
    /// Menú Frente 1936 → Pruebas → P0-09 Puerta. Escribe las medidas en la consola y en Editor.log
    /// con el prefijo «P0-09 UNITY» para que un agente las lea después sin ejecutar Unity.
    /// </summary>
    public static class PruebaPuertaP009
    {
        private const string Fbx = "Assets/Pruebas/P0-09/PuertaQuaternius.fbx";
        private const string Escena = "Assets/Pruebas/P0-09/PruebaPuerta.unity";

        [MenuItem("Frente 1936/Pruebas/P0-09 Puerta")]
        public static void Montar()
        {
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            if (modelo == null)
            {
                Debug.LogError("P0-09 UNITY no se encuentra " + Fbx);
                return;
            }

            ModelImporter imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp != null)
                Debug.Log("P0-09 UNITY importador globalScale=" + imp.globalScale + " useFileScale=" + imp.useFileScale +
                          " fileScale=" + imp.fileScale + " bakeAxisConversion=" + imp.bakeAxisConversion);

            var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject puerta = (GameObject)Object.Instantiate(modelo);
            puerta.name = "PuertaQuaternius";
            puerta.transform.position = Vector3.zero;
            puerta.AddComponent<GiroPivote>();

            // Referencias: cubo de 1 m apoyado en el suelo y figura de 1,80 m.
            GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo.name = "Referencia_1m";
            cubo.transform.position = new Vector3(-2f, 0.5f, 0f);
            GameObject figura = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            figura.name = "Referencia_1m80";
            figura.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            figura.transform.position = new Vector3(2f, 0.9f, 0f);
            GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.name = "Suelo";

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 1.6f, -7f);
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.3f, 0f) - cam.transform.position);
            }

            Informar(puerta);
            EditorSceneManager.SaveScene(escena, Escena);
            Debug.Log("P0-09 UNITY escena guardada " + Escena + ". Pulsa Play y graba con Recorder.");
        }

        private static void Informar(GameObject puerta)
        {
            Renderer[] partes = puerta.GetComponentsInChildren<Renderer>(true);
            if (partes.Length == 0)
            {
                Debug.LogError("P0-09 UNITY la puerta no tiene Renderer");
                return;
            }
            Bounds caja = partes[0].bounds;
            int materiales = 0;
            foreach (Renderer r in partes)
            {
                caja.Encapsulate(r.bounds);
                materiales += r.sharedMaterials.Length;
            }
            Transform t = puerta.transform;
            Debug.Log("P0-09 UNITY tamaño=" + F(caja.size) + " min=" + F(caja.min) + " max=" + F(caja.max));
            Debug.Log("P0-09 UNITY pivote=" + F(t.position) + " centro_inferior=" +
                      F(new Vector3(caja.center.x, caja.min.y, caja.center.z)) +
                      " escala_raiz=" + F(t.localScale) + " rotacion_raiz=" + F(t.eulerAngles));
            Debug.Log("P0-09 UNITY renderers=" + partes.Length + " materiales=" + materiales);
        }

        private static string F(Vector3 v)
        {
            return "(" + v.x.ToString("0.###") + ", " + v.y.ToString("0.###") + ", " + v.z.ToString("0.###") + ")";
        }
    }
}
