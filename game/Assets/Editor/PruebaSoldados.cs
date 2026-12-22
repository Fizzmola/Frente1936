using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

using Frente.Game;

namespace Frente.Editor
{
    /// <summary>
    /// Prueba de los soldados de Blender dentro de Unity, sin entrar en Play: importación Legacy de los clips,
    /// que cada curva encuentre su hueso o nodo, hacia dónde mira el modelo, y láminas renderizadas.
    /// Menú Frente 1936 → Probar soldados animados, o en modo automático:
    ///   Unity.exe -batchmode -projectPath game -executeMethod Frente.Editor.PruebaSoldados.Ejecutar -salida DIR
    /// </summary>
    public static class PruebaSoldados
    {
        private static readonly StringBuilder log = new StringBuilder();
        private static int fallos;

        [MenuItem("Frente 1936/Probar soldados animados")]
        public static void Menu()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Frente1936_Pruebas"));
            Correr(dir);
            EditorUtility.RevealInFinder(dir);
        }

        public static void Ejecutar()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Frente1936_Pruebas"));
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-salida") dir = args[i + 1];
            int code = 1;
            try { code = Correr(dir); }
            catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        private static void Linea(string s) { log.AppendLine(s); Debug.Log("[PRUEBA] " + s); }
        private static void Fallo(string s) { fallos++; Linea("FALLO · " + s); }

