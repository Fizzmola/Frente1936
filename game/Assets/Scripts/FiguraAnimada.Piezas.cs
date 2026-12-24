using System.Collections.Generic;
using UnityEngine;

using Frente.Core;

namespace Frente.Game
{
    /// <summary>
    /// Piezas del arma que los clips no mueven bien, porque se animaron con un arma por familia: el cargador de cada
    /// una, los cañones de las escopetas que se abren, la palanca, la válvula del lanzallamas, el arma que va a la
    /// espalda y el montaje de la ametralladora y del mortero. Todo se calcula sobre la malla que se ve.
    /// </summary>
    public sealed partial class FiguraAnimada
    {
        private GaleriaCatalogo.Arma armaPuesta;
        private Transform cargador, canones, palanca;
        private float culata = -0.47f;
        /// <summary>La pistola usa el nodo del fusil: va en la mano que lo cogería.</summary>
        private bool prestada;
        private float recargaDesde = -1f;

        /// <summary>De los ejes del arma (y arriba, z hacia la boca) a los del nodo del que cuelga.</summary>
        private static Vector3 AlNodo(Vector3 p) { return new Vector3(p.x, -p.z, p.y); }

        /// <summary>Busca las piezas móviles de la malla recién puesta y mide dónde acaba la culata.</summary>
        private void MirarPiezas(GaleriaFamilia f, GaleriaCatalogo.Arma a)
        {
            armaPuesta = a;
            cargador = canones = palanca = null;
            culata = -0.47f;
            if (armaMalla == null || a == null) return;
            Transform raiz = armaMalla.transform;
            cargador = GaleriaMuneco.Buscar(raiz, "Cargador");
            if (a.Puntos != null && a.Puntos.Modo == "palanca") palanca = GaleriaMuneco.Buscar(raiz, "Cerrojo");
            if (f.Id == "escopeta2") canones = HeldWeapon.SeparaCanones(raiz, p => GaleriaMuneco.EnElArma(raiz, p), AlNodo(HeldWeapon.Charnela));
            culata = Culata(raiz);
        }

        private static float Culata(Transform raiz)
        {
            float z = 0f;
            foreach (MeshFilter f in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    z = Mathf.Min(z, GaleriaMuneco.EnElArma(raiz, p).z);
                }
            }
            return z;
        }

        /// <summary>
        /// Lo que hay que adelantar el arma para que su culata caiga donde la del arma con la que se animó el nodo: la del
        /// fusil antitanque, veinte centímetros más larga, atravesaba el hombro.
        /// </summary>
        private float Adelanto(string nodo)
        {
            if (nodo != "Fusil" && nodo != "Fusil_Bayoneta" && nodo != "Subfusil") return 0f;
            return Mathf.Max(0f, (nodo == "Subfusil" ? -0.42f : -0.49f) - culata);
        }

        /// <summary>
        /// Los clips de cuerpo entero solo traen el fusil. La pistola va entonces en la mano que lo sujeta: por la
        /// empuñadura si es la derecha, y si esa mano está ocupada, en la izquierda.
        /// </summary>
        private bool SitioPrestado(GaleriaCatalogo.Arma a, Transform nodo, out Vector3 sitio)
        {
            sitio = Vector3.zero;
            if (!M.HayPalmas || a.Puntos == null || !a.Puntos.Derecha.HasValue) return false;
            Brazos();
            Vector3 d = GaleriaMuneco.EnElArma(nodo, brazoDer[2].TransformPoint(M.PalmaDer)), i = GaleriaMuneco.EnElArma(nodo, brazoIzq[2].TransformPoint(M.PalmaIzq));
            Vector3 puno = a.Puntos.Derecha.Value + PalmaDer;
            if ((d - new Vector3(0.026f, -0.08f, -0.05f)).magnitude < 0.14f) sitio = d - puno;
            else if (AlTramo(i, new Vector3(0f, -0.05f, -0.1f), new Vector3(0f, -0.05f, 0.4f)) < 0.14f) sitio = i - puno;
            else return false;
            return true;
        }

