using System.Collections.Generic;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Afina al importar las mallas de soldados, armas y equipo: parte cada triángulo en cuatro siguiendo la curva que
    /// marcan sus normales (un cañón de ocho lados pasa a dieciséis), conserva los cantos vivos, reparte coordenadas de
    /// textura en metros y guarda en el color del vértice los cantos (rojo), los rincones (verde) y lo cercano al suelo (azul).
    /// Los pesos de hueso se interpolan: la animación no cambia.
    /// </summary>
    public static class MallaFina
    {
        public struct Cara { public int A, B, C, Sub; }

        private sealed class Arista
        {
            public int P, Q, F0 = -1, F1 = -1, Medio = -1;
            public bool Viva;
        }

        /// <param name="aMetros">De la malla a metros, con y hacia arriba en los soldados.</param>
        /// <param name="angulo">Dos caras que se doblan menos que esto son una misma superficie curva.</param>
        public static void Refinar(Mesh malla, Matrix4x4 aMetros, float angulo, bool suelo, string nombre = "", int tipo = 0, int piel = 0, int pelo = 1, int semilla = 0)
        {
            Refinar(malla, malla, aMetros, angulo, suelo, nombre, tipo, piel, pelo, true, false, semilla);
        }

        /// <summary>La misma malla sin afinar, para verla de lejos: coge textura y color como la buena con la cuarta parte de caras.</summary>
        public static Mesh Sencilla(Mesh malla, Matrix4x4 aMetros, float angulo, bool suelo, bool cabeza = false, int tipo = 0, int piel = 0, int pelo = 0, int semilla = 0)
        {
            Mesh m = new Mesh { name = malla.name + "_lejos" };
            Refinar(malla, m, aMetros, angulo, suelo, cabeza ? "Cabeza" : "", tipo, piel, pelo, false, false, semilla);
            return m;
        }

        /// <summary>Forma de cuerpo y casco bien calado, antes de sacar la malla fina y la de lejos. Solo piezas que están en su sitio del cuerpo.</summary>
        public static void Moldear(Mesh malla, string nombre, float escala)
        {
            Vector3[] v = malla.vertices;
            if (v.Length == 0) return;
            float arriba = float.MinValue;
            foreach (Vector3 q in v) arriba = Mathf.Max(arriba, q.z * escala);
            if (nombre.EndsWith("_Tocado") && malla.subMeshCount == 1 && arriba > 0.14f && arriba < 0.2f)
                for (int i = 0; i < v.Length; i++) v[i] += new Vector3(0f, -0.005f, -0.017f) / escala;
            else if (nombre.Contains("Cabeza") || nombre.EndsWith("_Tocado"))
                for (int i = 0; i < v.Length; i++) v[i] += new Vector3(0f, -0.005f, -0.010f) / escala;
            else if (arriba < 0.5f || nombre.Contains("Botas")) return;
            else
            {
                bool correa = nombre.Contains("Tirante");
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 q = v[i] * escala;
                    // El tirante pasa junto al cuello: más afuera, al bajar los brazos se lo tragaba el hombro.
                    float sube = correa ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.34f, 1.44f, q.z)) : 0f;
                    q = Escultor.Cuerpo(new Vector3(q.x - Mathf.Sign(q.x) * 0.032f * sube, q.y, q.z), nombre.EndsWith("_Prenda"));
                    v[i] = new Vector3(q.x, q.y, q.z + 0.012f * sube) / escala;
                }
            }
            malla.vertices = v;
        }

        /// <summary>Un arma que ya viene con todo su detalle: solo coge normales, textura y color, sin partir caras.</summary>
        public static void Vestir(Mesh malla)
        {
            Refinar(malla, malla, Matrix4x4.identity, 40f, false, "", 0, 0, 0, false, true);
        }

        /// <summary>La forma sencilla que trae el FBX aparte, con los materiales en el mismo orden que la buena.</summary>
        public static Mesh Pareja(Mesh sencilla, Material[] suyos, Mesh fina, Material[] buenos)
        {
            Mesh m = new Mesh { name = fina.name + "_lejos", vertices = sencilla.vertices };
            List<int>[] t = new List<int>[fina.subMeshCount];
            for (int k = 0; k < t.Length; k++) t[k] = new List<int>();
            for (int s = 0; s < sencilla.subMeshCount; s++)
            {
                int donde = 0;
                for (int k = 0; k < t.Length; k++) if (buenos[k] != null && suyos[s] != null && buenos[k].name == suyos[s].name) donde = k;
                t[donde].AddRange(sencilla.GetTriangles(s));
            }
            m.subMeshCount = t.Length;
            for (int k = 0; k < t.Length; k++) m.SetTriangles(t[k], k);
            Refinar(m, m, Matrix4x4.identity, 48f, false, "", 0, 0, 0, false, true);
            return m;
        }

        private static void Refinar(Mesh malla, Mesh destino, Matrix4x4 aMetros, float angulo, bool suelo, string nombre, int tipo, int piel, int pelo, bool afinar, bool peso = false, int semilla = 0)
        {
            Vector3[] origen = malla.vertices;
            if (origen.Length == 0) return;
            BoneWeight[] pesosOrigen = malla.boneWeights;
            Matrix4x4[] atado = malla.bindposes;
            bool conPesos = pesosOrigen.Length == origen.Length;
            int subs = malla.subMeshCount;
            float corte = Mathf.Cos(angulo * Mathf.Deg2Rad);
            float escala = Mathf.Max(1e-6f, aMetros.MultiplyVector(Vector3.right).magnitude);

            // Vértices repetidos por normal o material: aquí cuenta solo la posición.
            List<Vector3> puntos = new List<Vector3>();
            List<BoneWeight> pesos = new List<BoneWeight>();
            Dictionary<Vector3Int, int> soldados = new Dictionary<Vector3Int, int>();
            int[] de = new int[origen.Length];
            float paso = 0.00005f / escala;
            for (int i = 0; i < origen.Length; i++)
            {
                Vector3Int k = Vector3Int.RoundToInt(origen[i] / paso);
                int id;
                if (!soldados.TryGetValue(k, out id))
                {
                    soldados[k] = id = puntos.Count;
                    puntos.Add(origen[i]);
                    if (conPesos) pesos.Add(pesosOrigen[i]);
                }
                de[i] = id;
            }
            List<Cara> caras = new List<Cara>();
            for (int s = 0; s < subs; s++)
            {
                int[] t = malla.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Cara c = new Cara { A = de[t[i]], B = de[t[i + 1]], C = de[t[i + 2]], Sub = s };
                    if (c.A != c.B && c.B != c.C && c.A != c.C) caras.Add(c);
                }
            }
            List<float> pintura = null, vello = null;
            bool cabeza = nombre.Contains("Cabeza"), manos = nombre.EndsWith("_Piel"), botas = nombre.EndsWith("_Botas");
            // De la piel del modelo se conserva el cuello; las manos son nuevas.
            if (manos) caras.RemoveAll(c => Mathf.Abs(puntos[c.A].x) > 0.3f);
            if (manos && afinar)
            {
                // El cuello se abre hacia los hombros y se marca por los lados, en vez de ser un tubo recto.
                float abajo = float.MaxValue, arriba = float.MinValue;
                foreach (Cara c in caras) { abajo = Mathf.Min(abajo, puntos[c.A].z); arriba = Mathf.Max(arriba, puntos[c.A].z); }
                HashSet<int> hechos = new HashSet<int>();
                foreach (Cara c in caras)
                    for (int k = 0; k < 3; k++)
                    {
                        int i = Esquina(c, k);
                        if (!hechos.Add(i)) continue;
                        float bajo = 1f - Mathf.Clamp01((puntos[i].z - abajo) / Mathf.Max(1e-6f, (arriba - abajo) * 0.8f));
                        puntos[i] = new Vector3(puntos[i].x * (0.87f + 0.2f * bajo * bajo), puntos[i].y * (0.93f + 0.13f * bajo * bajo) - 0.004f * (1f - bajo), puntos[i].z);
                    }
            }
            if (afinar && !cabeza && !botas) caras = Partir(puntos, pesos, conPesos, caras, corte, nombre.EndsWith("_Prenda") ? 0.55f : 1f, (nombre.Length > 0 ? 0.012f : 0.0016f) / escala);
            if (afinar && (nombre.EndsWith("_Prenda") || nombre.EndsWith("_Pantalon")))
            {
                // La ropa se parte otra vez y se arruga: codos, puños, cintura, corvas y bajos.
                caras = Partir(puntos, pesos, conPesos, caras, corte, 0.5f, 0.006f / escala);
                Arrugar(puntos, nombre.EndsWith("_Prenda"), escala);
            }
            if (cabeza || manos || botas)
            {
                Vector3 sitio = cabeza ? new Vector3(0f, -0.005f, -0.010f) : Vector3.zero;
                Escultor.Pieza e = cabeza ? Escultor.Cabeza(tipo, piel, pelo, semilla, !afinar) : new Escultor.Pieza();
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    if (manos) Escultor.Mano(e, lado, piel);
                    if (botas) Escultor.Bota(e, lado, 0, subs - 1);
                }
                if (cabeza || botas) caras.Clear();
                int primero = puntos.Count;
                BoneWeight[] pie = botas && conPesos ? HuesosDelPie(puntos, pesos) : null;
                pintura = new List<float>();
                vello = new List<float>();
                for (int i = 0; i < primero; i++) { pintura.Add(1f); vello.Add(0f); }
                for (int i = 0; i < e.Puntos.Count; i++)
                {
                    // Cada punto nuevo se mueve con los huesos del más cercano de los antiguos.
                    int cerca = 0;
                    float mejor = float.MaxValue;
                    for (int k = 0; k < primero; k++)
                    {
                        float d = (puntos[k] - e.Puntos[i]).sqrMagnitude;
                        if (d < mejor) { mejor = d; cerca = k; }
                    }
                    puntos.Add(e.Puntos[i] + sitio);
                    pintura.Add(e.Pintura[i]);
                    vello.Add(e.Vello[i]);
                    if (pie != null) pesos.Add(PesoDeBota(pie, e.Puntos[i]));
                    else if (conPesos) pesos.Add(pesos[cerca]);
                }
                foreach (Cara c in e.Caras) caras.Add(new Cara { A = c.A + primero, B = c.B + primero, C = c.C + primero, Sub = c.Sub });
                corte = Mathf.Cos((botas ? 50f : 85f) * Mathf.Deg2Rad);
            }
            // Las correas van pegadas a la ropa: al redondearse la guerrera las tapaba.
            if (nombre.Contains("Tirante") || nombre.Contains("Bandolera") || nombre.Contains("Correa"))
            {
                Hinchar(puntos, caras, 0.004f / escala);
                // Hacia fuera del pecho y por encima del hombro, todo el ancho por igual: así no asoma a trozos.
                if (!nombre.Contains("Correa"))
                    for (int i = 0; i < puntos.Count; i++)
                    {
                        Vector3 q = puntos[i] * escala, eje = new Vector3(Mathf.Clamp(q.x, -0.1f, 0.1f), 0f, Mathf.Clamp(q.z, 0.9f, 1.36f));
                        puntos[i] += (q - eje).normalized * (0.011f / escala);
                    }
            }
            else if (nombre.Contains("Cinturon")) Hinchar(puntos, caras, 0.005f / escala);
            Montar(destino, puntos, pesos, conPesos, atado, caras, subs, corte, aMetros, suelo && !cabeza, pintura, cabeza ? vello : null, peso);
        }

        /// <summary>Hueso del pie y de los dedos de cada lado: los que mandan en el talón y en la puntera de la bota de antes.</summary>
        private static BoneWeight[] HuesosDelPie(List<Vector3> puntos, List<BoneWeight> pesos)
        {
            BoneWeight[] r = new BoneWeight[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 busca = i % 2 == 0 ? new Vector3(0f, 0.04f, 0.11f) : new Vector3(0f, -0.20f, 0.06f);
                busca.x = i < 2 ? 0.095f : -0.095f;
                float mejor = float.MaxValue;
                for (int k = 0; k < puntos.Count; k++)
                {
                    // La suela iba repartida entre los dos: solo cuentan los puntos de un hueso.
                    if (pesos[k].weight0 < 0.95f) continue;
                    float d = (puntos[k] - busca).sqrMagnitude;
                    if (d < mejor) { mejor = d; r[i] = pesos[k]; }
                }
                if (mejor == float.MaxValue) return null;
            }
            return r;
        }

        /// <summary>
        /// Bota y suela se doblan por el mismo sitio, la bola del pie, y con un paso suave. Antes cada punto copiaba al más
        /// cercano: la suela iba por su cuenta y al levantar el talón se abría la bota.
        /// </summary>
        private static BoneWeight PesoDeBota(BoneWeight[] pie, Vector3 p)
        {
            int i = p.x > 0f ? 0 : 2;
            float dedos = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.075f, -0.135f, p.y));
            return new BoneWeight { boneIndex0 = pie[i].boneIndex0, weight0 = 1f - dedos, boneIndex1 = pie[i + 1].boneIndex0, weight1 = dedos };
        }

        /// <summary>Pliegues anchos de la ropa, en la pose de brazos en cruz. Depende solo del sitio: bolsillos y botones van con su tela.</summary>
        private static void Arrugar(List<Vector3> puntos, bool prenda, float escala)
        {
            for (int i = 0; i < puntos.Count; i++)
            {
                Vector3 q = puntos[i] * escala, fuera;
                float ax = Mathf.Abs(q.x), cuanto;
                if (prenda && ax > 0.24f)
                {
                    fuera = new Vector3(0f, q.y, q.z - 1.435f);
                    float giro = Mathf.Atan2(fuera.z, fuera.y), fase = ax * 78f + Mathf.Sin(giro + q.x * 9f) * 1.5f + Mathf.Sin(giro * 2f) * 0.6f;
                    float donde = 0.35f + Campana(ax, 0.45f, 0.075f) + 0.7f * Campana(ax, 0.63f, 0.05f);
                    cuanto = Cresta(fase) * 0.0065f * donde * Mathf.InverseLerp(0.24f, 0.31f, ax);
                }
                else if (prenda)
                {
                    fuera = new Vector3(q.x, q.y, 0f);
                    float giro = Mathf.Atan2(q.y, q.x), fase = giro * 9f + Mathf.Sin(q.z * 24f + q.x * 13f) * 1.1f;
                    // La guerrera se ahueca encima del cinturón y se recoge en él.
                    float cintura = Campana(q.z, 1.05f, 0.035f), encima = Campana(q.z, 1.125f, 0.05f), faldon = Mathf.InverseLerp(1.0f, 0.93f, q.z);
                    cuanto = encima * 0.007f - cintura * 0.004f + Cresta(fase) * 0.006f * Mathf.Clamp01(encima + faldon * 0.8f);
                }
                else
                {
                    float lado = q.x < 0f ? -1f : 1f;
                    fuera = new Vector3(q.x - lado * 0.095f, q.y, 0f);
                    float giro = Mathf.Atan2(fuera.y, fuera.x * lado), fase = q.z * 72f + Mathf.Sin(giro + 0.6f * lado) * 1.7f + Mathf.Sin(giro * 2f + q.z * 11f) * 0.6f;
                    float donde = 0.25f + Campana(q.z, 0.52f, 0.075f) + 0.8f * Campana(q.z, 0.17f, 0.07f) + 0.6f * Campana(q.z, 0.86f, 0.06f);
                    cuanto = Cresta(fase) * 0.0075f * donde * Mathf.InverseLerp(1.0f, 0.92f, q.z);
                }
                if (fuera.sqrMagnitude > 1e-6f) puntos[i] += fuera.normalized * (cuanto / escala);
            }
        }

        private static float Campana(float x, float centro, float ancho) { x = (x - centro) / ancho; return Mathf.Exp(-x * x); }

        /// <summary>Lomo estrecho y valle ancho, de -0,4 a 1.</summary>
        private static float Cresta(float fase) { return Mathf.Pow(0.5f + 0.5f * Mathf.Sin(fase), 1.7f) * 1.4f - 0.4f; }

        private static void Hinchar(List<Vector3> puntos, List<Cara> caras, float cuanto)
        {
            Vector3[] n = new Vector3[puntos.Count];
            foreach (Cara c in caras)
            {
                Vector3 m = NormalDe(puntos, c);
                n[c.A] += m;
                n[c.B] += m;
                n[c.C] += m;
            }
            for (int i = 0; i < n.Length; i++) puntos[i] += n[i].normalized * cuanto;
        }

        /// <summary>En milímetros: con triángulos de cara o de dedo, en metros, Unity daba la normal por nula y salían manchas sin luz.</summary>
        private static Vector3 NormalDe(List<Vector3> p, Cara c) { return Vector3.Cross((p[c.B] - p[c.A]) * 1000f, (p[c.C] - p[c.A]) * 1000f).normalized; }

        private static long Clave(int a, int b) { return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; }

        private static Dictionary<long, Arista> Aristas(List<Cara> caras, Vector3[] normal, float corte)
        {
            Dictionary<long, Arista> d = new Dictionary<long, Arista>();
            for (int f = 0; f < caras.Count; f++)
            {
                Cara c = caras[f];
                for (int k = 0; k < 3; k++)
                {
                    int p = k == 0 ? c.A : k == 1 ? c.B : c.C, q = k == 0 ? c.B : k == 1 ? c.C : c.A;
                    long clave = Clave(p, q);
                    Arista a;
                    if (!d.TryGetValue(clave, out a)) d[clave] = a = new Arista { P = p, Q = q };
                    if (a.F0 < 0) a.F0 = f;
                    else if (a.F1 < 0) a.F1 = f;
                    else a.Viva = true;
                }
            }
            foreach (Arista a in d.Values)
                if (a.F1 < 0 || Vector3.Dot(normal[a.F0], normal[a.F1]) < corte) a.Viva = true;
            return d;
        }

        /// <summary>Normal de cada esquina: la media de las caras del vértice que se doblan poco respecto a la suya.</summary>
        private static Vector3[] Esquinas(List<Vector3> puntos, List<Cara> caras, Vector3[] normal, float corte, bool peso = false)
        {
            List<int>[] en = new List<int>[puntos.Count];
            for (int f = 0; f < caras.Count; f++)
                for (int k = 0; k < 3; k++)
                {
                    int p = Esquina(caras[f], k);
                    if (en[p] == null) en[p] = new List<int>();
                    en[p].Add(f);
                }
            Vector3[] n = new Vector3[caras.Count * 3];
            for (int f = 0; f < caras.Count; f++)
                for (int k = 0; k < 3; k++)
                {
                    int p = Esquina(caras[f], k);
                    Vector3 suma = Vector3.zero;
                    foreach (int g in en[p])
                    {
                        if (g != f && Vector3.Dot(normal[f], normal[g]) < corte) continue;
                        int j = caras[g].A == p ? 0 : caras[g].B == p ? 1 : 2;
                        Vector3 u = puntos[Esquina(caras[g], (j + 1) % 3)] - puntos[p], v = puntos[Esquina(caras[g], (j + 2) % 3)] - puntos[p];
                        // Manda la cara grande: si no, el chaflán torcía la luz de todo el costado y el cajón parecía alabeado.
                        suma += normal[g] * (Vector3.Angle(u, v) * (peso ? Vector3.Cross(u * 1000f, v * 1000f).magnitude : 1f));
                    }
                    n[f * 3 + k] = suma.sqrMagnitude > 1e-12f ? suma.normalized : normal[f];
                }
            return n;
        }

        private static int Esquina(Cara c, int k) { return k == 0 ? c.A : k == 1 ? c.B : c.C; }

        private static List<Cara> Partir(List<Vector3> puntos, List<BoneWeight> pesos, bool conPesos, List<Cara> caras, float corte, float redondeo, float tope)
        {
            Vector3[] normal = new Vector3[caras.Count];
            for (int f = 0; f < caras.Count; f++) normal[f] = NormalDe(puntos, caras[f]);
            Dictionary<long, Arista> aristas = Aristas(caras, normal, corte);
            Vector3[] esquina = Esquinas(puntos, caras, normal, corte);
            int antes = puntos.Count;
            // Los cantos vivos también son curvas (la boca de un cañón): cada extremo sabe qué canto sigue al suyo.
            List<int>[] cantos = new List<int>[antes];
            foreach (Arista a in aristas.Values)
            {
                if (!a.Viva) continue;
                (cantos[a.P] ?? (cantos[a.P] = new List<int>())).Add(a.Q);
                (cantos[a.Q] ?? (cantos[a.Q] = new List<int>())).Add(a.P);
            }
            foreach (Arista a in aristas.Values)
            {
                Vector3 p = puntos[a.P], q = puntos[a.Q], m = (p + q) * 0.5f;
                if (a.Viva) m += Vector3.ClampMagnitude((Tangente(puntos, cantos, a.P, a.Q) + Tangente(puntos, cantos, a.Q, a.P)) * -0.125f, tope);
                else
                {
                    Vector3 np = Media(caras, esquina, a, a.P), nq = Media(caras, esquina, a, a.Q);
                    // La mitad de la proyección de Phong da justo el arco de un cilindro.
                    // Con tope: en un canto largo de culata o corredera, dos normales algo giradas la abombaban.
                    m -= Vector3.ClampMagnitude((Vector3.Dot(m - p, np) * np + Vector3.Dot(m - q, nq) * nq) * 0.25f * redondeo, tope);
                }
                a.Medio = puntos.Count;
                puntos.Add(m);
                if (conPesos) pesos.Add(Mezcla(pesos[a.P], pesos[a.Q]));
            }
            List<Cara> nuevas = new List<Cara>(caras.Count * 4);
            foreach (Cara c in caras)
            {
                int ab = aristas[Clave(c.A, c.B)].Medio, bc = aristas[Clave(c.B, c.C)].Medio, ca = aristas[Clave(c.C, c.A)].Medio;
                nuevas.Add(new Cara { A = c.A, B = ab, C = ca, Sub = c.Sub });
                nuevas.Add(new Cara { A = ab, B = c.B, C = bc, Sub = c.Sub });
                nuevas.Add(new Cara { A = ca, B = bc, C = c.C, Sub = c.Sub });
                nuevas.Add(new Cara { A = ab, B = bc, C = ca, Sub = c.Sub });
            }
            return nuevas;
        }

        /// <summary>Lo que el canto se desvía de la recta p→q al salir de p; cero en esquinas y cruces.</summary>
        private static Vector3 Tangente(List<Vector3> puntos, List<int>[] cantos, int p, int q)
        {
            List<int> l = cantos[p];
            if (l == null || l.Count != 2) return Vector3.zero;
            int otro = l[0] == q ? l[1] : l[0];
            Vector3 sale = puntos[q] - puntos[p], entra = puntos[p] - puntos[otro];
            if (sale.sqrMagnitude < 1e-14f || entra.sqrMagnitude < 1e-14f || Vector3.Angle(sale, entra) > 50f
                || sale.sqrMagnitude > entra.sqrMagnitude * 9f || entra.sqrMagnitude > sale.sqrMagnitude * 9f) return Vector3.zero;
            Vector3 t = (sale.normalized + entra.normalized).normalized * sale.magnitude;
            return sale - t;
        }

        private static Vector3 Media(List<Cara> caras, Vector3[] esquina, Arista a, int p)
        {
            Vector3 n = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                int f = i == 0 ? a.F0 : a.F1;
                Cara c = caras[f];
                n += esquina[f * 3 + (c.A == p ? 0 : c.B == p ? 1 : 2)];
            }
            return n.normalized;
        }

        private static BoneWeight Mezcla(BoneWeight a, BoneWeight b)
        {
            Dictionary<int, float> w = new Dictionary<int, float>();
            Suma(w, a.boneIndex0, a.weight0); Suma(w, a.boneIndex1, a.weight1); Suma(w, a.boneIndex2, a.weight2); Suma(w, a.boneIndex3, a.weight3);
            Suma(w, b.boneIndex0, b.weight0); Suma(w, b.boneIndex1, b.weight1); Suma(w, b.boneIndex2, b.weight2); Suma(w, b.boneIndex3, b.weight3);
            List<KeyValuePair<int, float>> l = new List<KeyValuePair<int, float>>(w);
            l.Sort((x, y) => y.Value != x.Value ? y.Value.CompareTo(x.Value) : x.Key.CompareTo(y.Key));
            float total = 0f;
            for (int i = 0; i < Mathf.Min(4, l.Count); i++) total += l[i].Value;
            if (total <= 0f) return a;
            BoneWeight r = new BoneWeight();
            if (l.Count > 0) { r.boneIndex0 = l[0].Key; r.weight0 = l[0].Value / total; }
            if (l.Count > 1) { r.boneIndex1 = l[1].Key; r.weight1 = l[1].Value / total; }
            if (l.Count > 2) { r.boneIndex2 = l[2].Key; r.weight2 = l[2].Value / total; }
            if (l.Count > 3) { r.boneIndex3 = l[3].Key; r.weight3 = l[3].Value / total; }
            return r;
        }

        private static void Suma(Dictionary<int, float> w, int hueso, float peso)
        {
            if (peso <= 0f) return;
            float x;
            w.TryGetValue(hueso, out x);
            w[hueso] = x + peso;
        }

        private static void Montar(Mesh malla, List<Vector3> puntos, List<BoneWeight> pesos, bool conPesos, Matrix4x4[] atado,
            List<Cara> caras, int subs, float corte, Matrix4x4 aMetros, bool suelo, List<float> pintura, List<float> vello, bool peso)
        {
            Vector3[] normal = new Vector3[caras.Count];
            for (int f = 0; f < caras.Count; f++) normal[f] = NormalDe(puntos, caras[f]);
            Vector3[] esquina = Esquinas(puntos, caras, normal, corte, peso);

            // Cuánto sobresale o se hunde cada punto respecto a sus vecinos.
            Vector3[] media = new Vector3[puntos.Count];
            float[] curva = new float[puntos.Count];
            int[] vecinos = new int[puntos.Count];
            bool[] canto = new bool[puntos.Count];
            float[] largo = new float[puntos.Count];
            for (int i = 0; i < esquina.Length; i++) media[Esquina(caras[i / 3], i % 3)] += normal[i / 3];
            for (int i = 0; i < media.Length; i++) media[i] = media[i].normalized;
            foreach (Arista a in Aristas(caras, normal, corte).Values)
            {
                Vector3 d = (puntos[a.P] - puntos[a.Q]).normalized;
                if (a.Viva) canto[a.P] = canto[a.Q] = true;
                float mide = aMetros.MultiplyVector(puntos[a.P] - puntos[a.Q]).magnitude;
                if (!peso)
                {
                    largo[a.P] += mide;
                    largo[a.Q] += mide;
                }
                else if (!a.Viva)
                {
                    // En las armas cuenta la cara más larga que sale del canto: en un visor el desgaste se corría a tiras por todo el tubo.
                    largo[a.P] = Mathf.Max(largo[a.P], mide);
                    largo[a.Q] = Mathf.Max(largo[a.Q], mide);
                }
                curva[a.P] += Vector3.Dot(media[a.P], d);
                curva[a.Q] -= Vector3.Dot(media[a.Q], d);
                vecinos[a.P]++;
                vecinos[a.Q]++;
            }

            Vector3[] metros = new Vector3[puntos.Count];
            Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
            for (int i = 0; i < metros.Length; i++)
            {
                metros[i] = aMetros.MultiplyPoint3x4(puntos[i]);
                min = Vector3.Min(min, metros[i]);
                max = Vector3.Max(max, metros[i]);
            }
            Vector3 talla = max - min;
            Matrix4x4 vuelta = aMetros.inverse;

            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            List<Vector4> tan = new List<Vector4>();
            List<Vector2> uv = new List<Vector2>();
            List<Color32> color = new List<Color32>();
            List<BoneWeight> w = new List<BoneWeight>();
            Dictionary<string, int> hechos = new Dictionary<string, int>();
            List<int>[] indices = new List<int>[subs];
            for (int s = 0; s < subs; s++) indices[s] = new List<int>();
            for (int f = 0; f < caras.Count; f++)
            {
                // Proyección en caja: el plano que mejor mira a la cara, con la u a lo largo de la pieza.
                Vector3 m = aMetros.MultiplyVector(normal[f]);
                Vector3 abs = new Vector3(Mathf.Abs(m.x), Mathf.Abs(m.y), Mathf.Abs(m.z));
                int eje = abs.x >= abs.y && abs.x >= abs.z ? 0 : abs.y >= abs.z ? 1 : 2;
                int eu = (eje + 1) % 3, ev = (eje + 2) % 3;
                if (talla[ev] > talla[eu]) { int x = eu; eu = ev; ev = x; }
                Vector3 du = Vector3.zero, dv = Vector3.zero;
                du[eu] = 1f;
                dv[ev] = 1f;
                du = vuelta.MultiplyVector(du);
                dv = vuelta.MultiplyVector(dv);
                for (int k = 0; k < 3; k++)
                {
                    int p = Esquina(caras[f], k);
                    Vector3 nn = esquina[f * 3 + k];
                    Vector3Int q = Vector3Int.RoundToInt(nn * 500f);
                    string clave = p + "/" + eje + "/" + q.x + "/" + q.y + "/" + q.z;
                    int id;
                    if (!hechos.TryGetValue(clave, out id))
                    {
                        hechos[clave] = id = v.Count;
                        v.Add(puntos[p]);
                        n.Add(nn);
                        Vector3 t = du - nn * Vector3.Dot(du, nn);
                        t = t.sqrMagnitude > 1e-12f ? t.normalized : Vector3.Cross(nn, dv).normalized;
                        tan.Add(new Vector4(t.x, t.y, t.z, Vector3.Dot(Vector3.Cross(nn, t), dv) < 0f ? -1f : 1f));
                        uv.Add(new Vector2(metros[p][eu], metros[p][ev]));
                        float c = curva[p] / Mathf.Max(1, vecinos[p]) * 1.6f;
                        // Solo gasta un canto vivo, y menos si la cara que sale de él es larga: el color se estira por toda ella.
                        float gasta = canto[p] ? Mathf.Clamp01(c) * Mathf.Clamp01((peso ? 0.014f : 0.014f * Mathf.Max(1, vecinos[p])) / Mathf.Max(0.0001f, largo[p])) : 0f;
                        color.Add(new Color(gasta, Mathf.Clamp01(-c), suelo ? Mathf.Clamp01(1f - metros[p].y / 0.7f) : vello != null ? vello[p] : 0f, pintura != null ? pintura[p] : 1f));
                        if (conPesos) w.Add(pesos[p]);
                    }
                    indices[caras[f].Sub].Add(id);
                }
            }
            // Sin Clear: durante la importación deja la malla vacía para siempre. Aquí solo crece, así que se puede escribir encima.
            if (v.Count > 65000) malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            malla.SetVertices(v);
            malla.SetNormals(n);
            malla.SetTangents(tan);
            malla.SetUVs(0, uv);
            malla.SetColors(color);
            if (conPesos)
            {
                malla.boneWeights = w.ToArray();
                malla.bindposes = atado;
            }
            malla.subMeshCount = subs;
            for (int s = 0; s < subs; s++) malla.SetTriangles(indices[s], s);
            malla.RecalculateBounds();
        }
    }
}