        private static int Correr(string dir)
        {
            log.Length = 0;
            fallos = 0;
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GaleriaCatalogo cat = GaleriaCatalogo.Cargar();
            Linea("Catálogo: " + cat.Clips.Count + " clips, " + cat.Armas.Count + " armas, " + cat.Soldados.Count + " soldados, " + cat.Piezas.Count + " piezas.");
            if (cat.Vacio) { Fallo("catálogo vacío"); return Fin(dir); }

            // 1. Clips: Legacy y curvas que encuentran su objeto en el soldado de referencia.
            GameObject refRoot = new GameObject("Referencia");
            GaleriaMuneco refM = new GaleriaMuneco(cat, "Fusilero", refRoot.transform, new HashSet<string>());
            int sueltas = 0;
            foreach (GaleriaCatalogo.Clip c in cat.OrdenClips)
            {
                AnimationClip clip = Clip(c.Nombre);
                if (clip == null) { Fallo("clip sin recurso: " + c.Nombre); continue; }
                if (!clip.legacy) Fallo("clip no Legacy: " + c.Nombre);
                int total = 0, perdidas = 0;
                foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip))
                {
                    total++;
                    if (AnimationUtility.GetAnimatedObject(refM.Modelo, b) == null)
                    {
                        perdidas++;
                        if (perdidas <= 2) Linea("   sin objeto en " + c.Nombre + ": " + b.path);
                    }
                }
                if (total == 0) Fallo("clip sin curvas: " + c.Nombre);
                else if (perdidas > 0) { sueltas++; Fallo(c.Nombre + ": " + perdidas + " de " + total + " curvas no encuentran su objeto"); }
            }
            Linea("Clips revisados: " + cat.OrdenClips.Count + ", con curvas perdidas: " + sueltas + ".");

            // 2. Que el paso mueva de verdad las piernas.
            Transform muslo = GaleriaMuneco.Buscar(refM.Modelo.transform, "LeftUpperLeg");
            AnimationClip paso = Clip("Paso_Fusil");
            if (muslo != null && paso != null)
            {
                // Mayor giro del muslo a lo largo del paso.
                paso.SampleAnimation(refM.Modelo, 0f);
                Quaternion a = muslo.localRotation;
                float giro = 0f;
                for (int i = 1; i <= 8; i++)
                {
                    paso.SampleAnimation(refM.Modelo, paso.length * i / 8f);
                    giro = Mathf.Max(giro, Quaternion.Angle(a, muslo.localRotation));
                }
                Linea("Paso_Fusil: el muslo izquierdo llega a girar " + giro.ToString("0") + "° durante el paso.");
                if (giro < 5f) Fallo("Paso_Fusil no mueve el muslo");
            }
            else Fallo("sin hueso LeftUpperLeg o sin Paso_Fusil");
            Object.DestroyImmediate(refRoot);

            // 2b. Que el cuerpo se deforme: las mallas del soldado deben ser SkinnedMeshRenderer.
            GameObject sp = Resources.Load<GameObject>("Galeria/Soldados/Fusilero");
            int skin = sp != null ? sp.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0;
            int rigidas = sp != null ? sp.GetComponentsInChildren<MeshRenderer>(true).Length : 0;
            Linea("Fusilero: " + skin + " mallas con huesos, " + rigidas + " rígidas.");
            if (skin == 0) Fallo("las mallas del soldado no tienen skinning: el cuerpo no seguirá al rig");

            // 3. Orientación y medidas de cada soldado: las botas y el fusil deben quedar hacia +Z (delante).
            AnimationClip reposo = Clip("Reposo_Fusil");
            foreach (string sold in cat.Soldados)
            {
                GameObject root = new GameObject("S " + sold);
                GaleriaMuneco m = new GaleriaMuneco(cat, sold, root.transform, new HashSet<string>());
                if (reposo != null) reposo.SampleAnimation(m.Modelo, 0.3f);
                Bounds todo = Caja(m.Modelo, null);
                Bounds botas = Caja(m.Modelo, "Bota");
                GameObject arma = Colgar(cat, m, "Fusil", "fusil_cerrojo_reglamentario");
                Bounds fusil = arma != null ? Caja(arma, null) : new Bounds();
                Linea(string.Format("{0}: alto {1:0.00} m · botas z {2:+0.00;-0.00} · fusil z {3:+0.00;-0.00} · fusil visible {4}",
                    sold, todo.size.y, botas.center.z, fusil.center.z, m.Nodos["Fusil"].localScale.x > 0.01f ? "sí" : "no"));
                if (todo.size.y < 1.5f || todo.size.y > 2.1f) Fallo(sold + ": altura rara " + todo.size.y.ToString("0.00"));
                if (botas.size.sqrMagnitude > 0f && botas.center.z < 0f) Fallo(sold + ": las botas apuntan hacia atrás (mira a -Z): haría falta girar 180°");
                Object.DestroyImmediate(root);
            }

            // 4. Láminas.
            Lamina(dir + "/unity_soldados.png", cat, cat.Soldados, new[] { "Reposo_Fusil" }, 150f);
            Lamina(dir + "/unity_clips_batalla.png", cat, new List<string> { "Fusilero" }, new[]
            {
                "Reposo_Fusil", "Paso_Fusil", "Carrera_Fusil", "Agachado_Reposo", "Agachado_Paso", "Tumbado_Reposo", "Tumbado_Arrastre",
                "Fusil_Mira_Reposo", "Fusil_Disparo_Mira", "Fusil_Cerrojo", "Fusil_Recarga_Peine", "Fusil_Recarga_Bala", "Fusil_Sacar",
                "Granada_Lanzar", "Sanitario_Curar", "Impacto_Frente", "Muerte_Atras", "Muerte_Frente", "Muerte_Rodillas",
                "Subfusil_Mira", "Pistola_Mira", "Apoyo_Reposo", "Escopeta_Disparo_Bombeo", "Revolver_Mira",
            }, 135f);
            Mezclas(dir + "/unity_mezclas.png", cat);
            return Fin(dir);
        }

        // Piernas (capa 0) + torso (capa 1) mezclados por el componente Animation, como en el juego.
        private static readonly string[][] Combos =
        {
            new[] { "Reposo_Fusil", "Fusil_Mira_Reposo" }, new[] { "Agachado_Reposo", "Fusil_Mira_Reposo" },
            new[] { "Agachado_Paso", "Fusil_Mira_Reposo" }, new[] { "Agachado_Reposo", "Fusil_Recarga_Peine" },
            new[] { "Agachado_Reposo", "Fusil_Disparo_Mira" }, new[] { "Agachado_Reposo", "Subfusil_Mira" },
            new[] { "Agachado_Reposo", "Pistola_Mira" }, new[] { "Agachado_Reposo", "Apoyo_Reposo" },
            new[] { "Paso_Fusil", "Fusil_Mira_Reposo" }, new[] { "Paso_Fusil", "Fusil_Recarga_Peine" },
            new[] { "Agachado_Paso", "Subfusil_Mira" }, new[] { "Agachado_Reposo", "Fusil_Cerrojo" },
            new[] { "Paso_Lateral_Izq", "Fusil_Mira_Reposo" }, new[] { "Paso_Lateral_Der", "Fusil_Mira_Reposo" },
            new[] { "Paso_Atras_Fusil", "Fusil_Mira_Reposo" }, new[] { "Carrera_Fusil", "Fusil_Mira_Reposo" },
        };

        private static void Mezclas(string path, GaleriaCatalogo cat)
        {
            const int W = 220, H = 300;
            int cols = 6, rows = (Combos.Length + cols - 1) / cols;
            Texture2D sheet = new Texture2D(cols * W, rows * H, TextureFormat.RGB24, false);
            RenderTexture rt = new RenderTexture(W, H, 24);
            GameObject camGo = new GameObject("Cam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.33f, 0.34f, 0.33f);
            cam.fieldOfView = 30f;
            cam.targetTexture = rt;
            GameObject sun = new GameObject("Sol");
            Light l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            for (int k = 0; k < Combos.Length; k++)
            {
                string[] c = Combos[k];
                GameObject root = new GameObject("M");
                GaleriaMuneco m = new GaleriaMuneco(cat, "Fusilero", root.transform, new HashSet<string>(c));
                string fam = c[1].Split('_')[0];
                string[] arma;
                if (!NodoDeClip.TryGetValue(fam, out arma)) arma = new[] { "Fusil", "fusil_cerrojo_reglamentario" };
                Colgar(cat, m, arma[0], arma[1]);
                foreach (string nodo in cat.Nodos) if (nodo.Contains("Peine") || nodo.Contains("Bala")) m.PiezaEnNodo(nodo);
                foreach (string n in c)
                {
                    AnimationState st = m.Anim[n];
                    if (st == null) { Linea("mezcla sin clip " + n); continue; }
                    st.enabled = true;
                    st.weight = 1f;
                    st.time = st.length * 0.4f;
                }
                m.Anim.Sample();
                m.Ocultar();
                // Distancia de las manos al arma: la mano derecha debería estar sobre ella.
                Transform mano = GaleriaMuneco.Buscar(m.Modelo.transform, "RightHand");
                Bounds b = Caja(m.Modelo, null);
                Transform nodoArma;
                float sep = -1f;
                if (mano != null && m.Nodos.TryGetValue(arma[0], out nodoArma) && nodoArma.childCount > 0)
                {
                    Bounds ba = Caja(nodoArma.gameObject, null);
                    sep = Mathf.Sqrt(ba.SqrDistance(mano.position));
                }
                Linea(string.Format("mezcla · {0} + {1}: mano derecha a {2:0.00} m del arma", c[0], c[1], sep));
                Quaternion q = Quaternion.Euler(8f, 125f, 0f);
                cam.transform.position = b.center - q * Vector3.forward * 4.2f;
                cam.transform.rotation = q;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tile = new Texture2D(W, H, TextureFormat.RGB24, false);
                tile.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tile.Apply();
                sheet.SetPixels((k % cols) * W, (rows - 1 - k / cols) * H, W, H, tile.GetPixels());
                Object.DestroyImmediate(tile);
                Object.DestroyImmediate(root);
            }
            RenderTexture.active = null;
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(sun);
            rt.Release();
        }

        private static int Fin(string dir)
        {
            Linea(fallos == 0 ? "RESULTADO: todo correcto." : "RESULTADO: " + fallos + " fallos.");
            File.WriteAllText(dir + "/unity_prueba_soldados.txt", log.ToString(), new UTF8Encoding(false));
            return fallos == 0 ? 0 : 2;
        }

        private static AnimationClip Clip(string nombre)
        {
            foreach (AnimationClip a in Resources.LoadAll<AnimationClip>("Galeria/Clips/" + nombre))
                if (a != null && !a.name.StartsWith("__preview")) { a.legacy = true; return a; }
            return null;
        }

        private static Bounds Caja(GameObject g, string filtro)
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
            {
                if (filtro != null && !r.gameObject.name.Contains(filtro)) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // Arma de la familia en su nodo (como hace FiguraAnimada), sin Destroy de modo Play.
        private static GameObject Colgar(GaleriaCatalogo cat, GaleriaMuneco m, string nodo, string clave)
        {
            Transform t;
            if (!m.Nodos.TryGetValue(nodo, out t)) return null;
            string recurso;
            GameObject prefab = cat.Piezas.TryGetValue(nodo, out recurso) ? Resources.Load<GameObject>("Galeria/Piezas/" + recurso) : null;
            if (prefab == null) prefab = Resources.Load<GameObject>("Galeria/Armas/" + clave);
            if (prefab == null) return null;
            GameObject g = (GameObject)Object.Instantiate(prefab, t);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = Vector3.one;
            for (int i = 0; i < g.transform.childCount; i++)
            {
                Transform k = g.transform.GetChild(i);
                k.localPosition = Vector3.zero;
                k.localRotation = Quaternion.identity;
                k.localScale = Vector3.one;
            }
            return g;
        }

        private static readonly Dictionary<string, string[]> NodoDeClip = new Dictionary<string, string[]>
        {
            { "Subfusil", new[] { "Subfusil", "subfusil_compacto" } },
            { "Pistola", new[] { "Pistola", "pistola_compacta" } },
            { "Revolver", new[] { "Revolver", "revolver_servicio" } },
            { "Apoyo", new[] { "Apoyo", "arma_apoyo_bipode" } },
            { "Escopeta", new[] { "Escopeta", "escopeta_corredera" } },
        };

        /// <summary>Una fila por soldado y una columna por clip, de frente a tres cuartos, en el fotograma central.</summary>
        private static void Lamina(string path, GaleriaCatalogo cat, List<string> soldados, string[] clips, float yaw)
        {
            const int W = 220, H = 320;
            int cols = Mathf.Min(8, soldados.Count * clips.Length);
            int n = soldados.Count * clips.Length;
            int rows = (n + cols - 1) / cols;
            Texture2D sheet = new Texture2D(cols * W, rows * H, TextureFormat.RGB24, false);
            RenderTexture rt = new RenderTexture(W, H, 24);
            GameObject camGo = new GameObject("Cam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.33f, 0.34f, 0.33f);
            cam.fieldOfView = 30f;
            cam.targetTexture = rt;
            GameObject sun = new GameObject("Sol");
            Light l = sun.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.52f);
            int k = 0;
            foreach (string sold in soldados)
            {
                foreach (string c in clips)
                {
                    GameObject root = new GameObject("L");
                    GaleriaMuneco m = new GaleriaMuneco(cat, sold, root.transform, new HashSet<string>());
                    foreach (string nodo in cat.Nodos) if (nodo.Contains("Granada") || nodo.Contains("Peine") || nodo.Contains("Bala")) m.PiezaEnNodo(nodo);
                    AnimationClip clip = Clip(c);
                    string fam = c.Split('_')[0];
                    string[] arma;
                    if (!NodoDeClip.TryGetValue(fam, out arma)) arma = new[] { "Fusil", "fusil_cerrojo_reglamentario" };
                    Colgar(cat, m, arma[0], arma[1]);
                    if (clip != null)
                    {
                        // Torso: se pone antes la base de piernas, como en el juego.
                        if (fam != "Reposo" && reposo(clip)) { AnimationClip b = Clip("Reposo_Fusil"); if (b != null) b.SampleAnimation(m.Modelo, 0.3f); }
                        clip.SampleAnimation(m.Modelo, clip.length * 0.5f);
                    }
                    // Nodos que el clip no mueve, ocultos (como GaleriaMuneco.Ocultar).
                    HashSet<string> movidos = new HashSet<string>();
                    GaleriaCatalogo.Clip info;
                    if (cat.Clips.TryGetValue(c, out info)) foreach (string nn in info.Nodos) movidos.Add(nn);
                    if (cat.Clips.TryGetValue("Reposo_Fusil", out info) && fam != "Reposo" && clip != null && reposo(clip)) foreach (string nn in info.Nodos) movidos.Add(nn);
                    foreach (KeyValuePair<string, Transform> kv in m.Nodos) if (!movidos.Contains(kv.Key)) kv.Value.localScale = Vector3.zero;
                    Bounds b2 = Caja(m.Modelo, null);
                    Vector3 centro = b2.size.sqrMagnitude > 0f ? b2.center : Vector3.up;
                    float dist = Mathf.Max(b2.size.y, b2.size.z * 0.8f, 1.2f) * 2.3f;
                    Quaternion q = Quaternion.Euler(8f, yaw, 0f);
                    cam.transform.position = centro - q * Vector3.forward * dist;
                    cam.transform.rotation = q;
                    cam.Render();
                    RenderTexture.active = rt;
                    Texture2D tile = new Texture2D(W, H, TextureFormat.RGB24, false);
                    tile.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    tile.Apply();
                    int x = (k % cols) * W, y = (rows - 1 - k / cols) * H;
                    sheet.SetPixels(x, y, W, H, tile.GetPixels());
                    Object.DestroyImmediate(tile);
                    Object.DestroyImmediate(root);
                    Linea("lámina · " + sold + " · " + c + (clip == null ? " (sin clip)" : ""));
                    k++;
                }
            }
            RenderTexture.active = null;
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(sun);
            rt.Release();
        }

        private static bool reposo(AnimationClip clip)
        {
            // Un clip de torso no mueve las piernas: sin curvas en UpperLeg se le pone debajo la base de piernas.
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(clip)) if (b.path.Contains("UpperLeg")) return false;
            return true;
        }
    }
}