        // ---- a la espalda ------------------------------------------------------------

        private Transform lomo;
        private Quaternion lomoGiro;
        private Vector3 lomoAtras, lomoArriba;
        private GameObject espalda;
        private string espaldaClave;
        private bool espaldaPesada;

        /// <summary>En la postura de reposo, recién creado el soldado: hacia dónde cae la espalda en los ejes del pecho.</summary>
        private void MedirEspalda()
        {
            lomo = GaleriaMuneco.Buscar(M.Modelo.transform, "Chest") ?? M.Columna;
            if (lomo == null) return;
            Transform cuerpo = M.Raiz.transform.parent;
            Vector3 frente = cuerpo != null ? cuerpo.forward : Vector3.forward, alto = cuerpo != null ? cuerpo.up : Vector3.up;
            lomoGiro = Quaternion.Inverse(lomo.rotation) * Quaternion.LookRotation(-frente, alto);
            lomoAtras = lomo.InverseTransformVector(-frente);
            lomoArriba = lomo.InverseTransformVector(alto);
            if (M.Cabeza != null && cuerpo != null) cabezaRecta = Quaternion.Inverse(cuerpo.rotation) * M.Cabeza.rotation;
        }

        /// <summary>
        /// El arma que no está en las manos va colgada del pecho por la espalda, no de la columna: al inclinarse no se
        /// separa del cuerpo ni sube hasta el casco. La pesada desmontada va en un fardo; el fusil, cruzado.
        /// </summary>
        private void Espalda(Soldier s, bool ver)
        {
            if (!ver || lomo == null)
            {
                if (espalda != null && espalda.activeSelf) espalda.SetActive(false);
                return;
            }
            bool pesada = s.Primary != null && s.Primary.NeedsDeploy;
            GaleriaCatalogo.Arma a = ArmaLarga(s);
            if (a == null) return;
            if (espalda == null || espaldaClave != a.Clave)
            {
                if (espalda != null) Object.Destroy(espalda);
                espaldaClave = a.Clave;
                espalda = pesada
                    ? Fardo(M.Raiz.transform, s.Primary.Mortar)
                    : GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Armas/" + a.Clave), M.Raiz.transform);
                if (espalda == null) return;
                espaldaPesada = pesada;
                Renderer cuerpoVisto = M.Modelo.GetComponentInChildren<Renderer>(true);
                if (cuerpoVisto != null && !cuerpoVisto.enabled)
                    foreach (Renderer r in espalda.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                Transform t = espalda.transform;
                bool macuto = false;
                foreach (Renderer r in M.Modelo.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.name.Contains("Macuto") && !r.name.Contains("Mochila")) continue;
                    // Con la ametralladora o el mortero a cuestas no cabe además el macuto.
                    if (pesada) r.gameObject.SetActive(false);
                    else if (r.gameObject.activeSelf) macuto = true;
                }
                t.SetParent(lomo, false);
                t.localScale = Vector3.one;
                Vector3 e = lomo.lossyScale;
                t.localScale = new Vector3(1f / Mathf.Max(1e-4f, e.x), 1f / Mathf.Max(1e-4f, e.y), 1f / Mathf.Max(1e-4f, e.z));
                if (pesada)
                {
                    t.localRotation = lomoGiro * Quaternion.Euler(0f, 0f, 14f);
                    t.localPosition = lomoAtras * 0.15f - lomoArriba * 0.02f;
                }
                else
                {
                    // Cañón arriba y a la izquierda, plano contra la espalda: el dorso del arma mira a un lado.
                    t.localRotation = lomoGiro * Quaternion.Euler(0f, 0f, 32f) * Quaternion.LookRotation(Vector3.right, Vector3.down);
                    Vector3 centro = t.localRotation * AlNodo(new Vector3(0f, -0.03f, 0.12f));
                    t.localPosition = lomoAtras * (macuto ? 0.25f : 0.125f) + lomoArriba * 0.02f - centro * t.localScale.x;
                }
                cuerpo = null;
                detalle = -1;
            }
            if (!espalda.activeSelf) espalda.SetActive(true);
        }

