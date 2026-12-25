using System.Collections.Generic;
using UnityEngine;

using Frente.Core;

namespace Frente.Game
{
    /// <summary>
    /// Soldado de batalla con el modelo de Blender y sus clips (los mismos de la galería). Lee el estado del núcleo
    /// cada fotograma y elige qué suena en cada capa: piernas (reposo, paso, carrera, agachado, tumbado, sentado) y
    /// torso (apuntar, disparar, cerrojo, recargar con peine o bala a bala, sacar y guardar). Las acciones de cuerpo
    /// entero (granada, curar) sustituyen a las piernas mientras duran. Solo imagen: no decide nada del juego.
    /// La figura de cubos de BattlefieldView sigue debajo, oculta, para la boca del arma y como respaldo.
    /// </summary>
    public sealed partial class FiguraAnimada
    {
        // ---- recursos compartidos -------------------------------------------------

        private static GaleriaCatalogo catalogo;
        private static bool cargado;

        public static GaleriaCatalogo Catalogo
        {
            get
            {
                if (!cargado)
                {
                    cargado = true;
                    catalogo = GaleriaCatalogo.Cargar();
                }
                return catalogo;
            }
        }

        /// <summary>Hay modelos exportados y el jugador no ha vuelto a los muñecos de cubos.</summary>
        public static bool Disponible { get { return Prefs.NewSoldiers && Catalogo != null && !Catalogo.Vacio; } }

        /// <summary>Giro del modelo respecto a la figura (0 o 180), el mismo que se fija con F9 en la galería.</summary>
        public static float Giro { get { return PlayerPrefs.GetInt(ClaveGiro, 0) == 1 ? 180f : 0f; } }
        public const string ClaveGiro = "galeria.giro";

        // Referencias vivas: sin ellas Unity puede soltar los modelos al descargar recursos sin uso.
        private static readonly List<GameObject> precargados = new List<GameObject>();

        /// <summary>
        /// Armas, piezas sueltas y equipo en mano, cargados antes de empezar. La primera pistola, peine o jeringuilla de
        /// la partida se leía del disco en mitad del combate y paraba la imagen.
        /// </summary>
        public static void Precargar()
        {
            if (precargados.Count > 0) return;
            foreach (string carpeta in new[] { "Galeria/Armas", "Galeria/Piezas", "Galeria/EnMano" })
                foreach (GameObject g in Resources.LoadAll<GameObject>(carpeta)) precargados.Add(g);
        }

        // Clips que usa la batalla: el resto (gestos, puestos fijos, galería) no se cargan en cada soldado.
        private static HashSet<string> clipsBatalla;

        private static HashSet<string> ClipsBatalla()
        {
            if (clipsBatalla != null) return clipsBatalla;
            clipsBatalla = new HashSet<string>
            {
                "Reposo_Fusil", "Paso_Fusil", "Paso_Atras_Fusil", "Paso_Lateral_Izq", "Paso_Lateral_Der", "Carrera_Fusil",
                "Trote_Atras", "Trote_Lateral_Izq", "Trote_Lateral_Der", "Pie_A_Tumbado", "Tumbado_A_Pie", "Agachado_A_Tumbado", "Tumbado_A_Agachado", "Agachado_Reposo", "Agachado_Paso", "Tumbado_Reposo", "Tumbado_Arrastre",
                "Granada_Lanzar", "Granada_Lanzar_Agachado", "Sanitario_Curar", "Ingeniero_Martillar", "Tumbado_Disparo", "Tumbado_Cerrojo",
                "Salto_Vuelo", "Salto_Aterrizaje", "Apoyo_Dar_Municion", "Gesto_Avanzar", "Gesto_Alto", "Gesto_Agruparse",
                "Impacto_Frente", "Impacto_Izq", "Impacto_Der", "Impacto_Espalda", "Muerte_Atras", "Muerte_Frente", "Muerte_Rodillas",
                "Ametralladora_Servir", "Ametralladora_Rafaga", "Ametralladora_Cinta", "Mortero_Cargar",
                "Franqueo_Muro", "Arranque_Carrera", "Frenada", "Pie_A_Agachado", "Agachado_A_Pie", "Aterrizaje_Fuerte", "Sanitario_Arrodillarse",
                "Cambio_Fusil_A_Pistola", "Cambio_Pistola_A_Fusil",
            };
            foreach (GaleriaFamilia f in GaleriaFamilia.Todas.Values)
            {
                foreach (string c in new[] { f.Reposo, f.Mira, f.DisparoMira, f.DisparoCadera, f.Accion, f.Recarga, f.BalaInicio, f.Bala, f.BalaFin, f.Sacar, f.Guardar, f.TumbadoDisparo, f.TumbadoAccion })
                    if (c != null) clipsBatalla.Add(c);
            }
            return clipsBatalla;
        }

        /// <summary>
        /// Metros por segundo a los que cada clip pisa sin patinar (zancada entre duración del apoyo). Si se cambian
        /// los ciclos en tools/blender/animaciones hay que ponerlos al día. 0: el clip no es de desplazamiento.
        /// </summary>
        public static float VelocidadNatural(string clip)
        {
            switch (clip)
            {
                case "Paso_Fusil": return 1.56f;
                case "Paso_Atras_Fusil": return 1.12f;
                case "Paso_Lateral_Izq":
                case "Paso_Lateral_Der": return 0.96f;
                case "Trote_Atras": return 2.68f;
                case "Trote_Lateral_Izq":
                case "Trote_Lateral_Der": return 2.36f;
                case "Carrera_Fusil": return 4.16f;
                case "Agachado_Paso": return 1.15f;
                case "Tumbado_Arrastre": return 0.45f;
                default: return 0f;
            }
        }

        /// <summary>De pie: paso de frente, atrás o de lado según hacia dónde se mueve respecto a donde mira.</summary>
        private string ClipDePie(Soldier s, float speed)
        {
            double mx = s.Intent.MoveX, my = s.Intent.MoveY;
            double frente = mx * s.LookX + my * s.LookY;
            double derecha = my * s.LookX - mx * s.LookY;
            if (System.Math.Abs(derecha) > System.Math.Abs(frente) * 1.2)
            {
                bool vivo = speed > (piernas != null && piernas.StartsWith("Trote_Lateral", System.StringComparison.Ordinal) ? 1.4f : 1.65f);
                return (vivo ? "Trote_Lateral_" : "Paso_Lateral_") + (derecha > 0.0 ? "Der" : "Izq");
            }
            if (frente < 0.0) return speed > (piernas == "Trote_Atras" ? 1.6f : 1.9f) ? "Trote_Atras" : "Paso_Atras_Fusil";
            // Al paso vivo del juego (3 m/s) el clip de andar iría al doble: se trota.
            return speed > (piernas == "Carrera_Fusil" ? 2.1f : 2.4f) ? "Carrera_Fusil" : "Paso_Fusil";
        }

        /// <summary>Modelo exportado para un bando y una clase: los de bando donde los hay, si no el de la clase.</summary>
        public static string ModeloPara(int side, int kind)
        {
            string bando = side == 0 ? "Rep_" : "Sub_";
            string clase;
            switch (kind)
            {
                case 1:
                case Arsenal.Heavy: clase = "Apoyo"; break;
                case Arsenal.Assault: clase = "Asalto"; break;
                case Arsenal.Medic: clase = "Sanitario"; break;
                case Arsenal.Engineer: clase = "Ingeniero"; break;
                case Arsenal.Sniper: clase = "Explorador"; break;
                case Arsenal.Officer: clase = "Oficial"; break;
                default: clase = "Fusilero"; break;
            }
            GaleriaCatalogo c = Catalogo;
            if (c == null) return clase;
            if (c.Soldados.Contains(bando + clase)) return bando + clase;
            if (c.Soldados.Contains(clase)) return clase;
            return c.Soldados.Count > 0 ? c.Soldados[0] : clase;
        }

