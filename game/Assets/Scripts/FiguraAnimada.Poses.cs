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
        /// <summary>Altura del suelo en un punto, para apoyar los pies en cuestas y escalones; null: suelo llano.</summary>
        public System.Func<Vector3, float> Suelo;
        private float hundido;
        private readonly float[] apoyo = new float[2];
        /// <summary>Lo que se asoma, de -1 a 1.</summary>
        public float Asomado;
        /// <summary>Lo pone la vista: va por el aire (salto o franqueo).</summary>
        public bool EnElAire;
        /// <summary>Lo pone la vista: altura de la cadera sobre el punto del asiento.</summary>
        public float AlturaAsiento = 0.49f;
        /// <summary>De dónde vino el último impacto, en grados respecto al frente (positivo, a su derecha).</summary>
        public float LadoDelGolpe;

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
                if (partes[i] != null) partes[i].sharedMesh = quiere ? lejanas[i] : buenas[i];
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
        private void Sentado(bool conduce)
        {
            if (!M.Muestreado) return;
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            if (piernaDer[0] == null || piernaIzq[0] == null || piernaDer[2] == null || piernaIzq[2] == null) return;
            Transform cuerpo = M.Raiz.transform.parent;
            float cadera = cuerpo.InverseTransformPoint((piernaDer[0].position + piernaIzq[0].position) * 0.5f).y;
            Asentar(M.Raiz.transform.localPosition.y + AlturaAsiento - cadera);
            Sentar(piernaDer, cuerpo, 1f);
            Sentar(piernaIzq, cuerpo, -1f);
            if (!conduce) return;
            Brazos();
            SinArma();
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

        /// <summary>
        /// Cada pie, a la altura del suelo que pisa: la cadera baja lo que pide el pie más hondo y la rodilla del otro
        /// se dobla. Solo de pie o agachado, cerca y en marcha normal; en llano no toca nada.
        /// </summary>
        private void Pisar(bool puede)
        {
            if (Suelo == null || !M.Muestreado) return;
            if (piernaDer == null) { piernaDer = Pierna("Right"); piernaIzq = Pierna("Left"); }
            if (piernaDer[0] == null || piernaIzq[0] == null || piernaDer[1] == null || piernaIzq[1] == null || piernaDer[2] == null || piernaIzq[2] == null) return;
            Transform cuerpo = M.Raiz.transform.parent;
            float centro = puede ? Suelo(cuerpo.position) : 0f, bajo = 0f;
            float paso = Time.deltaTime * 1.6f;
            for (int i = 0; i < 2; i++)
            {
                // Un salto mayor que un escalón es un borde: ahí el pie no busca el fondo.
                float d = puede ? Suelo((i == 0 ? piernaDer : piernaIzq)[2].position) - centro : 0f;
                apoyo[i] = Mathf.MoveTowards(apoyo[i], Mathf.Abs(d) > 0.45f ? 0f : d, paso);
                bajo = Mathf.Min(bajo, apoyo[i]);
            }
            hundido = Mathf.MoveTowards(hundido, bajo, paso);
            if (hundido > -0.005f && Mathf.Abs(apoyo[0]) < 0.01f && Mathf.Abs(apoyo[1]) < 0.01f) return;
            Vector3 derecho = piernaDer[2].position, izquierdo = piernaIzq[2].position;
            Asentar(hundido);
            Doblar(piernaDer, derecho + Vector3.up * apoyo[0], cuerpo.forward, 1f);
            Doblar(piernaIzq, izquierdo + Vector3.up * apoyo[1], cuerpo.forward, 1f);
        }

        private Transform[] Pierna(string lado)
        {
            Transform m = M.Modelo.transform;
            return new[] { GaleriaMuneco.Buscar(m, lado + "UpperLeg"), GaleriaMuneco.Buscar(m, lado + "LowerLeg"), GaleriaMuneco.Buscar(m, lado + "Foot") };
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
            M.Raiz.transform.localRotation = Quaternion.Euler(w * 4f, Giro + w * 20f, -12f * Asomado);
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