        private static GaleriaCatalogo.Arma ArmaLarga(Soldier s)
        {
            GaleriaCatalogo.Arma a = s.Primary != null && !string.IsNullOrEmpty(s.Primary.Model) ? ArmaPorClave(s.Primary.Model) : null;
            return a ?? ArmaPara(Gunsmith.ModelFor(s));
        }

        // ---- piezas y recargas ---------------------------------------------------------

        private static bool Visor(GaleriaCatalogo.Arma a)
        {
            return a != null && (a.Clave == "fusil_largo_visor" || a.Clave == "fusil_cerrojo_tirador" || a.Clave == "fusil_antitanque");
        }

        /// <summary>El arma se carga cambiando su cargador, y esa pieza está suelta en la malla.</summary>
        private bool DeCargador(GaleriaFamilia f) { return cargador != null && !f.Secundaria && armaPuesta != null && armaPuesta.Puntos != null && armaPuesta.Puntos.Carga.HasValue; }

        /// <summary>El lanzallamas no lleva cargador: se cierra y se abre la válvula del depósito.</summary>
        private bool DeValvula { get { return armaPuesta != null && armaPuesta.Clave == "lanzallamas"; } }

        /// <summary>Vuelve a su sitio lo que se haya movido y mueve lo que toque ahora.</summary>
        private void MoverPiezas(Soldier s, GaleriaFamilia f, float now)
        {
            if (armaMalla == null || !armaMalla.activeInHierarchy || armaPuesta == null || armaPuesta.Puntos == null) return;
            if (s.ReloadUntil <= 0) recargaDesde = -1f;
            else if (recargaDesde < 0f) recargaDesde = now;
            if (cargador != null)
            {
                cargador.localPosition = Vector3.zero;
                if (!cargador.gameObject.activeSelf) cargador.gameObject.SetActive(true);
            }
            float q = recargaDesde < 0f ? -1f : Mathf.Clamp01((now - recargaDesde) / Mathf.Max(1f, s.ReloadUntil - recargaDesde));
            bool enLaMano = !Simulation.CarriesHeavy(s) || s.Slot != 0;
            if (canones != null)
            {
                float abre = 0f;
                AnimationState st = torso == "Escopeta2_Recarga" ? M.Estado(torso) : null;
                // Los fotogramas del clip: basculada en el 10, cerrada en el 33, de 40.
                if (st != null) { float c = st.normalizedTime * 40f; abre = Suave((c - 4f) / 6f) * (1f - Suave((c - 29f) / 4f)); }
                else if (q >= 0f && s.Prone) abre = Suave((q - 0.05f) / 0.1f) * (1f - Suave((q - 0.88f) / 0.08f));
                canones.localRotation = Quaternion.Euler(abre * 34f, 0f, 0f);
            }
            if (palanca != null)
            {
                float p = (now - s.LastShotTick) / Simulation.TicksPerSecond;
                float g = s.LastShotTick > 0 && s.Rounds > 0 && enLaMano && s.Riding < 0 ? Mathf.Sin(Mathf.Clamp01((p - 0.18f) / 0.55f) * Mathf.PI) : 0f;
                Vector3 eje = armaPuesta.Puntos.Cerrojo ?? Vector3.zero;
                Quaternion giro = Quaternion.Euler(-g * 52f, 0f, 0f);
                palanca.localRotation = giro;
                palanca.localPosition = AlNodo(eje) - giro * AlNodo(eje);
                if (g > 0.001f && !Lejos && armaPuesta.Puntos.Manilla.HasValue && M.HayPalmas)
                {
                    Brazos();
                    Vector3 mano = AlNodo(eje) + giro * (AlNodo(armaPuesta.Puntos.Manilla.Value) - AlNodo(eje));
                    Llevar(brazoDer, M.PalmaDer, armaMalla.transform.TransformPoint(mano), Atras(armaMalla.transform), Suave(g * 4f));
                }
            }
            if (q < 0f || !enLaMano || s.Riding >= 0 || !M.HayPalmas) return;
            if (DeCargador(f)) CambiarCargador(s, q);
            else if (DeValvula) Valvula(q);
        }