        // Modelo de Gunsmith (el mismo que eligen el sonido y la primera persona) → malla exportada de art/.
        // Así un fusilero republicano con Mosin suena y se ve como Mosin, y el Degtyarev lleva su plato.
        private static readonly Dictionary<int, string> ArmaModelo = new Dictionary<int, string>
        {
            { Gunsmith.Mauser, "fusil_cerrojo_reglamentario" },
            { Gunsmith.Mosin, "fusil_largo_bayoneta" },
            { Gunsmith.Degtyarev, "ametralladora_plato" },
            { Gunsmith.Zb26, "fusil_ametrallador" },
            { Gunsmith.Naranjero, "subfusil_compacto" },
            { Gunsmith.Mp28, "subfusil_madera_largo" },
            { Gunsmith.Mosqueton, "mosqueton_corto" },
            { Gunsmith.Pistol, "pistola_compacta" },
            { Gunsmith.ScopedRifle, "fusil_largo_visor" },
            { Gunsmith.LeverCarbine, "escopeta_palanca" },
            { Gunsmith.Shotgun, "escopeta_corredera" },
        };

        /// <summary>
        /// Malla de la galería del arma que el soldado tiene en la mano: la del arma larga elegida si trae una;
        /// si no, la de su modelo. La usan la tercera persona y la primera, para que se vea la misma.
        /// </summary>
        public static GaleriaCatalogo.Arma MallaEnMano(Soldier s)
        {
            GaleriaCatalogo.Arma arma = null;
            if (HeldWeapon.PruebaMalla != null) return ArmaPorClave(HeldWeapon.PruebaMalla);
            if (Gunsmith.ModelOf(s) == Gunsmith.Launcher) return Lanzacohetes;
            bool larga = !(s.Slot == 1 && s.HasSidearm);
            if (larga && s.Primary != null && !string.IsNullOrEmpty(s.Primary.Model)) arma = ArmaPorClave(s.Primary.Model);
            return arma ?? ArmaPara(Gunsmith.ModelOf(s));
        }

        /// <summary>El lanzacohetes no está en la galería de Blender: se monta con las piezas de Gunsmith y se coge como un subfusil.</summary>
        public static readonly GaleriaCatalogo.Arma Lanzacohetes = new GaleriaCatalogo.Arma { Clave = "lanzacohetes", Familia = "subfusil", Nombre = "Lanzacohetes", Largo = 1.46f };
        internal static BattlefieldView Vista;

        /// <summary>Malla de un arma colgada de un nodo animado; null si no la hay.</summary>
        private static GameObject MallaDe(GaleriaCatalogo.Arma a, Transform padre)
        {
            if (a != Lanzacohetes) return GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Armas/" + a.Clave), padre);
            if (Vista == null) return null;
            GameObject g = new GameObject(a.Clave);
            g.transform.SetParent(padre, false);
            // En los nodos el cañón va hacia -y y el dorso hacia +z.
            Transform eje = new GameObject("Ejes").transform;
            eje.SetParent(g.transform, false);
            eje.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Gunsmith.Build(Gunsmith.Launcher, eje, Vista, true);
            return g;
        }

        public static GaleriaCatalogo.Arma ArmaPorClave(string clave)
        {
            GaleriaCatalogo c = Catalogo;
            if (c == null) return null;
            GaleriaCatalogo.Arma hallada;
            if (armasPorClave.TryGetValue(clave, out hallada)) return hallada;
            foreach (GaleriaCatalogo.Arma a in c.Armas) if (a.Clave == clave) { hallada = a; break; }
            return armasPorClave[clave] = hallada;
        }

        private static readonly Dictionary<string, GaleriaCatalogo.Arma> armasPorClave = new Dictionary<string, GaleriaCatalogo.Arma>();
        private static readonly Dictionary<int, GaleriaCatalogo.Arma> armasPorModelo = new Dictionary<int, GaleriaCatalogo.Arma>();

        public static GaleriaCatalogo.Arma ArmaPara(int modelo)
        {
            GaleriaCatalogo c = Catalogo;
            if (c == null) return null;
            GaleriaCatalogo.Arma hallada;
            if (!armasPorModelo.TryGetValue(modelo, out hallada)) armasPorModelo[modelo] = hallada = BuscaArma(c, modelo);
            return hallada;
        }

        private static GaleriaCatalogo.Arma BuscaArma(GaleriaCatalogo c, int modelo)
        {
            string clave;
            if (!ArmaModelo.TryGetValue(modelo, out clave)) clave = modelo == Gunsmith.Pistol ? "pistola_compacta" : "fusil_cerrojo_reglamentario";
            foreach (GaleriaCatalogo.Arma a in c.Armas) if (a.Clave == clave) return a;
            foreach (GaleriaCatalogo.Arma a in c.Armas) if (a.Familia == (modelo == Gunsmith.Pistol ? "pistola" : "fusil")) return a;
            return null;
        }

        // ---- un soldado -----------------------------------------------------------

        public readonly GaleriaMuneco M;
        private readonly GaleriaCatalogo cat;

        private string piernas;
        private string unico;        // acción de cuerpo entero en curso
        private float unicoHasta;
        private string unicoLuego;   // acción de cuerpo entero que sigue (cerrojo tras el disparo tumbado)
        private string torso;        // clip de torso con peso
        private float torsoHasta;    // fin de un disparo, cerrojo, recarga o cambio (Time.time)
        private string despues;      // clip de torso que sigue al actual (cerrojo tras el disparo)
        private readonly List<Tanda> cola = new List<Tanda>(); // lo que falta de una recarga bala a bala
        private struct Tanda { public string Clip; public float Segundos; public int Veces; }
        private string paso;         // clip de transición de las piernas (arrancar a correr, frenar, agacharse…)
        private float pasoHasta, pasoRitmo, cambioPiernas = -10f;
        private string quiso;        // última postura pedida a las piernas
        private bool franqueaba;
        private GaleriaCatalogo.Arma armaAntes, armaAhora; // la de antes de cambiar de arma y la de la mano
        private GaleriaFamilia famAntes, famAhora;
        /// <summary>Tiene la ametralladora o el mortero montados delante.</summary>
        public bool Montada { get; private set; }
        private readonly float fase;     // 0..1: cada soldado respira y pisa a su aire, no todos a la vez
        private bool tumbado, agachado;  // postura del fotograma anterior
        private int ultimoDisparo = -1000;
        private int ultimoCambio = -1000;
        private bool recargando;
        private float ultimaGranada = -10f;
        private float ultimoGolpe;
        private GameObject armaMalla;
        private string armaClave;
        /// <summary>Lo pone la vista antes de Actualizar: el sanitario reanima (jeringuilla en vez de venda).</summary>
        public bool Reanimando;
        private bool conJeringa;

        public FiguraAnimada(Transform padre, Soldier s)
        {
            cat = Catalogo;
            M = new GaleriaMuneco(cat, ModeloPara(s.Side, s.Kind), padre, ClipsBatalla());
            Tocados.Poner(M, s.Side, s.Id);
            M.Raiz.transform.localEulerAngles = new Vector3(0f, Giro, 0f);
            // Fuera de cámara no se anima (rendimiento); Recolocar no actúa entonces para no acumular.
            M.Anim.cullingType = AnimationCullingType.BasedOnRenderers;
            // Granadas, balas, peines y herramientas que mueven los clips; las armas van aparte (ColocarArma).
            foreach (string n in cat.Nodos) if (!NodoDeArma(n)) M.PiezaEnNodo(n);
            ultimoDisparo = s.LastShotTick;
            ultimoCambio = s.SwitchTick;
            fase = Mathf.Repeat(s.Id * 0.618f, 1f);
            tumbado = s.Prone;
            agachado = s.Crouched;
            MedirEspalda();
            Piernas("Reposo_Fusil", 0f);
        }

