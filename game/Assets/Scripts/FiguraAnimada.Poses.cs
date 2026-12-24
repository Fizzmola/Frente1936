using System.Collections.Generic;
using UnityEngine;

using Frente.Core;

namespace Frente.Game
{
    /// <summary>
    /// Posturas que no traen clip propio y se calculan sobre los huesos después de la animación: brazos en alto al
    /// rendirse, sentado en un vehículo (con las manos al volante el conductor) y el cuerpo ladeado al cruzar una puerta.
    /// </summary>
    public sealed partial class FiguraAnimada
    {
        /// <summary>Lo pone la vista antes de Actualizar: 0 en campo abierto, 1 en el hueco de una puerta.</summary>
        public float Puerta;
        /// <summary>Lo pone la vista: va por el aire (salto o franqueo).</summary>
        public bool EnElAire;
        /// <summary>Lo pone la vista: altura de la cadera sobre el punto del asiento.</summary>
        public float AlturaAsiento = 0.49f;
        /// <summary>Manos y pies (derecha, izquierda) sobre el manillar y los pedales; null en el camión. Un cero, sin apoyo.</summary>
        public Vector3[] Apoyos;
        /// <summary>De dónde vino el último impacto, en grados respecto al frente (positivo, a su derecha).</summary>
        public float LadoDelGolpe;

        /// <summary>Lo pone la vista: va en moto o en bicicleta, sin sitio para el fusil entre las rodillas.</summary>
        public bool EnDosRuedas;
        /// <summary>Lo pone la vista: tan lejos que sobran los ajustes finos de las manos.</summary>
        public bool Lejos;

        private float alto;          // 0..1: brazos en alto
        private float ladeo;         // Puerta suavizada
        private bool enElAire;
        private string gesto;        // gesto de mando pendiente
        private Transform[] piernaDer, piernaIzq;

        private Renderer[] cuerpo;
        private int detalle = -1;

        /// <summary>De lejos el soldado no proyecta sombra propia: son decenas de dibujos por cada cascada para unos píxeles.</summary>
        public void Detalle(float metros, bool tapado)
        {
            bool otra = armaMalla != armaVista;
            armaVista = armaMalla;
            Mallas(metros, otra);
            // Con margen, para no cambiar cada fotograma al borde del límite.
            float limite = Prefs.SombraSoldados;
            int nivel = metros < (detalle == 1 ? limite * 0.92f : limite) ? 0 : 1;
            if (nivel == detalle && tapado == escondido && !otra) return;
            detalle = nivel;
            escondido = tapado;
            if (cuerpo == null) cuerpo = M.Modelo.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in cuerpo)
                if (r != null) Pon(r, nivel == 0 && !Menudo(r.name), tapado);
            if (armaMalla == null) return;
            foreach (Renderer r in armaMalla.GetComponentsInChildren<Renderer>(true)) Pon(r, nivel == 0, tapado);
        }

