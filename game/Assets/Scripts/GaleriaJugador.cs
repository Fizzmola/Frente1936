using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Cómo se coge, dispara y recarga cada familia de armas, con los clips de Blender que le tocan.</summary>
    public sealed class GaleriaFamilia
    {
        public string Id;
        public string Nodo;               // nodo que mueven los clips propios de la familia
        public string[] Alternos;         // nodos que llevan el arma cuando el clip activo es de otra familia (andar, asomarse…)
        public string[] Partes;           // piezas sueltas del arma de referencia (cargador, cañones, bípode)
        public string Referencia;         // arma con la que se animó la familia: solo ella usa las piezas sueltas
        public string Reposo, Mira, DisparoMira, DisparoCadera, Accion;
        public string Recarga;            // peine o cargador entero
        public string BalaInicio, Bala, BalaFin; // una bala cada vez
        public string Sacar, Guardar;
        public string TumbadoDisparo, TumbadoAccion, TumbadoPreparar;
        public int Capacidad;
        public bool Automatica;
        public float Cadencia;
        public string Sonido;
        public bool Secundaria;

        public static readonly Dictionary<string, GaleriaFamilia> Todas = new Dictionary<string, GaleriaFamilia>
        {
            { "fusil", new GaleriaFamilia { Id = "fusil", Nodo = "Fusil", Alternos = new[] { "Fusil_Bayoneta" }, Partes = new string[0], Referencia = "fusil_cerrojo_reglamentario",
                Mira = "Fusil_Mira_Reposo", DisparoMira = "Fusil_Disparo_Mira", DisparoCadera = "Fusil_Disparo_Cadera", Accion = "Fusil_Cerrojo",
                Recarga = "Fusil_Recarga_Peine", BalaInicio = "Fusil_Recarga_Bala_Inicio", Bala = "Fusil_Recarga_Bala", BalaFin = "Fusil_Recarga_Bala_Fin",
                Sacar = "Fusil_Sacar", Guardar = "Fusil_Guardar", TumbadoDisparo = "Tumbado_Disparo", TumbadoAccion = "Tumbado_Cerrojo",
                Capacidad = 5, Cadencia = 0.2f, Sonido = "Rifle" } },
            { "subfusil", new GaleriaFamilia { Id = "subfusil", Nodo = "Subfusil", Alternos = new[] { "Fusil" }, Partes = new[] { "Subfusil_Cargador" }, Referencia = "subfusil_compacto",
                Reposo = "Subfusil_Reposo", Mira = "Subfusil_Mira", DisparoMira = "Subfusil_Rafaga_Mira", DisparoCadera = "Subfusil_Rafaga_Cadera",
                Recarga = "Subfusil_Recarga", Sacar = "Subfusil_Sacar", Guardar = "Subfusil_Guardar", TumbadoDisparo = "Tumbado_Disparo", Capacidad = 30, Automatica = true, Cadencia = 0.1f, Sonido = "Smg" } },
            { "pistola", new GaleriaFamilia { Id = "pistola", Nodo = "Pistola", Alternos = new string[0], Partes = new string[0], Referencia = "pistola_compacta",
                Reposo = "Pistola_Reposo", Mira = "Pistola_Mira", DisparoMira = "Pistola_Disparo", DisparoCadera = "Pistola_Disparo",
                Recarga = "Pistola_Recarga", Sacar = "Pistola_Sacar", Guardar = "Pistola_Guardar", TumbadoDisparo = "Tumbado_Disparo", Capacidad = 8, Cadencia = 0.22f, Sonido = "Pistol", Secundaria = true } },
            { "revolver", new GaleriaFamilia { Id = "revolver", Nodo = "Revolver", Alternos = new[] { "Pistola" }, Partes = new string[0], Referencia = "revolver_servicio",
                Reposo = "Pistola_Reposo", Mira = "Revolver_Mira", DisparoMira = "Revolver_Disparo", DisparoCadera = "Revolver_Disparo",
                BalaInicio = "Revolver_Recarga_Inicio", Bala = "Revolver_Recarga_Bala", BalaFin = "Revolver_Recarga_Fin",
                Sacar = "Pistola_Sacar", Guardar = "Pistola_Guardar", TumbadoDisparo = "Tumbado_Disparo", Capacidad = 6, Cadencia = 0.35f, Sonido = "Pistol", Secundaria = true } },
            { "escopeta", new GaleriaFamilia { Id = "escopeta", Nodo = "Escopeta", Alternos = new[] { "Fusil" }, Partes = new string[0], Referencia = "escopeta_corredera",
                Mira = "Fusil_Mira_Reposo", DisparoMira = "Escopeta_Disparo_Bombeo", DisparoCadera = "Escopeta_Disparo_Bombeo",
                BalaInicio = "Escopeta_Recarga_Inicio", Bala = "Escopeta_Recarga_Bala", BalaFin = "Escopeta_Recarga_Fin",
                Sacar = "Fusil_Sacar", Guardar = "Fusil_Guardar", TumbadoDisparo = "Tumbado_Disparo", Capacidad = 5, Cadencia = 0.3f, Sonido = "Shotgun" } },
            { "escopeta2", new GaleriaFamilia { Id = "escopeta2", Nodo = "Escopeta2", Alternos = new[] { "Fusil" }, Partes = new[] { "Escopeta2_Canones" }, Referencia = "escopeta_dos_canones",
                Mira = "Fusil_Mira_Reposo", DisparoMira = "Escopeta2_Disparo", DisparoCadera = "Escopeta2_Disparo", Recarga = "Escopeta2_Recarga",
                Sacar = "Fusil_Sacar", Guardar = "Fusil_Guardar", TumbadoDisparo = "Tumbado_Disparo", Capacidad = 2, Cadencia = 0.3f, Sonido = "Shotgun" } },
            { "apoyo", new GaleriaFamilia { Id = "apoyo", Nodo = "Apoyo", Alternos = new[] { "Fusil" }, Partes = new[] { "Apoyo_Cargador", "Apoyo_bipode" }, Referencia = "arma_apoyo_bipode",
                Reposo = "Apoyo_Reposo", Mira = "Fusil_Mira_Reposo", DisparoMira = "Fusil_Disparo_Mira", DisparoCadera = "Apoyo_Rafaga_Cadera", Recarga = "Apoyo_Recarga",
                TumbadoDisparo = "Tumbado_Bipode_Rafaga", TumbadoPreparar = "Tumbado_Bipode_Desplegar",
                Capacidad = 25, Automatica = true, Cadencia = 0.13f, Sonido = "Lmg" } },
        };
    }

    /// <summary>
    /// Jugador de la galería: movimiento con CharacterController y el soldado de Blender animado por encima.
    /// Las piernas (capa 0) llevan andar, correr, agacharse, tumbarse, saltar, franquear y asomarse; el torso
    /// (capa 1) apunta, dispara, recarga y cambia de arma. Solo imagen: no hay enemigos ni daño.
    /// </summary>
    public sealed class GaleriaJugador : MonoBehaviour
    {
        private enum Postura { Pie, Agachado, Tumbado }

        public GaleriaCatalogo Cat;
        public Galeria Mundo;
        public Camera Cam;
        public GaleriaMuneco Muneco;
        public string Mensaje = "";
        public float MensajeHasta;

        private CharacterController cc;
        private Postura postura = Postura.Pie;
        private float yaw, pitch, velY, giroModelo;
        private bool primeraPersona;
        private bool apuntando;
        private int soldado;
        private Vector3 velocidad;

        // Piernas
        private string clipPiernas;
        private string unicoPiernas;     // transición o acción de cuerpo entero en curso
        private float unicoPiernasHasta;
        private float unicoPiernasT;
        private bool enElAire;
        private float alturaMax;
        private bool franqueando;
        private Vector3 franqueoDesde, franqueoHasta;
        private float franqueoT;
        private bool muerto;
        private string puestoClip;       // usando ametralladora o mortero fijos
        private GameObject puestoObjeto;
        private int asomar;              // -1 izquierda, 1 derecha

        // Torso y arma
        private readonly List<GaleriaCatalogo.Arma> armas = new List<GaleriaCatalogo.Arma>();
        private int primaria, secundaria;
        private bool conSecundaria;
        private readonly Dictionary<string, int> municion = new Dictionary<string, int>();
        private GameObject armaMalla;
        private GaleriaFuego fuego;
        private string armaMallaClave;
        private string torsoBase;        // bucle del torso (reposo o mira) o null
        private string torsoUnico;       // disparo, cerrojo, recarga…
        private float torsoUnicoT;
        private int recargandoBalas;     // 0 no; 1 inicio; 2 bucle; 3 fin
        private float siguienteDisparo;
        private System.Action alAcabarTorso;
        private int tipoGranada;
        private int accionClase;
        private readonly List<Proyectil> proyectiles = new List<Proyectil>();
        private readonly List<KeyValuePair<GameObject, float>> efimeros = new List<KeyValuePair<GameObject, float>>();
        private AudioSource voz;
        private Light fogonazo;
        private float fogonazoHasta;
        private float retroceso;

        // Primera persona: el arma y las manos van delante de la cámara; el cuerpo solo da sombra.
        private GameObject vista;
        private Transform vistaArma;
        private string vistaClave;
        private float vistaMira, vistaRecarga, vistaPaso, patada;
        private float vistaOjo = -0.075f;
        private bool cuerpoOculto;

        private sealed class Proyectil
        {
            public GameObject G;
            public Vector3 V;
            public bool Humo;
            public float Vida;
        }

        private static readonly string[] Granadas = { "Granada_Lanzar|Asalto_Granada_Redonda|Granada redonda", "Granada_Mango_Lanzar|Granada_Mango|Granada de mango", "Granada_Humo_Rodar|Asalto_Granada_Humo|Bote de humo" };
        private static readonly string[] Gestos = { "Gesto_Alto", "Gesto_Avanzar", "Gesto_Agruparse", "Gesto_Senalar", "Gesto_Agacharse" };

        public string Soldado { get { return Cat.Soldados.Count == 0 ? "" : Cat.Soldados[soldado % Cat.Soldados.Count]; } }
        public GaleriaCatalogo.Arma Arma { get { return armas.Count == 0 ? null : armas[conSecundaria ? secundaria : primaria]; } }
        public GaleriaFamilia Familia { get { GaleriaCatalogo.Arma a = Arma; GaleriaFamilia f; return a != null && GaleriaFamilia.Todas.TryGetValue(a.Familia, out f) ? f : null; } }
        public int Municion { get { GaleriaCatalogo.Arma a = Arma; int n; return a != null && municion.TryGetValue(a.Clave, out n) ? n : 0; } }
        public bool PrimeraPersona { get { return primeraPersona; } set { primeraPersona = value; } }
        public bool Apuntando { get { return apuntando; } }
        public string PosturaNombre { get { return muerto ? "Abatido" : puestoClip != null ? "En el puesto" : postura == Postura.Pie ? "De pie" : postura == Postura.Agachado ? "Agachado" : "Cuerpo a tierra"; } }
        public string GranadaNombre { get { return Granadas[tipoGranada].Split('|')[2]; } }
        public string ClipsActivos { get { return (unicoPiernas ?? clipPiernas ?? "") + (torsoUnico != null ? " + " + torsoUnico : torsoBase != null ? " + " + torsoBase : ""); } }

        public void Setup(GaleriaCatalogo cat, Galeria mundo, Camera cam)
        {
            Cat = cat;
            Mundo = mundo;
            Cam = cam;
            gameObject.layer = 2; // Ignore Raycast: los disparos, la cámara y los franqueos no chocan con el propio jugador
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            voz = gameObject.AddComponent<AudioSource>();
            voz.spatialBlend = 0f;
            voz.playOnAwake = false;
            GameObject luz = new GameObject("Fogonazo");
            luz.transform.SetParent(transform, false);
            fogonazo = luz.AddComponent<Light>();
            fogonazo.type = LightType.Point;
            fogonazo.range = 6f;
            fogonazo.intensity = 0f;
            fogonazo.color = new Color(1f, 0.78f, 0.45f);
            // Fuera del jugador: colgadas de él, las llamas se moverían a su paso.
            GameObject efectos = new GameObject("Fuego y explosiones");
            efectos.transform.SetParent(mundo.Raiz, false);
            fuego = efectos.AddComponent<GaleriaFuego>();
            fuego.Setup(cam, Boca);
            foreach (GaleriaCatalogo.Arma a in cat.Armas)
                if (a.Familia != "fija") { armas.Add(a); municion[a.Clave] = Capacidad(a); }
            primaria = Mathf.Max(0, armas.FindIndex(a => a.Clave == "fusil_cerrojo_reglamentario"));
            secundaria = Mathf.Max(0, armas.FindIndex(a => a.Clave == "pistola_compacta"));
            soldado = Mathf.Max(0, cat.Soldados.IndexOf("Fusilero"));
            CrearMuneco();
        }

        private int Capacidad(GaleriaCatalogo.Arma a)
        {
            GaleriaFamilia f;
            if (!GaleriaFamilia.Todas.TryGetValue(a.Familia, out f)) return 0;
            if (a.Clave.Contains("senales") || a.Clave.Contains("antitanque") || a.Clave.Contains("un_canon")) return 1;
            if (a.Clave.Contains("tambor")) return 50;
            if (a.Clave.Contains("tubular") && f.Id == "fusil") return 8;
            if (a.Clave.Contains("semiauto")) return 10;
            if (a.Clave.Contains("lanzallamas")) return 100;
            return f.Capacidad;
        }

        private void CrearMuneco()
        {
            // El giro elegido con F9 se guarda: la batalla coloca los soldados nuevos igual.
            float guardaGiro = Muneco != null ? Muneco.Raiz.transform.localEulerAngles.y : FiguraAnimada.Giro;
            giroModelo = guardaGiro > 90f ? 180f : 0f;
            if (Muneco != null) Destroy(Muneco.Raiz);
            Muneco = new GaleriaMuneco(Cat, Soldado, transform);
            cuerpoOculto = false;
            Muneco.Raiz.transform.localEulerAngles = new Vector3(0f, guardaGiro, 0f);
            foreach (string n in Cat.Nodos)
                if (!EsNodoArma(n)) Muneco.PiezaEnNodo(n);
            armaMalla = null;
            armaMallaClave = null;
            clipPiernas = null;
            torsoBase = null;
            torsoUnico = null;
            unicoPiernas = null;
            recargandoBalas = 0;
            Piernas(ClipReposo(), 0f);
        }

        private static bool EsNodoArma(string n)
        {
            foreach (GaleriaFamilia f in GaleriaFamilia.Todas.Values)
            {
                if (f.Nodo == n) return true;
                foreach (string p in f.Partes) if (p == n) return true;
            }
            return n == "Fusil_Bayoneta" || n.StartsWith("Ametralladora") || n.StartsWith("Mortero");
        }

        // ------------------------------------------------------------------------------------------------ Update
        private void Update()
        {
            if (Cam == null || Muneco == null) return;
            if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return; }
            float dt = Time.deltaTime;
            Mirar(dt);
            Teclas();
            Mover(dt);
            if (unicoPiernas != null)
            {
                float antes = unicoPiernasT;
                unicoPiernasT += dt;
                Eventos(unicoPiernas, antes, unicoPiernasT);
            }
            Torso(dt);
            Proyectiles(dt);
            Efimeros();
            if (fogonazo.intensity > 0f && Time.time > fogonazoHasta) fogonazo.intensity = 0f;
        }

        private void Mirar(float dt)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float s = apuntando ? 1.2f : 2.4f;
                yaw += Input.GetAxis("Mouse X") * s;
                pitch -= Input.GetAxis("Mouse Y") * s;
            }
            pitch = Mathf.Clamp(pitch - retroceso, -70f, 75f);
            retroceso = Mathf.MoveTowards(retroceso, 0f, dt * 30f);
            if (retroceso > 0f) retroceso *= 0.5f;
            if (puestoClip == null && !muerto) transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void Teclas()
        {
            if (Input.GetKeyDown(KeyCode.V)) primeraPersona = !primeraPersona;
            if (Input.GetKeyDown(KeyCode.O))
            {
                giroModelo = giroModelo == 0f ? 180f : 0f;
                Muneco.Raiz.transform.localEulerAngles = new Vector3(0f, giroModelo, 0f);
                PlayerPrefs.SetInt(FiguraAnimada.ClaveGiro, giroModelo == 0f ? 0 : 1);
                PlayerPrefs.Save();
                Avisar(giroModelo == 0f ? "Modelo sin girar (se usa también en batalla)." : "Modelo girado 180° (se usa también en batalla).");
            }
            if (Input.GetKeyDown(KeyCode.P))
            {
                soldado = (soldado + 1) % Mathf.Max(1, Cat.Soldados.Count);
                CrearMuneco();
                Avisar("Soldado: " + Soldado.Replace('_', ' '));
            }
            if (muerto)
            {
                if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Space)) { muerto = false; unicoPiernas = null; Piernas(ClipReposo(), 0.3f); Avisar("De nuevo en pie."); }
                return;
            }
            if (puestoClip != null)
            {
                if (Input.GetKeyDown(KeyCode.F)) DejarPuesto();
                return;
            }
            if (Input.GetKeyDown(KeyCode.L)) { Morir(); return; }
            if (Input.GetKeyDown(KeyCode.J)) Impacto();
            if (Input.GetKeyDown(KeyCode.F)) Usar();
            if (Input.GetKeyDown(KeyCode.Y)) { tipoGranada = (tipoGranada + 1) % Granadas.Length; Avisar("Granada: " + GranadaNombre); }
            if (Input.GetKeyDown(KeyCode.G)) Granada();
            if (Input.GetKeyDown(KeyCode.B)) CuerpoACuerpo();
            if (Input.GetKeyDown(KeyCode.K)) AccionDeClase();
            for (int i = 0; i < Gestos.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha5 + i)) Torsear(Gestos[i], null);
            if (Input.GetKeyDown(KeyCode.Alpha1) && conSecundaria) Cambiar(false, primaria);
            if (Input.GetKeyDown(KeyCode.Alpha2) && !conSecundaria) Cambiar(true, secundaria);
            int paso = 0;
            float rueda = Input.mouseScrollDelta.y;
            if (rueda > 0.1f || Input.GetKeyDown(KeyCode.M)) paso = 1;
            if (rueda < -0.1f || Input.GetKeyDown(KeyCode.N)) paso = -1;
            if (paso != 0) Siguiente(paso);
            if (Input.GetKeyDown(KeyCode.R)) Recargar(false);
            if (Input.GetKeyDown(KeyCode.T)) Recargar(true);
            if (Input.GetKeyDown(KeyCode.C)) CambiarPostura(postura == Postura.Agachado ? Postura.Pie : Postura.Agachado);
            if (Input.GetKeyDown(KeyCode.Z)) CambiarPostura(postura == Postura.Tumbado ? Postura.Pie : Postura.Tumbado);
            asomar = postura == Postura.Tumbado ? 0 : Input.GetKey(KeyCode.Q) ? -1 : Input.GetKey(KeyCode.E) ? 1 : 0;
        }

        public void Avisar(string texto)
        {
            Mensaje = texto;
            MensajeHasta = Time.time + 3f;
        }

        // ------------------------------------------------------------------------------------------------ Piernas
        private string ClipReposo()
        {
            if (postura == Postura.Agachado) return "Agachado_Reposo";
            if (postura == Postura.Tumbado) return "Tumbado_Reposo";
            return "Reposo_Fusil";
        }

        private void Piernas(string clip, float fundido)
        {
            if (clip == null || !Muneco.Tiene(clip) || clip == clipPiernas) return;
            clipPiernas = clip;
            Muneco.Anim.CrossFade(clip, fundido, PlayMode.StopSameLayer);
        }

        /// <summary>Clip de cuerpo entero que se reproduce una vez; las piernas esperan a que acabe.</summary>
        private bool Unico(string clip, float fundido)
        {
            if (!Muneco.Tiene(clip)) return false;
            unicoPiernas = clip;
            clipPiernas = clip;
            AnimationState st = Muneco.Anim[clip];
            st.time = 0f;
            Muneco.Anim.CrossFade(clip, fundido, PlayMode.StopSameLayer);
            unicoPiernasHasta = Time.time + st.length;
            unicoPiernasT = 0f;
            return true;
        }

        private void CambiarPostura(Postura nueva)
        {
            if (nueva == postura || unicoPiernas != null || !cc.isGrounded) return;
            if (nueva != Postura.Pie && !Libre(nueva)) return;
            if (nueva == Postura.Pie && !Libre(Postura.Pie)) { Avisar("No hay sitio para levantarse."); return; }
            string t = null;
            if (postura == Postura.Pie && nueva == Postura.Agachado) t = "Pie_A_Agachado";
            if (postura == Postura.Agachado && nueva == Postura.Pie) t = "Agachado_A_Pie";
            if (postura == Postura.Pie && nueva == Postura.Tumbado) t = "Pie_A_Tumbado";
            if (postura == Postura.Tumbado && nueva == Postura.Pie) t = "Tumbado_A_Pie";
            if (postura == Postura.Agachado && nueva == Postura.Tumbado) t = "Agachado_A_Tumbado";
            if (postura == Postura.Tumbado && nueva == Postura.Agachado) t = "Tumbado_A_Agachado";
            postura = nueva;
            Capsula();
            CancelarTorso();
            Unico(t, 0.1f);
            GaleriaFamilia f = Familia;
            if (nueva == Postura.Tumbado && f != null && f.TumbadoPreparar != null)
                Mundo.Despues(Muneco.Anim[t] != null ? Muneco.Anim[t].length : 0.8f, () => { if (postura == Postura.Tumbado && unicoPiernas == null) Unico(f.TumbadoPreparar, 0.1f); });
        }

        private bool Libre(Postura p)
        {
            if (p != Postura.Pie) return true;
            RaycastHit hit;
            return !Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.up, out hit, 1.25f);
        }

        private void Capsula()
        {
            float h = postura == Postura.Pie ? 1.8f : postura == Postura.Agachado ? 1.15f : 0.6f;
            cc.height = h;
            cc.radius = postura == Postura.Tumbado ? 0.28f : 0.32f;
            cc.center = new Vector3(0f, h * 0.5f, 0f);
        }

        private void Mover(float dt)
        {
            if (franqueando)
            {
                franqueoT += dt / Mathf.Max(0.2f, Muneco.Anim["Franqueo_Muro"] != null ? Muneco.Anim["Franqueo_Muro"].length : 1f);
                float k = Mathf.Clamp01(franqueoT);
                Vector3 p = Vector3.Lerp(franqueoDesde, franqueoHasta, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.35f;
                cc.enabled = false;
                transform.position = p;
                cc.enabled = true;
                if (k >= 1f) { franqueando = false; unicoPiernas = null; }
                return;
            }
            if (puestoClip != null || muerto) return;

            bool ocupado = unicoPiernas != null && Time.time < unicoPiernasHasta;
            if (unicoPiernas != null && !ocupado) unicoPiernas = null;

            float ax = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float az = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            bool correr = Input.GetKey(KeyCode.LeftShift) && az > 0.1f && postura == Postura.Pie && !apuntando;
            if (ocupado || asomar != 0) { ax = 0f; az = 0f; correr = false; }
            float v = postura == Postura.Tumbado ? 0.45f : postura == Postura.Agachado ? 1.2f : correr ? 4.6f : apuntando ? 1.2f : 1.7f;
            Vector3 dir = transform.right * ax + transform.forward * az;
            if (dir.sqrMagnitude > 1f) dir = dir.normalized;
            Vector3 objetivo = dir * v;
            velocidad = Vector3.Lerp(velocidad, objetivo, Mathf.Clamp01(dt * (cc.isGrounded ? 10f : 1.5f)));

            if (cc.isGrounded)
            {
                if (enElAire)
                {
                    enElAire = false;
                    float caida = alturaMax - transform.position.y;
                    Unico(caida > 2.2f ? "Aterrizaje_Fuerte" : "Salto_Aterrizaje", 0.05f);
                    if (caida > 2.2f) velocidad = Vector3.zero;
                }
                velY = -1f;
                if (Input.GetKeyDown(KeyCode.Space) && !ocupado && postura == Postura.Pie)
                {
                    if (!IntentarFranqueo())
                    {
                        velY = 4.3f;
                        Unico("Salto_Impulso", 0.05f);
                        unicoPiernasHasta = Time.time + 0.12f;
                    }
                }
                else if (Input.GetKeyDown(KeyCode.Space) && postura != Postura.Pie) CambiarPostura(Postura.Pie);
            }
            else
            {
                if (!enElAire) { enElAire = true; alturaMax = transform.position.y; }
                alturaMax = Mathf.Max(alturaMax, transform.position.y);
                velY -= 9.8f * dt;
            }
            if (franqueando) return;
            cc.Move((velocidad + Vector3.up * velY) * dt);

            if (unicoPiernas != null) return;
            float fwd = Vector3.Dot(velocidad, transform.forward);
            float side = Vector3.Dot(velocidad, transform.right);
            float rapidez = velocidad.magnitude;
            string clip;
            if (enElAire && velY < 1f) clip = "Salto_Vuelo";
            else if (asomar != 0) clip = postura == Postura.Agachado ? (asomar < 0 ? "Asomar_Agachado_Izq" : "Asomar_Agachado_Der") : (asomar < 0 ? "Asomar_Izq" : "Asomar_Der");
            else if (postura == Postura.Tumbado) clip = rapidez > 0.1f ? "Tumbado_Arrastre" : "Tumbado_Reposo";
            else if (postura == Postura.Agachado) clip = rapidez > 0.15f ? "Agachado_Paso" : "Agachado_Reposo";
            else if (rapidez < 0.15f)
            {
                clip = "Reposo_Fusil";
                if (clipPiernas == "Carrera_Fusil" && Unico("Frenada", 0.1f)) return;
            }
            else if (correr || rapidez > 3.2f)
            {
                if (clipPiernas == "Reposo_Fusil" && Unico("Arranque_Carrera", 0.08f)) { unicoPiernasHasta = Time.time + 0.25f; return; }
                clip = "Carrera_Fusil";
            }
            else if (Mathf.Abs(side) > Mathf.Abs(fwd)) clip = side > 0f ? "Paso_Lateral_Der" : "Paso_Lateral_Izq";
            else clip = fwd >= 0f ? "Paso_Fusil" : "Paso_Atras_Fusil";
            Piernas(clip, 0.18f);
            AnimationState st = Muneco.Anim[clipPiernas];
            if (st != null && (clip == "Paso_Fusil" || clip == "Paso_Atras_Fusil" || clip.StartsWith("Paso_Lateral") || clip == "Agachado_Paso" || clip == "Tumbado_Arrastre"))
            {
                st.speed = Mathf.Clamp(rapidez / FiguraAnimada.VelocidadNatural(clip), 0.5f, 2.2f);
            }
        }

        /// <summary>Muro, parapeto o ventana de 0,5 a 1,4 m delante: se pasa por encima con Franqueo_Muro.</summary>
        private bool IntentarFranqueo()
        {
            if (!Muneco.Tiene("Franqueo_Muro")) return false;
            Vector3 f = transform.forward;
            RaycastHit bajo;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, f, out bajo, 1.1f)) return false;
            RaycastHit alto;
            if (Physics.Raycast(transform.position + Vector3.up * 1.55f, f, out alto, 1.6f)) return false;
            Vector3 encima = bajo.point + f * 0.9f + Vector3.up * 1.8f;
            RaycastHit suelo;
            if (!Physics.Raycast(encima, -Vector3.up, out suelo, 3f)) return false;
            float altura = suelo.point.y - transform.position.y;
            RaycastHit cima;
            float cimaY = Physics.Raycast(bajo.point + f * 0.12f + Vector3.up * 1.7f, -Vector3.up, out cima, 1.7f) ? cima.point.y - transform.position.y : 1f;
            if (cimaY < 0.4f || cimaY > 1.45f || altura > 0.6f) return false;
            franqueando = true;
            franqueoT = 0f;
            franqueoDesde = transform.position;
            franqueoHasta = new Vector3(suelo.point.x, suelo.point.y + 0.02f, suelo.point.z);
            CancelarTorso();
            Unico("Franqueo_Muro", 0.08f);
            return true;
        }

        // ------------------------------------------------------------------------------------------------ Torso
        private void Torso(float dt)
        {
            GaleriaFamilia f = Familia;
            if (f == null || muerto || puestoClip != null) { PuestoDisparo(); return; }
            bool corriendo = clipPiernas == "Carrera_Fusil" || clipPiernas == "Arranque_Carrera";
            bool libre = unicoPiernas == null && !franqueando && asomar == 0;
            apuntando = Input.GetMouseButton(1) && libre && !corriendo && torsoUnico == null && postura != Postura.Tumbado;

            if (torsoUnico != null)
            {
                AnimationState st = Muneco.Anim[torsoUnico];
                float antes = torsoUnicoT;
                torsoUnicoT += dt * (st != null ? st.speed : 1f);
                Eventos(torsoUnico, antes, torsoUnicoT);
                bool bucle = recargandoBalas == 2;
                if (bucle && Input.GetMouseButtonDown(0)) { FinBalas(); return; }
                if (st == null || (!bucle && torsoUnicoT >= st.length))
                {
                    string acabado = torsoUnico;
                    torsoUnico = null;
                    if (st != null) Muneco.Anim.Blend(acabado, 0f, 0.15f);
                    System.Action fin = alAcabarTorso;
                    alAcabarTorso = null;
                    if (fin != null) fin();
                }
                if (bucle && st != null && torsoUnicoT >= st.length)
                {
                    torsoUnicoT -= st.length;
                    if (Municion >= Capacidad(Arma)) FinBalas();
                }
            }

            string baseClip = postura == Postura.Tumbado || !libre ? null : apuntando ? f.Mira : corriendo ? f.Reposo : f.Reposo;
            if (torsoUnico == null) TorsoBase(baseClip);
            Inclinacion(f);

            if (!libre && postura != Postura.Tumbado) return;
            if (postura == Postura.Tumbado && (unicoPiernas != null || franqueando)) return;
            bool quiere = f.Automatica ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
            if (quiere && Time.time >= siguienteDisparo && (torsoUnico == null || EsDisparo(torsoUnico)) && !corriendo) Disparar(f);
        }

        private bool EsDisparo(string clip)
        {
            GaleriaFamilia f = Familia;
            return f != null && (clip == f.DisparoMira || clip == f.DisparoCadera || clip == f.TumbadoDisparo);
        }

        private void TorsoBase(string clip)
        {
            if (clip == torsoBase) return;
            if (torsoBase != null && Muneco.Tiene(torsoBase)) Muneco.Anim.Blend(torsoBase, 0f, 0.2f);
            torsoBase = clip != null && Muneco.Tiene(clip) ? clip : null;
            if (torsoBase != null)
            {
                Muneco.Anim[torsoBase].time = 0f;
                Muneco.Anim.Blend(torsoBase, 1f, 0.2f);
            }
        }

        /// <summary>Con el fusil apuntado, mezcla las poses de mira arriba y abajo según hacia dónde se mira.</summary>
        private void Inclinacion(GaleriaFamilia f)
        {
            bool fusil = apuntando && f.Mira == "Fusil_Mira_Reposo" && torsoUnico == null;
            float arriba = fusil ? Mathf.Clamp01(-pitch / 45f) : 0f;
            float abajo = fusil ? Mathf.Clamp01(pitch / 45f) : 0f;
            Peso("Fusil_Mira_Arriba", arriba);
            Peso("Fusil_Mira_Abajo", abajo);
        }

        private void Peso(string clip, float w)
        {
            if (!Muneco.Tiene(clip)) return;
            AnimationState st = Muneco.Anim[clip];
            if (w <= 0.01f) { if (st.enabled) Muneco.Anim.Blend(clip, 0f, 0.1f); return; }
            st.layer = 2;
            Muneco.Anim.Blend(clip, w, 0.08f);
        }

        /// <summary>Clip del torso que se reproduce una vez (o en bucle para cargar balas una a una).</summary>
        private bool Torsear(string clip, System.Action alAcabar)
        {
            if (!Muneco.Tiene(clip)) { if (alAcabar != null) alAcabar(); return false; }
            if (torsoUnico != null && torsoUnico != clip) Muneco.Anim.Blend(torsoUnico, 0f, 0.08f);
            GaleriaCatalogo.Clip c;
            bool entero = Cat.Clips.TryGetValue(clip, out c) && !c.Torso;
            if (entero)
            {
                CancelarTorso();
                if (Unico(clip, 0.12f) && alAcabar != null) alAcabar();
                return true;
            }
            if (torsoBase != null && Muneco.Tiene(torsoBase)) Muneco.Anim.Blend(torsoBase, 0f, 0.06f);
            torsoBase = null;
            torsoUnico = clip;
            torsoUnicoT = 0f;
            alAcabarTorso = alAcabar;
            AnimationState st = Muneco.Anim[clip];
            st.time = 0f;
            st.speed = 1f;
            Muneco.Anim.Blend(clip, 1f, 0.06f);
            Muneco.Anim[clip].time = 0f;
            return true;
        }

        private void CancelarTorso()
        {
            if (torsoUnico != null && Muneco.Tiene(torsoUnico)) Muneco.Anim.Blend(torsoUnico, 0f, 0.1f);
            torsoUnico = null;
            alAcabarTorso = null;
            recargandoBalas = 0;
            TorsoBase(null);
        }

        private void Eventos(string clip, float t0, float t1)
        {
            GaleriaCatalogo.Clip c;
            if (!Cat.Clips.TryGetValue(clip, out c)) return;
            foreach (KeyValuePair<int, string> ev in c.Eventos)
            {
                float t = ev.Key / 30f;
                if (t < t0 || t >= t1) continue;
                if (t0 == 0f && t == 0f && ev.Value == "disparo") continue;
                Evento(ev.Value);
            }
        }

        private void Evento(string nombre)
        {
            GaleriaCatalogo.Arma a = Arma;
            switch (nombre)
            {
                case "cerrojo_arriba": case "cerrojo_abierto": case "corredera_atras": case "bascula_abierta": case "tambor_abierto": Sonar("RifleBoltOpen"); break;
                case "cerrojo_cerrado": case "cerrojo_adelante": case "corredera_adelante": case "bascula_cerrada": case "tambor_cerrado": Sonar("RifleBoltClose"); break;
                case "peine_puesto": Sonar("RifleClip1"); break;
                case "cartuchos_dentro":
                    Sonar("RifleClip2");
                    if (a != null) municion[a.Clave] = Capacidad(a);
                    break;
                case "cargador_fuera": Sonar("SmgMagOut"); break;
                case "cargador_dentro":
                    Sonar("SmgMagIn");
                    if (a != null) municion[a.Clave] = Capacidad(a);
                    break;
                case "montado": case "corredera": Sonar("SmgCharge"); break;
                case "bala_dentro": case "cartucho_dentro":
                    Sonar("ShellIn");
                    if (a != null) municion[a.Clave] = Mathf.Min(Capacidad(a), Municion + 1);
                    break;
                case "suelta":
                    if (unicoPiernas != null && unicoPiernas.StartsWith("Granada")) Lanzar();
                    break;
                case "golpe": case "corte": Sonar("RifleBoltClose", 0.5f); break;
            }
        }

        private void Disparar(GaleriaFamilia f)
        {
            GaleriaCatalogo.Arma a = Arma;
            if (a == null) return;
            if (Municion <= 0)
            {
                Sonar("RifleBoltClose", 0.4f);
                siguienteDisparo = Time.time + 0.35f;
                if (Input.GetMouseButtonDown(0)) Recargar(false);
                return;
            }
            string clip = postura == Postura.Tumbado ? f.TumbadoDisparo : apuntando ? f.DisparoMira : f.DisparoCadera;
            if (postura == Postura.Tumbado && clip == null) return;
            municion[a.Clave] = Municion - 1;
            siguienteDisparo = Time.time + f.Cadencia;
            if (postura == Postura.Tumbado && f.Accion != null) siguienteDisparo = Time.time + 1.1f;
            bool semi = a.Clave.Contains("semiauto");
            bool cerrojo = f.Accion != null && !semi && Municion > 0;
            string accion = postura == Postura.Tumbado ? f.TumbadoAccion : f.Accion;
            if (f.Automatica && torsoUnico == clip)
            {
                torsoUnicoT = 0f;
            }
            else
            {
                Torsear(clip, cerrojo && accion != null ? (System.Action)(() => Torsear(accion, null)) : null);
                if (postura == Postura.Tumbado && cerrojo && accion != null) alAcabarTorso = null;
            }
            if (postura == Postura.Tumbado && cerrojo && accion != null) Mundo.Despues(f.Cadencia + 0.25f, () => { if (!muerto && postura == Postura.Tumbado) Unico(accion, 0.08f); });
            Fuego(f);
        }

        /// <summary>Punto del que sale el chorro: delante del arma, o abajo a la derecha del ojo en primera persona.</summary>
        private Vector3 Boca()
        {
            Transform c = Cam.transform;
            if (primeraPersona || armaMalla == null) return c.position + c.forward * 0.9f + c.right * 0.16f - c.up * 0.18f;
            return armaMalla.transform.position + transform.forward * 0.7f;
        }

        private void Fuego(GaleriaFamilia f)
        {
            if (puestoClip == null && Arma != null && Arma.Clave.Contains("lanzallamas"))
            {
                retroceso = 0f;
                fuego.Chorro(Cam.transform.position + Cam.transform.forward * 0.6f, Cam.transform.forward);
                return;
            }
            string s = f.Sonido;
            GaleriaCatalogo.Arma a = Arma;
            if (a != null && f.Id == "fusil" && (a.Clave.Contains("carabina") || a.Clave.Contains("mosqueton"))) s = "Carbine";
            if (a != null && a.Clave.Contains("palanca")) s = "Lever";
            Sonar(s + "Near" + (Random.value < 0.5f ? "1" : "2"));
            retroceso = f.Automatica ? 0.6f : f.Id == "pistola" || f.Id == "revolver" ? 2.2f : 3.4f;
            patada = 1f;
            Transform boca = armaMalla != null ? armaMalla.transform : transform;
            fogonazo.transform.position = boca.position + Cam.transform.forward * 0.5f;
            fogonazo.intensity = 3.5f;
            fogonazoHasta = Time.time + 0.05f;
            Vector3 origen = Cam.transform.position;
            Vector3 dir = Cam.transform.forward;
            float dispersion = apuntando ? 0.004f : 0.03f;
            int perdigones = f.Id == "escopeta" || f.Id == "escopeta2" ? 7 : 1;
            for (int i = 0; i < perdigones; i++)
            {
                Vector3 d = (dir + Cam.transform.right * Random.Range(-dispersion, dispersion) * (perdigones > 1 ? 3f : 1f)
                             + Cam.transform.up * Random.Range(-dispersion, dispersion) * (perdigones > 1 ? 3f : 1f)).normalized;
                RaycastHit hit;
                if (Physics.Raycast(origen + d * 0.6f, d, out hit, 400f))
                {
                    GameObject marca = Mundo.Caja("Impacto", hit.point + hit.normal * 0.01f, new Vector3(0.06f, 0.06f, 0.06f), new Color(0.12f, 0.1f, 0.08f));
                    Efimero(marca, 12f);
                    GameObject polvo = Mundo.Caja("Polvo", hit.point + hit.normal * 0.1f, new Vector3(0.18f, 0.18f, 0.18f), new Color(0.62f, 0.56f, 0.46f));
                    Efimero(polvo, 0.25f);
                }
            }
        }

        private void FinBalas()
        {
            GaleriaFamilia f = Familia;
            recargandoBalas = 3;
            if (f == null || f.BalaFin == null) { recargandoBalas = 0; return; }
            Torsear(f.BalaFin, () => recargandoBalas = 0);
        }

        private void Recargar(bool balaABala)
        {
            GaleriaFamilia f = Familia;
            GaleriaCatalogo.Arma a = Arma;
            if (f == null || a == null || torsoUnico != null || unicoPiernas != null || postura == Postura.Tumbado && f.Id != "apoyo") return;
            if (Municion >= Capacidad(a)) { Avisar("El arma ya está llena."); return; }
            bool porBalas = f.Bala != null && (balaABala || f.Recarga == null || Municion > 0 && f.Id != "fusil");
            if (f.Id == "fusil" && !balaABala) porBalas = false;
            if (porBalas)
            {
                recargandoBalas = 1;
                Torsear(f.BalaInicio, () =>
                {
                    recargandoBalas = 2;
                    Torsear(f.Bala, null);
                });
                Avisar(f.Id == "fusil" ? "Recarga bala a bala: dispara para cerrar el cerrojo." : "Recarga bala a bala.");
            }
            else if (f.Recarga != null)
            {
                Torsear(f.Recarga, null);
                Avisar(f.Id == "fusil" ? "Recarga con peine entero." : "Cargador nuevo.");
            }
        }

        private void Siguiente(int paso)
        {
            if (torsoUnico != null || unicoPiernas != null || armas.Count == 0) return;
            int i = conSecundaria ? secundaria : primaria;
            for (int n = 0; n < armas.Count; n++)
            {
                i = (i + paso + armas.Count) % armas.Count;
                GaleriaFamilia f;
                if (GaleriaFamilia.Todas.TryGetValue(armas[i].Familia, out f) && f.Secundaria == conSecundaria) break;
            }
            Cambiar(conSecundaria, i);
        }

        public void Coger(GaleriaCatalogo.Arma a)
        {
            int i = armas.IndexOf(a);
            GaleriaFamilia f;
            if (i < 0 || !GaleriaFamilia.Todas.TryGetValue(a.Familia, out f)) return;
            Cambiar(f.Secundaria, i);
        }

        /// <summary>Guarda el arma actual y saca la nueva; entre fusil y pistola usa los clips de cambio.</summary>
        private void Cambiar(bool aSecundaria, int indice)
        {
            if (torsoUnico != null || unicoPiernas != null) return;
            GaleriaFamilia antes = Familia;
            bool cambiaRanura = aSecundaria != conSecundaria;
            System.Action poner = () =>
            {
                conSecundaria = aSecundaria;
                if (aSecundaria) secundaria = indice; else primaria = indice;
                GaleriaFamilia ahora = Familia;
                Avisar(Arma.Nombre + " (" + Nombre(ahora) + ")");
                if (!cambiaRanura && ahora != null) Torsear(ahora.Sacar, null);
            };
            if (cambiaRanura && postura != Postura.Tumbado)
            {
                string clip = aSecundaria ? "Cambio_Fusil_A_Pistola" : "Cambio_Pistola_A_Fusil";
                TorsoBase(null);
                Torsear(clip, null);
                Mundo.Despues(Muneco.Anim[clip] != null ? Muneco.Anim[clip].length * 0.5f : 0f, poner);
                return;
            }
            if (antes != null && antes.Guardar != null && postura != Postura.Tumbado) { TorsoBase(null); Torsear(antes.Guardar, poner); }
            else poner();
        }

        public static string Nombre(GaleriaFamilia f)
        {
            if (f == null) return "";
            switch (f.Id)
            {
                case "fusil": return "fusil de cerrojo";
                case "subfusil": return "subfusil";
                case "pistola": return "pistola";
                case "revolver": return "revólver";
                case "escopeta": return "escopeta de depósito";
                case "escopeta2": return "escopeta basculante";
                case "apoyo": return "arma de apoyo";
            }
            return f.Id;
        }

        // ------------------------------------------------------------------------------------------------ Acciones
        private void Granada()
        {
            if (torsoUnico != null || unicoPiernas != null || postura == Postura.Tumbado) return;
            string[] g = Granadas[tipoGranada].Split('|');
            string clip = postura == Postura.Agachado && tipoGranada == 0 ? "Granada_Lanzar_Agachado" : g[0];
            CancelarTorso();
            Unico(clip, 0.1f);
        }

        private void Lanzar()
        {
            string[] g = Granadas[tipoGranada].Split('|');
            Transform nodo;
            Vector3 desde = Muneco.Nodos.TryGetValue(g[1], out nodo) ? nodo.position : transform.position + Vector3.up * 1.5f;
            GameObject pieza = new GameObject("Granada");
            pieza.transform.position = desde;
            string recurso;
            if (Cat.Piezas.TryGetValue(g[1], out recurso)) Mundo.Modelo("Galeria/Piezas/" + recurso, pieza.transform);
            Vector3 v = Cam.transform.forward * (tipoGranada == 2 ? 7f : 13f) + Vector3.up * (tipoGranada == 2 ? 1f : 4f);
            proyectiles.Add(new Proyectil { G = pieza, V = v, Humo = tipoGranada == 2, Vida = 0f });
        }

        private void Proyectiles(float dt)
        {
            for (int i = proyectiles.Count - 1; i >= 0; i--)
            {
                Proyectil p = proyectiles[i];
                p.Vida += dt;
                p.V += Vector3.up * (-9.8f * dt);
                Vector3 a = p.G.transform.position;
                Vector3 b = a + p.V * dt;
                RaycastHit hit;
                if (Physics.Raycast(a, (b - a).normalized, out hit, (b - a).magnitude + 0.05f))
                {
                    b = hit.point + hit.normal * 0.05f;
                    p.V = Vector3.Reflect(p.V, hit.normal) * 0.3f;
                }
                p.G.transform.position = b;
                p.G.transform.rotation = Quaternion.Euler(p.Vida * 400f, p.Vida * 90f, 0f);
                if (p.Vida > (p.Humo ? 2.5f : 3.2f))
                {
                    Explosion(b, p.Humo);
                    Destroy(p.G);
                    proyectiles.RemoveAt(i);
                }
            }
        }

        private void Explosion(Vector3 en, bool humo)
        {
            if (humo)
            {
                for (int i = 0; i < 9; i++)
                {
                    Vector3 o = en + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 2.4f), Random.Range(-1.6f, 1.6f));
                    float s = Random.Range(1.4f, 2.4f);
                    Efimero(Mundo.Bola("Humo", o, s, new Color(0.78f, 0.78f, 0.74f)), 9f);
                }
                Sonar("ShellIn", 0.5f);
                Avisar("Cortina de humo.");
                return;
            }
            fuego.Explosion(en, false);
        }

        private void CuerpoACuerpo()
        {
            if (torsoUnico != null || unicoPiernas != null || postura != Postura.Pie) return;
            GaleriaCatalogo.Arma a = Arma;
            string clip = a != null && a.Clave.Contains("bayoneta") ? "Bayoneta" : "Culatazo";
            CancelarTorso();
            Unico(clip, 0.08f);
        }

        private void AccionDeClase()
        {
            if (torsoUnico != null || unicoPiernas != null || postura == Postura.Tumbado) return;
            string s = Soldado;
            CancelarTorso();
            if (s.Contains("Sanitario"))
            {
                Unico("Sanitario_Arrodillarse", 0.12f);
                Mundo.Despues(0.5f, () => { if (unicoPiernas == "Sanitario_Arrodillarse" || unicoPiernas == null) { Unico("Sanitario_Curar", 0.15f); unicoPiernasHasta = Time.time + 3.2f; } });
                Avisar("Sanitario: curar.");
            }
            else if (s.Contains("Ingeniero"))
            {
                string[] c = { "Ingeniero_Martillar", "Ingeniero_Cortar_Alambre", "Ingeniero_Colocar_Carga" };
                string clip = c[accionClase++ % c.Length];
                Unico(clip, 0.12f);
                if (clip != "Ingeniero_Colocar_Carga") unicoPiernasHasta = Time.time + 2.4f;
                Avisar("Ingeniero: " + clip.Substring(10).Replace('_', ' ').ToLowerInvariant() + ".");
            }
            else if (s.Contains("Apoyo")) { Unico("Apoyo_Dar_Municion", 0.12f); Avisar("Apoyo: dar munición."); }
            else { Torsear("Gesto_Senalar", null); Avisar("Señalar."); }
        }

        private void Impacto()
        {
            string[] c = { "Impacto_Frente", "Impacto_Der", "Impacto_Izq", "Impacto_Espalda" };
            if (torsoUnico != null || postura == Postura.Tumbado) return;
            Torsear(c[Random.Range(0, c.Length)], null);
        }

        private void Morir()
        {
            string[] c = { "Muerte_Frente", "Muerte_Atras", "Muerte_Rodillas" };
            CancelarTorso();
            postura = Postura.Pie;
            Capsula();
            Unico(c[Random.Range(0, c.Length)], 0.1f);
            unicoPiernasHasta = float.MaxValue;
            muerto = true;
            Avisar("Abatido. L o Espacio para levantarse.");
        }

        private void Usar()
        {
            GaleriaCatalogo.Arma arma;
            GameObject puesto;
            string clip = Mundo.Cercano(transform.position, out arma, out puesto);
            if (arma != null) { Coger(arma); return; }
            if (clip == null || puesto == null || postura != Postura.Pie || unicoPiernas != null) return;
            CancelarTorso();
            puestoClip = clip;
            puestoObjeto = puesto;
            puesto.SetActive(false);
            cc.enabled = false;
            transform.position = puesto.transform.position;
            transform.rotation = puesto.transform.rotation;
            cc.enabled = true;
            yaw = transform.eulerAngles.y;
            foreach (string n in Cat.Nodos)
                if (n.StartsWith(clip == "Ametralladora_Servir" ? "Ametralladora" : "Mortero")) Muneco.PiezaEnNodo(n);
            unicoPiernas = null;
            clipPiernas = null;
            Piernas(clip, 0.2f);
            Avisar(clip == "Mortero_Cargar" ? "Mortero: clic para cargar y disparar, F para dejarlo." : "Ametralladora: clic para disparar, R para la cinta, F para dejarla.");
        }

        private void PuestoDisparo()
        {
            if (puestoClip == null || muerto) return;
            bool libre = unicoPiernas == null || Time.time >= unicoPiernasHasta;
            if (!libre) return;
            if (unicoPiernas != null) { unicoPiernas = null; clipPiernas = null; Piernas(puestoClip, 0.15f); }
            if (puestoClip == "Ametralladora_Servir")
            {
                if (Input.GetMouseButton(0))
                {
                    Piernas("Ametralladora_Rafaga", 0.05f);
                    if (Time.time >= siguienteDisparo)
                    {
                        siguienteDisparo = Time.time + 0.09f;
                        GaleriaFamilia lmg = GaleriaFamilia.Todas["apoyo"];
                        Fuego(lmg);
                    }
                }
                else Piernas("Ametralladora_Servir", 0.1f);
                if (Input.GetKeyDown(KeyCode.R)) Unico("Ametralladora_Cinta", 0.1f);
            }
            else if (Input.GetMouseButtonDown(0))
            {
                Unico("Mortero_Cargar", 0.1f);
                Mundo.Despues(1f, () =>
                {
                    fuego.DisparoMortero(transform.position + transform.forward * 0.7f + Vector3.up * 0.9f, (transform.forward * 0.45f + Vector3.up).normalized);
                    Vector3 cae = transform.position + transform.forward * 60f;
                    // Si hay un tejado debajo, revienta en él y no dentro de la casa.
                    RaycastHit techo;
                    if (Physics.Raycast(cae + Vector3.up * 60f, Vector3.down, out techo, 80f)) cae = techo.point;
                    Mundo.Despues(1f, () => fuego.Silbido());
                    Mundo.Despues(2.5f, () => fuego.Explosion(cae, true));
                });
            }
        }

        private void DejarPuesto()
        {
            if (puestoObjeto != null) puestoObjeto.SetActive(true);
            cc.enabled = false;
            transform.position = transform.position - transform.forward * 1.2f;
            cc.enabled = true;
            puestoClip = null;
            puestoObjeto = null;
            unicoPiernas = null;
            clipPiernas = null;
            foreach (string n in Cat.Nodos)
                if (n.StartsWith("Ametralladora") || n.StartsWith("Mortero")) Muneco.VaciarNodo(n);
            Piernas(ClipReposo(), 0.2f);
        }

        // ------------------------------------------------------------------------------------------------ Imagen
        private void LateUpdate()
        {
            if (Muneco == null || Cam == null) return;
            Muneco.Ocultar();
            ColocarArma();
            Camara();
        }

        /// <summary>
        /// El arma elegida va en el nodo que la mueve en ese momento: el de su familia en sus propios clips y el del
        /// fusil al andar o asomarse. El arma de referencia de cada familia usa sus piezas sueltas animadas.
        /// </summary>
        private void ColocarArma()
        {
            GaleriaFamilia f = Familia;
            GaleriaCatalogo.Arma a = Arma;
            if (f == null || a == null || puestoClip != null) { if (armaMalla != null) armaMalla.SetActive(false); return; }
            // La escopeta de dos cañones y el arma de apoyo se ven enteras aunque el clip no mueva sus piezas.
            bool referencia = a.Clave == f.Referencia && f.Id != "escopeta2" && f.Id != "apoyo";
            string nodo = null;
            if (Muneco.Visible(f.Nodo)) nodo = f.Nodo;
            else foreach (string alt in f.Alternos) if (Muneco.Visible(alt)) { nodo = alt; break; }
            if (nodo == null && !f.Secundaria && Muneco.Visible("Fusil")) nodo = "Fusil";
            if (armaMallaClave != a.Clave)
            {
                if (armaMalla != null) Destroy(armaMalla);
                armaMalla = null;
                armaMallaClave = a.Clave;
                string recurso;
                GameObject prefab = referencia && Cat.Piezas.TryGetValue(f.Nodo, out recurso)
                    ? Resources.Load<GameObject>("Galeria/Piezas/" + recurso)
                    : Resources.Load<GameObject>("Galeria/Armas/" + a.Clave);
                if (prefab != null) armaMalla = GaleriaMuneco.Colgar(prefab, transform);
                if (armaMalla != null && cuerpoOculto)
                    foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                foreach (GaleriaFamilia o in GaleriaFamilia.Todas.Values)
                    foreach (string p in o.Partes) Muneco.VaciarNodo(p);
                if (referencia) foreach (string p in f.Partes) Muneco.PiezaEnNodo(p);
            }
            if (armaMalla == null) return;
            Transform t;
            if (nodo == null || !Muneco.Nodos.TryGetValue(nodo, out t)) { armaMalla.SetActive(false); return; }
            armaMalla.SetActive(true);
            if (armaMalla.transform.parent != t)
            {
                armaMalla.transform.SetParent(t, false);
                armaMalla.transform.localPosition = Vector3.zero;
                armaMalla.transform.localRotation = Quaternion.identity;
                armaMalla.transform.localScale = Vector3.one;
            }
        }

        private void Camara()
        {
            bool fp = primeraPersona && !muerto;
            OcultarCuerpo(fp && puestoClip == null);
            Vista(fp && puestoClip == null);
            Quaternion mira = Quaternion.Euler(pitch, yaw, 0f);
            float fov = apuntando ? (fp ? 42f : 50f) : 65f;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, Mathf.Clamp01(Time.deltaTime * 12f));
            if (fp && Muneco.Cabeza != null)
            {
                Cam.transform.position = Muneco.Cabeza.position + Vector3.up * 0.08f + (transform.forward * 0.1f);
                Cam.transform.rotation = mira;
                Cam.nearClipPlane = 0.05f;
                return;
            }
            Cam.nearClipPlane = 0.1f;
            float altura = postura == Postura.Pie ? 1.65f : postura == Postura.Agachado ? 1.15f : 0.6f;
            Vector3 foco = transform.position + Vector3.up * altura + transform.right * (apuntando ? 0.55f : 0.45f);
            float distancia = apuntando ? 1.4f : 2.8f;
            Vector3 deseada = foco - (mira * Vector3.forward) * distancia;
            RaycastHit hit;
            Vector3 hacia = deseada - foco;
            if (Physics.Raycast(foco, hacia.normalized, out hit, hacia.magnitude + 0.2f)) deseada = foco + hacia.normalized * Mathf.Max(0.3f, hit.distance - 0.2f);
            Cam.transform.position = deseada;
            Cam.transform.rotation = mira;
        }

        /// <summary>
        /// En primera persona el cuerpo propio solo proyecta sombra: con la cámara en la cabeza, el pecho, los
        /// brazos y el arma animados quedan por debajo o atraviesan la vista. Se dibuja aparte el arma de la mano.
        /// </summary>
        private void OcultarCuerpo(bool ocultar)
        {
            if (ocultar == cuerpoOculto) return;
            cuerpoOculto = ocultar;
            UnityEngine.Rendering.ShadowCastingMode modo = ocultar ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (Renderer r in Muneco.Modelo.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = modo;
            if (armaMalla != null) foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = modo;
        }

        /// <summary>
        /// Arma de primera persona: la misma malla del arma elegida, colgada de la cámara. De cadera abajo a la
        /// derecha; al apuntar, centrada con el lomo bajo el ojo. Patea al disparar, baja al recargar y se mece al
        /// andar. Dos manos sencillas la sujetan por la empuñadura y el guardamanos.
        /// </summary>
        private void Vista(bool activa)
        {
            GaleriaCatalogo.Arma a = Arma;
            if (!activa || a == null)
            {
                if (vista != null && vista.activeSelf) vista.SetActive(false);
                return;
            }
            if (vista == null)
            {
                vista = new GameObject("Arma en primera persona");
                vista.transform.SetParent(Cam.transform, false);
            }
            if (vistaClave != a.Clave) MontarVista(a);
            if (!vista.activeSelf) vista.SetActive(true);
            float dt = Time.deltaTime;
            bool recargando = torsoUnico != null && (torsoUnico.Contains("Recarga") || torsoUnico.Contains("Bala"));
            vistaMira = Mathf.MoveTowards(vistaMira, apuntando && !recargando ? 1f : 0f, dt * 7f);
            vistaRecarga = Mathf.MoveTowards(vistaRecarga, recargando ? 1f : 0f, dt * 5f);
            patada = Mathf.MoveTowards(patada, 0f, dt * 7f);
            float rapidez = new Vector3(velocidad.x, 0f, velocidad.z).magnitude;
            vistaPaso += dt * rapidez * 2.4f;
            float meneo = Mathf.Min(rapidez, 5f) * (1f - vistaMira * 0.8f);
            Vector3 cadera = new Vector3(0.17f, -0.2f, 0.34f);
            Vector3 mira = new Vector3(0f, vistaOjo, 0.24f);
            Vector3 p = Vector3.Lerp(cadera, mira, vistaMira);
            p += new Vector3(Mathf.Sin(vistaPaso) * 0.006f, -Mathf.Abs(Mathf.Cos(vistaPaso)) * 0.008f, 0f) * meneo;
            p += new Vector3(0f, -0.12f, -0.04f) * vistaRecarga;
            p += new Vector3(0f, 0.01f, -0.05f) * patada;
            vista.transform.localPosition = p;
            vista.transform.localRotation = Quaternion.Euler(-6f * patada + 25f * vistaRecarga, 0f, -20f * vistaRecarga);
        }

        private void MontarVista(GaleriaCatalogo.Arma a)
        {
            vistaClave = a.Clave;
            for (int i = vista.transform.childCount - 1; i >= 0; i--) Destroy(vista.transform.GetChild(i).gameObject);
            GameObject prefab = Resources.Load<GameObject>("Galeria/Armas/" + a.Clave);
            if (prefab == null) return;
            // Blender: cañón hacia -Y y arriba +Z. Se gira para que el cañón mire hacia delante de la cámara.
            GameObject giro = new GameObject("Giro");
            giro.transform.SetParent(vista.transform, false);
            giro.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            GameObject m = GaleriaMuneco.Colgar(prefab, giro.transform);
            vistaArma = giro.transform;
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            // Manos: derecha en la empuñadura (el pivote de las armas exportadas) y la izquierda en el guardamanos.
            bool corta = a.Familia == "pistola" || a.Familia == "revolver";
            float largo = Mathf.Max(0.15f, a.Largo);
            Material piel = Mundo.Pintura(new Color(0.8f, 0.62f, 0.5f));
            Material manga = Mundo.Pintura(new Color(0.36f, 0.35f, 0.24f));
            // Con los puntos del catálogo (ejes del arma: x derecha, y arriba, z boca) las manos van a su sitio y
            // al apuntar el alza queda bajo el ojo; sin ellos, posiciones fijas aproximadas.
            GaleriaCatalogo.Puntos pt = a.Puntos;
            vistaOjo = pt != null && pt.Alza.HasValue ? -pt.Alza.Value.y - 0.012f : -0.075f;
            Vector3 der = pt != null && pt.Derecha.HasValue ? pt.Derecha.Value : new Vector3(0.0f, -0.05f, -0.03f);
            Vector3 izq = pt != null && pt.Izquierda.HasValue ? pt.Izquierda.Value
                : !corta ? new Vector3(-0.01f, -0.035f, Mathf.Min(0.42f, largo * 0.36f)) : new Vector3(-0.025f, -0.06f, -0.02f);
            Mano(der, piel, manga, 1f);
            Mano(izq, piel, manga, -1f);
        }

        private void Mano(Vector3 en, Material piel, Material manga, float lado)
        {
            GameObject h = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(h.GetComponent<Collider>());
            h.transform.SetParent(vista.transform, false);
            h.transform.localPosition = en;
            h.transform.localScale = new Vector3(0.05f, 0.05f, 0.08f);
            h.GetComponent<Renderer>().sharedMaterial = piel;
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(vista.transform, false);
            // Antebrazo hacia abajo y hacia la cámara, como si saliera del borde de la pantalla.
            b.transform.localPosition = en + new Vector3(0.05f * lado, -0.09f, -0.15f);
            b.transform.localRotation = Quaternion.Euler(-35f, -12f * lado, 0f);
            b.transform.localScale = new Vector3(0.07f, 0.07f, 0.3f);
            b.GetComponent<Renderer>().sharedMaterial = manga;
            foreach (Renderer r in new[] { h.GetComponent<Renderer>(), b.GetComponent<Renderer>() })
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void Sonar(string clip, float vol = 0.8f)
        {
            AudioClip c = Mundo.Sonido(clip);
            if (c != null) voz.PlayOneShot(c, vol);
        }

        private void Efimero(GameObject g, float segundos)
        {
            if (g != null) efimeros.Add(new KeyValuePair<GameObject, float>(g, Time.time + segundos));
        }

        private void Efimeros()
        {
            for (int i = efimeros.Count - 1; i >= 0; i--)
            {
                if (Time.time < efimeros[i].Value) continue;
                if (efimeros[i].Key != null) Destroy(efimeros[i].Key);
                efimeros.RemoveAt(i);
            }
        }

        private void OnDestroy()
        {
            foreach (Proyectil p in proyectiles) if (p.G != null) Destroy(p.G);
            foreach (KeyValuePair<GameObject, float> e in efimeros) if (e.Key != null) Destroy(e.Key);
        }
    }
}