        private static bool NodoDeArma(string n)
        {
            if (n == "Fusil") return true;
            foreach (GaleriaFamilia f in GaleriaFamilia.Todas.Values)
            {
                if (f.Nodo == n) return true;
                foreach (string a in f.Alternos) if (a == n) return true;
                foreach (string p in f.Partes) if (p == n) return true;
            }
            return false;
        }

        private GaleriaFamilia Familia(Soldier s, out GaleriaCatalogo.Arma arma)
        {
            arma = MallaEnMano(s);
            GaleriaFamilia f;
            if (arma != null && GaleriaFamilia.Todas.TryGetValue(arma.Familia, out f)) return f;
            return GaleriaFamilia.Todas["fusil"];
        }

        /// <param name="lanzo">Time.time del último lanzamiento de granada.</param>
        /// <param name="golpe">1 justo tras recibir un impacto; baja a 0.</param>
        public void Actualizar(Soldier s, float now, bool tratando, float lanzo, float golpe)
        {
            if (s.Surrendered)
            {
                Rendido(true, 0f);
                recargando = false;
                ultimoDisparo = s.LastShotTick;
                ultimoCambio = s.SwitchTick;
                ultimoGolpe = golpe;
                return;
            }
            alto = Mathf.MoveTowards(alto, 0f, Time.deltaTime * 2.5f);
            float t = Time.time;
            GaleriaCatalogo.Arma arma;
            GaleriaFamilia fam = Familia(s, out arma);
            bool sentado = s.Riding >= 0;
            float speed = sentado ? 0f : (float)s.Speed;
            bool corre = s.Running && speed > 0.5f && !s.Prone && !s.Crouched;
            bool anda = speed > 0.3f;
            bool pesada = Simulation.CarriesHeavy(s) && s.Slot == 0;
            bool plantado = pesada && Simulation.Planted(s);
            Montada = plantado && s.DeployUntil <= 0;
            if (armaAhora != null && arma != null && arma.Clave != armaAhora.Clave) { armaAntes = armaAhora; famAntes = famAhora; }
            armaAhora = arma;
            famAhora = fam;

            // Cuerpo entero: granada y curar.
            if (lanzo > ultimaGranada + 0.05f)
            {
                ultimaGranada = lanzo;
                // La granada sale de la mano en el fotograma 25 de 30 por segundo: el ritmo lo hace coincidir con el núcleo.
                if (Time.time - lanzo < 0.3f && !s.Prone) Unico(s.Crouched ? "Granada_Lanzar_Agachado" : "Granada_Lanzar", 25f / 30f * Simulation.TicksPerSecond / Simulation.WindupTicks);
            }
            // Salto: el arco lo da el núcleo; aquí, las piernas recogidas y, si cae casi parado, la flexión al aterrizar.
            // El franqueo tiene su clip: la mano en el muro y las piernas por encima.
            if (!enElAire && EnElAire && s.Vaulting) { Unico("Franqueo_Muro", M.Tiene("Franqueo_Muro") ? M.Estado("Franqueo_Muro").length * Simulation.TicksPerSecond / Simulation.JumpTicks : 1f); franqueaba = true; }
            if (enElAire && !EnElAire && speed < 1.5f && !s.Prone) Unico(franqueaba ? "Aterrizaje_Fuerte" : "Salto_Aterrizaje", franqueaba ? 2.2f : 1.5f);
            enElAire = EnElAire;
            if (!enElAire) franqueaba = false;
            // Tumbarse y levantarse pasan por la rodilla y las manos en vez de fundir de pie a tumbado.
            if (s.Prone != tumbado && !sentado && !tratando)
            {
                if (s.Prone) Unico(agachado ? "Agachado_A_Tumbado" : "Pie_A_Tumbado", 1.6f);
                else Unico(s.Crouched ? "Tumbado_A_Agachado" : "Tumbado_A_Pie", 1.8f);
            }
            tumbado = s.Prone;
            agachado = s.Crouched;
            if (unico != null && (t >= unicoHasta || (!s.Prone && EsTumbado(unico))))
            {
                string sigue = s.Prone && t >= unicoHasta ? unicoLuego : null;
                unico = null;
                unicoLuego = null;
                piernas = null;
                paso = null;
                if (sigue != null) Unico(sigue);
            }

            // Piernas.
            if (unico == null)
            {
                string want;
                if (tratando) want = "Sanitario_Curar";
                else if (!sentado && s.RebuildTarget >= 0 && s.RebuildProgress > 0) want = "Ingeniero_Martillar";
                else if (plantado) want = ClipDelPuesto(s, now);
                else if (sentado) want = "Reposo_Fusil";
                else if (EnElAire) want = "Salto_Vuelo";
                else if (s.Prone) want = anda && !DeCostado(s) ? "Tumbado_Arrastre" : "Tumbado_Reposo";
                else if (s.Crouched) want = anda ? "Agachado_Paso" : "Agachado_Reposo";
                else if (corre) want = "Carrera_Fusil";
                else if (anda) want = ClipDePie(s, speed);
                else want = "Reposo_Fusil";
                if (want != quiso) { Transicion(quiso, want); quiso = want; }
                if (paso != null && t >= pasoHasta) paso = null;
                if (paso != null) want = paso;
                if (want != piernas) { Piernas(want, paso != null ? 0.12f : 0.22f); cambioPiernas = t; if (paso != null) M.Estado(paso).time = 0f; }
                AnimationState st = M.Estado(piernas);
                if (st != null)
                {
                    float natural = VelocidadNatural(piernas);
                    st.speed = natural > 0f ? Mathf.Clamp(speed / natural, 0.5f, 2.2f) : 1f;
                    // Agachado y tumbado solo hay clip de avance: hacia atrás se da al revés.
                    if ((s.Prone || s.Crouched) && anda && natural > 0f && Avance(s) < -0.35f) st.speed = -st.speed;
                    if (paso != null) st.speed = pasoRitmo;
                    if (plantado) RitmoDelPuesto(s, now, st);
                }
            }

            // Torso: lo que pide el núcleo, de más a menos urgente.
            bool libre = unico == null && !plantado && !s.Prone && !tratando && !sentado && !(s.RebuildTarget >= 0 && s.RebuildProgress > 0);
            bool recarga = s.ReloadUntil > 0;
            float sinceShot = (now - s.LastShotTick) / Simulation.TicksPerSecond;
            // Cerrojo, palanca o corredera solo en las armas que se accionan a mano entre tiro y tiro: el
            // semiautomático y la recortada no hacen el gesto del cerrojo de su familia, tampoco tumbados.
            Frente.Core.Weapon w = s.Weapon;
            int ticks = w == null ? 30 : w.PlayerIntervalTicks > 0 ? w.PlayerIntervalTicks : w.IntervalTicks;
            bool rafaga = w != null && w.Automatic();
            string modo = arma != null && arma.Puntos != null ? arma.Puntos.Modo : "";
            // La palanca se mueve aparte, con su pieza (MoverPiezas).
            bool acciona = !fam.Automatica && !rafaga && ticks >= 10 && s.Rounds > 0 && modo != "palanca";
            string disparo = s.Intent.Aim ? fam.DisparoMira : fam.DisparoCadera;
            // El gesto de la corredera es solo de la que la lleva.
            if (fam.Id == "escopeta" && modo != "corredera") disparo = s.Intent.Aim ? "Fusil_Disparo_Mira" : "Fusil_Disparo_Cadera";
            if (s.Prone && s.LastShotTick != ultimoDisparo && (unico == null || EsTumbado(unico)) && fam.TumbadoDisparo != null)
            {
                // Tumbado, el disparo es de cuerpo entero (y el cerrojo, si toca).
                Unico(fam.TumbadoDisparo);
                unicoLuego = acciona ? fam.TumbadoAccion : null;
            }
            if (!libre)
            {
                Torso(null, 0.15f);
                despues = null;
                cola.Clear();
                recargando = recarga;
                ultimoDisparo = s.LastShotTick;
                ultimoCambio = s.SwitchTick;
            }
            else
            {
                if (recarga && !recargando)
                {
                    float seconds = Mathf.Max(0.3f, (s.ReloadUntil - now) / Simulation.TicksPerSecond);
                    // Con balas aún en el arma se mete bala a bala (si la familia sabe); vacía, o si lleva cargador, entero.
                    bool cargador = arma != null && arma.Puntos != null && (arma.Puntos.Modo == "cargador" || arma.Puntos.Modo == "cerrojo_cargador");
                    bool sueltas = fam.Bala != null && (fam.Recarga == null || (s.Rounds > 0 && !cargador));
                    // Con la mira telescópica encima tampoco cabe el peine.
                    if (fam.Bala != null && Visor(arma)) sueltas = true;
                    cola.Clear();
                    // Cargador y válvula los mueven las manos (MoverPiezas) con el arma en su postura de reposo.
                    if (DeCargador(fam) || DeValvula) { torsoHasta = 0f; despues = null; }
                    else if (sueltas) BalaABala(fam, seconds, Mathf.Max(1, (w == null ? 5 : w.Rounds) - s.Rounds));
                    else if (fam.Recarga != null) TorsoUnico(fam.Recarga, seconds, null);
                }
                else if (s.LastShotTick != ultimoDisparo)
                {
                    string shot = disparo;
                    cola.Clear();
                    string bolt = acciona ? fam.Accion : null;
                    // En ráfaga el golpe dura lo que va de un disparo al siguiente: antes el clip volvía a empezar
                    // cada 0,1 s y el torso quedaba clavado en el primer fotograma.
                    float seconds = rafaga && w.Rpm > 0.0 ? Mathf.Max(0.07f, (float)(60.0 / w.Rpm)) : -1f;
                    if (rafaga && torso == shot && t < torsoHasta)
                    {
                        torsoHasta = Time.time + seconds;
                        if (M.Estado(shot).wrapMode != WrapMode.Loop) M.Estado(shot).time = 0f;
                    }
                    else TorsoUnico(shot, seconds, bolt);
                }
                else if (s.SwitchTick != ultimoCambio && fam.Sacar != null)
                {
                    string cambio = s.Secondary.Rocket ? "" : s.Slot == 1 ? "Cambio_Fusil_A_Pistola" : "Cambio_Pistola_A_Fusil";
                    bool entero = armaAntes != null && s.Primary != null && !s.Primary.NeedsDeploy && s.HasSidearm && M.Tiene(cambio);
                    TorsoUnico(entero ? cambio : fam.Sacar, Simulation.DrawTicks / (float)Simulation.TicksPerSecond, null);
                }
                recargando = recarga;
                ultimoDisparo = s.LastShotTick;
                ultimoCambio = s.SwitchTick;

                if (t >= torsoHasta)
                {
                    if (cola.Count > 0)
                    {
                        Tanda x = cola[0];
                        cola.RemoveAt(0);
                        TorsoUnico(x.Clip, x.Segundos, null, x.Veces);
                    }
                    else if (despues != null)
                    {
                        string next = despues;
                        despues = null;
                        // El cerrojo acaba antes de que toque el tiro siguiente.
                        float queda = ticks / (float)Simulation.TicksPerSecond - sinceShot;
                        TorsoUnico(next, next == fam.Accion && queda > 0.3f && M.Tiene(next) ? Mathf.Min(M.Estado(next).length, queda) : -1f, null);
                    }
                    else
                    {
                        // Postura sostenida.
                        string steady = null;
                        if (gesto != null && !s.Intent.Aim && sinceShot > 1.5f && !corre)
                        {
                            string g = gesto;
                            gesto = null;
                            TorsoUnico(g, M.Tiene(g) ? M.Estado(g).length : -1f, null);
                            steady = torso;
                        }
                        // Con pistola no hay carrera propia: se corre con ella recogida en las dos manos.
                        else if (corre || EnElAire) steady = fam.Secundaria ? fam.Reposo : null;
                        else if (Puerta > 0.5f && !s.Intent.Fire && sinceShot > 0.6f) steady = fam.Reposo;
                        else if (s.Intent.Aim || sinceShot < 2f) steady = fam.Mira;
                        else steady = fam.Reposo;
                        Torso(steady, 0.2f);
                    }
                }
            }
            // Se mira si ha subido, no a cuánto: a 30 imágenes por segundo ya llegaba por debajo de 0,95 y casi nunca saltaba.
            if (golpe > ultimoGolpe + 0.05f && libre && !recarga) { cola.Clear(); TorsoUnico(ClipDeImpacto(), -1f, null); }
            ultimoGolpe = golpe;

            // Al reanimar, el gesto de curar lleva la jeringuilla en la mano en lugar de la venda.
            bool jeringa = tratando && Reanimando;
            if (jeringa != conJeringa)
            {
                conJeringa = jeringa;
                M.VaciarNodo("Sanitario_Vendaje");
                Transform nodo;
                if (jeringa && M.Nodos.TryGetValue("Sanitario_Vendaje", out nodo))
                    GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Piezas/04_Sanitario_Jeringuilla"), nodo);
                else M.PiezaEnNodo("Sanitario_Vendaje");
            }
            Ladear();
            if (!sentado) Asentar(0f);
            // Fuera de cámara no se ha animado: no hay nada que ocultar ni que recolocar. Al volver a verse se pone al día.
            if (!M.Muestreado) return;
            M.Ocultar();
            PiernasDeLado(s, anda && !s.Prone && unico == null && !tratando && !sentado && !plantado && !EnElAire);
            // Al cambiar de arma, hasta media maniobra se ve la que se guarda.
            float maniobra = torso != null && torso.StartsWith("Cambio_", System.StringComparison.Ordinal) && t < torsoHasta ? Mathf.Clamp01(M.Estado(torso).normalizedTime) : 1f;
            bool aPistola = torso == "Cambio_Fusil_A_Pistola";
            bool conLaDeAntes = maniobra < (aPistola ? 0.44f : 0.30f) && armaAntes != null && famAntes != null;
            // Al atender o al martillar, el arma va a la espalda de golpe: el clip la pasaba de las manos al lomo a través del pecho.
            bool guardada = tratando || (!sentado && !s.Prone && s.RebuildTarget >= 0 && s.RebuildProgress > 0);
            ColocarArma(guardada ? null : conLaDeAntes ? famAntes : fam, conLaDeAntes ? armaAntes : arma);
            Espalda(s, !(plantado && Montaje(s, now) != -1f && Montaje(s, now) >= 0.1f) && !Montada
                && (pesada || guardada || (s.Slot == 1 && s.HasSidearm && !conLaDeAntes) || (s.Slot == 0 && conLaDeAntes) || (sentado && EnDosRuedas)));
            if (unico == "Franqueo_Muro") BajarFranqueo();
            else if (!sentado && !Lejos && t < cambioPiernas + 0.35f) NoHundirse();
            if (s.Prone && anda && DeCostado(s) && unico == null) ReptarDeCostado(s, speed);
            if (pesada) { if (plantado) Puesto(s, now); }
            // De lejos no se distingue si la palma toca el guardamanos.
            else if (Lejos && arma != Lanzacohetes) { }
            else if (!sentado && arma == Lanzacohetes && !conLaDeAntes && (unico == null || EsTumbado(unico))) TuboAlHombro(s, now);
            else if (!sentado) Agarrar(arma);
            SinCargadores(arma == Lanzacohetes);
            if (s.Prone && !pesada && !sentado && !Lejos && (unico == null || EsTumbado(unico))) PegarAlSuelo(arma);
            if (!pesada) MoverPiezas(s, fam, now);
            if (s.Prone && !pesada && !sentado && !Lejos) ManosTumbado(s, now, lanzo);
            else tumbadoRecarga = -1f;
            if (sentado) Sentado(s, pesada);
            if (alto > 0f) BrazosEnAlto(Suave(alto));
        }

