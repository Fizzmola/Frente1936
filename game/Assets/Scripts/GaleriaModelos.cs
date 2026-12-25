using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Galería de modelos: lee el índice que escribe tools/blender/exportar_galeria.py
    /// (Resources/Galeria/catalogo_*.txt) con los clips, armas, piezas, soldados y edificios exportados.
    /// </summary>
    public sealed class GaleriaCatalogo
    {
        public sealed class Clip
        {
            public string Nombre;
            public string Lote;
            public int Fotogramas;
            public bool Bucle;
            public bool Torso;
            public readonly List<KeyValuePair<int, string>> Eventos = new List<KeyValuePair<int, string>>();
            public readonly List<string> Nodos = new List<string>();
            public float Duracion { get { return Mathf.Max(1, Fotogramas) / 30f; } }
        }

        public sealed class Arma
        {
            public string Clave;
            public string Familia;
            public string Nombre;
            public float Largo;
            /// <summary>Miras, manos y piezas móviles de su malla; null si el catálogo no los trae.</summary>
            public Puntos Puntos;
        }

        /// <summary>
        /// Puntos de una malla de arma (catalogo_puntos_armas.txt, lo escribe tools/blender/armas.py), en los ejes del
        /// arma: x derecha, y arriba, z hacia la boca, origen en el gatillo. En metros.
        /// </summary>
        public sealed class Puntos
        {
            public string Modo;
            public string Agarre;
            public string Apoyo;
            public Vector3? Alza, Punto, Boca, Derecha, Izquierda, Cerrojo, Manilla, Cargador, Carga, Salida, Vaina;
        }

        public sealed class Edificio
        {
            public string Clave;
            public string Grupo;
        }

        public readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        public readonly List<Clip> OrdenClips = new List<Clip>();
        public readonly List<Arma> Armas = new List<Arma>();
        public readonly List<Edificio> Edificios = new List<Edificio>();
        public readonly List<string> Soldados = new List<string>();
        /// <summary>Nodo animado → recurso de su malla en Galeria/Piezas (se prefiere el lote 03, el de las familias de armas).</summary>
        public readonly Dictionary<string, string> Piezas = new Dictionary<string, string>();
        public readonly HashSet<string> Nodos = new HashSet<string>();
        private readonly Dictionary<string, Puntos> puntos = new Dictionary<string, Puntos>();

        public bool Vacio { get { return Clips.Count == 0 || Soldados.Count == 0; } }

        public static GaleriaCatalogo Cargar()
        {
            GaleriaCatalogo c = new GaleriaCatalogo();
            TextAsset[] files = Resources.LoadAll<TextAsset>("Galeria");
            if (files == null) return c;
            foreach (TextAsset f in files)
                if (f != null && f.name.StartsWith("catalogo")) c.Leer(f.text);
            foreach (Arma a in c.Armas) c.puntos.TryGetValue(a.Clave, out a.Puntos);
            return c;
        }

        private void Leer(string text)
        {
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string[] p = line.Split('|');
                switch (p[0])
                {
                    case "CLIP":
                        if (p.Length < 8) break;
                        Clip clip = new Clip { Nombre = p[1], Lote = p[2], Fotogramas = Entero(p[3]), Bucle = p[4] == "1", Torso = p[5] == "torso" };
                        foreach (string ev in p[6].Split(','))
                        {
                            int colon = ev.IndexOf(':');
                            if (colon > 0) clip.Eventos.Add(new KeyValuePair<int, string>(Entero(ev.Substring(0, colon)), ev.Substring(colon + 1)));
                        }
                        foreach (string n in p[7].Split(';'))
                            if (n.Length > 0) { clip.Nodos.Add(n); Nodos.Add(n); }
                        if (!Clips.ContainsKey(clip.Nombre)) OrdenClips.Add(clip);
                        Clips[clip.Nombre] = clip;
                        break;
                    case "ARMA":
                        if (p.Length < 5) break;
                        Armas.Add(new Arma { Clave = p[1], Familia = p[2], Nombre = p[3], Largo = Real(p[4]) });
                        break;
                    case "PUNTOS":
                        if (p.Length < 16) break;
                        puntos[p[1]] = new Puntos
                        {
                            Modo = p[2], Agarre = p[3], Alza = Vector(p[4]), Punto = Vector(p[5]), Boca = Vector(p[6]),
                            Derecha = Vector(p[7]), Izquierda = Vector(p[8]), Cerrojo = Vector(p[9]), Manilla = Vector(p[10]),
                            Cargador = Vector(p[11]), Carga = Vector(p[12]), Salida = Vector(p[13]), Vaina = Vector(p[14]), Apoyo = p[15],
                        };
                        break;
                    case "EDIF":
                        if (p.Length < 3) break;
                        Edificios.Add(new Edificio { Clave = p[1], Grupo = p[2] });
                        break;
                    case "SOLD":
                        if (p.Length >= 2 && !Soldados.Contains(p[1])) Soldados.Add(p[1]);
                        break;
                    case "PIEZA":
                        if (p.Length < 4) break;
                        string prev;
                        if (!Piezas.TryGetValue(p[1], out prev) || p[2] == "03") Piezas[p[1]] = p[3];
                        Nodos.Add(p[1]);
                        break;
                }
            }
        }

        private static Vector3? Vector(string s)
        {
            string[] p = s.Split(',');
            if (p.Length != 3) return null;
            return new Vector3(Real(p[0]), Real(p[1]), Real(p[2]));
        }

        private static int Entero(string s)
        {
            int v;
            return int.TryParse(s, out v) ? v : 0;
        }

        private static float Real(string s)
        {
            float v;
            return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0f;
        }
    }

    /// <summary>
    /// Un soldado exportado con sus clips de Blender. Los clips usan animación «Legacy»: cada uno mueve el rig
    /// (Fusilero_Rig/…) y los nodos de atrezo hermanos (Fusil, Peine, Pistola…). Un nodo que el clip activo no
    /// mueve se oculta, para que no quede a la vista lo que dejó el clip anterior.
    /// </summary>
    public sealed class GaleriaMuneco
    {
        public readonly GameObject Raiz;
        public readonly GameObject Modelo;
        public readonly Animation Anim;
        /// <summary>Mallas sin afinar del mismo soldado, por el nombre de la buena.</summary>
        public readonly Dictionary<string, Mesh> Lejanas = new Dictionary<string, Mesh>();
        public readonly Transform Cabeza;
        public readonly Transform Columna;
        public readonly Dictionary<string, Transform> Nodos = new Dictionary<string, Transform>();
        public readonly List<Renderer> RenderCabeza = new List<Renderer>();
        private readonly GaleriaCatalogo cat;
        /// <summary>Un nodo de atrezo y las piezas colgadas de él, que se apagan cuando el nodo no se ve.</summary>
        private sealed class Nodo
        {
            public Transform T;
            public readonly List<GameObject> Piezas = new List<GameObject>();
            public bool Puestas = true;
            public int Movido, DeTorso;
            public bool Arma;
        }

        private sealed class Pista
        {
            public AnimationState Estado;
            public bool Torso, EnUso;
            public Nodo[] Nodos;
        }

        private readonly Dictionary<string, Nodo> porNombre = new Dictionary<string, Nodo>();
        private readonly List<Nodo> todos = new List<Nodo>();
        private readonly Dictionary<string, Pista> pistas = new Dictionary<string, Pista>();
        /// <summary>Clips que pueden tener peso: preguntar cada fotograma por los sesenta de cada soldado costaba más que animarlos.</summary>
        private readonly List<Pista> enUso = new List<Pista>();
        private int vuelta;
        /// <summary>La galería pone clips por su cuenta: allí se miran todos siempre.</summary>
        private readonly bool todosEnUso;
        private readonly Transform cadera;
        private Matrix4x4 caderaRef = Matrix4x4.identity;
        private bool hayRef;
        /// <summary>Centro del puño (lo que se coge queda ahí) en coordenadas del hueso de cada mano.</summary>
        public Vector3 PalmaDer, PalmaIzq;
        /// <summary>Piel de la palma izquierda: ahí descansa el guardamanos.</summary>
        public Vector3 PielIzq;
        /// <summary>Dónde tenía la palma la mano de caja con la que se animaron los clips: solo para saber si el clip la tiene en el arma.</summary>
        public Vector3 ClipDer, ClipIzq;
        /// <summary>Hacia dónde van los dedos y hacia dónde mira la palma, en los ejes de cada hueso.</summary>
        public Vector3 DedosDer, DedosIzq, CaraDer, CaraIzq;
        public bool HayPalmas;

        private static int creados;

        private static bool EsDeArma(string nodo)
        {
            if (nodo.StartsWith("Ametralladora") || nodo.StartsWith("Mortero")) return true;
            foreach (GaleriaFamilia f in GaleriaFamilia.Todas.Values)
            {
                if (f.Nodo == nodo) return true;
                foreach (string a in f.Alternos) if (a == nodo) return true;
                foreach (string p in f.Partes) if (p == nodo) return true;
            }
            return false;
        }

        public GaleriaMuneco(GaleriaCatalogo catalogo, string soldado, Transform padre) : this(catalogo, soldado, padre, null) { }

        /// <summary>Con <paramref name="soloClips"/> se añaden solo esos clips (la batalla no necesita los gestos de la galería).</summary>
        public GaleriaMuneco(GaleriaCatalogo catalogo, string soldado, Transform padre, HashSet<string> soloClips)
        {
            cat = catalogo;
            todosEnUso = soloClips == null;
            Raiz = new GameObject("Soldado " + soldado);
            Raiz.transform.SetParent(padre, false);
            GameObject prefab = Resources.Load<GameObject>("Galeria/Soldados/" + soldado);
            Modelo = prefab != null ? Object.Instantiate(prefab, Raiz.transform) : new GameObject("Sin modelo");
            if (prefab == null) Modelo.transform.SetParent(Raiz.transform, false);
            foreach (Mesh m in Resources.LoadAll<Mesh>("Galeria/Soldados/" + soldado))
                if (m.name.EndsWith("_lejos")) Lejanas[m.name.Substring(0, m.name.Length - 6)] = m;
            Telas.Vestir(Modelo);
            Telas.Variar(Modelo, creados++);
            Modelo.transform.localPosition = Vector3.zero;
            Modelo.transform.localRotation = Quaternion.identity;
            foreach (SkinnedMeshRenderer r in Modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true)) CajaDelCuerpo(r);
            Cabeza = Buscar(Modelo.transform, "Head");
            cadera = Buscar(Modelo.transform, "Hips");
            Columna = Buscar(Modelo.transform, "Spine");
            foreach (Renderer r in Modelo.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                // Atrezo de la muestra de Blender que estaba en el suelo junto al soldado (botiquín, vendaje, caja,
                // gorra de repuesto). Va emparentado al rig: dentro del juego flotaría delante de él siempre.
                if (n.Contains("_Suelo") || n.Contains("_Repuesto")) { r.gameObject.SetActive(false); continue; }
                if (n.Contains("Cabeza") || n.Contains("Tocado") || n.Contains("Casco") || n.Contains("Gorr")) RenderCabeza.Add(r);
            }
            foreach (string nodo in cat.Nodos)
            {
                GameObject g = new GameObject(nodo);
                g.transform.SetParent(Modelo.transform, false);
                g.transform.localScale = Vector3.zero;
                Nodos[nodo] = g.transform;
                Nodo n = new Nodo { T = g.transform, Arma = EsDeArma(nodo) };
                porNombre[nodo] = n;
                todos.Add(n);
            }
            Anim = Modelo.GetComponent<Animation>();
            if (Anim == null) Anim = Modelo.AddComponent<Animation>();
            Anim.playAutomatically = false;
            Anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (GaleriaCatalogo.Clip c in cat.OrdenClips)
                if (soloClips == null || soloClips.Contains(c.Nombre)) Anadir(c);
            // Cadera de pie, de referencia: los clips de torso se animaron con el soldado de pie.
            AnimationClip pie = CargarClip("Reposo_Fusil");
            if (pie != null && cadera != null)
            {
                pie.SampleAnimation(Modelo, 0f);
                caderaRef = Modelo.transform.worldToLocalMatrix * cadera.localToWorldMatrix;
                hayRef = true;
                MedirPalmas();
            }
        }

        /// <summary>
        /// En Reposo_Fusil se sabe en qué punto del fusil está cada palma. De ahí sale su sitio en el hueso de la mano,
        /// sin depender de cómo oriente los huesos el importador.
        /// </summary>
        private void MedirPalmas()
        {
            Transform fusil, der = Buscar(Modelo.transform, "RightHand"), izq = Buscar(Modelo.transform, "LeftHand");
            if (der == null || izq == null || !Nodos.TryGetValue("Fusil", out fusil) || fusil.localScale.x < 0.01f) return;
            PalmaDer = ClipDer = der.InverseTransformPoint(DelArma(fusil, new Vector3(0.026f, -0.063f, -0.044f)));
            PalmaIzq = PielIzq = ClipIzq = izq.InverseTransformPoint(DelArma(fusil, new Vector3(0.002f, -0.049f, 0.202f)));
            // La mano que se ve la hace Escultor.Mano: su hueco, su palma y sus dedos se pasan al hueso con la pose de atado.
            foreach (SkinnedMeshRenderer r in Modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || !r.name.EndsWith("_Piel")) continue;
                Transform[] huesos = r.bones;
                Matrix4x4[] atado = r.sharedMesh.bindposes;
                for (int i = 0; i < huesos.Length && i < atado.Length; i++)
                {
                    if (huesos[i] == der)
                    {
                        PalmaDer = atado[i].MultiplyPoint3x4(new Vector3(0.820f, 0f, 1.395f));
                        DedosDer = atado[i].MultiplyVector(Vector3.right).normalized;
                        CaraDer = atado[i].MultiplyVector(Vector3.back).normalized;
                    }
                    if (huesos[i] != izq) continue;
                    PalmaIzq = atado[i].MultiplyPoint3x4(new Vector3(-0.820f, 0f, 1.395f));
                    PielIzq = atado[i].MultiplyPoint3x4(new Vector3(-0.820f, 0f, 1.417f));
                    DedosIzq = atado[i].MultiplyVector(Vector3.left).normalized;
                    CaraIzq = atado[i].MultiplyVector(Vector3.back).normalized;
                }
            }
            HayPalmas = true;
        }

        /// <summary>Punto del arma (z hacia la boca, y arriba) colgada de un nodo animado, en el mundo.</summary>
        public static Vector3 DelArma(Transform nodo, Vector3 p) { return nodo.TransformPoint(new Vector3(p.x, -p.z, p.y)); }
        /// <summary>Lo contrario: un punto del mundo, en los ejes del arma.</summary>
        public static Vector3 EnElArma(Transform nodo, Vector3 mundo)
        {
            Vector3 v = nodo.InverseTransformPoint(mundo);
            return new Vector3(v.x, v.z, -v.y);
        }

        /// <summary>Los clips se han muestreado en este fotograma: fuera de cámara los huesos conservan la postura anterior.</summary>
        public bool Muestreado { get { return Visible(); } }

        // Los clips son recursos compartidos: se buscan una vez y sirven para todos los soldados.
        private static readonly Dictionary<string, AnimationClip> clipCache = new Dictionary<string, AnimationClip>();

        private static AnimationClip CargarClip(string nombre)
        {
            AnimationClip clip;
            if (clipCache.TryGetValue(nombre, out clip) && clip != null) return clip;
            clip = null;
            AnimationClip[] found = Resources.LoadAll<AnimationClip>("Galeria/Clips/" + nombre);
            if (found != null)
                foreach (AnimationClip a in found)
                    if (a != null && !a.name.StartsWith("__preview")) { clip = a; break; }
            if (clip != null) clip.legacy = true;
            clipCache[nombre] = clip;
            return clip;
        }

        /// <summary>Pone en un nodo la malla de su pieza exportada (balas, peines, granadas, herramientas…).</summary>
        public void PiezaEnNodo(string nodo)
        {
            Transform t;
            string recurso;
            if (!Nodos.TryGetValue(nodo, out t) || !cat.Piezas.TryGetValue(nodo, out recurso)) return;
            if (t.childCount > 0) return;
            GameObject pieza = Colgar(Resources.Load<GameObject>("Galeria/Piezas/" + recurso), t);
            if (pieza == null) return;
            Nodo n = porNombre[nodo];
            n.Piezas.Add(pieza);
            if (!n.Puestas) pieza.SetActive(false);
        }

        public void VaciarNodo(string nodo)
        {
            Transform t;
            if (!Nodos.TryGetValue(nodo, out t)) return;
            porNombre[nodo].Piezas.Clear();
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>
        /// Cuelga un modelo exportado de un nodo animado. Blender guarda la conversión de ejes en los objetos raíz
        /// del FBX; dentro de un nodo que ya la lleva por la animación, esos hijos van en identidad.
        /// </summary>
        public static GameObject Colgar(GameObject prefab, Transform nodo)
        {
            return Cuelga(prefab, nodo);
        }

        private static readonly Dictionary<Mesh, Mesh> sencillas = new Dictionary<Mesh, Mesh>(), finas = new Dictionary<Mesh, Mesh>();
        private static readonly HashSet<string> cargadas = new HashSet<string>();

        /// <summary>Empareja cada malla de un arma con la suya sin afinar.</summary>
        public static void CargaLejanas(string recurso)
        {
            if (!cargadas.Add(recurso)) return;
            Mesh[] todas = Resources.LoadAll<Mesh>(recurso);
            foreach (Mesh lejos in todas)
                foreach (Mesh fina in todas)
                    if (lejos.name == fina.name + "_lejos") { sencillas[fina] = lejos; finas[lejos] = fina; }
        }

        /// <summary>Empareja dos mallas hechas en el juego, como las mitades de una escopeta.</summary>
        public static void Empareja(Mesh fina, Mesh lejos) { sencillas[fina] = lejos; finas[lejos] = fina; }

        /// <summary>
        /// La caja que trae cada pieza del cuerpo es la de la pose en cruz: arrodillado, las botas quedaban fuera de la suya
        /// y desaparecían según el encuadre. Vale para todas una caja alrededor de la cadera que abarque cualquier postura.
        /// </summary>
        public static void CajaDelCuerpo(SkinnedMeshRenderer r)
        {
            Transform raiz = r.rootBone != null ? r.rootBone : r.transform;
            Vector3 e = raiz.lossyScale;
            r.localBounds = new Bounds(Vector3.zero, new Vector3(2.4f / Mathf.Max(1e-4f, Mathf.Abs(e.x)), 2.4f / Mathf.Max(1e-4f, Mathf.Abs(e.y)), 2.4f / Mathf.Max(1e-4f, Mathf.Abs(e.z))));
        }

        /// <summary>La versión sencilla o la fina de esa malla; si no tiene pareja, ella misma.</summary>
        public static Mesh Cambia(Mesh m, bool sencilla)
        {
            Mesh otra;
            return m != null && (sencilla ? sencillas : finas).TryGetValue(m, out otra) ? otra : m;
        }

        private static GameObject Cuelga(GameObject prefab, Transform nodo)
        {
            if (prefab == null) return null;
            GameObject g = Object.Instantiate(prefab, nodo);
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
            foreach (Collider c in g.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            Telas.Vestir(g);
            return g;
        }

        private void Anadir(GaleriaCatalogo.Clip c)
        {
            AnimationClip clip = CargarClip(c.Nombre);
            if (clip == null) return;
            Anim.AddClip(clip, c.Nombre);
            AnimationState st = Anim[c.Nombre];
            if (st == null) return;
            st.wrapMode = c.Bucle ? WrapMode.Loop : WrapMode.ClampForever;
            if (c.Torso)
            {
                st.layer = 1;
                if (Columna != null) st.AddMixingTransform(Columna, true);
                foreach (string n in c.Nodos)
                {
                    Transform t;
                    if (Nodos.TryGetValue(n, out t)) st.AddMixingTransform(t, true);
                }
            }
            Pista p = new Pista { Estado = st, Torso = c.Torso };
            List<Nodo> mueve = new List<Nodo>();
            foreach (string nodo in c.Nodos)
            {
                Nodo n;
                if (porNombre.TryGetValue(nodo, out n)) mueve.Add(n);
            }
            p.Nodos = mueve.ToArray();
            pistas[c.Nombre] = p;
            if (todosEnUso) Estado(c.Nombre);
        }

        public bool Tiene(string clip) { return clip != null && pistas.ContainsKey(clip); }

        /// <summary>Estado de un clip, o null si este soldado no lo tiene. Desde aquí cuenta como clip en uso.</summary>
        public AnimationState Estado(string clip)
        {
            Pista p;
            if (clip == null || !pistas.TryGetValue(clip, out p)) return null;
            if (!p.EnUso)
            {
                p.EnUso = true;
                enUso.Add(p);
            }
            return p.Estado;
        }

        /// <summary>
        /// Oculta lo que ningún clip activo mueve y recoloca lo que mueve el torso. Se llama en LateUpdate, después
        /// del muestreo.
        /// </summary>
        public void Ocultar()
        {
            vuelta++;
            float torso = 0f;
            for (int i = enUso.Count - 1; i >= 0; i--)
            {
                Pista p = enUso[i];
                float peso = p.Estado.enabled ? p.Estado.weight : 0f;
                if (peso <= 0.001f)
                {
                    // Recién pedido aún no pesa, pero ya está encendido: solo se olvida el que se ha apagado.
                    if (!todosEnUso && !p.Estado.enabled) { p.EnUso = false; enUso.RemoveAt(i); }
                    continue;
                }
                if (p.Torso) torso += peso;
                foreach (Nodo n in p.Nodos)
                {
                    // Lo que se coge aparece cuando la mano ya ha llegado, no flotando mientras funde la postura.
                    if (!n.Arma && peso < 0.8f && !todosEnUso) continue;
                    n.Movido = vuelta;
                    if (p.Torso) n.DeTorso = vuelta;
                }
            }
            foreach (Nodo n in todos)
            {
                bool ver = n.Movido == vuelta;
                if (!ver) { if (n.Puestas || n.T.localScale.x != 0f) n.T.localScale = Vector3.zero; }
                else ver = n.T.localScale.x > 0.01f;
                // A escala cero no se ve, pero se dibujaba igual: cada soldado llevaba decenas de piezas de más.
                if (n.Puestas == ver) continue;
                n.Puestas = ver;
                foreach (GameObject g in n.Piezas) if (g != null) g.SetActive(ver);
            }
            Recolocar(Mathf.Clamp01(torso));
        }

        /// <summary>
        /// Las armas y el atrezo cuelgan de la raíz del modelo, no de los huesos, y los clips de torso los colocan
        /// como si el soldado estuviera de pie. Agachado o andando, la cadera está en otro sitio: sin esto el fusil
        /// se queda a la altura de pie, por encima de la cabeza, y las manos apuntan al aire. Se les aplica el mismo
        /// desplazamiento y giro que tiene la cadera respecto a la de pie.
        /// </summary>
        private Renderer[] renderers;
        private int visto = -1;
        private bool aLaVista;

        private bool Visible()
        {
            if (Anim.cullingType == AnimationCullingType.AlwaysAnimate) return true;
            // Se pregunta varias veces por fotograma y soldado: la respuesta vale para todo el fotograma.
            if (visto == Time.frameCount) return aLaVista;
            visto = Time.frameCount;
            if (renderers == null) renderers = Modelo.GetComponentsInChildren<Renderer>(true);
            aLaVista = false;
            foreach (Renderer r in renderers) if (r != null && r.isVisible) { aLaVista = true; break; }
            return aLaVista;
        }

        private void Recolocar(float peso)
        {
            if (!hayRef || peso <= 0.001f) return;
            // Sin muestreo nuevo (modelo fuera de cámara) los nodos conservan el desplazamiento anterior: no repetirlo.
            if (!Visible()) return;
            Matrix4x4 ahora = Modelo.transform.worldToLocalMatrix * cadera.localToWorldMatrix;
            Matrix4x4 d = ahora * caderaRef.inverse;
            Quaternion giro = d.rotation;
            foreach (Nodo n in todos)
            {
                if (n.DeTorso != vuelta) continue;
                Transform t = n.T;
                Vector3 p = t.localPosition;
                t.localPosition = Vector3.Lerp(p, d.MultiplyPoint3x4(p), peso);
                t.localRotation = Quaternion.Slerp(t.localRotation, giro * t.localRotation, peso);
            }
        }

        public bool Visible(string nodo)
        {
            Transform t;
            return nodo != null && Nodos.TryGetValue(nodo, out t) && t.localScale.x > 0.01f;
        }

        public static Transform Buscar(Transform t, string nombre)
        {
            if (t == null) return null;
            if (t.name == nombre) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = Buscar(t.GetChild(i), nombre);
                if (r != null) return r;
            }
            return null;
        }
    }
}
