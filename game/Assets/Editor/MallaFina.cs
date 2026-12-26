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
        public static void Refinar(Mesh malla, Matrix4x4 aMetros, float angulo, bool suelo, string nombre = "", int tipo = 0, int piel = 0, int pelo = 1, int semilla = 0, Mesh ropa = null, int[] huesos = null)
        {
            Refinar(malla, malla, aMetros, angulo, suelo, nombre, tipo, piel, pelo, true, false, semilla, ropa, huesos);
        }

        /// <summary>Correas que van tendidas sobre la guerrera, y la manta enrollada, que descansa en ella.</summary>
        public static bool EsCorreaje(string nombre) { return nombre.Contains("Tirante") || nombre.Contains("Bandolera") || nombre.Contains("Correaje") || nombre.EndsWith("_Manta"); }

        /// <summary>Añade a la correa los huesos de la guerrera que no tenga; devuelve qué número lleva cada uno en la correa.</summary>
        public static int[] MismosHuesos(SkinnedMeshRenderer correa, SkinnedMeshRenderer ropa)
        {
            List<Transform> suyos = new List<Transform>(correa.bones);
            List<Matrix4x4> atado = new List<Matrix4x4>(correa.sharedMesh.bindposes);
            Transform[] otros = ropa.bones;
            Matrix4x4[] pose = ropa.sharedMesh.bindposes;
            int[] r = new int[otros.Length];
            for (int i = 0; i < otros.Length; i++)
            {
                r[i] = suyos.IndexOf(otros[i]);
                if (r[i] >= 0) continue;
                r[i] = suyos.Count;
                suyos.Add(otros[i]);
                atado.Add(pose[i]);
            }
            correa.sharedMesh.bindposes = atado.ToArray();
            correa.bones = suyos.ToArray();
            return r;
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

        private static void Refinar(Mesh malla, Mesh destino, Matrix4x4 aMetros, float angulo, bool suelo, string nombre, int tipo, int piel, int pelo, bool afinar, bool peso = false, int semilla = 0, Mesh ropa = null, int[] huesos = null)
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
            if (afinar && !cabeza && !botas && ropa == null) caras = Partir(puntos, pesos, conPesos, caras, corte, nombre.EndsWith("_Prenda") ? 0.55f : 1f, (nombre.Length > 0 ? 0.012f : 0.0016f) / escala);
            if (manos && afinar)
            {
                caras = Partir(puntos, pesos, conPesos, caras, corte, 1f, 0.006f / escala);
                float abajo = float.MaxValue, arriba = float.MinValue, delante = float.MaxValue, detras = float.MinValue;
                HashSet<int> hechos = new HashSet<int>();
                foreach (Cara c in caras) for (int k = 0; k < 3; k++) hechos.Add(Esquina(c, k));
                foreach (int i in hechos)
                {
                    abajo = Mathf.Min(abajo, puntos[i].z);
                    arriba = Mathf.Max(arriba, puntos[i].z);
                    delante = Mathf.Min(delante, puntos[i].y);
                    detras = Mathf.Max(detras, puntos[i].y);
                }
                foreach (int i in hechos)
                    puntos[i] = Escultor.Cuello(puntos[i] * escala, Mathf.InverseLerp(abajo, arriba, puntos[i].z), (delante + detras) * 0.5f * escala) / escala;
            }
            bool tela = nombre.EndsWith("_Prenda") || nombre.EndsWith("_Pantalon");
            if (afinar && tela)
            {
                Alisar(puntos, caras, 9, 0.3f / escala);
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
            if (ropa != null && nombre.EndsWith("_Manta")) Enrollar(puntos, pesos, conPesos, caras, ropa, escala);
            else if (ropa != null) Cenir(puntos, pesos, conPesos, caras, ropa, huesos, escala, nombre);
            else if (nombre.Contains("Tirante") || nombre.Contains("Bandolera") || nombre.Contains("Correa"))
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
            Montar(destino, puntos, pesos, conPesos, atado, caras, subs, corte, aMetros, suelo && !cabeza, pintura, cabeza ? vello : null, peso, nombre.EndsWith("_Tocado"), tela ? escala : 0f);
        }

        /// <summary>
        /// Tiende la correa sobre la guerrera: saca por dónde iba la del modelo y la hace de nuevo, de un ancho, siguiendo la tela que
        /// tiene debajo y con sus mismos huesos. La de antes era una tabla con picos en cada quiebro del hombro.
        /// </summary>
        private static void Cenir(List<Vector3> puntos, List<BoneWeight> pesos, bool conPesos, List<Cara> caras, Mesh ropa, int[] huesos, float escala, string nombre)
        {
            const int Ancho = 6;
            bool abierta = nombre.Contains("Tirante");
            float medio = (abierta ? 0.034f : nombre.Contains("Correaje") ? 0.028f : 0.04f) * 0.5f;
            Vector3[] tela = ropa.vertices, normal = ropa.normals;
            BoneWeight[] suyos = ropa.boneWeights;
            List<int> sirven = new List<int>();
            for (int i = 0; i < tela.Length; i++)
            {
                Vector3 q = tela[i] = tela[i] * escala;
                // Ni mangas ni cuello: la correa pasa por fuera del cuello y no sube a él.
                if (Mathf.Abs(q.x) > 0.27f || q.z < 0.85f || q.z > 1.478f && Mathf.Abs(q.x) < 0.1f) continue;
                Vector3 eje = new Vector3(Mathf.Clamp(q.x, -0.1f, 0.1f), 0f, Mathf.Clamp(q.z, 0.9f, 1.36f));
                if (Vector3.Dot(normal[i], (q - eje).normalized) > 0.25f) sirven.Add(i);
            }
            List<Vector3> linea = abierta ? LineaAbierta(puntos, caras, escala) : LineaCerrada(puntos, escala);
            if (sirven.Count == 0 || linea.Count < 4) return;
            linea = Repartir(linea, 0.010f, !abierta);
            int n = linea.Count;
            for (int vuelta = 0; vuelta < 12; vuelta++)
            {
                List<Vector3> nueva = new List<Vector3>(linea);
                for (int i = abierta ? 1 : 0; i < (abierta ? n - 1 : n); i++) nueva[i] = (linea[(i + n - 1) % n] + linea[(i + 1) % n]) * 0.25f + linea[i] * 0.5f;
                linea = nueva;
            }
            Vector3[,] sitio = new Vector3[n, Ancho], sale = new Vector3[n, Ancho];
            int cerca;
            for (int i = 0; i < n; i++)
            {
                Vector3 t = (linea[abierta ? Mathf.Min(n - 1, i + 1) : (i + 1) % n] - linea[abierta ? Mathf.Max(0, i - 1) : (i + n - 1) % n]).normalized, mira;
                ALaTela(tela, normal, sirven, linea[i], 0.03f, out mira, out cerca);
                Vector3 lado = Vector3.Cross(t, mira).normalized;
                for (int k = 0; k < Ancho; k++) sitio[i, k] = ALaTela(tela, normal, sirven, linea[i] + lado * (medio * (2f * k / (Ancho - 1) - 1f)), 0.014f, out sale[i, k], out cerca);
            }
            // El cuero es más tieso que la tela: no entra en cada pliegue ni en los bolsillos.
            for (int vuelta = 0; vuelta < 14; vuelta++)
            {
                Vector3[,] s2 = new Vector3[n, Ancho], n2 = new Vector3[n, Ancho];
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < Ancho; k++)
                    {
                        int antes = abierta ? Mathf.Max(0, i - 1) : (i + n - 1) % n, luego = abierta ? Mathf.Min(n - 1, i + 1) : (i + 1) % n;
                        Vector3 m = (sitio[antes, k] + sitio[luego, k]) * 0.5f;
                        n2[i, k] = (sale[antes, k] + sale[i, k] + sale[luego, k]).normalized;
                        float alza = Vector3.Dot(m - sitio[i, k], sale[i, k]);
                        // Lo que sale tira de la correa hacia fuera; hacia dentro cede poco.
                        s2[i, k] = (abierta && (i == 0 || i == n - 1)) ? sitio[i, k] : sitio[i, k] + (m - sitio[i, k]) * 0.5f + sale[i, k] * (alza < 0f ? -alza * 0.42f : 0f);
                    }
                sitio = s2;
                sale = n2;
            }
            // Y lo que se haya hundido al alisar, fuera otra vez, con sus vecinos detrás para que no haga escalón.
            for (int vuelta = 0; vuelta < 5; vuelta++)
            {
                float[,] falta = new float[n, Ancho];
                Vector3 dir;
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < Ancho; k++) falta[i, k] = Mathf.Max(0f, Vector3.Dot(ALaTela(tela, normal, sirven, sitio[i, k], 0.006f, out dir, out cerca) - sitio[i, k], sale[i, k]) + 0.0002f);
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < Ancho; k++)
                    {
                        float m = falta[i, k];
                        for (int di = -4; di <= 4; di++)
                            for (int dk = -2; dk <= 2; dk++)
                            {
                                int i2 = abierta ? Mathf.Clamp(i + di, 0, n - 1) : (i + di + n) % n;
                                m = Mathf.Max(m, falta[i2, Mathf.Clamp(k + dk, 0, Ancho - 1)] * (1f - Mathf.Abs(di) * 0.2f) * (1f - Mathf.Abs(dk) * 0.12f));
                            }
                        sitio[i, k] += sale[i, k] * m;
                    }
            }
            int sub = caras.Count > 0 ? caras[0].Sub : 0;
            puntos.Clear();
            pesos.Clear();
            caras.Clear();
            for (int i = 0; i < n; i++)
                for (int k = 0; k < Ancho * 2; k++)
                {
                    int j = k < Ancho ? k : Ancho * 2 - 1 - k;
                    Vector3 p = sitio[i, j], nada;
                    puntos.Add((p + sale[i, j] * (k >= Ancho ? -0.005f : j == 0 || j == Ancho - 1 ? 0.0045f : 0.006f)) / escala);
                    if (!conPesos) continue;
                    ALaTela(tela, normal, sirven, p, 0.01f, out nada, out cerca);
                    BoneWeight w = suyos[cerca];
                    w.boneIndex0 = huesos[w.boneIndex0];
                    w.boneIndex1 = huesos[w.boneIndex1];
                    w.boneIndex2 = huesos[w.boneIndex2];
                    w.boneIndex3 = huesos[w.boneIndex3];
                    pesos.Add(w);
                }
            const int Vuelta = Ancho * 2;
            bool alReves = Vector3.Dot(Vector3.Cross(sitio[0, 1] - sitio[0, 0], sitio[1, 0] - sitio[0, 0]), sale[0, 0]) < 0f;
            for (int i = 0; i < (abierta ? n - 1 : n); i++)
                for (int k = 0; k < Vuelta; k++)
                {
                    int a = i * Vuelta + k, b = i * Vuelta + (k + 1) % Vuelta, c = (i + 1) % n * Vuelta + k, d = (i + 1) % n * Vuelta + (k + 1) % Vuelta;
                    caras.Add(new Cara { A = a, B = alReves ? c : b, C = alReves ? b : c, Sub = sub });
                    caras.Add(new Cara { A = b, B = alReves ? c : d, C = alReves ? d : c, Sub = sub });
                }
        }

        /// <summary>Punto de la tela bajo p, en metros, con su normal; lo dan todos los vértices de alrededor, no solo el más cercano.</summary>
        private static Vector3 ALaTela(Vector3[] tela, Vector3[] normal, List<int> sirven, Vector3 p, float radio, out Vector3 sale, out int cerca)
        {
            float mejor = float.MaxValue;
            cerca = sirven[0];
            foreach (int k in sirven)
            {
                float d = (tela[k] - p).sqrMagnitude;
                if (d < mejor) { mejor = d; cerca = k; }
            }
            Vector3 baja = Vector3.zero;
            sale = Vector3.zero;
            float suma = 0f;
            foreach (int k in sirven)
            {
                float d = ((tela[k] - p).sqrMagnitude - mejor) / (radio * radio);
                if (d > 5f || Vector3.Dot(normal[k], normal[cerca]) < 0.3f) continue;
                d = Mathf.Exp(-d);
                baja -= normal[k] * (Vector3.Dot(p - tela[k], normal[k]) * d);
                sale += normal[k] * d;
                suma += d;
            }
            sale = sale.normalized;
            return p + baja / suma;
        }

        /// <summary>Línea de una correa con dos cabos: el medio de cada anillo de la malla, contado desde un extremo.</summary>
        private static List<Vector3> LineaAbierta(List<Vector3> puntos, List<Cara> caras, float escala)
        {
            int[] nivel = Niveles(puntos.Count, caras, 0);
            int cabo = 0;
            for (int i = 0; i < nivel.Length; i++) if (nivel[i] > nivel[cabo]) cabo = i;
            nivel = Niveles(puntos.Count, caras, cabo);
            int tope = 0;
            foreach (int v in nivel) tope = Mathf.Max(tope, v);
            Vector3[] suma = new Vector3[tope + 1];
            int[] cuantos = new int[tope + 1];
            for (int i = 0; i < nivel.Length; i++)
            {
                if (nivel[i] < 0) continue;
                suma[nivel[i]] += puntos[i] * escala;
                cuantos[nivel[i]]++;
            }
            List<Vector3> r = new List<Vector3>();
            for (int i = 0; i <= tope; i++) if (cuantos[i] > 1) r.Add(suma[i] / cuantos[i]);
            int n = r.Count;
            if (n < 4) return r;
            // Los cabos se meten un poco más bajo el macuto.
            r.Insert(0, r[0] + (r[0] - r[1]).normalized * 0.02f);
            r.Add(r[n] + (r[n] - r[n - 1]).normalized * 0.02f);
            return r;
        }

        private static int[] Niveles(int cuantos, List<Cara> caras, int desde)
        {
            int[] nivel = new int[cuantos];
            for (int i = 0; i < cuantos; i++) nivel[i] = -1;
            nivel[desde] = 0;
            for (int paso = 0, sigue = 1; sigue > 0; paso++)
            {
                sigue = 0;
                foreach (Cara c in caras)
                {
                    if (nivel[c.A] != paso && nivel[c.B] != paso && nivel[c.C] != paso) continue;
                    if (nivel[c.A] < 0) { nivel[c.A] = paso + 1; sigue++; }
                    if (nivel[c.B] < 0) { nivel[c.B] = paso + 1; sigue++; }
                    if (nivel[c.C] < 0) { nivel[c.C] = paso + 1; sigue++; }
                }
            }
            return nivel;
        }

        /// <summary>Línea de una correa terciada, que da la vuelta entera: el medio de lo que hay en cada ángulo.</summary>
        private static List<Vector3> LineaCerrada(List<Vector3> puntos, float escala)
        {
            Vector3 alto = puntos[0], bajo = puntos[0];
            foreach (Vector3 p in puntos) { if (p.z > alto.z) alto = p; if (p.z < bajo.z) bajo = p; }
            Vector3 centro = (alto + bajo) * 0.5f, u = new Vector3(alto.x - bajo.x, 0f, alto.z - bajo.z).normalized;
            centro.y = 0f;
            const int Trozos = 28;
            Vector3[] suma = new Vector3[Trozos];
            int[] cuantos = new int[Trozos];
            foreach (Vector3 p in puntos)
            {
                int k = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(-p.y, Vector3.Dot(p - centro, u)) / (Mathf.PI * 2f), 1f) * Trozos) % Trozos;
                suma[k] += p * escala;
                cuantos[k]++;
            }
            List<Vector3> r = new List<Vector3>();
            for (int k = 0; k < Trozos; k++) if (cuantos[k] > 1) r.Add(suma[k] / cuantos[k]);
            return r;
        }

        private static List<Vector3> Repartir(List<Vector3> linea, float paso, bool cerrada)
        {
            List<Vector3> r = new List<Vector3>();
            int tramos = cerrada ? linea.Count : linea.Count - 1;
            float total = 0f;
            for (int i = 0; i < tramos; i++) total += (linea[(i + 1) % linea.Count] - linea[i]).magnitude;
            int n = Mathf.Max(4, Mathf.RoundToInt(total / paso));
            float cada = total / n, van = 0f;
            for (int i = 0; i < tramos; i++)
            {
                Vector3 a = linea[i], b = linea[(i + 1) % linea.Count];
                float largo = (b - a).magnitude;
                while (r.Count < n && r.Count * cada <= van + largo + 1e-6f) r.Add(Vector3.Lerp(a, b, (r.Count * cada - van) / Mathf.Max(1e-6f, largo)));
                van += largo;
            }
            if (!cerrada) r.Add(linea[linea.Count - 1]);
            return r;
        }

        /// <summary>
        /// Manta enrollada y terciada, del hombro izquierdo a la cadera derecha: un rollo atado que descansa en la guerrera. El del
        /// modelo pasaba por dentro del hombro y, empujado hacia fuera, quedaba en una lámina rota.
        /// </summary>
        private static void Enrollar(List<Vector3> puntos, List<BoneWeight> pesos, bool conPesos, List<Cara> caras, Mesh ropa, float escala)
        {
            const int Vueltas = 72, Lados = 14;
            const float Radio = 0.036f;
            Vector3 hombro = new Vector3(0.105f, 0f, 1.49f), cadera = new Vector3(-0.19f, 0f, 1.0f);
            Vector3 centro = (hombro + cadera) * 0.5f, u = (hombro - cadera).normalized, frente = Vector3.down, lado = Vector3.Cross(u, frente).normalized;
            Vector3[] tela = ropa.vertices;
            float[] lejos = new float[Vueltas];
            foreach (Vector3 t in tela)
            {
                Vector3 q = t * escala - centro;
                // Las mangas quedan fuera; el resto cuenta si el rollo pasa por encima.
                if (Mathf.Abs(t.x * escala) > 0.215f || Mathf.Abs(Vector3.Dot(q, lado)) > Radio * 0.8f) continue;
                float a = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(q, frente), Vector3.Dot(q, u)) / (Mathf.PI * 2f), 1f) * Vueltas, r = new Vector2(Vector3.Dot(q, frente), Vector3.Dot(q, u)).magnitude;
                for (int k = -1; k <= 2; k++)
                {
                    int i = (Mathf.FloorToInt(a) + k + Vueltas) % Vueltas;
                    lejos[i] = Mathf.Max(lejos[i], r);
                }
            }
            // Tensa: va recta por encima de los huecos y no se mete en ellos.
            Vector2[] linea = new Vector2[Vueltas];
            for (int i = 0; i < Vueltas; i++)
            {
                float a = i * Mathf.PI * 2f / Vueltas;
                linea[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * lejos[i];
            }
            for (int vuelta = 0; vuelta < 24; vuelta++)
            {
                Vector2[] nueva = new Vector2[Vueltas];
                for (int i = 0; i < Vueltas; i++)
                {
                    Vector2 m = (linea[(i + Vueltas - 1) % Vueltas] + linea[(i + 1) % Vueltas]) * 0.5f;
                    nueva[i] = m.magnitude > linea[i].magnitude ? m : Vector2.Lerp(linea[i], m, vuelta < 20 ? 0.1f : 0.4f);
                }
                linea = nueva;
            }
            List<Vector3> antes = new List<Vector3>(puntos);
            List<BoneWeight> suyos = new List<BoneWeight>(pesos);
            int sub = caras.Count > 0 ? caras[0].Sub : 0;
            puntos.Clear();
            pesos.Clear();
            caras.Clear();
            for (int i = 0; i < Vueltas; i++)
            {
                Vector2 t = (linea[(i + 1) % Vueltas] - linea[(i + Vueltas - 1) % Vueltas]).normalized, n = new Vector2(t.y, -t.x);
                if (Vector2.Dot(n, linea[i]) < 0f) n = -n;
                Vector3 sale = u * n.x + frente * n.y;
                // Tres ataduras y el bulto desigual de la lana.
                float atada = 0f;
                foreach (int k in new[] { 7, 27, 63 }) atada = Mathf.Max(atada, Mathf.Exp(-(i - k) * (i - k) / 1.6f));
                float grueso = Radio * (1f - 0.2f * atada + 0.035f * Mathf.Sin(i * 1.1f) + 0.03f * Mathf.Sin(i * 0.47f + 1f));
                Vector3 eje = centro + u * linea[i].x + frente * linea[i].y + sale * (Radio * 0.8f);
                BoneWeight w = new BoneWeight();
                if (conPesos)
                {
                    float mejor = float.MaxValue;
                    for (int k = 0; k < antes.Count; k++)
                    {
                        float d = (antes[k] * escala - eje).sqrMagnitude;
                        if (d < mejor) { mejor = d; w = suyos[k]; }
                    }
                }
                for (int k = 0; k < Lados; k++)
                {
                    float a = k * Mathf.PI * 2f / Lados;
                    // La vuelta de la manta deja un surco a lo largo.
                    float r = grueso * (1f - 0.1f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 60f) / 16f, 2f)));
                    puntos.Add((eje + (lado * Mathf.Cos(a) + sale * (Mathf.Sin(a) * 0.9f)) * r) / escala);
                    if (conPesos) pesos.Add(w);
                }
            }
            Vector3 medio = Vector3.zero;
            for (int k = 0; k < Lados; k++) medio += puntos[k] / Lados;
            bool alReves = Vector3.Dot(Vector3.Cross(puntos[1] - puntos[0], puntos[Lados] - puntos[0]), puntos[0] - medio) < 0f;
            for (int i = 0; i < Vueltas; i++)
                for (int k = 0; k < Lados; k++)
                {
                    int a = i * Lados + k, b = i * Lados + (k + 1) % Lados, c = (i + 1) % Vueltas * Lados + k, d = (i + 1) % Vueltas * Lados + (k + 1) % Lados;
                    caras.Add(new Cara { A = a, B = alReves ? c : b, C = alReves ? b : c, Sub = sub });
                    caras.Add(new Cara { A = b, B = alReves ? c : d, C = alReves ? d : c, Sub = sub });
                }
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
                    cuanto = Cresta(fase) * 0.005f * donde * Mathf.InverseLerp(0.24f, 0.31f, ax);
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
                    cuanto = Cresta(fase) * 0.0055f * donde * Mathf.InverseLerp(1.0f, 0.92f, q.z);
                }
                if (fuera.sqrMagnitude > 1e-6f) puntos[i] += fuera.normalized * (cuanto / escala);
            }
        }

        private static float Campana(float x, float centro, float ancho) { x = (x - centro) / ancho; return Mathf.Exp(-x * x); }

        private static float Vuelta(int parte) { return parte == 0 ? 0.92f : 0.46f; }

        /// <summary>Sitio en el patrón, en metros: 0 tronco, 1 manga, 2 y 3 perneras.</summary>
        private static Vector2 Patron(Vector3 q, ref int parte, bool decide, out float giro)
        {
            if (decide) parte = Mathf.Abs(q.x) > 0.235f && q.z > 1.2f ? 1 : q.z < 0.86f ? q.x < 0f ? 2 : 3 : 0;
            if (parte == 1)
            {
                giro = Mathf.Atan2(q.z - 1.435f, q.y);
                return new Vector2(q.x + 3f, giro / (Mathf.PI * 2f) * Vuelta(1));
            }
            float cx = parte == 0 ? 0f : parte == 2 ? -0.095f : 0.095f, x = q.x - cx;
            giro = Mathf.Atan2(q.y, x);
            // Por encima del hombro la tela se tumba: cuenta lo que se acerca al cuello.
            float hombro = parte == 0 ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 1.44f, q.z)) : 0f;
            return new Vector2(giro / (Mathf.PI * 2f) * Vuelta(parte) + parte * 0.31f, q.z - hombro * Mathf.Sqrt(x * x + q.y * q.y) * 0.9f);
        }

        /// <summary>
        /// Quita los planos del modelo sin encogerlo (una pasada hacia dentro y otra hacia fuera). Solo piezas grandes: botones y
        /// bolsillos se quedan como están, y los bordes no se mueven.
        /// </summary>
        private static void Alisar(List<Vector3> puntos, List<Cara> caras, int vueltas, float minimo)
        {
            int n = puntos.Count;
            int[] jefe = new int[n];
            for (int i = 0; i < n; i++) jefe[i] = i;
            System.Func<int, int> raiz = i => { while (jefe[i] != i) i = jefe[i] = jefe[jefe[i]]; return i; };
            Dictionary<long, int> usos = new Dictionary<long, int>();
            foreach (Cara c in caras)
                for (int k = 0; k < 3; k++)
                {
                    int a = Esquina(c, k), b = Esquina(c, (k + 1) % 3), u;
                    jefe[raiz(a)] = raiz(b);
                    usos.TryGetValue(Clave(a, b), out u);
                    usos[Clave(a, b)] = u + 1;
                }
            Dictionary<int, Bounds> talla = new Dictionary<int, Bounds>();
            for (int i = 0; i < n; i++)
            {
                Bounds b;
                int r = raiz(i);
                if (!talla.TryGetValue(r, out b)) b = new Bounds(puntos[i], Vector3.zero);
                b.Encapsulate(puntos[i]);
                talla[r] = b;
            }
            bool[] quieto = new bool[n];
            for (int i = 0; i < n; i++) { Vector3 s = talla[raiz(i)].size; quieto[i] = Mathf.Max(s.x, Mathf.Max(s.y, s.z)) < minimo; }
            foreach (KeyValuePair<long, int> u in usos)
                if (u.Value == 1) quieto[(int)(u.Key >> 32)] = quieto[(int)(u.Key & 0xffffffffL)] = true;
            Vector3[] suma = new Vector3[n];
            int[] cuantos = new int[n];
            for (int v = 0; v < vueltas * 2; v++)
            {
                System.Array.Clear(suma, 0, n);
                System.Array.Clear(cuantos, 0, n);
                foreach (long k in usos.Keys)
                {
                    int a = (int)(k >> 32), b = (int)(k & 0xffffffffL);
                    suma[a] += puntos[b];
                    suma[b] += puntos[a];
                    cuantos[a]++;
                    cuantos[b]++;
                }
                float f = v % 2 == 0 ? 0.5f : -0.52f;
                for (int i = 0; i < n; i++) if (!quieto[i] && cuantos[i] > 0) puntos[i] += (suma[i] / cuantos[i] - puntos[i]) * f;
            }
        }

        /// <summary>Lomo y valle redondos, de -0,3 a 0,9: con el lomo afilado la malla no daba para tanto y salían escamas.</summary>
        private static float Cresta(float fase) { return 0.3f + 0.6f * Mathf.Sin(fase); }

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
            List<Cara> caras, int subs, float corte, Matrix4x4 aMetros, bool suelo, List<float> pintura, List<float> vello, bool peso, bool casco = false, float tela = 0f)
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
            // Casco y gorra: la textura se abre desde la coronilla, sin costuras. En caja, medio casco salía de otro tono.
            Vector3 centro = new Vector3((min.x + max.x) * 0.5f, Mathf.Lerp(min.y, max.y, 0.25f), (min.z + max.z) * 0.5f);
            float bola = (max.x - min.x + max.z - min.z) * 0.23f;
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
                if (casco) eje = 1;
                int eu = (eje + 1) % 3, ev = (eje + 2) % 3;
                if (talla[ev] > talla[eu]) { int x = eu; eu = ev; ev = x; }
                Vector3 du = Vector3.zero, dv = Vector3.zero;
                du[eu] = 1f;
                dv[ev] = 1f;
                du = vuelta.MultiplyVector(du);
                dv = vuelta.MultiplyVector(dv);
                // La ropa se abre como un patrón: tronco, mangas y perneras, cada uno enrollado. En caja, cada cara iba por su lado y salían facetas.
                int parte = 0;
                float giroCara = 0f;
                Vector3 centroCara = (puntos[caras[f].A] + puntos[caras[f].B] + puntos[caras[f].C]) / 3f;
                if (tela > 0f) Patron(centroCara * tela, ref parte, true, out giroCara);
                for (int k = 0; k < 3; k++)
                {
                    int p = Esquina(caras[f], k);
                    Vector3 nn = esquina[f * 3 + k];
                    Vector3Int q = Vector3Int.RoundToInt(nn * 500f);
                    Vector2 suya = Vector2.zero;
                    if (tela > 0f)
                    {
                        float giro;
                        suya = Patron(puntos[p] * tela, ref parte, false, out giro);
                        float salto = giro - giroCara > Mathf.PI ? -1f : giro - giroCara < -Mathf.PI ? 1f : 0f;
                        if (parte == 1) suya.y += salto * Vuelta(parte); else suya.x += salto * Vuelta(parte);
                        eje = parte * 10 + (int)salto + 5;
                        du = parte == 1 ? Vector3.right : new Vector3(-Mathf.Sin(giroCara), Mathf.Cos(giroCara), 0f);
                        dv = parte == 1 ? new Vector3(0f, -Mathf.Sin(giroCara), Mathf.Cos(giroCara)) : Vector3.forward;
                    }
                    string clave = p + "/" + eje + "/" + q.x + "/" + q.y + "/" + q.z;
                    int id;
                    if (!hechos.TryGetValue(clave, out id))
                    {
                        hechos[clave] = id = v.Count;
                        v.Add(puntos[p]);
                        n.Add(nn);
                        Vector2 abre = Vector2.zero;
                        if (casco)
                        {
                            Vector3 h = metros[p] - centro;
                            Vector2 llano = new Vector2(h.x, h.z), hacia = llano.sqrMagnitude > 1e-10f ? llano.normalized : Vector2.right;
                            float cae = Mathf.Atan2(llano.magnitude, h.y);
                            abre = hacia * (cae * bola);
                            Vector3 baja = new Vector3(Mathf.Cos(cae) * hacia.x, -Mathf.Sin(cae), Mathf.Cos(cae) * hacia.y), gira = new Vector3(-hacia.y, 0f, hacia.x);
                            du = vuelta.MultiplyVector(baja * hacia.x - gira * hacia.y);
                            dv = vuelta.MultiplyVector(baja * hacia.y + gira * hacia.x);
                        }
                        Vector3 t = du - nn * Vector3.Dot(du, nn);
                        t = t.sqrMagnitude > 1e-12f ? t.normalized : Vector3.Cross(nn, dv).normalized;
                        tan.Add(new Vector4(t.x, t.y, t.z, Vector3.Dot(Vector3.Cross(nn, t), dv) < 0f ? -1f : 1f));
                        uv.Add(tela > 0f ? suya : casco ? abre : new Vector2(metros[p][eu], metros[p][ev]));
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