        /// <summary>
        /// La izquierda baja al cargador, lo saca por donde sale en esa arma, lo guarda en la cartuchera, vuelve con otro
        /// y lo encaja; la derecha monta el cerrojo. El cargador va en la palma todo el camino.
        /// </summary>
        private void CambiarCargador(Soldier s, float q)
        {
            Brazos();
            if (brazoIzq[2] == null || brazoDer[2] == null || M.Columna == null) return;
            GaleriaCatalogo.Puntos p = armaPuesta.Puntos;
            Transform m = armaMalla.transform, cuerpoT = M.Raiz.transform.parent;
            Vector3 carga = p.Carga.Value;
            Vector3 fuera = p.Salida ?? new Vector3(0f, -0.13f, 0f);
            Vector3 puesto = GaleriaMuneco.DelArma(m, carga), sacado = GaleriaMuneco.DelArma(m, carga + fuera);
            Vector3 bolsa = s.Prone
                ? M.Columna.position - cuerpoT.right * 0.22f + cuerpoT.forward * 0.04f - Vector3.up * 0.02f
                : M.Columna.position - cuerpoT.right * 0.13f + cuerpoT.forward * 0.17f - cuerpoT.up * 0.06f;
            Vector3 mano;
            if (q < 0.14f) mano = puesto;
            else if (q < 0.24f) mano = Vector3.Lerp(puesto, sacado, Suave((q - 0.14f) / 0.10f));
            else if (q < 0.40f) mano = Vector3.Lerp(sacado, bolsa, Suave((q - 0.24f) / 0.16f));
            else if (q < 0.46f) mano = bolsa;
            else if (q < 0.62f) mano = Vector3.Lerp(bolsa, sacado, Suave((q - 0.46f) / 0.16f));
            else mano = Vector3.Lerp(sacado, puesto, Suave((q - 0.62f) / 0.10f));
            float peso = Suave(q / 0.12f) * (1f - Suave((q - 0.75f) / 0.09f));
            Cerrar(brazoIzq[2], M.PalmaIzq, ManoCerrada, peso);
            Llevar(brazoIzq, M.PalmaIzq, mano, -cuerpoT.forward, peso);
            if (q >= 0.14f && q < 0.72f)
            {
                bool guardado = q > 0.385f && q < 0.475f;
                if (cargador.gameObject.activeSelf == guardado) cargador.gameObject.SetActive(!guardado);
                Vector3 palma = brazoIzq[2].TransformPoint(M.PalmaIzq);
                cargador.localPosition = AlNodo(GaleriaMuneco.EnElArma(m, palma) - carga);
            }
            if (!p.Manilla.HasValue) return;
            float monta = Suave((q - 0.78f) / 0.05f) * (1f - Suave((q - 0.94f) / 0.06f));
            if (monta <= 0f) return;
            float tira = Mathf.Sin(Mathf.Clamp01((q - 0.83f) / 0.10f) * Mathf.PI) * 0.07f;
            Llevar(brazoDer, M.PalmaDer, GaleriaMuneco.DelArma(m, p.Manilla.Value + new Vector3(0.02f, 0f, -tira)), Atras(m), monta);
        }

