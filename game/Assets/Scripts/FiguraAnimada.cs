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
    public sealed class FiguraAnimada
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

        // Clips que usa la batalla: el resto (gestos, puestos fijos, galería) no se cargan en cada soldado.
        private static HashSet<string> clipsBatalla;

        private static HashSet<string> ClipsBatalla()
        {
            if (clipsBatalla != null) return clipsBatalla;
            clipsBatalla = new HashSet<string>
            {
                "Reposo_Fusil", "Paso_Fusil", "Carrera_Fusil", "Agachado_Reposo", "Agachado_Paso", "Tumbado_Reposo", "Tumbado_Arrastre",
                "Granada_Lanzar", "Granada_Lanzar_Agachado", "Sanitario_Curar", "Ingeniero_Martillar", "Tumbado_Disparo", "Tumbado_Cerrojo",
                "Impacto_Frente", "Muerte_Atras", "Muerte_Frente", "Muerte_Rodillas",
            };
            foreach (GaleriaFamilia f in GaleriaFamilia.Todas.Values)
            {
                foreach (string c in new[] { f.Reposo, f.Mira, f.DisparoMira, f.DisparoCadera, f.Accion, f.Recarga, f.BalaInicio, f.Bala, f.BalaFin, f.Sacar, f.Guardar, f.TumbadoDisparo, f.TumbadoAccion })
                    if (c != null) clipsBatalla.Add(c);
            }
            return clipsBatalla;
        }

        /// <summary>Modelo exportado para un bando y una clase: los de bando donde los hay, si no el de la clase.</summary>
        public static string ModeloPara(int side, int kind)
        {
            string bando = side == 0 ? "Rep_" : "Sub_";
            string clase;
            switch (kind)
            {
                case 1: clase = "Apoyo"; break;
                case Arsenal.Assault: clase = "Asalto"; break;
                case Arsenal.Medic: clase = "Sanitario"; break;
                case Arsenal.Engineer: clase = "Ingeniero"; break;
                case Arsenal.Sniper: clase = side == 0 ? "Explorador_Gorro" : "Explorador"; break;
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
            bool larga = !(s.Slot == 1 && s.HasSidearm);
            if (larga && s.Primary != null && !string.IsNullOrEmpty(s.Primary.Model)) arma = ArmaPorClave(s.Primary.Model);
            return arma ?? ArmaPara(Gunsmith.ModelOf(s));
        }

        public static GaleriaCatalogo.Arma ArmaPorClave(string clave)
        {
            GaleriaCatalogo c = Catalogo;
            if (c == null) return null;
            foreach (GaleriaCatalogo.Arma a in c.Armas) if (a.Clave == clave) return a;
            return null;
        }

        public static GaleriaCatalogo.Arma ArmaPara(int modelo)
        {
            GaleriaCatalogo c = Catalogo;
            if (c == null) return null;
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
        private string torso;        // clip de torso con peso
        private float torsoHasta;    // fin de un disparo, cerrojo, recarga o cambio (Time.time)
        private string despues;      // clip de torso que sigue al actual (cerrojo tras el disparo, fin de recarga)
        private int ultimoDisparo = -1000;
        private int ultimoCambio = -1000;
        private bool recargando;
        private float ultimaGranada = -10f;
        private float ultimoGolpe;
        private GameObject armaMalla;
        private string armaClave;

        public FiguraAnimada(Transform padre, Soldier s)
        {
            cat = Catalogo;
            M = new GaleriaMuneco(cat, ModeloPara(s.Side, s.Kind), padre, ClipsBatalla());
            M.Raiz.transform.localEulerAngles = new Vector3(0f, Giro, 0f);
            // Siempre animado: Recolocar suma un desplazamiento a las armas cada fotograma y, sin muestreo nuevo,
            // lo acumularía (el soldado propio en primera persona tiene los renderizadores apagados).
            M.Anim.cullingType = AnimationCullingType.AlwaysAnimate;
            // Granadas, balas, peines y herramientas que mueven los clips; las armas van aparte (ColocarArma).
            foreach (string n in cat.Nodos) if (!NodoDeArma(n)) M.PiezaEnNodo(n);
            ultimoDisparo = s.LastShotTick;
            ultimoCambio = s.SwitchTick;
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
            float t = Time.time;
            GaleriaCatalogo.Arma arma;
            GaleriaFamilia fam = Familia(s, out arma);
            bool sentado = s.Riding >= 0;
            float speed = sentado ? 0f : (float)s.Speed;
            bool corre = speed > 4f && !s.Prone && !s.Crouched;
            bool anda = speed > 0.3f;

            // Cuerpo entero: granada y curar.
            if (lanzo > ultimaGranada + 0.05f)
            {
                ultimaGranada = lanzo;
                if (Time.time - lanzo < 0.3f && !s.Prone) Unico(s.Crouched ? "Granada_Lanzar_Agachado" : "Granada_Lanzar");
            }
            if (unico != null && t >= unicoHasta) { unico = null; piernas = null; }

            // Piernas.
            if (unico == null)
            {
                string want;
                if (tratando) want = "Sanitario_Curar";
                else if (sentado) want = "Agachado_Reposo";
                else if (s.Prone) want = anda ? "Tumbado_Arrastre" : "Tumbado_Reposo";
                else if (s.Crouched) want = anda ? "Agachado_Paso" : "Agachado_Reposo";
                else if (corre) want = "Carrera_Fusil";
                else if (anda) want = "Paso_Fusil";
                else want = "Reposo_Fusil";
                if (want != piernas) Piernas(want, 0.22f);
                AnimationState st = M.Anim[piernas];
                if (st != null)
                {
                    if (piernas == "Paso_Fusil" || piernas == "Agachado_Paso") st.speed = Mathf.Clamp(speed / 1.6f, 0.6f, 1.7f);
                    else if (piernas == "Carrera_Fusil") st.speed = Mathf.Clamp(speed / 5f, 0.8f, 1.4f);
                    else if (piernas == "Tumbado_Arrastre") st.speed = Mathf.Clamp(speed / 0.8f, 0.6f, 1.5f);
                    else st.speed = 1f;
                }
            }

            // Torso: lo que pide el núcleo, de más a menos urgente.
            bool libre = unico == null && !s.Prone && !tratando && !sentado;
            bool recarga = s.ReloadUntil > 0;
            float sinceShot = (now - s.LastShotTick) / Simulation.TicksPerSecond;
            if (s.Prone && s.LastShotTick != ultimoDisparo && unico == null && fam.TumbadoDisparo != null)
            {
                // Tumbado, el disparo es de cuerpo entero (y el cerrojo, si toca).
                Unico(fam.TumbadoDisparo);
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
                    // Con balas aún en el arma se mete bala a bala (si la familia sabe); vacía, peine o cargador entero.
                    bool sueltas = fam.Bala != null && (fam.Recarga == null || s.Rounds > 0);
                    if (sueltas) TorsoUnico(fam.Bala, seconds, fam.BalaFin);
                    else if (fam.Recarga != null) TorsoUnico(fam.Recarga, seconds, null);
                }
                else if (s.LastShotTick != ultimoDisparo)
                {
                    string shot = s.Intent.Aim ? fam.DisparoMira : fam.DisparoCadera;
                    string bolt = !fam.Automatica && fam.Accion != null && s.Rounds > 0 ? fam.Accion : null;
                    TorsoUnico(shot, -1f, bolt);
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
                        TorsoUnico(next, -1f, null);
                    }
                    else
                    {
                        // Postura sostenida.
                        string steady = null;
                        if (corre) steady = null;
                        else if (s.Intent.Aim || sinceShot < 2f) steady = fam.Mira;
                        else steady = fam.Reposo;
                        Torso(steady, 0.2f);
                    }
                }
            }
            if (golpe > 0.95f && ultimoGolpe <= 0.95f && libre && t >= torsoHasta) TorsoUnico("Impacto_Frente", -1f, null);
            ultimoGolpe = golpe;

            M.Ocultar();
            ColocarArma(fam, arma);
        }

        private void Piernas(string clip, float fade)
        {
            if (!M.Tiene(clip)) clip = "Reposo_Fusil";
            if (!M.Tiene(clip)) return;
            piernas = clip;
            M.Anim.CrossFade(clip, fade, PlayMode.StopSameLayer);
        }

        private void Unico(string clip)
        {
            if (!M.Tiene(clip)) return;
            AnimationState st = M.Anim[clip];
            st.time = 0f;
            st.speed = 1f;
            M.Anim.CrossFade(clip, 0.1f, PlayMode.StopSameLayer);
            unico = clip;
            unicoHasta = Time.time + st.length;
            piernas = clip;
        }

        /// <summary>Clip de torso de una vez. Con <paramref name="seconds"/> &gt; 0 se estira o encoge para durar eso.</summary>
        private void TorsoUnico(string clip, float seconds, string luego)
        {
            if (!M.Tiene(clip)) { despues = luego; torsoHasta = 0f; return; }
            AnimationState st = M.Anim[clip];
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
            if (clip != null && (clip != torso || M.Anim[clip].weight < 0.99f))
            {
                if (clip != torso) M.Anim[clip].time = 0f;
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
                if (prefab != null) armaMalla = GaleriaMuneco.Colgar(prefab, M.Raiz.transform);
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
            if (armaMalla.transform.parent != t)
            {
                armaMalla.transform.SetParent(t, false);
                armaMalla.transform.localPosition = Vector3.zero;
                armaMalla.transform.localRotation = Quaternion.identity;
                armaMalla.transform.localScale = Vector3.one;
            }
        }

        /// <summary>
        /// Boca del arma que se ve: el extremo de su malla hacia donde mira el soldado. Falso si no hay malla a la vista.
        /// </summary>
        public bool Boca(Vector3 forward, out Vector3 boca)
        {
            boca = Vector3.zero;
            if (armaMalla == null || !armaMalla.activeInHierarchy) return false;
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
            string clip = muertes[Mathf.Abs(variante) % muertes.Length];
            GameObject raiz = new GameObject("Caído " + s.Id);
            raiz.transform.SetParent(padre, false);
            raiz.transform.position = posicion;
            raiz.transform.rotation = giro;
            GaleriaMuneco m = new GaleriaMuneco(c, ModeloPara(s.Side, s.Kind), raiz.transform, new HashSet<string> { clip });
            m.Raiz.transform.localEulerAngles = new Vector3(0f, Giro, 0f);
            m.Anim.cullingType = AnimationCullingType.BasedOnRenderers;
            if (m.Tiene(clip)) m.Anim.Play(clip);
            return raiz;
        }
    }
}