        // ---- armas que se montan ---------------------------------------------------

        /// <summary>Montando o desmontando se trabaja con las manos; montada, cada arma tiene sus clips con sus piezas.</summary>
        private static string ClipDelPuesto(Soldier s, float now)
        {
            if (s.Primary.Mortar) return "Mortero_Cargar";
            if (s.DeployUntil > 0) return Montaje(s, now) < 0.78f ? "Ametralladora_Servir" : "Ametralladora_Cinta";
            if (s.ReloadUntil > 0) return "Ametralladora_Cinta";
            return (now - s.LastShotTick) / Simulation.TicksPerSecond < 0.2f ? "Ametralladora_Rafaga" : "Ametralladora_Servir";
        }

        /// <summary>
        /// La cinta dura lo que la recarga. En el mortero, coger y soltar el proyectil (fotogramas 0 a 25) va con la
        /// carga y el final con el disparo; mientras espera, el servidor se queda preparado.
        /// </summary>
        private static void RitmoDelPuesto(Soldier s, float now, AnimationState st)
        {
            float carga = s.ReloadUntil > 0 ? Mathf.Clamp01(1f - (s.ReloadUntil - now) / s.Primary.ReloadTicks) : -1f;
            float monta = Montaje(s, now);
            if (monta >= 0f)
            {
                // Al montarla, lo último es pasar la cinta. El mortero se queda en el primer fotograma, con las manos libres.
                if (st.name == "Ametralladora_Cinta") { st.speed = 0f; st.normalizedTime = Mathf.Clamp((monta - 0.78f) / 0.22f, 0f, 0.99f); }
                else if (st.name == "Mortero_Cargar") { st.speed = 0f; st.normalizedTime = 0f; }
            }
            else if (st.name == "Ametralladora_Cinta" && carga >= 0f)
            {
                st.speed = 0f;
                st.normalizedTime = Mathf.Min(0.99f, carga);
            }
            else if (st.name == "Mortero_Cargar")
            {
                st.speed = 0f;
                float desde = (now - s.LastShotTick) / Simulation.TicksPerSecond;
                st.normalizedTime = desde < 0.8f ? 0.5f + desde * 0.6f : carga >= 0f ? carga * 0.44f : 0.44f;
            }
        }