        private void Valvula(float q)
        {
            Brazos();
            GaleriaCatalogo.Puntos p = armaPuesta.Puntos;
            Transform m = armaMalla.transform;
            float peso = Suave(q / 0.12f) * (1f - Suave((q - 0.88f) / 0.12f));
            // Tres vueltas de llave a un lado y tres al otro, con una pausa mientras coge presión.
            float vuelta = (q < 0.5f ? Mathf.Clamp01((q - 0.12f) / 0.3f) : 1f - Mathf.Clamp01((q - 0.58f) / 0.3f)) * Mathf.PI * 6f;
            Vector3 llave = (p.Carga ?? new Vector3(0.03f, -0.04f, -0.12f)) + new Vector3(-0.05f, Mathf.Sin(vuelta) * 0.022f - 0.02f, Mathf.Cos(vuelta) * 0.022f);
            Cerrar(brazoIzq[2], M.PalmaIzq, ManoCerrada, peso);
            Llevar(brazoIzq, M.PalmaIzq, GaleriaMuneco.DelArma(m, llave), Atras(m), peso);
        }

        // ---- ametralladora y mortero en su sitio -----------------------------------------

        private Quaternion cabezaRecta;

        /// <summary>De 0 a 1 lo que lleva montado; -1 si no se está montando ni desmontando.</summary>
        private static float Montaje(Soldier s, float now)
        {
            if (s.DeployUntil <= 0) return -1f;
            float queda = Mathf.Max(0f, s.DeployUntil - now);
            return s.Deployed ? Mathf.Clamp01(queda / Simulation.PackTicks) : Mathf.Clamp01(1f - queda / Simulation.DeployTicks);
        }

        private void Puesto(Soldier s, float now)
        {
            if (!s.Primary.Mortar) SentarAlSuelo();
            float q = Montaje(s, now);
            if (q >= 0f) MontarPiezas(s, q);
            else if (s.Primary.Mortar) Proyectil();
        }

        /// <summary>
        /// El clip sienta al tirador a medio metro del suelo, sobre nada, y mirando a sus manos. Se baja la cadera hasta el
        /// suelo con los pies donde estaban, se inclina el tronco hasta que el ojo queda detrás del alza y se levanta la cara.
        /// </summary>
        private void SentarAlSuelo()
        {
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            Transform hips = GaleriaMuneco.Buscar(M.Modelo.transform, "Hips"), cuerpoT = M.Raiz.transform.parent;
            if (hips == null || M.Cabeza == null || M.Columna == null || piernaDer[2] == null || piernaIzq[2] == null) return;
            Brazos();
            Vector3 pieD = piernaDer[2].position, pieI = piernaIzq[2].position;
            Quaternion giroD = piernaDer[2].rotation, giroI = piernaIzq[2].rotation;
            Vector3 palmaD = brazoDer[2].TransformPoint(M.PalmaDer), palmaI = brazoIzq[2].TransformPoint(M.PalmaIzq);
            float suelo = cuerpoT.position.y;
            hips.position += Vector3.up * (suelo + 0.15f - hips.position.y);
            Vector3 lado = cuerpoT.right;
            // El ojo, a la altura de las miras: unos 62 cm del suelo.
            for (int i = 0; i < 24; i++)
            {
                float sobra = M.Cabeza.position.y - (suelo + 0.60f);
                if (Mathf.Abs(sobra) < 0.02f) break;
                M.Columna.rotation = Quaternion.AngleAxis(sobra > 0f ? 2.5f : -2.5f, lado) * M.Columna.rotation;
            }
            M.Cabeza.rotation = cuerpoT.rotation * Quaternion.Euler(6f, 0f, 0f) * cabezaRecta;
            Doblar(piernaDer, pieD, Vector3.up + lado * 0.6f, 1f);
            Doblar(piernaIzq, pieI, Vector3.up - lado * 0.6f, 1f);
            piernaDer[2].rotation = giroD;
            piernaIzq[2].rotation = giroI;
            Llevar(brazoDer, M.PalmaDer, palmaD, -cuerpoT.forward, 1f);
            Llevar(brazoIzq, M.PalmaIzq, palmaI, -cuerpoT.forward, 1f);
        }

