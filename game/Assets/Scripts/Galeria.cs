using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Galería jugable sin enemigos: un llano con los edificios, el atrezo, los soldados y las armas exportados
    /// de Blender (Resources/Galeria). El jugador lleva el soldado animado con todos los clips. Se abre desde
    /// Campo de entrenamiento y deja la batalla de fondo en pausa mientras dura.
    /// </summary>
    public sealed class Galeria : MonoBehaviour
    {
        public static bool Activa { get; private set; }

        private static readonly Vector3 Origen = new Vector3(6000f, 0f, 6000f);
        private const float Calle = 12f;

        private GameSession session;
        private GaleriaCatalogo cat;
        private GameObject mundo;
        private Camera cam;
        private Camera camaraJuego;
        private AudioListener oidoJuego;
        private GaleriaJugador jugador;
        /// <summary>Galería abierta (para las capturas automáticas).</summary>
        public static Galeria Instancia { get; private set; }
        public GaleriaJugador Jugador { get { return jugador; } }
        /// <summary>Raíz de todo lo que desaparece al cerrar la galería.</summary>
        public Transform Raiz { get { return mundo.transform; } }
        private Material baseMaterial;
        private bool niebla;
        private bool pausaAntes;
        private bool ayuda = true;
        private readonly Dictionary<Color, Material> pinturas = new Dictionary<Color, Material>();
        private readonly Dictionary<string, AudioClip> sonidos = new Dictionary<string, AudioClip>();
        private readonly List<KeyValuePair<float, System.Action>> agenda = new List<KeyValuePair<float, System.Action>>();
        private readonly List<KeyValuePair<Vector3, string>> rotulos = new List<KeyValuePair<Vector3, string>>();
        private readonly List<KeyValuePair<GameObject, GaleriaCatalogo.Arma>> expuestas = new List<KeyValuePair<GameObject, GaleriaCatalogo.Arma>>();
        private readonly List<KeyValuePair<GameObject, string>> puestos = new List<KeyValuePair<GameObject, string>>();
        private readonly List<GaleriaMuneco> desfile = new List<GaleriaMuneco>();
        private readonly List<string> desfileClip = new List<string>();
        private float desfileSiguiente;
        private int desfileIndice;
        private GUIStyle estilo, estiloRotulo, estiloTitulo;

        /// <summary>Abre la galería. Devuelve un texto de error si faltan los modelos exportados.</summary>
        public static string Abrir(GameSession session)
        {
            if (Activa) return null;
            GaleriaCatalogo cat = GaleriaCatalogo.Cargar();
            if (cat.Vacio) return "Faltan los modelos de la galería: ejecuta tools/blender/exportar_galeria.py y abre Unity para importarlos.";
            GameObject g = new GameObject("Galería de modelos");
            Galeria gal = g.AddComponent<Galeria>();
            gal.session = session;
            gal.cat = cat;
            gal.Construir();
            return null;
        }

        private Vector4 nublado;

        private void Construir()
        {
            Activa = true;
            Instancia = this;
            pausaAntes = session.Paused;
            session.Paused = true;
            niebla = RenderSettings.fog;
            RenderSettings.fog = false;
            nublado = Shader.GetGlobalVector("_Nublado");
            Shader.SetGlobalVector("_Nublado", Vector4.zero);
            camaraJuego = Camera.main;
            if (camaraJuego != null)
            {
                camaraJuego.enabled = false;
                oidoJuego = camaraJuego.GetComponent<AudioListener>();
                if (oidoJuego != null) oidoJuego.enabled = false;
            }
            GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = new Material(probe.GetComponent<Renderer>().sharedMaterial);
            Destroy(probe);
            baseMaterial.SetFloat("_Glossiness", 0.05f);

            mundo = new GameObject("Mundo de la galería");
            mundo.transform.position = Origen;
            GameObject camGo = new GameObject("Cámara de la galería");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 900f;
            cam.fieldOfView = 65f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.72f, 0.82f);
            camGo.AddComponent<AudioListener>();
            if (RenderSettings.sun == null)
            {
                GameObject sol = new GameObject("Sol de la galería");
                sol.transform.SetParent(mundo.transform, false);
                sol.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
                Light l = sol.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.shadows = LightShadows.Soft;
            }

            Suelo();
            Armero();
            Edificios();
            Desfile();
            Pista();

            GameObject j = new GameObject("Jugador de la galería");
            j.transform.SetParent(mundo.transform, false);
            j.transform.position = Origen + new Vector3(0f, 0.05f, -26f);
            jugador = j.AddComponent<GaleriaJugador>();
            jugador.Setup(cat, this, cam);
            jugador.Avisar("Galería de modelos. H muestra u oculta los controles. Esc vuelve al menú.");
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Cerrar()
        {
            Activa = false;
            if (mundo != null) Destroy(mundo);
            foreach (GaleriaMuneco m in desfile) if (m != null && m.Raiz != null) Destroy(m.Raiz);
            if (camaraJuego != null) camaraJuego.enabled = true;
            if (oidoJuego != null) oidoJuego.enabled = true;
            RenderSettings.fog = niebla;
            Shader.SetGlobalVector("_Nublado", nublado);
            session.Paused = pausaAntes;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------------------------------------ Mundo
        private void Suelo()
        {
            GameObject suelo = Caja("Llano", Origen + new Vector3(0f, -0.5f, 60f), new Vector3(520f, 1f, 360f), new Color(0.55f, 0.5f, 0.4f));
            suelo.transform.SetParent(mundo.transform, true);
            for (int i = -6; i <= 6; i++)
            {
                GameObject raya = Caja("Raya", Origen + new Vector3(i * 20f, 0.005f, -34f), new Vector3(0.08f, 0.01f, 8f), new Color(0.42f, 0.38f, 0.3f));
                raya.transform.SetParent(mundo.transform, true);
                Destroy(raya.GetComponent<Collider>());
            }
        }

        /// <summary>Mesas con todas las armas, por familia; F junto a una la coge.</summary>
        private void Armero()
        {
            Dictionary<string, int> porFamilia = new Dictionary<string, int>();
            string[] orden = { "fusil", "subfusil", "pistola", "revolver", "escopeta", "escopeta2", "apoyo", "fija" };
            float z = -42f;
            float x0 = -60f;
            foreach (string fam in orden)
            {
                List<GaleriaCatalogo.Arma> lista = cat.Armas.FindAll(a => a.Familia == fam);
                if (lista.Count == 0) continue;
                GaleriaFamilia fd;
                Rotulo(Origen + new Vector3(x0, 2.1f, z), (GaleriaFamilia.Todas.TryGetValue(fam, out fd) ? GaleriaJugador.Nombre(fd) : "armas fijas").ToUpperInvariant());
                for (int i = 0; i < lista.Count; i++)
                {
                    Vector3 p = Origen + new Vector3(x0 + i * 1.7f, 0f, z);
                    GaleriaCatalogo.Arma a = lista[i];
                    if (fam == "fija")
                    {
                        GameObject puesto = new GameObject("Puesto " + a.Clave);
                        puesto.transform.SetParent(mundo.transform, false);
                        puesto.transform.position = p + new Vector3(i * 3f, 0f, 0f);
                        puesto.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                        Modelo("Galeria/Armas/" + a.Clave, puesto.transform);
                        puestos.Add(new KeyValuePair<GameObject, string>(puesto, a.Clave.Contains("mortero") ? "Mortero_Cargar" : "Ametralladora_Servir"));
                        Rotulo(puesto.transform.position + Vector3.up * 1.3f, a.Nombre + "\nF: usar");
                        continue;
                    }
                    GameObject mesa = Caja("Mesa", p + new Vector3(0f, 0.42f, 0f), new Vector3(1.5f, 0.84f, 0.7f), new Color(0.42f, 0.3f, 0.2f));
                    mesa.transform.SetParent(mundo.transform, true);
                    GameObject soporte = new GameObject("Arma " + a.Clave);
                    soporte.transform.SetParent(mundo.transform, false);
                    soporte.transform.position = p + new Vector3(0f, 1.05f, 0f);
                    soporte.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    Modelo("Galeria/Armas/" + a.Clave, soporte.transform);
                    expuestas.Add(new KeyValuePair<GameObject, GaleriaCatalogo.Arma>(soporte, a));
                    Rotulo(p + new Vector3(0f, 1.55f, 0f), a.Nombre);
                }
                x0 += lista.Count * 1.7f + 4f;
                if (x0 > 60f) { x0 = -60f; z -= 6f; }
            }
        }

        /// <summary>Cada grupo de edificios y atrezo en su calle, uno detrás de otro, con el rótulo de su archivo.</summary>
        private void Edificios()
        {
            string grupo = null;
            // borde = frente de la fila; fondo = lo más hondo que hay en ella: la siguiente empieza detrás, sin solaparse.
            float x = 0f, borde = 4f, fondo = 0f;
            foreach (GaleriaCatalogo.Edificio e in cat.Edificios)
            {
                if (e.Grupo != grupo)
                {
                    borde += grupo == null ? 0f : fondo + Calle;
                    fondo = 0f;
                    grupo = e.Grupo;
                    x = -110f;
                    float z = borde;
                    Rotulo(Origen + new Vector3(-125f, 3f, z), grupo.Replace('_', ' ').ToUpperInvariant());
                }
                GameObject g = new GameObject(e.Clave);
                g.transform.SetParent(mundo.transform, false);
                GameObject m = Modelo("Galeria/Edificios/" + e.Clave, g.transform);
                if (m == null) { Destroy(g); continue; }
                Bounds b;
                if (!Limites(g, out b)) { Destroy(g); continue; }
                float ancho = Mathf.Max(2f, b.size.x);
                if (x > -110f && x + ancho > 150f) { borde += fondo + Calle; fondo = 0f; x = -110f; }
                fondo = Mathf.Max(fondo, b.size.z);
                Vector3 destino = Origen + new Vector3(x + ancho * 0.5f, 0f, borde + b.size.z * 0.5f);
                g.transform.position += destino - new Vector3(b.center.x, b.min.y, b.center.z);
                string titulo = e.Clave.Substring(e.Clave.IndexOf("__") + 2).Replace('_', ' ');
                Rotulo(new Vector3(destino.x, b.size.y + 1.2f, destino.z - b.size.z * 0.5f - 1f), titulo);
                x += ancho + 6f;
            }
        }

        /// <summary>Un soldado de cada uniforme, cada uno repasando en bucle todos los clips exportados.</summary>
        private void Desfile()
        {
            for (int i = 0; i < cat.Soldados.Count; i++)
            {
                GaleriaMuneco m = new GaleriaMuneco(cat, cat.Soldados[i], mundo.transform);
                m.Raiz.transform.position = Origen + new Vector3(-26f + i * 3.6f, 0f, -14f);
                m.Raiz.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (string n in cat.Nodos) m.PiezaEnNodo(n);
                desfile.Add(m);
                desfileClip.Add(null);
                Rotulo(m.Raiz.transform.position + Vector3.up * 2.25f, cat.Soldados[i].Replace('_', ' '));
            }
            desfileIndice = 0;
            AvanzarDesfile();
        }

        private void AvanzarDesfile()
        {
            if (cat.OrdenClips.Count == 0) return;
            for (int i = 0; i < desfile.Count; i++)
            {
                GaleriaCatalogo.Clip c = cat.OrdenClips[(desfileIndice + i * 7) % cat.OrdenClips.Count];
                desfileClip[i] = c.Nombre;
                if (!desfile[i].Tiene(c.Nombre)) continue;
                desfile[i].Anim.Stop();
                AnimationState st = desfile[i].Anim[c.Nombre];
                st.wrapMode = WrapMode.Loop;
                st.layer = 0;
                desfile[i].Anim.Play(c.Nombre);
            }
            desfileIndice = (desfileIndice + 1) % cat.OrdenClips.Count;
            desfileSiguiente = Time.time + 4f;
        }

        /// <summary>Pista de medidas como la del campo L0: muro, parapeto, escalón, ventana y rampa.</summary>
        private void Pista()
        {
            Vector3 b = Origen + new Vector3(34f, 0f, -28f);
            Rotulo(b + new Vector3(0f, 3f, 0f), "PISTA: muro 2,4 · parapeto 1,0 · escalón 0,5 · ventana 0,9");
            Caja("Muro 2,4 m", b + new Vector3(-6f, 1.2f, 0f), new Vector3(4f, 2.4f, 0.4f), new Color(0.6f, 0.55f, 0.48f)).transform.SetParent(mundo.transform, true);
            Caja("Parapeto 1,0 m", b + new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 0.4f), new Color(0.58f, 0.5f, 0.42f)).transform.SetParent(mundo.transform, true);
            Caja("Escalón 0,5 m", b + new Vector3(6f, 0.25f, 0f), new Vector3(3f, 0.5f, 2f), new Color(0.5f, 0.46f, 0.4f)).transform.SetParent(mundo.transform, true);
            Caja("Ventana: alféizar", b + new Vector3(12f, 0.45f, 0f), new Vector3(3f, 0.9f, 0.4f), new Color(0.62f, 0.56f, 0.5f)).transform.SetParent(mundo.transform, true);
            Caja("Ventana: dintel", b + new Vector3(12f, 2.4f, 0f), new Vector3(3f, 0.6f, 0.4f), new Color(0.62f, 0.56f, 0.5f)).transform.SetParent(mundo.transform, true);
            GameObject rampa = Caja("Rampa", b + new Vector3(18f, 0.6f, 2f), new Vector3(3f, 0.2f, 6f), new Color(0.5f, 0.45f, 0.38f));
            rampa.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
            rampa.transform.SetParent(mundo.transform, true);
            for (int i = 0; i < 4; i++)
            {
                GameObject blanco = Caja("Blanco", Origen + new Vector3(-10f + i * 7f, 1f, -80f - i * 25f), new Vector3(0.6f, 1.6f, 0.08f), new Color(0.85f, 0.82f, 0.72f));
                blanco.transform.SetParent(mundo.transform, true);
                Rotulo(blanco.transform.position + Vector3.up * 1.2f, "Blanco " + (54 + i * 25) + " m");
            }
        }

        // ------------------------------------------------------------------------------------------------ Útiles
        public GameObject Modelo(string recurso, Transform padre)
        {
            GameObject prefab = Resources.Load<GameObject>(recurso);
            if (prefab == null) return null;
            GameObject g = Instantiate(prefab, padre);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.identity;
            if (!recurso.StartsWith("Galeria/Edificios")) Telas.Vestir(g);
            return g;
        }

        private static bool Limites(GameObject g, out Bounds b)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>(true);
            b = new Bounds(g.transform.position, Vector3.zero);
            bool hay = false;
            foreach (Renderer r in rs)
            {
                if (!hay) { b = r.bounds; hay = true; }
                else b.Encapsulate(r.bounds);
            }
            return hay;
        }

        public Material Pintura(Color c)
        {
            Material m;
            if (pinturas.TryGetValue(c, out m)) return m;
            m = new Material(baseMaterial);
            m.color = c;
            pinturas[c] = m;
            return m;
        }

        public GameObject Caja(string nombre, Vector3 en, Vector3 tamano, Color color)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nombre;
            g.transform.position = en;
            g.transform.localScale = tamano;
            g.GetComponent<Renderer>().sharedMaterial = Pintura(color);
            return g;
        }

        public GameObject Bola(string nombre, Vector3 en, float diametro, Color color)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = nombre;
            g.transform.position = en;
            g.transform.localScale = new Vector3(diametro, diametro, diametro);
            g.GetComponent<Renderer>().sharedMaterial = Pintura(color);
            Destroy(g.GetComponent<Collider>());
            return g;
        }

        public AudioClip Sonido(string nombre)
        {
            AudioClip c;
            if (sonidos.TryGetValue(nombre, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/Weapons/" + nombre);
            sonidos[nombre] = c;
            return c;
        }

        public void Despues(float segundos, System.Action accion)
        {
            agenda.Add(new KeyValuePair<float, System.Action>(Time.time + segundos, accion));
        }

        private void Rotulo(Vector3 en, string texto)
        {
            rotulos.Add(new KeyValuePair<Vector3, string>(en, texto));
        }

        /// <summary>Arma expuesta o puesto fijo a menos de 2 m. Devuelve el clip del puesto, si es un puesto.</summary>
        public string Cercano(Vector3 desde, out GaleriaCatalogo.Arma arma, out GameObject puesto)
        {
            arma = null;
            puesto = null;
            float mejor = 2.2f;
            foreach (KeyValuePair<GameObject, GaleriaCatalogo.Arma> kv in expuestas)
            {
                float d = Vector3.Distance(desde, kv.Key.transform.position - Vector3.up * 1.05f);
                if (d < mejor) { mejor = d; arma = kv.Value; }
            }
            string clip = null;
            foreach (KeyValuePair<GameObject, string> kv in puestos)
            {
                if (!kv.Key.activeSelf) continue;
                float d = Vector3.Distance(desde, kv.Key.transform.position);
                if (d < mejor) { mejor = d; arma = null; puesto = kv.Key; clip = kv.Value; }
            }
            return clip;
        }

        // ------------------------------------------------------------------------------------------------ Bucle
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Cerrar(); return; }
            if (Input.GetKeyDown(KeyCode.H)) ayuda = !ayuda;
            for (int i = agenda.Count - 1; i >= 0; i--)
            {
                if (Time.time < agenda[i].Key) continue;
                System.Action a = agenda[i].Value;
                agenda.RemoveAt(i);
                if (a != null) a();
            }
            if (Time.time >= desfileSiguiente) AvanzarDesfile();
        }

        private void LateUpdate()
        {
            foreach (GaleriaMuneco m in desfile) if (m != null) m.Ocultar();
        }

        private void OnGUI()
        {
            if (cam == null || jugador == null) return;
            if (estilo == null)
            {
                estilo = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
                estilo.normal.textColor = Color.white;
                estiloRotulo = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                estiloRotulo.normal.textColor = new Color(1f, 0.95f, 0.8f);
                estiloTitulo = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                estiloTitulo.normal.textColor = Color.white;
            }
            Vector3 yo = cam.transform.position;
            foreach (KeyValuePair<Vector3, string> r in rotulos)
            {
                float d = Vector3.Distance(yo, r.Key);
                if (d > 45f) continue;
                Vector3 s = cam.WorldToScreenPoint(r.Key);
                if (s.z <= 0f) continue;
                GUI.Label(new Rect(s.x - 110f, Screen.height - s.y - 20f, 220f, 40f), r.Value, estiloRotulo);
            }
            for (int i = 0; i < desfile.Count; i++)
            {
                if (desfile[i] == null || desfileClip[i] == null) continue;
                Vector3 p = desfile[i].Raiz.transform.position + Vector3.up * 1.95f;
                if (Vector3.Distance(yo, p) > 22f) continue;
                Vector3 s = cam.WorldToScreenPoint(p);
                if (s.z > 0f) GUI.Label(new Rect(s.x - 90f, Screen.height - s.y - 10f, 180f, 22f), desfileClip[i].Replace('_', ' '), estiloRotulo);
            }

            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            if (!jugador.Apuntando || !jugador.PrimeraPersona) GUI.Label(new Rect(cx - 6f, cy - 12f, 20f, 24f), "+", estiloTitulo);

            GaleriaCatalogo.Arma a = jugador.Arma;
            GUI.Label(new Rect(20f, Screen.height - 96f, 640f, 28f), a != null ? a.Nombre + " · " + GaleriaJugador.Nombre(jugador.Familia) : "Sin arma", estiloTitulo);
            GUI.Label(new Rect(20f, Screen.height - 66f, 900f, 24f),
                "Munición " + jugador.Municion + " · " + jugador.PosturaNombre + " · " + (jugador.PrimeraPersona ? "primera persona" : "tercera persona")
                + " · " + jugador.GranadaNombre + " · soldado " + jugador.Soldado.Replace('_', ' '), estilo);
            GUI.Label(new Rect(20f, Screen.height - 40f, 900f, 24f), "Clips: " + jugador.ClipsActivos.Replace('_', ' '), estilo);
            if (Time.time < jugador.MensajeHasta) GUI.Label(new Rect(cx - 300f, 40f, 600f, 50f), jugador.Mensaje, estiloTitulo);

            GaleriaCatalogo.Arma cerca;
            GameObject puesto;
            string clipPuesto = Cercano(jugador.transform.position, out cerca, out puesto);
            if (cerca != null) GUI.Label(new Rect(cx - 200f, cy + 40f, 400f, 26f), "F: coger " + cerca.Nombre, estilo);
            else if (clipPuesto != null) GUI.Label(new Rect(cx - 200f, cy + 40f, 400f, 26f), "F: usar el puesto", estilo);

            if (!ayuda) return;
            GUI.Box(new Rect(Screen.width - 380f, 20f, 360f, 430f), "");
            GUI.Label(new Rect(Screen.width - 366f, 28f, 340f, 420f),
                "GALERÍA DE MODELOS (H)\n" +
                "WASD mover · Mayús correr\n" +
                "C agacharse · Z cuerpo a tierra\n" +
                "Espacio saltar; ante un muro bajo, franquear\n" +
                "Q / E asomarse por una esquina\n" +
                "Clic derecho apuntar · clic izquierdo disparar\n" +
                "R recargar (peine o cargador entero)\n" +
                "T recargar bala a bala; disparo para cerrar\n" +
                "1 arma larga · 2 pistola\n" +
                "Rueda o N / M cambiar de arma\n" +
                "F coger el arma de la mesa o usar un puesto\n" +
                "G granada · Y tipo de granada\n" +
                "B culatazo o bayoneta · K acción de clase\n" +
                "5-9 gestos · J impacto · L caer abatido\n" +
                "P cambiar de soldado · V primera/tercera persona\n" +
                "O girar el modelo 180° si mira al revés\n" +
                "Esc volver al menú", estilo);
        }
    }
}