        /// <summary>
        /// El arma pesada desmontada para llevarla a cuestas: cada pieza derecha, con su lado largo hacia arriba, plegada
        /// a unos centímetros de fondo y una detrás de otra. El origen queda en el centro de la cara que toca la espalda.
        /// </summary>
        private static GameObject Fardo(Transform padre, bool mortero)
        {
            string[] piezas = mortero ? new[] { "03_Mortero_bipode", "03_Mortero_base", "03_Mortero" } : new[] { "03_Ametralladora_tripode", "03_Ametralladora" };
            GameObject fardo = new GameObject("Fardo");
            fardo.transform.SetParent(padre, false);
            float fondo = 0f;
            foreach (string pieza in piezas)
            {
                GameObject prefab = Resources.Load<GameObject>("Galeria/Piezas/" + pieza);
                if (prefab == null) continue;
                Transform hueco = new GameObject(pieza).transform;
                hueco.SetParent(fardo.transform, false);
                GameObject malla = GaleriaMuneco.Colgar(prefab, hueco);
                Bounds caja = new Bounds();
                bool hay = false;
                foreach (MeshFilter f in malla.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null) continue;
                    Bounds b = f.sharedMesh.bounds;
                    Matrix4x4 m = hueco.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                        if (hay) caja.Encapsulate(p);
                        else caja = new Bounds(p, Vector3.zero);
                        hay = true;
                    }
                }
                if (!hay) continue;
                Vector3 s = caja.size;
                int largo = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
                int corto = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;
                if (corto == largo) corto = (largo + 1) % 3;
                Vector3 arriba = Vector3.zero, detras = Vector3.zero;
                arriba[largo] = 1f;
                detras[corto] = 1f;
                Quaternion giro = Quaternion.Inverse(Quaternion.LookRotation(detras, arriba));
                float grueso = Mathf.Min(s[corto], 0.13f);
                // El pliegue aplasta solo el fondo: las patas abiertas quedan recogidas contra la espalda.
                Transform eje = new GameObject("Eje").transform;
                eje.SetParent(fardo.transform, false);
                eje.localPosition = new Vector3(0f, 0f, fondo + grueso * 0.5f);
                eje.localScale = new Vector3(1f, 1f, grueso / Mathf.Max(0.001f, s[corto]));
                hueco.SetParent(eje, false);
                hueco.localRotation = giro;
                hueco.localPosition = -(giro * caja.center);
                fondo += grueso * 0.8f;
            }
            return fardo;
        }

        // ---- manos sobre el arma ---------------------------------------------------

        /// <summary>
        /// Giros de las manos en el arma, en grados. Izquierda: cuánto cruza el guardamanos y cuánto sube por el costado.
        /// Derecha: cuánto adelanta los dedos en la garganta de la culata y en el pistolete, y cuánto monta por encima.
        /// </summary>
        public static float CruzaIzq = 25f, SubeIzq = 25f, Garganta = 45f, Pistolete = 70f, MontaDer = 15f;
        private Transform[] brazoDer, brazoIzq;

        /// <summary>
        /// Los clips se animaron con un arma por familia. Aquí se llevan las manos a la empuñadura y al guardamanos del
        /// arma que se ve, doblando el brazo. Solo mientras el clip las tiene en el arma: si van al cerrojo, al cargador
        /// o a la cartuchera, manda el clip, y el paso de una cosa a otra es gradual.
        /// </summary>
        private void Agarrar(GaleriaCatalogo.Arma a)
        {
            if (a == null || a.Puntos == null || armaMalla == null || !armaMalla.activeInHierarchy) return;
            if (!M.HayPalmas || !M.Muestreado) return;
            if (brazoDer == null) { brazoDer = Brazo("Right"); brazoIzq = Brazo("Left"); }
            Transform nodo = armaMalla.transform.parent;
            brazoDer[2].localScale = brazoIzq[2].localScale = Vector3.one;
            Transform malla = armaMalla.transform;
            if (prestada)
            {
                // La derecha ya la tiene cogida; tumbado, la izquierda la sujeta por debajo.
                if (tumbado && unico == null) Llevar(brazoIzq, M.PalmaIzq, GaleriaMuneco.DelArma(malla, a.Puntos.Derecha.Value + new Vector3(-0.03f, -0.035f, 0.005f)), Atras(nodo), 1f);
                return;
            }
            bool corta = nodo.name == "Pistola" || nodo.name == "Revolver";
            float adelanto = GaleriaMuneco.EnElArma(nodo, malla.position).z;
            if (a.Puntos.Derecha.HasValue)
            {
                Vector3 c = GaleriaMuneco.EnElArma(nodo, brazoDer[2].TransformPoint(M.ClipDer));
                Vector3 clip = corta ? new Vector3(0.022f, -0.095f, -0.026f) : new Vector3(0.026f, -0.08f, -0.05f);
                float w = Cerca((c - clip).magnitude);
                float g = (a.Puntos.Agarre == "fusil" ? Garganta : Pistolete) * Mathf.Deg2Rad, monta = MontaDer * Mathf.Deg2Rad;
                Vector3 dedos = new Vector3(0f, -Mathf.Cos(g), Mathf.Sin(g)), cara = new Vector3(-Mathf.Cos(monta), -Mathf.Sin(monta), 0f);
                Orientar(true, DelArmaHacia(malla, dedos), DelArmaHacia(malla, cara), w);
                Llevar(brazoDer, M.PalmaDer, GaleriaMuneco.DelArma(malla, a.Puntos.Derecha.Value), Atras(nodo), w);
                // Adelantada el arma, la mano que va al cerrojo tiene que ir lo mismo.
                if (adelanto > 0.03f && w < 1f && AlTramo(c, new Vector3(0.03f, 0f, -0.25f), new Vector3(0.03f, 0f, 0.15f)) < 0.13f)
                    Llevar(brazoDer, M.PalmaDer, brazoDer[2].TransformPoint(M.PalmaDer) - Atras(nodo) * adelanto, Atras(nodo), 1f - w);
            }
            if (a.Puntos.Izquierda.HasValue)
            {
                Vector3 c = GaleriaMuneco.EnElArma(nodo, brazoIzq[2].TransformPoint(M.ClipIzq));
                float lejos;
                if (corta) lejos = (c - new Vector3(-0.016f, -0.105f, -0.022f)).magnitude;
                else if (nodo.name == "Subfusil") lejos = (c - new Vector3(-0.023f, -0.125f, 0.073f)).magnitude;
                else lejos = AlTramo(c, new Vector3(-0.023f, -0.042f, 0.091f), new Vector3(-0.012f, -0.045f, 0.24f));
                float w = Cerca(lejos);
                bool debajo = a.Puntos.Apoyo == "palma";
                if (debajo)
                {
                    // Palma hacia arriba, algo vuelta por el costado izquierdo, y los dedos cruzados bajo el guardamanos.
                    float cruza = CruzaIzq * Mathf.Deg2Rad, sube = SubeIzq * Mathf.Deg2Rad;
                    Vector3 cara = new Vector3(Mathf.Sin(sube), Mathf.Cos(sube), 0f), dedos = new Vector3(Mathf.Cos(sube), -Mathf.Sin(sube), 0f) * Mathf.Cos(cruza) + Vector3.forward * Mathf.Sin(cruza);
                    Orientar(false, DelArmaHacia(malla, dedos), DelArmaHacia(malla, cara), w);
                }
                Llevar(brazoIzq, debajo ? M.PielIzq : M.PalmaIzq, GaleriaMuneco.DelArma(malla, a.Puntos.Izquierda.Value), Atras(nodo), w);
            }
        }

        private float encara, tuboDesde = -1f;
        private Transform cohete, coheteDe;
        private Vector3 coheteSitio;
        private static readonly string[] Cargadores = { "Subfusil_Cargador", "Pistola_Cargador", "Cargador_Nuevo", "Apoyo_Cargador" };
        private bool sinCargadores;

        /// <summary>El tubo se recarga con el clip del subfusil, que saca un cargador: ese no se enseña.</summary>
        private void SinCargadores(bool quita)
        {
            if (sinCargadores == quita) return;
            sinCargadores = quita;
            Transform t;
            foreach (string n in Cargadores)
                if (M.Nodos.TryGetValue(n, out t))
                    for (int i = 0; i < t.childCount; i++) t.GetChild(i).localScale = quita ? Vector3.zero : Vector3.one;
        }

        /// <summary>
        /// El tubo descansa en el hombro derecho, al lado de la cabeza, con una mano en cada empuñadura. Llevado como un subfusil
        /// atravesaba el casco al apuntar y la izquierda cogía el aire.
        /// </summary>
        private void TuboAlHombro(Soldier s, float now)
        {
            if (armaMalla == null || !armaMalla.activeInHierarchy || !M.HayPalmas || !M.Muestreado) return;
            Brazos();
            if (brazoDer[0] == null || brazoIzq[0] == null) return;
            Transform cuerpoT = M.Raiz.transform.parent, m = armaMalla.transform;
            float q = s.ReloadUntil <= 0 ? -1f : tuboDesde < 0f ? 0f : Mathf.Clamp01((now - tuboDesde) / Mathf.Max(1f, s.ReloadUntil - tuboDesde));
            if (q < 0f) tuboDesde = -1f;
            else if (tuboDesde < 0f) tuboDesde = now;
            encara = Mathf.MoveTowards(encara, q < 0f && s.Intent.Aim || s.Prone ? 1f : 0f, Time.deltaTime * 4f);
            float cae = s.Running && !s.Prone ? 0.12f : -0.14f;
            Vector3 apunta = -Atras(m), lleva = (cuerpoT.forward + cuerpoT.up * cae).normalized;
            Vector3 canon = Vector3.Slerp(lleva, apunta, Suave(encara)).normalized, dorso = Vector3.ProjectOnPlane(cuerpoT.up, canon).normalized;
            m.rotation = Quaternion.LookRotation(dorso, -canon);
            Vector3 hombro = brazoDer[0].position + cuerpoT.up * 0.055f + cuerpoT.right * 0.035f;
            m.position += hombro - GaleriaMuneco.DelArma(m, new Vector3(0f, 0.01f, -0.27f));
            if (M.Cabeza != null) M.Cabeza.rotation = Quaternion.FromToRotation(cuerpoT.forward, canon) * cuerpoT.rotation * cabezaRecta;
            if (Lejos) return;
            Orientar(true, DelArmaHacia(m, new Vector3(0f, -0.34f, 0.94f)), DelArmaHacia(m, Vector3.left), 1f);
            Llevar(brazoDer, M.PalmaDer, GaleriaMuneco.DelArma(m, new Vector3(0f, -0.005f, -0.038f)), Atras(m), 1f);
            // Al recargar, la izquierda suelta, saca un cohete de la cintura y lo sube al tubo.
            float coge = q < 0f ? 1f : Mathf.Max(1f - Suave(q / 0.14f), Suave((q - 0.8f) / 0.14f));
            if (coheteDe != m)
            {
                coheteDe = m;
                cohete = null;
                foreach (Transform hijo in m.GetComponentsInChildren<Transform>(true)) if (hijo.name == "cargador") cohete = hijo;
                if (cohete != null) coheteSitio = cohete.localPosition;
            }
            if (cohete != null && !cohete.gameObject.activeSelf) cohete.gameObject.SetActive(true);
            if (cohete != null) cohete.localPosition = coheteSitio;
            if (q >= 0f && q < 0.8f && M.Columna != null)
            {
                Vector3 bolsa = M.Columna.position - cuerpoT.right * 0.16f + cuerpoT.forward * 0.16f - cuerpoT.up * 0.08f, tubo = GaleriaMuneco.DelArma(m, new Vector3(-0.05f, 0.02f, -0.02f));
                Orientar(false, DelArmaHacia(m, new Vector3(0.5f, 0f, 0.85f)), DelArmaHacia(m, new Vector3(0.85f, 0f, -0.5f)), 1f - coge);
                Llevar(brazoIzq, M.PalmaIzq, Vector3.Lerp(bolsa, tubo, Suave((q - 0.36f) / 0.26f)), -cuerpoT.forward, 1f - coge);
                if (cohete != null && q < 0.66f)
                {
                    cohete.gameObject.SetActive(q > 0.28f);
                    cohete.position = brazoIzq[2].TransformPoint(M.PalmaIzq);
                }
            }
            Orientar(false, DelArmaHacia(m, new Vector3(0.3f, 0f, 0.95f)), DelArmaHacia(m, new Vector3(0.95f, 0f, -0.3f)), coge);
            Llevar(brazoIzq, M.PalmaIzq, GaleriaMuneco.DelArma(m, new Vector3(0f, -0.005f, 0.226f)), Atras(m), coge);
        }

        private Transform[] Brazo(string lado)
        {
            Transform m = M.Modelo.transform;
            return new[] { GaleriaMuneco.Buscar(m, lado + "UpperArm"), GaleriaMuneco.Buscar(m, lado + "LowerArm"), GaleriaMuneco.Buscar(m, lado + "Hand"), GaleriaMuneco.Buscar(m, lado + "Shoulder") };
        }

        /// <summary>1 si la mano está donde el clip coge el arma; baja a 0 entre 5 y 10 cm.</summary>
        private static float Cerca(float metros) { return 1f - Mathf.Clamp01((metros - 0.05f) / 0.05f); }

        private static float AlTramo(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            return (p - (a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude))).magnitude;
        }

        private static Vector3 DelArmaHacia(Transform nodo, Vector3 v) { return (GaleriaMuneco.DelArma(nodo, v) - GaleriaMuneco.DelArma(nodo, Vector3.zero)).normalized; }

        /// <summary>Gira la mano sobre la muñeca para que los dedos y la palma miren adonde se pide.</summary>
        private void Orientar(bool derecha, Vector3 dedos, Vector3 cara, float peso)
        {
            Transform mano = derecha ? brazoDer[2] : brazoIzq[2];
            Vector3 d = derecha ? M.DedosDer : M.DedosIzq, c = derecha ? M.CaraDer : M.CaraIzq;
            if (mano == null || peso <= 0.001f || d == Vector3.zero) return;
            Quaternion ahora = Quaternion.LookRotation(mano.TransformDirection(d), mano.TransformDirection(c)), quiere = Quaternion.LookRotation(dedos, cara);
            mano.rotation = Quaternion.Slerp(Quaternion.identity, quiere * Quaternion.Inverse(ahora), peso) * mano.rotation;
        }

        private static Vector3 Atras(Transform nodo) { return (GaleriaMuneco.DelArma(nodo, Vector3.zero) - GaleriaMuneco.DelArma(nodo, Vector3.forward)).normalized; }

        /// <summary>
        /// Dobla hombro y codo para que la palma llegue al sitio, sin girar la mano. Si no alcanza, adelanta el hombro
        /// hasta 30 grados y, si aún falta, agarra más atrás por el mismo guardamanos.
        /// </summary>
        private static void Llevar(Transform[] brazo, Vector3 palma, Vector3 sitio, Vector3 atras, float peso)
        {
            if (peso <= 0.001f || brazo[0] == null || brazo[1] == null || brazo[2] == null) return;
            Vector3 hombro = brazo[0].position, codo = brazo[1].position, muneca = brazo[2].position;
            Quaternion giro = brazo[2].rotation;
            Vector3 hasta = muneca + (sitio - brazo[2].TransformPoint(palma)) * peso;
            float arriba = (codo - hombro).magnitude, abajo = (muneca - codo).magnitude;
            float tope = (arriba + abajo) * 0.995f;
            Transform clavicula = brazo[3];
            if (clavicula != null)
            {
                Vector3 raiz = clavicula.position;
                Quaternion parado = clavicula.rotation;
                Vector3 d = hombro - raiz;
                Quaternion entero = Quaternion.FromToRotation(d, hasta - raiz);
                float angulo = Mathf.Max(1f, Quaternion.Angle(Quaternion.identity, entero));
                for (float g = 0f; g <= 30f && (hasta - hombro).magnitude > tope; g += 3f)
                {
                    Quaternion q = Quaternion.Slerp(Quaternion.identity, entero, Mathf.Clamp01(g / angulo));
                    clavicula.rotation = q * parado;
                    hombro = raiz + q * d;
                }
                codo = brazo[1].position;
                muneca = brazo[2].position;
            }
            for (int i = 0; i < 16 && (hasta - hombro).magnitude > tope; i++) hasta += atras * 0.01f;
            if ((hasta - hombro).magnitude > tope) hasta = hombro + (hasta - hombro).normalized * tope;
            Vector3 dobla = Gunsmith.Elbow(hombro, hasta, arriba, abajo, codo - (hombro + muneca) * 0.5f);
            brazo[0].rotation = Quaternion.FromToRotation(codo - hombro, dobla - hombro) * brazo[0].rotation;
            brazo[1].rotation = Quaternion.FromToRotation(brazo[2].position - brazo[1].position, hasta - brazo[1].position) * brazo[1].rotation;
            brazo[2].rotation = giro;
        }

        private void Piernas(string clip, float fade)
        {
            if (!M.Tiene(clip)) clip = "Reposo_Fusil";
            if (!M.Tiene(clip)) return;
            // De un paso a otro se sigue con el mismo pie; al empezar a andar o quedarse quieto, cada uno en su fase.
            AnimationState antes = piernas != null && VelocidadNatural(piernas) > 0f ? M.Estado(piernas) : null;
            float momento = antes != null && VelocidadNatural(clip) > 0f ? Mathf.Repeat(antes.normalizedTime, 1f) : fase;
            piernas = clip;
            M.Anim.CrossFade(clip, fade, PlayMode.StopSameLayer);
            M.Estado(clip).normalizedTime = momento;
        }

        /// <summary>Clips de paso entre dos posturas de las piernas; el torso sigue a lo suyo.</summary>
        private void Transicion(string de, string a)
        {
            paso = null;
            if (de == null) return;
            bool quieto = de == "Reposo_Fusil", trabajo = de == "Sanitario_Curar" || de == "Ingeniero_Martillar";
            if (a == "Carrera_Fusil" && quieto) Paso("Arranque_Carrera", 1.4f);
            else if (de == "Carrera_Fusil" && a == "Reposo_Fusil") Paso("Frenada", 1.3f);
            else if (a == "Agachado_Reposo" && quieto) Paso("Pie_A_Agachado", 1.3f);
            else if (a == "Reposo_Fusil" && (de == "Agachado_Reposo" || trabajo)) Paso("Agachado_A_Pie", 1.4f);
            else if (a == "Sanitario_Curar" && !tumbado) Paso("Sanitario_Arrodillarse", 1.3f);
            else if (a == "Ingeniero_Martillar" && quieto) Paso("Pie_A_Agachado", 1.3f);
        }

        private void Paso(string clip, float ritmo)
        {
            if (!M.Tiene(clip)) return;
            paso = clip;
            pasoRitmo = ritmo;
            pasoHasta = Time.time + M.Estado(clip).length / ritmo;
        }

        /// <summary>Abre, mete las balas que faltan una a una y cierra, todo en lo que dura la recarga.</summary>
        private void BalaABala(GaleriaFamilia f, float segundos, int faltan)
        {
            float abre = M.Tiene(f.BalaInicio) ? M.Estado(f.BalaInicio).length : 0f, cierra = M.Tiene(f.BalaFin) ? M.Estado(f.BalaFin).length : 0f;
            float una = M.Tiene(f.Bala) ? M.Estado(f.Bala).length : 0.5f;
            // Si no da tiempo a todo, se acorta el abrir y el cerrar antes que quedarse sin meter ninguna.
            float corto = Mathf.Min(1f, segundos * 0.5f / Mathf.Max(0.01f, abre + cierra));
            abre *= corto;
            cierra *= corto;
            float resto = segundos - abre - cierra;
            int veces = Mathf.Clamp(Mathf.RoundToInt(resto / una), 1, faltan);
            if (cierra > 0f) cola.Add(new Tanda { Clip = f.BalaFin, Segundos = cierra, Veces = 1 });
            if (abre > 0f)
            {
                cola.Insert(0, new Tanda { Clip = f.Bala, Segundos = resto, Veces = veces });
                TorsoUnico(f.BalaInicio, abre, null);
            }
            else TorsoUnico(f.Bala, resto, null, veces);
        }

        private static bool EsTumbado(string clip) { return clip.StartsWith("Tumbado_", System.StringComparison.Ordinal) && !clip.StartsWith("Tumbado_A_", System.StringComparison.Ordinal); }

        private void Unico(string clip) { Unico(clip, 1f); }

        private void Unico(string clip, float ritmo)
        {
            unicoLuego = null;
            if (!M.Tiene(clip)) return;
            AnimationState st = M.Estado(clip);
            st.time = 0f;
            st.speed = ritmo;
            M.Anim.CrossFade(clip, 0.1f, PlayMode.StopSameLayer);
            unico = clip;
            unicoHasta = Time.time + st.length / ritmo;
            piernas = clip;
        }

        /// <summary>Clip de torso de una vez. Con <paramref name="seconds"/> &gt; 0 se estira o encoge para durar eso.</summary>
        private void TorsoUnico(string clip, float seconds, string luego, int veces = 1)
        {
            if (!M.Tiene(clip)) { despues = luego; torsoHasta = 0f; return; }
            AnimationState st = M.Estado(clip);
            float length = Mathf.Max(0.05f, st.length);
            st.speed = seconds > 0f && (st.wrapMode != WrapMode.Loop || veces > 1) ? length * veces / seconds : 1f;
            Torso(clip, 0.06f);
            st.time = 0f;
            torsoHasta = Time.time + (seconds > 0f ? seconds : length / Mathf.Max(0.05f, st.speed));
            despues = luego;
        }

        private void Torso(string clip, float fade)
        {
            if (clip != null && !M.Tiene(clip)) clip = null;
            if (torso != null && torso != clip && M.Tiene(torso)) M.Anim.Blend(torso, 0f, fade);
            if (clip != null && (clip != torso || M.Estado(clip).weight < 0.99f))
            {
                if (clip != torso) M.Estado(clip).time = 0f;
                M.Anim.Blend(clip, 1f, fade);
            }
            torso = clip;
        }

        /// <summary>
        /// El arma en el nodo que la mueve ahora, siempre con su malla completa: las piezas sueltas de los clips eran de
        /// un arma por familia y, cuando el clip no las movía, la escopeta se quedaba sin cañones.
        /// </summary>
        private void ColocarArma(GaleriaFamilia f, GaleriaCatalogo.Arma a)
        {
            if (f == null || a == null || a.Familia == "fija") { if (armaMalla != null) armaMalla.SetActive(false); return; }
            string nodo = null;
            prestada = false;
            if (M.Visible(f.Nodo)) nodo = f.Nodo;
            else foreach (string alt in f.Alternos) if (M.Visible(alt)) { nodo = alt; break; }
            if (nodo == null && M.Visible("Fusil")) { nodo = "Fusil"; prestada = f.Secundaria; }
            if (armaClave != a.Clave)
            {
                if (armaMalla != null) Object.Destroy(armaMalla);
                armaMalla = null;
                armaClave = a.Clave;
                GameObject prefab = a == Lanzacohetes ? null : Resources.Load<GameObject>("Galeria/Armas/" + a.Clave);
                if (a == Lanzacohetes) armaMalla = MallaDe(a, M.Raiz.transform);
                else if (prefab != null)
                {
                    GaleriaMuneco.CargaLejanas("Galeria/Armas/" + a.Clave);
                    armaMalla = GaleriaMuneco.Colgar(prefab, M.Raiz.transform);
                }
                MirarPiezas(f, a);
                // Si el soldado es el que se ve en primera persona, sus mallas están ocultas: la nueva también.
                Renderer cuerpo = M.Modelo.GetComponentInChildren<Renderer>(true);
                if (armaMalla != null && cuerpo != null && !cuerpo.enabled)
                    foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            if (armaMalla == null) return;
            Transform t;
            Vector3 sitio = Vector3.zero;
            bool ver = nodo != null && M.Nodos.TryGetValue(nodo, out t);
            t = ver ? M.Nodos[nodo] : null;
            if (ver && prestada) ver = SitioPrestado(a, t, out sitio);
            else if (ver && !f.Secundaria) sitio = new Vector3(0f, 0f, Adelanto(nodo));
            if (armaMalla.activeSelf != ver) armaMalla.SetActive(ver);
            if (!ver) return;
            if (armaMalla.transform.parent != t) armaMalla.transform.SetParent(t, false);
            armaMalla.transform.localPosition = AlNodo(sitio);
            armaMalla.transform.localRotation = Quaternion.identity;
            armaMalla.transform.localScale = Vector3.one;
        }

        /// <summary>
        /// Boca del arma que se ve: la de su catálogo o, si no la trae, el extremo de su malla hacia donde mira el
        /// soldado. Falso si no hay malla a la vista.
        /// </summary>
        public bool Boca(Vector3 forward, out Vector3 boca)
        {
            boca = Vector3.zero;
            if (armaMalla == null || !armaMalla.activeInHierarchy) return false;
            GaleriaCatalogo.Arma a = ArmaPorClave(armaClave);
            if (a != null && a.Puntos != null && a.Puntos.Boca.HasValue)
            {
                boca = GaleriaMuneco.DelArma(armaMalla.transform, a.Puntos.Boca.Value);
                return true;
            }
            bool any = false;
            Bounds b = new Bounds();
            foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return false;
            Vector3 e = b.extents;
            float reach = Mathf.Abs(e.x * forward.x) + Mathf.Abs(e.y * forward.y) + Mathf.Abs(e.z * forward.z);
            boca = b.center + forward.normalized * reach;
            return true;
        }

        /// <summary>Cuerpo caído: el modelo del soldado con una de las tres muertes, quieto en su último fotograma.</summary>
        public static GameObject Caido(Transform padre, Soldier s, Vector3 posicion, Quaternion giro, int variante, bool montada = false)
        {
            GaleriaCatalogo c = Catalogo;
            string[] muertes = { "Muerte_Atras", "Muerte_Frente", "Muerte_Rodillas" };
            // Quien ya estaba en el suelo no se levanta para caer: queda boca abajo.
            string clip = s.Prone ? "Muerte_Frente" : s.Crouched ? "Muerte_Rodillas" : muertes[Mathf.Abs(variante) % muertes.Length];
            GameObject raiz = new GameObject("Caído " + s.Id);
            raiz.transform.SetParent(padre, false);
            raiz.transform.position = posicion;
            raiz.transform.rotation = giro;
            GaleriaMuneco m = new GaleriaMuneco(c, ModeloPara(s.Side, s.Kind), raiz.transform, new HashSet<string> { clip });
            m.Raiz.transform.localEulerAngles = new Vector3(0f, Giro, 0f);
            m.Anim.cullingType = AnimationCullingType.BasedOnRenderers;
            // El fusil cae con el cuerpo: los clips de muerte mueven el nodo "Fusil".
            GaleriaCatalogo.Arma arma = MallaEnMano(s);
            Transform mano;
            // La ametralladora y el mortero no caen de las manos: el tubo atravesaba el cuerpo.
            if (arma != null && arma.Familia == "fija") PesadaEnElSuelo(raiz.transform, s, montada);
            else if (arma != null && m.Nodos.TryGetValue("Fusil", out mano))
            {
                MallaDe(arma, mano);
            }
            if (m.Tiene(clip))
            {
                m.Anim.Play(clip);
                if (s.Prone) m.Estado(clip).normalizedTime = 0.46f;
                else if (s.Crouched) m.Estado(clip).normalizedTime = 0.18f;
            }
            return raiz;
        }
    }
}