        private void MontarPiezas(Soldier s, float q)
        {
            Transform cuerpoT = M.Raiz.transform.parent;
            // Mientras se descuelga el fardo no hay nada en el suelo.
            bool colgado = q < 0.1f;
            string[] pie = s.Primary.Mortar ? new[] { "Mortero_base" } : new[] { "Ametralladora_tripode" };
            string[] arma = s.Primary.Mortar ? new[] { "Mortero", "Mortero_bipode", "Mortero_proyectil" } : new[] { "Ametralladora" };
            string[] resto = s.Primary.Mortar ? new string[0] : new[] { "Ametralladora_cinta", "Ametralladora_municion" };
            float baja = Suave((q - 0.1f) / 0.28f), pone = Suave((q - 0.42f) / 0.30f);
            Vector3 dPie = (cuerpoT.up * 0.45f - cuerpoT.forward * 0.12f) * (1f - baja);
            // El arma espera a la derecha, en el suelo, y pasa por encima hasta su apoyo.
            Vector3 dArma = (cuerpoT.right * 0.48f - cuerpoT.up * (s.Primary.Mortar ? 0.02f : 0.36f)) * (1f - pone) + cuerpoT.up * (Mathf.Sin(pone * Mathf.PI) * 0.22f);
            foreach (string n in pie) Desplaza(n, dPie, colgado);
            foreach (string n in arma) Desplaza(n, dArma, colgado || n == "Mortero_proyectil");
            foreach (string n in resto) Desplaza(n, Vector3.zero, q < 0.74f);
            if (!M.HayPalmas || Lejos) return;
            Brazos();
            Vector3 d, i;
            float peso = 1f;
            Bounds b;
            if (colgado)
            {
                // Las manos a los hombros, a soltar las correas.
                d = brazoDer[0].position + cuerpoT.forward * 0.10f + cuerpoT.up * 0.05f;
                i = brazoIzq[0].position + cuerpoT.forward * 0.10f + cuerpoT.up * 0.05f;
                peso = Suave(q / 0.05f);
            }
            else if (q < 0.42f && Caja(pie[0], out b)) { d = Asa(b, cuerpoT, 1f); i = Asa(b, cuerpoT, -1f); }
            else if (q < 0.76f && Caja(arma[0], out b)) { d = Asa(b, cuerpoT, 1f); i = Asa(b, cuerpoT, -1f); peso = 1f - Suave((q - 0.70f) / 0.06f); }
            else return;
            Llevar(brazoDer, M.PalmaDer, d, -cuerpoT.forward, peso);
            Llevar(brazoIzq, M.PalmaIzq, i, -cuerpoT.forward, peso);
        }

        /// <summary>Punto de la caja de la pieza más cercano al soldado, a un lado u otro.</summary>
        private static Vector3 Asa(Bounds b, Transform cuerpoT, float lado)
        {
            float ancho = Mathf.Min(0.14f, Mathf.Abs(b.extents.x * cuerpoT.right.x) + Mathf.Abs(b.extents.z * cuerpoT.right.z));
            float fondo = Mathf.Abs(b.extents.x * cuerpoT.forward.x) + Mathf.Abs(b.extents.z * cuerpoT.forward.z);
            return b.center + cuerpoT.right * (lado * ancho) - cuerpoT.forward * Mathf.Max(0f, fondo - 0.12f) + cuerpoT.up * (b.extents.y * 0.4f);
        }

        private void Desplaza(string nodo, Vector3 cuanto, bool oculto)
        {
            Transform t;
            if (!M.Nodos.TryGetValue(nodo, out t)) return;
            if (oculto) t.localScale = Vector3.zero;
            else t.position += cuanto;
        }

