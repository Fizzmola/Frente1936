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
            bool larga = !(s.Slot == 1 && s.HasSidearm);
            if (larga && s.Primary != null && !string.IsNullOrEmpty(s.Primary.Model)) arma = ArmaPorClave(s.Primary.Model);
            return arma ?? ArmaPara(Gunsmith.ModelOf(s));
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
        private string despues;      // clip de torso que sigue al actual (cerrojo tras el disparo, fin de recarga)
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

            // Cuerpo entero: granada y curar.
            if (lanzo > ultimaGranada + 0.05f)
            {
                ultimaGranada = lanzo;
                // La granada sale de la mano en el fotograma 25 de 30 por segundo: el ritmo lo hace coincidir con el núcleo.
                if (Time.time - lanzo < 0.3f && !s.Prone) Unico(s.Crouched ? "Granada_Lanzar_Agachado" : "Granada_Lanzar", 25f / 30f * Simulation.TicksPerSecond / Simulation.WindupTicks);
            }
            // Salto: el arco lo da el núcleo; aquí, las piernas recogidas y, si cae casi parado, la flexión al aterrizar.
            if (enElAire && !EnElAire && speed < 1.5f && !s.Prone) Unico("Salto_Aterrizaje", 1.5f);
            enElAire = EnElAire;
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
                else if (s.Prone) want = anda ? "Tumbado_Arrastre" : "Tumbado_Reposo";
                else if (s.Crouched) want = anda ? "Agachado_Paso" : "Agachado_Reposo";
                else if (corre) want = "Carrera_Fusil";
                else if (anda) want = ClipDePie(s, speed);
                else want = "Reposo_Fusil";
                if (want != piernas) Piernas(want, 0.22f);
                AnimationState st = M.Estado(piernas);
                if (st != null)
                {
                    float natural = VelocidadNatural(piernas);
                    st.speed = natural > 0f ? Mathf.Clamp(speed / natural, 0.5f, 2.2f) : 1f;
                    // Agachado y tumbado solo hay clip de avance: hacia atrás se da al revés.
                    if ((s.Prone || s.Crouched) && anda && natural > 0f && Avance(s) < -0.35f) st.speed = -st.speed;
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
            bool acciona = !fam.Automatica && !rafaga && ticks >= 10 && s.Rounds > 0;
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
                    if (sueltas) TorsoUnico(fam.Bala, seconds, fam.BalaFin);
                    else if (fam.Recarga != null) TorsoUnico(fam.Recarga, seconds, null);
                }
                else if (s.LastShotTick != ultimoDisparo)
                {
                    string shot = s.Intent.Aim ? fam.DisparoMira : fam.DisparoCadera;
                    string bolt = acciona ? fam.Accion : null;
                    // En ráfaga el golpe dura lo que va de un disparo al siguiente: antes el clip volvía a empezar
                    // cada 0,1 s y el torso quedaba clavado en el primer fotograma.
                    float seconds = rafaga && w.Rpm > 0.0 ? Mathf.Max(0.07f, (float)(60.0 / w.Rpm)) : -1f;
                    if (rafaga && torso == shot && t < torsoHasta) torsoHasta = Time.time + seconds;
                    else TorsoUnico(shot, seconds, bolt);
                }
                else if (s.SwitchTick != ultimoCambio && fam.Sacar != null)
                {
                    TorsoUnico(fam.Sacar, Simulation.DrawTicks / (float)Simulation.TicksPerSecond, null);
                }
                recargando = recarga;
                ultimoDisparo = s.LastShotTick;
                ultimoCambio = s.SwitchTick;

                if (t >= torsoHasta)
                {
                    if (despues != null)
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
                        else if (corre || EnElAire) steady = null;
                        else if (Puerta > 0.5f && !s.Intent.Fire && sinceShot > 0.6f) steady = fam.Reposo;
                        else if (s.Intent.Aim || sinceShot < 2f) steady = fam.Mira;
                        else steady = fam.Reposo;
                        Torso(steady, 0.2f);
                    }
                }
            }
            if (golpe > 0.95f && ultimoGolpe <= 0.95f && libre && t >= torsoHasta) TorsoUnico(ClipDeImpacto(), -1f, null);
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
            PiernasDeLado(s, anda && s.Crouched && !s.Prone && unico == null && !tratando);
            ColocarArma(fam, arma);
            if (pesada) CargarALaEspalda(plantado);
            // De lejos no se distingue si la palma toca el guardamanos.
            else if (Lejos) { }
            else if (!(sentado && s.Seat == 0)) Agarrar(arma);
            if (s.Prone && !pesada && !sentado && !Lejos) ManosTumbado(s, now, lanzo);
            else tumbadoRecarga = -1f;
            if (sentado) Sentado(s.Seat == 0);
            if (alto > 0f) BrazosEnAlto(Suave(alto));
        }

        // ---- armas que se montan ---------------------------------------------------

        /// <summary>Montando o desmontando se trabaja con las manos; montada, cada arma tiene sus clips con sus piezas.</summary>
        private static string ClipDelPuesto(Soldier s, float now)
        {
            if (s.DeployUntil > 0) return "Ingeniero_Martillar";
            if (s.Primary.Mortar) return "Mortero_Cargar";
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
            if (st.name == "Ametralladora_Cinta" && carga >= 0f)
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

        /// <summary>Desmontada, el arma pesada va atada a la espalda; montada, se ven las piezas del clip y no esta malla.</summary>
        private void CargarALaEspalda(bool plantado)
        {
            if (armaMalla == null) return;
            bool ver = !plantado && M.Columna != null;
            if (armaMalla.activeSelf != ver) armaMalla.SetActive(ver);
            if (!ver) return;
            Transform t = armaMalla.transform;
            if (t.parent != M.Raiz.transform) t.SetParent(M.Raiz.transform, false);
            // Sigue al tronco: de pie va vertical, agachado se inclina y tumbado queda a lo largo de la espalda.
            Vector3 frente = Quaternion.Euler(0f, -Giro, 0f) * M.Raiz.transform.forward;
            Vector3 alto = M.Cabeza != null ? (M.Cabeza.position - M.Columna.position).normalized : Vector3.up;
            Vector3 dorso = Vector3.Dot(alto, frente) > 0.7f ? Vector3.up : -frente;
            Vector3 atras = (dorso - alto * Vector3.Dot(dorso, alto)).normalized;
            t.rotation = Quaternion.LookRotation(atras, alto) * Quaternion.Euler(0f, 0f, 14f);
            t.position = M.Columna.position + atras * 0.19f + alto * 0.05f;
            t.localScale = Vector3.one;
        }

        /// <summary>
        /// El arma pesada desmontada para llevarla a cuestas: cada pieza derecha, con su lado largo hacia arriba, plegada
        /// a unos centímetros de fondo y una detrás de otra. El origen queda en el centro de la cara que toca la espalda.
        /// </summary>
        private GameObject Fardo(params string[] piezas)
        {
            GameObject fardo = new GameObject("Fardo");
            fardo.transform.SetParent(M.Raiz.transform, false);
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

        /// <summary>Dónde queda el centro de la palma respecto a los puntos de agarre del catálogo.</summary>
        private static readonly Vector3 PalmaDer = new Vector3(0.018f, -0.008f, 0.010f);
        private static readonly Vector3 PalmaIzq = new Vector3(0.000f, -0.012f, 0.000f);
        /// <summary>Los huesos no tienen dedos: la mano que coge el arma se encoge a lo largo y engorda, como un puño.</summary>
        private const float ManoCerrada = 0.62f;
        /// <summary>La que sostiene el guardamanos por debajo se cierra menos.</summary>
        private const float ManoAbierta = 0.8f;
        /// <summary>
        /// En los clips de subfusil la izquierda cuelga del cargador. En el guardamanos va por debajo, con esta dirección
        /// y esta vuelta de la palma, como en los fusiles.
        /// </summary>
        private static readonly Vector3 ManoBajoElArma = new Vector3(0.500f, 0.320f, 0.800f);
        private const float VueltaDeMano = 90f;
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
            bool corta = nodo.name == "Pistola" || nodo.name == "Revolver";
            if (a.Puntos.Derecha.HasValue)
            {
                Vector3 c = GaleriaMuneco.EnElArma(nodo, brazoDer[2].TransformPoint(M.PalmaDer));
                Vector3 clip = corta ? new Vector3(0.022f, -0.095f, -0.026f) : new Vector3(0.026f, -0.08f, -0.05f);
                float w = Cerca((c - clip).magnitude);
                Cerrar(brazoDer[2], M.PalmaDer, ManoCerrada, w);
                Llevar(brazoDer, M.PalmaDer, GaleriaMuneco.DelArma(nodo, a.Puntos.Derecha.Value + PalmaDer), Atras(nodo), w);
            }
            if (a.Puntos.Izquierda.HasValue)
            {
                Vector3 c = GaleriaMuneco.EnElArma(nodo, brazoIzq[2].TransformPoint(M.PalmaIzq));
                float lejos;
                if (corta) lejos = (c - new Vector3(-0.016f, -0.105f, -0.022f)).magnitude;
                else if (nodo.name == "Subfusil") lejos = (c - new Vector3(-0.023f, -0.125f, 0.073f)).magnitude;
                else lejos = AlTramo(c, new Vector3(-0.023f, -0.042f, 0.091f), new Vector3(-0.012f, -0.045f, 0.24f));
                float w = Cerca(lejos);
                if (nodo.name == "Subfusil" && a.Puntos.Apoyo == "palma" && w > 0f)
                {
                    Transform mano = brazoIzq[2];
                    Vector3 hacia = (GaleriaMuneco.DelArma(nodo, ManoBajoElArma) - GaleriaMuneco.DelArma(nodo, Vector3.zero)).normalized;
                    Quaternion giro = Quaternion.AngleAxis(VueltaDeMano, hacia) * Quaternion.FromToRotation(mano.TransformPoint(M.PalmaIzq) - mano.position, hacia);
                    mano.rotation = Quaternion.Slerp(Quaternion.identity, giro, w) * mano.rotation;
                }
                Cerrar(brazoIzq[2], M.PalmaIzq, a.Puntos.Apoyo == "palma" ? ManoAbierta : ManoCerrada, w);
                Llevar(brazoIzq, M.PalmaIzq, GaleriaMuneco.DelArma(nodo, a.Puntos.Izquierda.Value + PalmaIzq), Atras(nodo), w);
            }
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

        private static void Cerrar(Transform mano, Vector3 palma, float largo, float peso)
        {
            float x = Mathf.Abs(palma.x), y = Mathf.Abs(palma.y), z = Mathf.Abs(palma.z);
            Vector3 puno = Vector3.one * 1.12f;
            if (x > y && x > z) puno.x = largo;
            else if (y > z) puno.y = largo;
            else puno.z = largo;
            mano.localScale = Vector3.Lerp(Vector3.one, puno, peso);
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
        private void TorsoUnico(string clip, float seconds, string luego)
        {
            if (!M.Tiene(clip)) { despues = luego; torsoHasta = 0f; return; }
            AnimationState st = M.Estado(clip);
            float length = Mathf.Max(0.05f, st.length);
            st.speed = seconds > 0f && st.wrapMode != WrapMode.Loop ? length / seconds : 1f;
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

        /// <summary>El arma en el nodo que la mueve ahora; el arma de referencia de su familia usa sus piezas sueltas.</summary>
        private void ColocarArma(GaleriaFamilia f, GaleriaCatalogo.Arma a)
        {
            if (f == null || a == null) { if (armaMalla != null) armaMalla.SetActive(false); return; }
            bool referencia = a.Clave == f.Referencia;
            string nodo = null;
            if (M.Visible(f.Nodo)) nodo = f.Nodo;
            else foreach (string alt in f.Alternos) if (M.Visible(alt)) { nodo = alt; break; }
            if (nodo == null && !f.Secundaria && M.Visible("Fusil")) nodo = "Fusil";
            if (armaClave != a.Clave)
            {
                if (armaMalla != null) Object.Destroy(armaMalla);
                armaMalla = null;
                armaClave = a.Clave;
                string recurso;
                GameObject prefab = referencia && cat.Piezas.TryGetValue(f.Nodo, out recurso)
                    ? Resources.Load<GameObject>("Galeria/Piezas/" + recurso)
                    : Resources.Load<GameObject>("Galeria/Armas/" + a.Clave);
                if (a.Clave == "ametralladora_pesada" && !referencia) armaMalla = Fardo("03_Ametralladora_tripode", "03_Ametralladora");
                else if (a.Clave == "mortero_ligero" && !referencia) armaMalla = Fardo("03_Mortero_bipode", "03_Mortero_base", "03_Mortero");
                else if (prefab != null)
            {
                GaleriaMuneco.CargaLejanas((prefab.name == a.Clave ? "Galeria/Armas/" : "Galeria/Piezas/") + prefab.name);
                armaMalla = GaleriaMuneco.Colgar(prefab, M.Raiz.transform);
            }
                foreach (GaleriaFamilia o in GaleriaFamilia.Todas.Values)
                    foreach (string p in o.Partes) M.VaciarNodo(p);
                if (referencia) foreach (string p in f.Partes) M.PiezaEnNodo(p);
                // Si el soldado es el que se ve en primera persona, sus mallas están ocultas: la nueva también.
                Renderer cuerpo = M.Modelo.GetComponentInChildren<Renderer>(true);
                if (armaMalla != null && cuerpo != null && !cuerpo.enabled)
                    foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            if (armaMalla == null) return;
            Transform t;
            if (nodo == null || !M.Nodos.TryGetValue(nodo, out t)) { armaMalla.SetActive(false); return; }
            if (!armaMalla.activeSelf) armaMalla.SetActive(true);
            if (armaMalla.transform.parent != t || armaMovida)
            {
                armaMovida = false;
                armaMalla.transform.SetParent(t, false);
                armaMalla.transform.localPosition = Vector3.zero;
                armaMalla.transform.localRotation = Quaternion.identity;
                armaMalla.transform.localScale = Vector3.one;
            }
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
        public static GameObject Caido(Transform padre, Soldier s, Vector3 posicion, Quaternion giro, int variante)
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
            if (arma != null && m.Nodos.TryGetValue("Fusil", out mano))
            {
                GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Armas/" + arma.Clave), mano);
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
