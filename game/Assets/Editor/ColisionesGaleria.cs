using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Paredes reales de los edificios de la galería para el núcleo. Corta cada modelo a 0,5, 1,0 y 1,5 m sobre su
    /// cota cero, marca en una rejilla de 0,25 m lo que corta, quita las hojas de puerta y une las casillas en
    /// rectángulos. Así se entra por las puertas, en los patios, corrales y pasadizos que el modelo deja abiertos.
    /// tools/galeria_fbx.py hace lo mismo sin abrir Unity.
    /// Escribe Resources/Galeria/colisiones_edificios.txt:
    ///   P|clave|alto(1)/bajo(0)|x0|y0|x1|y1   pared en metros del escenario respecto al centro del modelo, sin girar
    ///   H|clave|x0|y0|z0|x1|y1|z1            caja de una hoja de puerta en el espacio del modelo: la vista la quita
    /// </summary>
    public static class ColisionesGaleria
    {
        private const string Carpeta = "Assets/Resources/Galeria/Edificios";
        private const string Salida = "Assets/Resources/Galeria/colisiones_edificios.txt";
        private const float Celda = 0.25f;
        /// <summary>Lo que sobresale de la hoja un herraje suyo: el margen con que la vista la quita.</summary>
        private const float Herraje = 0.03f;
        /// <summary>Un canto se recorta a la obra si sobra más que esto.</summary>
        private const float Ajuste = 0.03f;
        private static readonly float[] Cortes = { 0.5f, 1.0f, 1.5f };

        [MenuItem("Frente 1936/Galería/Generar colisiones de edificios")]
        public static void Generar()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder o = new StringBuilder();
            o.Append("# Generado por ColisionesGaleria.Generar: no editar a mano.\n");
            List<string> rutas = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Carpeta })) rutas.Add(AssetDatabase.GUIDToAssetPath(guid));
            rutas.Sort(System.StringComparer.Ordinal);
            int total = 0;
            foreach (string ruta in rutas)
            {
                string clave = Path.GetFileNameWithoutExtension(ruta);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (prefab == null) continue;
                GameObject g = Object.Instantiate(prefab);
                try
                {
                    total += Modelo(clave, g, o, inv);
                }
                finally
                {
                    Object.DestroyImmediate(g);
                }
            }
            File.WriteAllText(Salida, o.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(Salida);
            Debug.Log("Frente 1936: colisiones de " + rutas.Count + " modelos, " + total + " paredes.");
        }

        private struct Tri { public Vector3 A, B, C; public int Comp; }

        private static int Modelo(string clave, GameObject g, StringBuilder o, CultureInfo inv)
        {
            Transform root = g.transform;
            Renderer[] renderers = g.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return 0;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

            // El suelo del modelo es su cota cero, la misma en que lo apoya la vista; el andén o un canal bajan de ahí.
            float suelo = root.position.y;

            // Triángulos en espacio de mundo (el modelo está en el origen sin girar) y piezas conexas.
            List<Tri> tris = new List<Tri>();
            List<Bounds> piezas = new List<Bounds>();
            List<bool> hojaPorNombre = new List<bool>();
            List<bool> obraFija = new List<bool>(), tablero = new List<bool>();
            List<Bounds> hojas = new List<Bounds>(), macizos = new List<Bounds>();
            foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                string nombre = mf.gameObject.name.ToLowerInvariant();
                bool hoja = nombre.Contains("hoja") || nombre.Contains("porton") || nombre.Contains("portón") || nombre.Contains("cancela") || nombre.Contains("portillo");
                // Los pilares y marcos llevan el nombre de su puerta, pero son obra: se quedan y hacen de pared.
                bool obra = nombre.Contains("pilar") || nombre.Contains("marco");
                if (obra) hoja = false;
                // Una hoja con nombre propio, o sus herrajes, es una sola pieza aunque la malla venga en tablas sueltas:
                // si se miran una a una, los travesaños quedan de pared invisible en mitad de la puerta.
                if (!obra && m.vertices.Length > 0 && (nombre.Contains("hoja") || nombre.Contains("herraje")))
                {
                    Vector3 o0 = mf.transform.TransformPoint(m.vertices[0]);
                    Bounds entera = new Bounds(o0, Vector3.zero);
                    foreach (Vector3 q in m.vertices) entera.Encapsulate(mf.transform.TransformPoint(q));
                    if (entera.min.y - suelo <= 0.45f && entera.size.y >= 1.2f)
                    {
                        if (nombre.Contains("hoja"))
                        {
                            CajaHoja(clave, root, entera, o, inv);
                            hojas.Add(entera);
                        }
                        continue;
                    }
                }
                Vector3[] v = m.vertices;
                int[] t = m.triangles;
                Vector3[] w = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) w[i] = mf.transform.TransformPoint(v[i]);
                if (nombre.Contains("contencion") && w.Length > 0)
                {
                    // Terraplén: lleno por dentro.
                    Bounds t0 = new Bounds(w[0], Vector3.zero);
                    foreach (Vector3 q in w) t0.Encapsulate(q);
                    if (t0.size.y > 1.8f) macizos.Add(t0);
                }
                // Unión de vértices por posición (1 mm) para hallar piezas conexas dentro de una misma malla.
                Dictionary<long, int> soldado = new Dictionary<long, int>();
                int[] id = new int[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    long k = ((long)Mathf.RoundToInt(w[i].x * 1000f) * 73856093L) ^ ((long)Mathf.RoundToInt(w[i].y * 1000f) * 19349663L) ^ ((long)Mathf.RoundToInt(w[i].z * 1000f) * 83492791L);
                    int j;
                    if (!soldado.TryGetValue(k, out j)) { j = soldado.Count; soldado[k] = j; }
                    id[i] = j;
                }
                int[] padre = new int[soldado.Count];
                for (int i = 0; i < padre.Length; i++) padre[i] = i;
                System.Func<int, int> raiz = null;
                raiz = x => { while (padre[x] != x) { padre[x] = padre[padre[x]]; x = padre[x]; } return x; };
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = raiz(id[t[i]]), c = raiz(id[t[i + 1]]), d = raiz(id[t[i + 2]]);
                    padre[c] = a; padre[raiz(d)] = raiz(a);
                }
                Dictionary<int, int> comp = new Dictionary<int, int>();
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int r = raiz(id[t[i]]);
                    int ci;
                    if (!comp.TryGetValue(r, out ci))
                    {
                        ci = piezas.Count;
                        comp[r] = ci;
                        piezas.Add(new Bounds(w[t[i]], Vector3.zero));
                        hojaPorNombre.Add(hoja);
                        obraFija.Add(obra);
                        tablero.Add(nombre.Contains("madera"));
                    }
                    Bounds pb = piezas[ci];
                    pb.Encapsulate(w[t[i]]); pb.Encapsulate(w[t[i + 1]]); pb.Encapsulate(w[t[i + 2]]);
                    piezas[ci] = pb;
                    tris.Add(new Tri { A = w[t[i]], B = w[t[i + 1]], C = w[t[i + 2]], Comp = ci });
                }
            }

            // Hojas de puerta: por nombre o por forma (losa vertical fina, de 1,6 a 3,2 m, que arranca del suelo).
            bool[] esHoja = new bool[piezas.Count];
            for (int i = 0; i < piezas.Count; i++)
            {
                Bounds p = piezas[i];
                float alto = p.size.y, fino = Mathf.Min(p.size.x, p.size.z), ancho = Mathf.Max(p.size.x, p.size.z);
                // Una hoja mide de 1,6 a 2,7 m y como mucho 1,8 m de ancho: los tabiques llegan al techo y no se quitan.
                esHoja[i] = alto >= 1.6f && alto <= 2.7f && fino <= 0.3f && ancho >= 0.6f && ancho <= 1.8f && p.min.y - suelo <= 0.45f;
                if (hojaPorNombre[i] && p.min.y - suelo <= 0.45f && alto >= 1.2f) esHoja[i] = true;
                // Portón de pajar: un solo tablero de 3 m con las dos hojas pintadas.
                if (tablero[i] && p.min.y - suelo <= 0.45f && fino <= 0.12f && ancho >= 2.5f && ancho <= 3.1f && alto >= 2.3f && alto <= 2.9f) esHoja[i] = true;
                if (obraFija[i]) esHoja[i] = false;
                if (!esHoja[i]) continue;
                CajaHoja(clave, root, p, o, inv);
                hojas.Add(p);
            }
            // El cerrojo y los clavos se van con su hoja: si no, quedan de poste invisible en mitad de la puerta.
            for (int i = 0; i < piezas.Count; i++)
                foreach (Bounds h in hojas)
                {
                    Bounds caja = h;
                    caja.Expand(2f * Herraje);
                    if (caja.Contains(piezas[i].min) && caja.Contains(piezas[i].max)) esHoja[i] = true;
                }

            // Rejilla en planta sobre la caja del modelo.
            float x0 = b.min.x - Celda, z0 = b.min.z - Celda;
            int nx = Mathf.CeilToInt((b.size.x + 2 * Celda) / Celda), nz = Mathf.CeilToInt((b.size.z + 2 * Celda) / Celda);
            bool[] alta = new bool[nx * nz], baja = new bool[nx * nz];
            // Lo que la obra ocupa de verdad en cada celda: x0, z0, x1, z1.
            Vector4[] obraReal = new Vector4[nx * nz];
            for (int i = 0; i < obraReal.Length; i++) obraReal[i] = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            foreach (Tri tr in tris)
            {
                if (esHoja[tr.Comp]) continue;
                for (int k = 0; k < Cortes.Length; k++)
                {
                    float y = suelo + Cortes[k];
                    Vector3 p, q;
                    if (!Corte(tr, y, out p, out q)) continue;
                    bool[] marca = k == 0 ? baja : alta;
                    float largo = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z));
                    int pasos = Mathf.Max(1, Mathf.CeilToInt(largo / 0.05f));
                    for (int s = 0; s <= pasos; s++)
                    {
                        Vector3 e = Vector3.Lerp(p, q, s / (float)pasos);
                        int cx = Mathf.FloorToInt((e.x - x0) / Celda), cz = Mathf.FloorToInt((e.z - z0) / Celda);
                        if (cx < 0 || cz < 0 || cx >= nx || cz >= nz) continue;
                        marca[cz * nx + cx] = true;
                        Vector4 u = obraReal[cz * nx + cx];
                        obraReal[cz * nx + cx] = new Vector4(Mathf.Min(u.x, e.x), Mathf.Min(u.y, e.z), Mathf.Max(u.z, e.x), Mathf.Max(u.w, e.z));
                    }
                }
            }
            foreach (Bounds t0 in macizos)
                for (int z = Mathf.FloorToInt((t0.min.z + 0.01f - z0) / Celda); z <= Mathf.FloorToInt((t0.max.z - 0.01f - z0) / Celda); z++)
                    for (int x = Mathf.FloorToInt((t0.min.x + 0.01f - x0) / Celda); x <= Mathf.FloorToInt((t0.max.x - 0.01f - x0) / Celda); x++)
                        alta[z * nx + x] = true;
            bool[] lleno = new bool[nx * nz];
            for (int i = 0; i < baja.Length; i++)
            {
                if (alta[i]) baja[i] = false;
                lleno[i] = alta[i] || baja[i];
            }
            int n = Rectangulos(clave, alta, true, lleno, obraReal, nx, nz, x0, z0, b, o, inv);
            n += Rectangulos(clave, baja, false, lleno, obraReal, nx, nz, x0, z0, b, o, inv);
            return n;
        }

        private static void CajaHoja(string clave, Transform root, Bounds p, StringBuilder o, CultureInfo inv)
        {
            Vector3 lo = root.InverseTransformPoint(p.min), hi = root.InverseTransformPoint(p.max);
            Vector3 mn = Vector3.Min(lo, hi), mx = Vector3.Max(lo, hi);
            o.Append("H|").Append(clave);
            foreach (float f in new[] { mn.x, mn.y, mn.z, mx.x, mx.y, mx.z }) o.Append('|').Append(f.ToString("0.###", inv));
            o.Append('\n');
        }

        /// <summary>Segmento en que el plano horizontal y corta al triángulo.</summary>
        private static bool Corte(Tri t, float y, out Vector3 p, out Vector3 q)
        {
            p = q = Vector3.zero;
            Vector3[] v = { t.A, t.B, t.C };
            List<Vector3> pts = new List<Vector3>(2);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = v[i], c = v[(i + 1) % 3];
                if ((a.y - y) * (c.y - y) > 0f || Mathf.Approximately(a.y, c.y)) continue;
                float f = (y - a.y) / (c.y - a.y);
                if (f < 0f || f > 1f) continue;
                pts.Add(Vector3.Lerp(a, c, f));
            }
            if (pts.Count < 2) return false;
            p = pts[0];
            q = pts[1];
            return true;
        }

        /// <summary>Une casillas marcadas en rectángulos (barrido codicioso) y los escribe en metros del escenario.</summary>
        private static int Rectangulos(string clave, bool[] m, bool alto, bool[] lleno, Vector4[] obraReal, int nx, int nz, float x0, float z0, Bounds b, StringBuilder o, CultureInfo inv)
        {
            bool[] hecho = new bool[m.Length];
            int n = 0;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    if (!m[z * nx + x] || hecho[z * nx + x]) continue;
                    int x1 = x;
                    while (x1 + 1 < nx && m[z * nx + x1 + 1] && !hecho[z * nx + x1 + 1]) x1++;
                    int z1 = z;
                    while (z1 + 1 < nz)
                    {
                        bool fila = true;
                        for (int k = x; k <= x1; k++) if (!m[(z1 + 1) * nx + k] || hecho[(z1 + 1) * nx + k]) { fila = false; break; }
                        if (!fila) break;
                        z1++;
                    }
                    for (int zz = z; zz <= z1; zz++) for (int k = x; k <= x1; k++) hecho[zz * nx + k] = true;
                    // Unity (x, z) → escenario (x, -z), respecto al centro de la caja del modelo.
                    float ux0 = x0 + x * Celda, ux1 = x0 + (x1 + 1) * Celda;
                    float uz0 = z0 + z * Celda, uz1 = z0 + (z1 + 1) * Celda;
                    // La celda redondea hacia fuera y se come las puertas: los cantos que dan a un hueco vuelven a la obra.
                    Vector4 u = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
                    bool oeste = true, este = true, sur = true, norte = true;
                    for (int zz = z; zz <= z1; zz++)
                    {
                        if (x > 0 && lleno[zz * nx + x - 1]) oeste = false;
                        if (x1 + 1 < nx && lleno[zz * nx + x1 + 1]) este = false;
                    }
                    for (int k = x; k <= x1; k++)
                    {
                        if (z > 0 && lleno[(z - 1) * nx + k]) sur = false;
                        if (z1 + 1 < nz && lleno[(z1 + 1) * nx + k]) norte = false;
                    }
                    for (int zz = z; zz <= z1; zz++)
                        for (int k = x; k <= x1; k++)
                        {
                            Vector4 c = obraReal[zz * nx + k];
                            u = new Vector4(Mathf.Min(u.x, c.x), Mathf.Min(u.y, c.y), Mathf.Max(u.z, c.z), Mathf.Max(u.w, c.w));
                        }
                    if (u.x <= u.z)
                    {
                        if (oeste && Mathf.Abs(u.x - ux0) > Ajuste) ux0 = u.x;
                        if (este && Mathf.Abs(u.z - ux1) > Ajuste) ux1 = u.z;
                        if (sur && Mathf.Abs(u.y - uz0) > Ajuste) uz0 = u.y;
                        if (norte && Mathf.Abs(u.w - uz1) > Ajuste) uz1 = u.w;
                    }
                    // Ni una lámina: la rejilla del núcleo necesita algo de grueso.
                    if (ux1 - ux0 < 0.1f) { float h = (ux0 + ux1) / 2f; ux0 = h - 0.05f; ux1 = h + 0.05f; }
                    if (uz1 - uz0 < 0.1f) { float h = (uz0 + uz1) / 2f; uz0 = h - 0.05f; uz1 = h + 0.05f; }
                    float sx0 = ux0 - b.center.x, sx1 = ux1 - b.center.x;
                    float sy0 = -(uz1 - b.center.z), sy1 = -(uz0 - b.center.z);
                    o.Append("P|").Append(clave).Append('|').Append(alto ? '1' : '0');
                    foreach (float f in new[] { sx0, sy0, sx1, sy1 }) o.Append('|').Append(f.ToString("0.###", inv));
                    o.Append('\n');
                    n++;
                }
            return n;
        }
    }
}