        private bool Caja(string nodo, out Bounds b)
        {
            b = new Bounds();
            Transform t;
            if (!M.Nodos.TryGetValue(nodo, out t)) return false;
            bool hay = false;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (hay) b.Encapsulate(r.bounds);
                else b = r.bounds;
                hay = true;
            }
            return hay;
        }

        /// <summary>
        /// La granada de mortero va en las manos hasta la boca del tubo, con las aletas hacia abajo, y desde ahí cae
        /// dentro. En el clip iba suelta, a palmo y medio de la mano.
        /// </summary>
        private void Proyectil()
        {
            AnimationState st = M.Estado("Mortero_Cargar");
            Transform t;
            if (st == null || !M.HayPalmas || !M.Nodos.TryGetValue("Mortero_proyectil", out t)) return;
            float f = st.normalizedTime * 50f;
            if (f < 10f || f > 29f || t.localScale.x < 0.01f) { t.localScale = Vector3.zero; return; }
            Transform tubo, bola, cuerpoT = M.Raiz.transform.parent;
            if (!M.Nodos.TryGetValue("Mortero", out tubo) || !M.Nodos.TryGetValue("Mortero_base", out bola)) return;
            Bounds b, pie;
            if (!Caja("Mortero", out b) || !Caja("Mortero_base", out pie)) return;
            // Tubo inclinado hacia delante: la boca es la esquina alta y adelantada de su caja.
            float fondo = Mathf.Abs(b.extents.x * cuerpoT.forward.x) + Mathf.Abs(b.extents.z * cuerpoT.forward.z);
            Vector3 boca = b.center + cuerpoT.forward * (fondo - 0.03f) + Vector3.up * (b.extents.y - 0.03f);
            Vector3 eje = (boca - (b.center - cuerpoT.forward * (fondo - 0.03f) - Vector3.up * (b.extents.y - 0.03f))).normalized;
            Brazos();
            Vector3 encima = boca + eje * 0.16f;
            Vector3 suya = brazoDer[2].TransformPoint(M.PalmaDer);
            // La derecha la recoge del suelo y la lleva a la boca; la izquierda ayuda al final.
            float sube = Suave((f - 13f) / 7f);
            Vector3 donde = Vector3.Lerp(suya, encima, sube);
            if (f < 25f)
            {
                Llevar(brazoDer, M.PalmaDer, donde + cuerpoT.right * (0.035f * sube), -cuerpoT.forward, sube);
                Llevar(brazoIzq, M.PalmaIzq, donde - cuerpoT.right * 0.035f, -cuerpoT.forward, Suave((f - 17f) / 4f));
                donde = brazoDer[2].TransformPoint(M.PalmaDer) - cuerpoT.right * (0.035f * sube);
            }
            else donde = encima - eje * ((f - 25f) / 4f * 0.42f);
            Vector3 punta = Vector3.Lerp(cuerpoT.forward, eje, sube).normalized;
            t.rotation = Quaternion.FromToRotation(t.TransformDirection(PuntaProyectil(t)), punta) * t.rotation;
            Bounds g;
            if (Caja("Mortero_proyectil", out g)) t.position += donde - g.center;
        }

        private static Vector3 puntaProyectil;

        /// <summary>Lado largo de la malla de la granada. El origen está del lado de las aletas o en el centro.</summary>
        private static Vector3 PuntaProyectil(Transform nodo)
        {
            if (puntaProyectil != Vector3.zero) return puntaProyectil;
            foreach (MeshFilter f in nodo.GetComponentsInChildren<MeshFilter>(true))
            {
                Vector3 s = f.sharedMesh.bounds.size;
                int largo = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
                Vector3 e = Vector3.zero;
                e[largo] = 1f;
                puntaProyectil = nodo.InverseTransformDirection(f.transform.TransformDirection(e)).normalized;
                break;
            }
            return puntaProyectil == Vector3.zero ? Vector3.up : puntaProyectil;
        }

        /// <summary>El arma pesada de un caído: montada, se queda en pie donde estaba; si no, tirada a su lado.</summary>
        private static void PesadaEnElSuelo(Transform raiz, Soldier s, bool montada)
        {
            if (!montada)
            {
                // La llevaba a cuestas: el fardo queda tendido junto al cuerpo.
                Transform f = Fardo(raiz, s.Primary.Mortar).transform;
                f.localRotation = Quaternion.LookRotation(Vector3.up, Quaternion.Euler(0f, 18f, 0f) * Vector3.forward);
                f.localPosition = new Vector3(0.62f, 0f, 0f);
                return;
            }
            GaleriaCatalogo.Arma arma = ArmaLarga(s);
            GameObject g = arma == null ? null : GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Armas/" + arma.Clave), raiz);
            if (g == null) return;
            g.transform.localPosition = new Vector3(0f, 0f, s.Primary.Mortar ? 0.22f : 0.84f);
            g.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }

        // ---- montado: qué hacer con el arma y las manos ------------------------------------

        /// <summary>Fusil derecho entre las rodillas, culata en el suelo y las dos manos en el guardamanos.</summary>
        private void ArmaDerecha()
        {
            if (armaMalla == null || !armaMalla.activeInHierarchy) return;
            Transform cuerpoT = M.Raiz.transform.parent, m = armaMalla.transform;
            Vector3 canon = (cuerpoT.up - cuerpoT.forward * 0.10f).normalized;
            // En la malla el cañón va hacia -y y el dorso hacia +z.
            m.rotation = Quaternion.LookRotation(cuerpoT.forward, -canon);
            m.position = cuerpoT.position + cuerpoT.forward * 0.34f + canon * (0.02f - culata);
            Brazos();
            if (!M.HayPalmas) return;
            float boca = armaPuesta != null && armaPuesta.Puntos != null && armaPuesta.Puntos.Boca.HasValue ? armaPuesta.Puntos.Boca.Value.z : 0.5f;
            float alta = Mathf.Min(0.80f + culata, boca - 0.08f), baja = Mathf.Min(0.66f + culata, alta - 0.11f);
            for (int i = 0; i < 2; i++)
            {
                Transform[] b = i == 0 ? brazoDer : brazoIzq;
                Vector3 palma = i == 0 ? M.PalmaDer : M.PalmaIzq;
                float lado = i == 0 ? 1f : -1f;
                Vector3 donde = GaleriaMuneco.DelArma(m, new Vector3(0f, -0.02f, i == 0 ? alta : baja)) + cuerpoT.right * (lado * 0.02f);
                Doblar(b, donde - cuerpoT.forward * 0.07f, cuerpoT.right * (lado * 0.6f) - cuerpoT.up, 1f);
                Cerrar(b[2], palma, ManoCerrada, 1f);
                Llevar(b, palma, donde, -cuerpoT.up, 1f);
            }
        }

        /// <summary>Sin arma en las manos: sobre los muslos o, detrás en la moto, a la cintura del conductor.</summary>
        private void ManosLibres(bool cintura)
        {
            Transform cuerpoT = M.Raiz.transform.parent;
            Brazos();
            for (int i = 0; i < 2; i++)
            {
                Transform[] b = i == 0 ? brazoDer : brazoIzq, p = i == 0 ? piernaDer : piernaIzq;
                float lado = i == 0 ? 1f : -1f;
                if (b[0] == null || b[1] == null || b[2] == null) continue;
                Vector3 donde = cintura
                    ? (piernaDer[0].position + piernaIzq[0].position) * 0.5f + cuerpoT.forward * 0.42f + cuerpoT.up * 0.16f + cuerpoT.right * (lado * 0.17f)
                    : Vector3.Lerp(p[0].position, p[1].position, 0.72f) + cuerpoT.up * 0.09f;
                b[2].localScale = Vector3.one;
                Doblar(b, donde, cuerpoT.right * (lado * 0.6f) - cuerpoT.up * 0.6f, 1f);
                Vector3 dedos = b[2].TransformPoint(i == 0 ? M.PalmaDer : M.PalmaIzq) - b[2].position;
                if (dedos.sqrMagnitude < 0.00001f) continue;
                Vector3 hacia = (cuerpoT.forward - cuerpoT.up * 0.2f - cuerpoT.right * (lado * 0.2f)).normalized;
                b[2].rotation = Quaternion.AngleAxis(170f, hacia) * Quaternion.FromToRotation(dedos, hacia) * b[2].rotation;
            }
        }
    }
}