        /// <summary>Detrás de una casa solo queda su sombra.</summary>
        private static void Pon(Renderer r, bool sombra, bool tapado)
        {
            r.forceRenderingOff = tapado && !sombra;
            r.shadowCastingMode = !sombra ? UnityEngine.Rendering.ShadowCastingMode.Off : tapado ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private GameObject armaVista;
        private bool escondido;

        private SkinnedMeshRenderer[] partes;
        private Mesh[] buenas, lejanas;
        private bool sencillo;

        /// <summary>Donde ya no se distinguen las caras ni las costuras, el soldado lleva la malla sencilla. La mira lo acerca.</summary>
        private void Mallas(float metros, bool otra)
        {
            float limite = Prefs.DetalleSoldados;
            bool quiere = metros > (sencillo ? limite * 0.92f : limite);
            if (quiere == sencillo && !otra) return;
            if (armaMalla != null)
                foreach (MeshFilter f in armaMalla.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh = GaleriaMuneco.Cambia(f.sharedMesh, quiere);
            if (quiere == sencillo) return;
            sencillo = quiere;
            if (partes == null)
            {
                partes = M.Modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                buenas = new Mesh[partes.Length];
                lejanas = new Mesh[partes.Length];
                for (int i = 0; i < partes.Length; i++)
                {
                    buenas[i] = partes[i].sharedMesh;
                    if (buenas[i] == null || !M.Lejanas.TryGetValue(buenas[i].name, out lejanas[i])) lejanas[i] = buenas[i];
                }
            }
            for (int i = 0; i < partes.Length; i++)
                if (partes[i] != null) { partes[i].sharedMesh = quiere ? lejanas[i] : buenas[i]; GaleriaMuneco.CajaDelCuerpo(partes[i]); }
        }

        /// <summary>Equipo pegado al cuerpo: su sombra cae dentro de la del soldado.</summary>
        private static bool Menudo(string n)
        {
            foreach (string s in new[] { "Tirante", "Cinturon", "Cartuchera", "Cuchillo", "Cantimplora", "Correa", "Bandolera", "Brazalete", "Panuelo" })
                if (n.Contains(s)) return true;
            return false;
        }

        /// <summary>Gesto de mando con el brazo, cuando no tenga el arma ocupada.</summary>
        public void Gesto(string clip) { gesto = clip; }

        /// <summary>Acción de cuerpo entero de una vez (dejar la caja de munición), si está de pie y quieto.</summary>
        public void Accion(string clip, float ritmo)
        {
            if (unico == null && !tumbado) Unico(clip, ritmo);
        }

        private string ClipDeImpacto()
        {
            float a = Mathf.Abs(LadoDelGolpe);
            string clip = a < 50f ? "Impacto_Frente" : a > 130f ? "Impacto_Espalda" : LadoDelGolpe > 0f ? "Impacto_Der" : "Impacto_Izq";
            return M.Tiene(clip) ? clip : "Impacto_Frente";
        }

        /// <summary>Entregándose o ya prisionero: arrodillado o andando despacio, sin arma y con los brazos en alto.</summary>
        public void Rendido(bool rodillas, float velocidad)
        {
            alto = Mathf.MoveTowards(alto, 1f, Time.deltaTime * 2.2f);
            unico = null;
            unicoLuego = null;
            despues = null;
            torsoHasta = 0f;
            Torso(null, 0.25f);
            string want = velocidad > 0.2f ? "Paso_Fusil" : rodillas ? "Agachado_Reposo" : "Reposo_Fusil";
            if (want != piernas) Piernas(want, 0.45f);
            AnimationState st = piernas == null ? null : M.Estado(piernas);
            if (st != null)
            {
                float natural = VelocidadNatural(piernas);
                st.speed = natural > 0f ? Mathf.Clamp(velocidad / natural, 0.4f, 1.4f) : 1f;
            }
            Asentar(0f);
            M.Ocultar();
            SinArma();
            BrazosEnAlto(Suave(alto));
        }

        /// <summary>Con el arma en el suelo no se ve ninguna de sus piezas.</summary>
        private void SinArma()
        {
            if (armaMalla != null && armaMalla.activeSelf) armaMalla.SetActive(false);
            foreach (KeyValuePair<string, Transform> n in M.Nodos) if (NodoDeArma(n.Key)) n.Value.localScale = Vector3.zero;
        }

        private static float Suave(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        private void Brazos()
        {
            if (brazoDer != null) return;
            brazoDer = Brazo("Right");
            brazoIzq = Brazo("Left");
        }

        /// <summary>Manos por encima de la cabeza, abiertas y a la vista, con los codos hacia fuera.</summary>
        private void BrazosEnAlto(float peso)
        {
            if (peso <= 0.001f || !M.Muestreado) return;
            Brazos();
            Transform cuerpo = M.Raiz.transform.parent;
            Subir(brazoDer, M.PalmaDer, cuerpo, 1f, peso);
            Subir(brazoIzq, M.PalmaIzq, cuerpo, -1f, peso);
        }

        private static void Subir(Transform[] brazo, Vector3 palma, Transform cuerpo, float lado, float peso)
        {
            if (brazo[0] == null || brazo[1] == null || brazo[2] == null) return;
            float largo = (brazo[1].position - brazo[0].position).magnitude + (brazo[2].position - brazo[1].position).magnitude;
            // Un temblor leve: nadie sostiene los brazos quietos del todo.
            float pulso = Mathf.Sin(Time.time * 2.3f + lado) * 0.012f;
            Vector3 mano = brazo[0].position + (cuerpo.right * (lado * 0.34f) + cuerpo.up * (0.80f + pulso) + cuerpo.forward * 0.10f) * largo;
            Doblar(brazo, mano, cuerpo.right * lado - cuerpo.forward * 0.25f, peso);
            brazo[2].localScale = Vector3.one;
            Vector3 dedos = brazo[2].TransformPoint(palma) - brazo[2].position;
            if (dedos.sqrMagnitude > 0.00001f)
                brazo[2].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(dedos, cuerpo.up + cuerpo.right * (lado * 0.15f)), peso) * brazo[2].rotation;
        }

        /// <summary>Lleva la punta de un miembro de dos tramos a un punto, doblando la articulación hacia un lado.</summary>
        private static void Doblar(Transform[] miembro, Vector3 hasta, Vector3 hacia, float peso)
        {
            Vector3 raiz = miembro[0].position, medio = miembro[1].position, punta = miembro[2].position;
            float arriba = (medio - raiz).magnitude, abajo = (punta - medio).magnitude;
            float tope = (arriba + abajo) * 0.995f;
            if ((hasta - raiz).magnitude > tope) hasta = raiz + (hasta - raiz).normalized * tope;
            Vector3 dobla = Gunsmith.Elbow(raiz, hasta, arriba, abajo, hacia);
            miembro[0].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(medio - raiz, dobla - raiz), peso) * miembro[0].rotation;
            Vector3 ahora = miembro[2].position - miembro[1].position;
            // Con peso entero la articulación ya está en su sitio; a medias, se gira lo mismo que faltaría.
            miembro[1].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ahora, hasta - dobla), peso) * miembro[1].rotation;
        }

        /// <summary>Sentado: cadera a la altura del asiento, muslos al frente, piernas colgando y, al volante, las manos delante.</summary>
        private void Sentado(Soldier s, bool pesada)
        {
            bool conduce = s.Seat == 0;
            if (!M.Muestreado) return;
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            if (piernaDer[0] == null || piernaIzq[0] == null || piernaDer[2] == null || piernaIzq[2] == null) return;
            Transform cuerpo = M.Raiz.transform.parent;
            float cadera = cuerpo.InverseTransformPoint((piernaDer[0].position + piernaIzq[0].position) * 0.5f).y;
            Asentar(M.Raiz.transform.localPosition.y + AlturaAsiento - cadera);
            Sentar(piernaDer, cuerpo, 1f);
            Sentar(piernaIzq, cuerpo, -1f);
            if (Apoyos != null)
                for (int i = 0; i < 2; i++)
                {
                    Transform[] p = i == 0 ? piernaDer : piernaIzq;
                    if (Apoyos[2 + i] == Vector3.zero) continue;
                    Quaternion pie = p[2].rotation;
                    Doblar(p, Apoyos[2 + i], cuerpo.forward + cuerpo.right * (i == 0 ? 0.22f : -0.22f) + cuerpo.up * 0.3f, 1f);
                    p[2].rotation = pie;
                }
            if (!conduce)
            {
                // El fusil cruzado se metía en el de delante y, en la primera fila, en la cabina.
                if (EnDosRuedas || pesada || s.Slot == 1) { SinArma(); ManosLibres(EnDosRuedas); }
                else ArmaDerecha();
                return;
            }
            Brazos();
            SinArma();
            if (Apoyos != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    Transform[] b = i == 0 ? brazoDer : brazoIzq;
                    float lado = i == 0 ? 1f : -1f;
                    if (b[0] == null || b[1] == null || b[2] == null) continue;
                    Vector3 agarre = Apoyos[i];
                    Doblar(b, agarre - (agarre - b[0].position).normalized * 0.07f, cuerpo.right * (lado * 0.6f) - cuerpo.up, 1f);
                    Vector3 dedos = b[2].TransformPoint(i == 0 ? M.PalmaDer : M.PalmaIzq) - b[2].position;
                    if (dedos.sqrMagnitude > 0.00001f)
                    {
                        // La palma viene hacia arriba, como sujetando el fusil: se vuelve para caer sobre el puño.
                        Vector3 hacia = (cuerpo.forward - cuerpo.up * 0.35f).normalized;
                        b[2].rotation = Quaternion.AngleAxis(170f, hacia) * Quaternion.FromToRotation(dedos, hacia) * b[2].rotation;
                    }
                    b[2].localScale = Vector3.one;
                    if (!M.HayPalmas) continue;
                    Cerrar(b[2], i == 0 ? M.PalmaDer : M.PalmaIzq, ManoCerrada, 1f);
                    Llevar(b, i == 0 ? M.PalmaDer : M.PalmaIzq, agarre, cuerpo.right * (lado * 0.6f) - cuerpo.up, 1f);
                }
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                Transform[] b = i == 0 ? brazoDer : brazoIzq;
                float lado = i == 0 ? 1f : -1f;
                if (b[0] == null || b[1] == null || b[2] == null) continue;
                Doblar(b, b[0].position + cuerpo.forward * 0.40f - cuerpo.up * 0.20f - cuerpo.right * (lado * 0.03f), cuerpo.right * (lado * 0.5f) - cuerpo.up, 1f);
            }
        }

        private static void Sentar(Transform[] pierna, Transform cuerpo, float lado)
        {
            float muslo = (pierna[1].position - pierna[0].position).magnitude, cana = (pierna[2].position - pierna[1].position).magnitude;
            Quaternion pie = pierna[2].rotation;
            Vector3 al = (cuerpo.forward + cuerpo.right * (lado * 0.12f) - cuerpo.up * 0.05f).normalized;
            Vector3 rodilla = pierna[0].position + al * muslo;
            pierna[0].rotation = Quaternion.FromToRotation(pierna[1].position - pierna[0].position, rodilla - pierna[0].position) * pierna[0].rotation;
            pierna[1].rotation = Quaternion.FromToRotation(pierna[2].position - pierna[1].position, (cuerpo.forward * 0.18f - cuerpo.up) * cana) * pierna[1].rotation;
            pierna[2].rotation = pie;
        }

        private Transform[] Pierna(string lado)
        {
            Transform m = M.Modelo.transform;
            return new[] { GaleriaMuneco.Buscar(m, lado + "UpperLeg"), GaleriaMuneco.Buscar(m, lado + "LowerLeg"), GaleriaMuneco.Buscar(m, lado + "Foot") };
        }

        /// <summary>De 1 (de frente) a -1 (de espaldas): hacia dónde se mueve respecto a donde mira.</summary>
        private static float Avance(Soldier s)
        {
            double mx = s.Intent.MoveX, my = s.Intent.MoveY, m = System.Math.Sqrt(mx * mx + my * my), l = System.Math.Sqrt(s.LookX * s.LookX + s.LookY * s.LookY);
            return m < 0.01 || l < 0.01 ? 1f : (float)((mx * s.LookX + my * s.LookY) / (m * l));
        }

        private float giroPiernas;

        private Transform cadera;

        /// <summary>
        /// En diagonal o agachado, la cadera y las piernas se giran hacia la marcha y el torso sigue apuntando: los clips
        /// solo van de frente, de lado y hacia atrás, y entre medias los pies patinaban a más de dos metros por segundo.
        /// </summary>
        private void PiernasDeLado(Soldier s, bool anda)
        {
            float quiere = 0f;
            if (anda)
            {
                double mx = s.Intent.MoveX, my = s.Intent.MoveY;
                float frente = (float)(mx * s.LookX + my * s.LookY), derecha = (float)(my * s.LookX - mx * s.LookY);
                // Hacia dónde anda el clip por sí solo; agachado hacia atrás, el paso va al revés.
                float propio = 0f;
                if (s.Crouched) { if (Avance(s) < -0.35f) propio = 180f; }
                else if (piernas == "Paso_Atras_Fusil" || piernas == "Trote_Atras") propio = 180f;
                else if (piernas == "Paso_Lateral_Der" || piernas == "Trote_Lateral_Der") propio = 90f;
                else if (piernas == "Paso_Lateral_Izq" || piernas == "Trote_Lateral_Izq") propio = -90f;
                if (Mathf.Abs(frente) + Mathf.Abs(derecha) > 0.01f) quiere = Mathf.Clamp(Mathf.DeltaAngle(propio, Mathf.Atan2(derecha, frente) * Mathf.Rad2Deg), -88f, 88f);
            }
            giroPiernas = Mathf.MoveTowards(giroPiernas, quiere, Time.deltaTime * 320f);
            if (Mathf.Abs(giroPiernas) < 0.5f || !M.Muestreado) return;
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            // La cadera acompaña hasta donde da la cintura y el resto lo ponen los muslos.
            if (cadera == null) cadera = GaleriaMuneco.Buscar(M.Modelo.transform, "Hips");
            float deCadera = Mathf.Clamp(giroPiernas, -40f, 40f);
            if (cadera != null && M.Columna != null)
            {
                Quaternion tronco = M.Columna.rotation;
                cadera.rotation = Quaternion.AngleAxis(deCadera, Vector3.up) * cadera.rotation;
                M.Columna.rotation = tronco;
            }
            else deCadera = 0f;
            Quaternion giro = Quaternion.AngleAxis(giroPiernas - deCadera, Vector3.up);
            if (piernaDer[0] != null) piernaDer[0].rotation = giro * piernaDer[0].rotation;
            if (piernaIzq[0] != null) piernaIzq[0].rotation = giro * piernaIzq[0].rotation;
        }

        /// <summary>Tumbado y moviéndose más de lado que de frente.</summary>
        private static bool DeCostado(Soldier s) { return Mathf.Abs(Avance(s)) < 0.6f; }

        private float reptado;

        /// <summary>
        /// Reptar de costado: el cuerpo se balancea y cada pierna se abre, se apoya y deja pasar el cuerpo, por turnos.
        /// Mientras apoya, el pie se queda clavado en el suelo.
        /// </summary>
        private void ReptarDeCostado(Soldier s, float velocidad)
        {
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            if (piernaDer[2] == null || piernaIzq[2] == null) return;
            const float zancada = 0.34f;
            // Media vuelta de cada pie apoyada: en ese tiempo el cuerpo avanza una zancada.
            reptado = Mathf.Repeat(reptado + velocidad * Time.deltaTime / (zancada * 2f), 1f);
            Transform cuerpo = M.Raiz.transform.parent;
            float haciaDer = (float)(s.Intent.MoveY * s.LookX - s.Intent.MoveX * s.LookY) >= 0f ? 1f : -1f;
            Vector3 lado = cuerpo.right * haciaDer;
            for (int i = 0; i < 2; i++)
            {
                Transform[] p = i == 0 ? piernaDer : piernaIzq;
                float f = Mathf.Repeat(reptado + i * 0.5f, 1f);
                float x = f < 0.5f ? 0.5f - f * 2f : Suave((f - 0.5f) * 2f) - 0.5f, sube = f < 0.5f ? 0f : Mathf.Sin((f - 0.5f) * 2f * Mathf.PI) * 0.05f;
                Quaternion pie = p[2].rotation;
                Doblar(p, p[2].position + lado * (x * zancada) + cuerpo.forward * (0.05f + sube) + Vector3.up * sube, (i == 0 ? cuerpo.right : -cuerpo.right) + Vector3.down * 0.15f, 1f);
                p[2].rotation = pie;
            }
        }

        private Transform[] apoyosDelSuelo;

        /// <summary>
        /// Al fundir de pie a arrodillado las piernas se doblan antes de que baje la cadera y se metían doce centímetros
        /// bajo tierra. Se sube el cuerpo lo que falte.
        /// </summary>
        private void NoHundirse()
        {
            if (apoyosDelSuelo == null)
            {
                Transform m = M.Modelo.transform;
                apoyosDelSuelo = new[] { GaleriaMuneco.Buscar(m, "RightFoot"), GaleriaMuneco.Buscar(m, "LeftFoot"), GaleriaMuneco.Buscar(m, "RightLowerLeg"), GaleriaMuneco.Buscar(m, "LeftLowerLeg"), GaleriaMuneco.Buscar(m, "RightToes"), GaleriaMuneco.Buscar(m, "LeftToes") };
            }
            Transform cuerpo = M.Raiz.transform.parent;
            float falta = 0f;
            for (int i = 0; i < 6; i++)
            {
                if (apoyosDelSuelo[i] == null) continue;
                float y = cuerpo.InverseTransformPoint(apoyosDelSuelo[i].position).y - M.Raiz.transform.localPosition.y;
                falta = Mathf.Max(falta, (i < 2 ? 0.055f : i < 4 ? 0.05f : 0.02f) - y);
            }
            if (falta > 0f) Asentar(Mathf.Min(falta, 0.25f));
        }

        /// <summary>El arco del franqueo ya lo pone el núcleo: del clip se quita lo que sube la cadera por su cuenta.</summary>
        private void BajarFranqueo()
        {
            if (cadera == null) cadera = GaleriaMuneco.Buscar(M.Modelo.transform, "Hips");
            if (cadera == null) return;
            float y = M.Raiz.transform.parent.InverseTransformPoint(cadera.position).y - M.Raiz.transform.localPosition.y;
            Asentar(-Mathf.Max(0f, y - 0.95f));
        }

        /// <summary>
        /// Tumbado, el arma de bípode quedaba con las patas a un palmo del suelo. Se bajan los hombros y el arma con ellos,
        /// y lo que falte se inclina el cañón desde la culata.
        /// </summary>
        private void PegarAlSuelo(GaleriaCatalogo.Arma a)
        {
            if (a == null || a.Familia != "apoyo" || a.Clave == "lanzallamas" || armaMalla == null || !armaMalla.activeInHierarchy || M.Columna == null || !M.HayPalmas) return;
            Transform malla = armaMalla.transform, cuerpo = M.Raiz.transform.parent;
            float patas = float.MaxValue;
            foreach (MeshFilter f in malla.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (GaleriaMuneco.EnElArma(malla, p).z > 0.1f) patas = Mathf.Min(patas, cuerpo.InverseTransformPoint(p).y);
                }
            }
            if (patas > 1f || patas < 0.015f) return;
            Brazos();
            Vector3 d = GaleriaMuneco.EnElArma(malla, brazoDer[2].TransformPoint(M.PalmaDer)), z = GaleriaMuneco.EnElArma(malla, brazoIzq[2].TransformPoint(M.PalmaIzq));
            Quaternion cara = M.Cabeza != null ? M.Cabeza.rotation : Quaternion.identity;
            // Hombros: hasta diez centímetros.
            float baja = Mathf.Min(0.10f, patas);
            float brazo = Mathf.Max(0.2f, Vector3.Dot(brazoDer[0].position - M.Columna.position, cuerpo.forward));
            M.Columna.rotation = Quaternion.AngleAxis(Mathf.Asin(Mathf.Clamp01(baja / brazo)) * Mathf.Rad2Deg, cuerpo.right) * M.Columna.rotation;
            malla.position -= Vector3.up * baja;
            float falta = patas - baja;
            if (falta > 0.005f)
            {
                Vector3 hombro = GaleriaMuneco.DelArma(malla, new Vector3(0f, 0f, culata));
                float largo = Mathf.Max(0.4f, 0.55f - culata);
                Quaternion q = Quaternion.AngleAxis(Mathf.Asin(Mathf.Clamp(falta / largo, 0f, 0.2f)) * Mathf.Rad2Deg, cuerpo.right);
                malla.position = hombro + q * (malla.position - hombro);
                malla.rotation = q * malla.rotation;
            }
            if (M.Cabeza != null) M.Cabeza.rotation = cara;
            Llevar(brazoDer, M.PalmaDer, GaleriaMuneco.DelArma(malla, d), -cuerpo.forward, 1f);
            Llevar(brazoIzq, M.PalmaIzq, GaleriaMuneco.DelArma(malla, z), -cuerpo.forward, 1f);
        }

        private float tumbadoRecarga = -1f;

        /// <summary>
        /// Cuerpo a tierra no hay clips de recargar, cambiar de arma, vendarse ni lanzar: los hacen los brazos, con el
        /// arma apoyada en el suelo.
        /// </summary>
        private void ManosTumbado(Soldier s, float now, float lanzo)
        {
            if (s.ReloadUntil <= 0) tumbadoRecarga = -1f;
            else if (tumbadoRecarga < 0f) tumbadoRecarga = now;
            if (!M.Muestreado || M.Columna == null) return;
            Brazos();
            if (brazoDer[2] == null || brazoIzq[2] == null) return;
            Transform cuerpo = M.Raiz.transform.parent;
            Vector3 adelante = cuerpo.forward, derecha = cuerpo.right;
            float lanza = (Time.time - lanzo) / 0.6f;
            if (lanza >= 0f && lanza < 1f)
            {
                // Media vuelta de hombro: el brazo va atrás y arriba, y suelta a la mitad del gesto.
                Vector3 atras = brazoDer[0].position - adelante * 0.28f + derecha * 0.22f + Vector3.up * 0.30f;
                Vector3 fin = brazoDer[0].position + adelante * 0.42f + derecha * 0.05f + Vector3.up * 0.22f;
                Vector3 donde = lanza < 0.32f ? atras : Vector3.Lerp(atras, fin, Suave((lanza - 0.32f) / 0.2f));
                Alcanzar(brazoDer, donde, derecha + Vector3.up * 0.4f, Suave(lanza / 0.2f) * (1f - Suave((lanza - 0.75f) / 0.25f)));
                return;
            }
            // El cargador y la válvula van aparte (MoverPiezas).
            if (tumbadoRecarga >= 0f && (cargador != null || DeValvula) && s.Slot == 0) return;
            if (tumbadoRecarga >= 0f)
            {
                float total = Mathf.Max(1f, s.ReloadUntil - tumbadoRecarga);
                float q = Mathf.Clamp01((now - tumbadoRecarga) / total);
                // La izquierda va y viene entre la cartuchera y el arma; la derecha acaba en el cerrojo.
                int viajes = Mathf.Clamp(Mathf.RoundToInt(total / Simulation.TicksPerSecond / 1.1f), 1, 4);
                float tramo = Mathf.Repeat(q * viajes, 1f);
                Vector3 bolsa = M.Columna.position - derecha * 0.20f + adelante * 0.04f - Vector3.up * 0.02f;
                Vector3 arma = armaMalla != null && armaMalla.activeInHierarchy
                    ? GaleriaMuneco.DelArma(armaMalla.transform.parent, new Vector3(-0.03f, -0.02f, 0.06f)) : brazoDer[2].position + adelante * 0.12f;
                Vector3 mano = tramo < 0.45f ? Vector3.Lerp(arma, bolsa, Suave(tramo / 0.35f)) : Vector3.Lerp(bolsa, arma, Suave((tramo - 0.45f) / 0.35f));
                Alcanzar(brazoIzq, mano, -derecha - Vector3.up * 0.3f, Suave(q / 0.06f) * (1f - Suave((q - 0.92f) / 0.08f)));
                float cierra = Suave((q - 0.8f) / 0.07f) * (1f - Suave((q - 0.93f) / 0.07f));
                if (cierra > 0f && armaMalla != null && armaMalla.activeInHierarchy)
                    Alcanzar(brazoDer, GaleriaMuneco.DelArma(armaMalla.transform.parent, new Vector3(0.05f, 0.03f, -0.04f)), derecha, cierra);
                return;
            }
            if (s.BandageProgress > 0 && s.BandageTarget >= 0)
            {
                // Las dos manos trabajan juntas delante del pecho.
                float vuelta = Time.time * 7f;
                Vector3 centro = M.Columna.position + adelante * 0.34f + Vector3.up * 0.04f;
                Alcanzar(brazoDer, centro + derecha * (0.05f + Mathf.Cos(vuelta) * 0.05f) + Vector3.up * (Mathf.Sin(vuelta) * 0.05f), derecha, 1f);
                Alcanzar(brazoIzq, centro - derecha * 0.05f, -derecha, 1f);
                return;
            }
            float saca = (now - s.SwitchTick) / Simulation.DrawTicks;
            if (s.SwitchTick > 0 && saca >= 0f && saca < 1f)
            {
                // Deja un arma al costado y vuelve con la otra: baja la mano, y el arma con ella.
                float baja = Mathf.Sin(saca * Mathf.PI);
                Alcanzar(brazoDer, M.Columna.position + derecha * 0.24f - adelante * 0.12f, derecha, Suave(baja));
                if (armaMalla != null) armaMalla.transform.position += (derecha * 0.16f - adelante * 0.22f) * baja;
            }
        }

        private static void Alcanzar(Transform[] brazo, Vector3 donde, Vector3 codo, float peso)
        {
            if (peso <= 0.001f || brazo[0] == null || brazo[1] == null || brazo[2] == null) return;
            brazo[2].localScale = Vector3.one;
            Doblar(brazo, donde, codo, peso);
        }

        private void Asentar(float y)
        {
            Transform r = M.Raiz.transform;
            if (Mathf.Abs(r.localPosition.y - y) > 0.0005f) r.localPosition = new Vector3(0f, y, 0f);
        }

        /// <summary>
        /// En el hueco de una puerta entra de medio lado, algo encogido y sin encarar el arma, en vez de cruzar con
        /// los codos y el fusil abiertos por dentro de las jambas.
        /// </summary>
        private void Ladear()
        {
            ladeo = Mathf.MoveTowards(ladeo, Puerta, Time.deltaTime * 4f);
            float w = Suave(ladeo);
            M.Raiz.transform.localRotation = Quaternion.Euler(w * 4f, Giro + w * 20f, 0f);
        }

        /// <summary>El arma del soldado, tumbada en el suelo donde la suelta.</summary>
        public static GameObject ArmaEnElSuelo(Transform padre, Soldier s, Vector3 punto, float rumbo)
        {
            GaleriaCatalogo.Arma arma = MallaEnMano(s);
            if (arma == null) return null;
            GameObject g = GaleriaMuneco.Colgar(Resources.Load<GameObject>("Galeria/Armas/" + arma.Clave), padre);
            if (g == null) return null;
            // En los ejes del modelo el cañón va hacia -y y el dorso hacia +z: de costado, los dos quedan a ras de suelo.
            Vector3 canon = Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward;
            Vector3 dorso = Quaternion.Euler(0f, rumbo + 90f, 0f) * Vector3.forward;
            g.transform.rotation = Quaternion.LookRotation(dorso, -canon);
            g.transform.position = punto + Vector3.up * 0.04f;
            return g;
        }
    }
}
