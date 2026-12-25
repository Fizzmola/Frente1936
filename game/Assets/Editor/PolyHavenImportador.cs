using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Prepara para el juego los recursos CC0 que baja tools/recursos/descargar_polyhaven.py: reduce los modelos, junta oclusión,
    /// aspereza y altura en una imagen y pasa los cielos HDR a la franja que se ve. Escribe en Resources; los originales no se guardan.
    /// Unity.exe -batchmode -quit -projectPath game -executeMethod Frente.Editor.PolyHavenImportador.Todo -poly CARPETA
    /// </summary>
    public static class PolyHavenImportador
    {
        private const string Paso = "Assets/ZZ_poly", Foto = "Assets/Resources/Foto/", Poli = "Assets/Resources/Poli/", Cielo = "Assets/Resources/Cielo/";

        public static void Todo()
        {
            string[] a = Environment.GetCommandLineArgs();
            string de = a[Array.IndexOf(a, "-poly") + 1];
            foreach (string d in new[] { Paso, Poli, Cielo }) Directory.CreateDirectory(d);
            try
            {
                Superficie(de, "rustic_stone_wall", "piedra_v2", 2048, 0.53f, 0.85f);
                Superficie(de, "cobblestone_floor_08", "canto_v2", 2048, 0.42f, 0.8f);
                Superficie(de, "burned_ground_01", "quemado_v2", 1024, 0.24f, 0.8f);
                Superficie(de, "rubble", "cascotes_v2", 2048, 0.44f, 0.9f);
                Superficie(de, "brown_mud_leaves_01", "barro_v2", 2048, 0.36f, 0.3f);
                Modelo(de, "old_military_crate", "caja_guerra", 500, 1);
                Modelo(de, "old_military_crate", "caja_abierta", 700, -1);
                Modelo(de, "wooden_crate_01", "caja_madera", 600);
                Modelo(de, "wine_barrel_01", "tonel", 800);
                Modelo(de, "dead_tree_trunk", "tronco", 900);
                Modelo(de, "rock_face_01", "penasco", 450);
                Techo(de, "fouriesburg_mountain_cloudy", "despejado");
                Techo(de, "overcast_soil_puresky", "cubierto");
                Techo(de, "farm_sunset", "atardecer");
                Techo(de, "rogland_moonlit_night", "noche");
            }
            finally { AssetDatabase.DeleteAsset(Paso); }
            AssetDatabase.Refresh();
            foreach (string f in Directory.GetFiles(Cielo, "*.jpg"))
            {
                TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
                t.maxTextureSize = 4096;
                t.mipmapEnabled = false;
                t.wrapModeU = TextureWrapMode.Repeat;
                t.wrapModeV = TextureWrapMode.Clamp;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
            }
            Debug.Log("[POLY] fin");
        }

        private static Texture2D Abre(string file, int lado)
        {
            string at = Paso + "/" + Path.GetFileName(Path.GetDirectoryName(file)) + "_" + Path.GetFileName(file);
            File.Copy(file, at, true);
            AssetDatabase.ImportAsset(at, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter t = (TextureImporter)AssetImporter.GetAtPath(at);
            // Números tal cual: el juego trabaja con los valores de la imagen.
            t.sRGBTexture = !file.EndsWith(".exr");
            t.isReadable = true;
            t.mipmapEnabled = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.maxTextureSize = lado;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(at);
        }

        private static void Guarda(string at, int w, int h, Color[] px, int calidad)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.SetPixels(px);
            File.WriteAllBytes(at, t.EncodeToJPG(calidad));
            UnityEngine.Object.DestroyImmediate(t);
        }

        /// <summary>Color con la luz media pedida: así casa con las demás superficies del pueblo.</summary>
        private static Color[] Entona(Color[] px, float media, float viveza)
        {
            double s = 0;
            foreach (Color c in px) s += c.r * 0.3 + c.g * 0.59 + c.b * 0.11;
            float gana = media / (float)(s / px.Length);
            for (int i = 0; i < px.Length; i++)
            {
                float l = px[i].r * 0.3f + px[i].g * 0.59f + px[i].b * 0.11f;
                px[i] = new Color(Mathf.Clamp01((l + (px[i].r - l) * viveza) * gana), Mathf.Clamp01((l + (px[i].g - l) * viveza) * gana), Mathf.Clamp01((l + (px[i].b - l) * viveza) * gana));
            }
            return px;
        }

        private static void Superficie(string de, string id, string name, int lado, float media, float viveza)
        {
            string d = Path.Combine(de, id) + "/";
            Guarda(Foto + name + ".jpg", lado, lado, Entona(Abre(d + "color.jpg", lado).GetPixels(), media, viveza), 88);
            Guarda(Foto + "n_" + name + ".jpg", lado, lado, Abre(d + "relieve.jpg", lado).GetPixels(), 90);
            int m = lado / 2;
            Color[] o = Abre(d + "oclusion.jpg", m).GetPixels(), r = Abre(d + "aspereza.jpg", m).GetPixels(), h = Abre(d + "altura.jpg", m).GetPixels();
            float lo = 1f, hi = 0f;
            foreach (Color c in h) { lo = Mathf.Min(lo, c.r); hi = Mathf.Max(hi, c.r); }
            for (int i = 0; i < o.Length; i++) o[i] = new Color(o[i].r, r[i].r, (h[i].r - lo) / Mathf.Max(0.01f, hi - lo));
            Guarda(Foto + "m_" + name + ".jpg", m, m, o, 88);
            Debug.Log("[POLY] " + name);
        }

        // ---- modelos -------------------------------------------------------------

        private struct V { public Vector3 P, N; public Vector2 U; }

        private static void Modelo(string de, string id, string name, int caras, int lado = 0)
        {
            string d = Path.Combine(de, id) + "/", at = Paso + "/" + id + ".fbx";
            File.Copy(d + id + ".fbx", at, true);
            AssetDatabase.ImportAsset(at, ImportAssetOptions.ForceSynchronousImport);
            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(at);
            mi.isReadable = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.SaveAndReimport();
            List<V> v = new List<V>();
            List<int> t = new List<int>();
            Dictionary<V, int> ya = new Dictionary<V, int>();
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(at);
            foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 m = f.transform.localToWorldMatrix;
                Vector3[] p = f.sharedMesh.vertices, n = f.sharedMesh.normals;
                Vector2[] u = f.sharedMesh.uv;
                int[] todas = f.sharedMesh.triangles;
                for (int e = 0; e < todas.Length; e++)
                {
                    int k = todas[e];
                    // La caja militar trae dos juntas, una abierta y otra cerrada: cada una es un modelo.
                    if (lado != 0 && m.MultiplyPoint3x4(p[todas[e - e % 3]]).x * lado < 0f) continue;
                    V c = new V { P = m.MultiplyPoint3x4(p[k]), N = m.inverse.transpose.MultiplyVector(n[k]).normalized, U = u[k] };
                    int i;
                    if (!ya.TryGetValue(c, out i)) { ya[c] = i = v.Count; v.Add(c); }
                    t.Add(i);
                }
            }
            int antes = t.Count / 3;
            t = Reduce(v, t, caras);
            Vector3 lo = v[t[0]].P, hi = lo;
            foreach (int i in t) { lo = Vector3.Min(lo, v[i].P); hi = Vector3.Max(hi, v[i].P); }
            Vector3 pie = new Vector3((lo.x + hi.x) / 2f, lo.y, (lo.z + hi.z) / 2f);
            Dictionary<int, int> queda = new Dictionary<int, int>();
            List<V> r = new List<V>();
            for (int i = 0; i < t.Count; i++)
            {
                int k;
                if (!queda.TryGetValue(t[i], out k)) { queda[t[i]] = k = r.Count; r.Add(v[t[i]]); }
                t[i] = k;
            }
            Mesh malla = new Mesh { vertices = r.ConvertAll(x => x.P - pie).ToArray(), normals = r.ConvertAll(x => x.N).ToArray(), uv = r.ConvertAll(x => x.U).ToArray(), triangles = t.ToArray() };
            malla.RecalculateTangents();
            Vector4[] tan = malla.tangents;
            using (BinaryWriter w = new BinaryWriter(File.Create(Poli + name + ".bytes")))
            {
                w.Write(r.Count);
                w.Write(t.Count);
                foreach (float f in new[] { hi.x - lo.x, hi.y - lo.y, hi.z - lo.z }) w.Write(f);
                for (int i = 0; i < r.Count; i++)
                    foreach (float f in new[] { r[i].P.x - pie.x, r[i].P.y - pie.y, r[i].P.z - pie.z, r[i].N.x, r[i].N.y, r[i].N.z, r[i].U.x, r[i].U.y, tan[i].x, tan[i].y, tan[i].z, tan[i].w }) w.Write(f);
                foreach (int i in t) w.Write((ushort)i);
            }
            Debug.Log("[POLY] " + name + ": " + antes + " caras a " + t.Count / 3 + ", " + r.Count + " vértices, mide " + (hi - lo).ToString("0.00"));
            if (lado < 0) return;
            string pre = d + id;
            Guarda(Foto + name + ".jpg", 1024, 1024, Abre(pre + "_diff_2k.jpg", 1024).GetPixels(), 90);
            Guarda(Foto + "n_" + name + ".jpg", 1024, 1024, Abre(pre + "_nor_gl_2k.exr", 1024).GetPixels(), 92);
            Color[] a = Abre(pre + (File.Exists(pre + "_rough_2k.exr") ? "_rough_2k.exr" : "_rough_2k.jpg"), 512).GetPixels();
            for (int i = 0; i < a.Length; i++) a[i] = new Color(1f, a[i].r, 0.5f);
            Guarda(Foto + "m_" + name + ".jpg", 512, 512, a, 88);
        }

        private sealed class Q
        {
            private readonly double[] a = new double[10];
            public void Suma(Vector3 n, double d, double w)
            {
                double[] p = { n.x, n.y, n.z, d };
                for (int i = 0, k = 0; i < 4; i++) for (int j = i; j < 4; j++) a[k++] += p[i] * p[j] * w;
            }
            public void Suma(Q o) { for (int i = 0; i < 10; i++) a[i] += o.a[i]; }
            public double En(Vector3 p)
            {
                double x = p.x, y = p.y, z = p.z;
                return a[0] * x * x + 2 * a[1] * x * y + 2 * a[2] * x * z + 2 * a[3] * x + a[4] * y * y + 2 * a[5] * y * z + 2 * a[6] * y + a[7] * z * z + 2 * a[8] * z + a[9];
            }
        }

        /// <summary>
        /// Pliega aristas de menos a más error, siempre hacia un vértice que ya existe, para no inventar coordenadas de textura.
        /// Un vértice de costura solo se pliega a lo largo de ella: cada copia tiene que encontrar la suya en el otro extremo.
        /// </summary>
        private static List<int> Reduce(List<V> v, List<int> t, int caras)
        {
            Dictionary<Vector3, int> sitio = new Dictionary<Vector3, int>();
            int[] de = new int[v.Count];
            List<List<int>> copias = new List<List<int>>();
            for (int i = 0; i < v.Count; i++)
            {
                int s;
                if (!sitio.TryGetValue(v[i].P, out s)) { sitio[v[i].P] = s = copias.Count; copias.Add(new List<int>()); }
                de[i] = s;
                copias[s].Add(i);
            }
            Q[] q = new Q[copias.Count];
            for (int i = 0; i < q.Length; i++) q[i] = new Q();
            Dictionary<long, int> uso = new Dictionary<long, int>();
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 c = Vector3.Cross(v[t[i + 1]].P - v[t[i]].P, v[t[i + 2]].P - v[t[i]].P);
                float area = c.magnitude;
                if (area < 1e-12f) continue;
                Vector3 n = c / area;
                for (int k = 0; k < 3; k++)
                {
                    q[de[t[i + k]]].Suma(n, -Vector3.Dot(n, v[t[i]].P), area);
                    int a = de[t[i + k]], b = de[t[i + (k + 1) % 3]];
                    long e = (long)Math.Min(a, b) << 32 | (uint)Math.Max(a, b);
                    int u;
                    uso.TryGetValue(e, out u);
                    uso[e] = u + 1;
                }
            }
            // Los bordes abiertos tiran de sus vértices para que el contorno no se encoja.
            for (int i = 0; i < t.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = de[t[i + k]], b = de[t[i + (k + 1) % 3]];
                    if (uso[(long)Math.Min(a, b) << 32 | (uint)Math.Max(a, b)] != 1) continue;
                    Vector3 pa = v[t[i + k]].P, lado = v[t[i + (k + 1) % 3]].P - pa, cara = Vector3.Cross(v[t[i + 1]].P - v[t[i]].P, v[t[i + 2]].P - v[t[i]].P);
                    Vector3 n = Vector3.Cross(lado, cara).normalized;
                    foreach (int s in new[] { a, b }) q[s].Suma(n, -Vector3.Dot(n, pa), lado.sqrMagnitude * 8f);
                }
            for (int vuelta = 0; vuelta < 400 && t.Count / 3 > caras; vuelta++)
            {
                List<int>[] en = new List<int>[copias.Count];
                Dictionary<int, HashSet<int>> junto = new Dictionary<int, HashSet<int>>();
                List<KeyValuePair<double, long>> aristas = new List<KeyValuePair<double, long>>();
                HashSet<long> vistas = new HashSet<long>();
                for (int i = 0; i < t.Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int x = t[i + k], a = de[x];
                        (en[a] = en[a] ?? new List<int>()).Add(i);
                        HashSet<int> h;
                        if (!junto.TryGetValue(x, out h)) junto[x] = h = new HashSet<int>();
                        for (int j = 1; j < 3; j++)
                        {
                            int y = t[i + (k + j) % 3], b = de[y];
                            h.Add(y);
                            if (a == b || !vistas.Add((long)a << 32 | (uint)b)) continue;
                            Vector3 p = v[y].P;
                            aristas.Add(new KeyValuePair<double, long>(Math.Max(0, q[a].En(p) + q[b].En(p)) + 1e-9 * (v[x].P - p).sqrMagnitude, (long)a << 32 | (uint)b));
                        }
                    }
                aristas.Sort((x, y) => x.Key.CompareTo(y.Key));
                bool[] quieto = new bool[copias.Count];
                int sobran = t.Count / 3 - caras, hechas = 0;
                double tope = aristas[Math.Min(aristas.Count - 1, aristas.Count / 6)].Key;
                foreach (KeyValuePair<double, long> e in aristas)
                {
                    if (hechas >= sobran || e.Key > tope && hechas > 0) break;
                    int a = (int)(e.Value >> 32), b = (int)(uint)e.Value;
                    if (quieto[a] || quieto[b]) continue;
                    Dictionary<int, int> va = new Dictionary<int, int>();
                    bool vale = true;
                    foreach (int x in copias[a])
                    {
                        if (!junto.ContainsKey(x)) continue;
                        int y = -1;
                        foreach (int o in copias[b]) if (junto[x].Contains(o)) y = o;
                        if (y < 0) { vale = false; break; }
                        va[x] = y;
                    }
                    if (!vale) continue;
                    Vector3 fin = v[copias[b][0]].P;
                    foreach (int i in en[a])
                    {
                        if (de[t[i]] == b || de[t[i + 1]] == b || de[t[i + 2]] == b) continue;
                        Vector3[] p = { v[t[i]].P, v[t[i + 1]].P, v[t[i + 2]].P };
                        Vector3 n0 = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                        for (int k = 0; k < 3; k++) if (de[t[i + k]] == a) p[k] = fin;
                        Vector3 n1 = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                        if (Vector3.Dot(n0, n1) <= 0.2f * n0.magnitude * n1.magnitude) { vale = false; break; }
                    }
                    if (!vale) continue;
                    foreach (int i in en[a])
                        for (int k = 0; k < 3; k++)
                        {
                            quieto[de[t[i + k]]] = true;
                            int y;
                            if (va.TryGetValue(t[i + k], out y)) t[i + k] = y;
                        }
                    q[b].Suma(q[a]);
                    quieto[a] = quieto[b] = true;
                    hechas += 2;
                }
                if (hechas == 0) break;
                List<int> r = new List<int>(t.Count);
                for (int i = 0; i < t.Count; i += 3)
                    if (de[t[i]] != de[t[i + 1]] && de[t[i + 1]] != de[t[i + 2]] && de[t[i]] != de[t[i + 2]]) { r.Add(t[i]); r.Add(t[i + 1]); r.Add(t[i + 2]); }
                t = r;
            }
            return t;
        }

        // ---- cielos --------------------------------------------------------------

        /// <summary>De la fotografía esférica se guarda lo que hay por encima del horizonte. Dice dónde está su sol o su luna.</summary>
        private static void Techo(string de, string id, string name)
        {
            int w, h;
            float[] px = Hdr(Path.Combine(de, id, id + ".hdr"), out w, out h);
            Func<int, int, float> luz = (x, y) => { int k = (y * w + x) * 3; return px[k] * 0.3f + px[k + 1] * 0.59f + px[k + 2] * 0.11f; };
            int sx = 0, sy = 0;
            float mejor = 0f;
            for (int y = 8; y < h / 2 - 8; y += 4)
                for (int x = 0; x < w; x += 4)
                {
                    float s = luz(x, y) + luz((x + 6) % w, y) + luz(x, y + 6) + luz((x + 6) % w, y + 6);
                    if (s > mejor) { mejor = s; sx = x; sy = y; }
                }
            List<float> muestras = new List<float>();
            for (int y = 0; y < h * 45 / 100; y += 9) for (int x = 0; x < w; x += 9) muestras.Add(luz(x, y));
            muestras.Sort();
            float media = muestras[muestras.Count / 2], gana = 0.62f / media;
            const int alto = 1024;
            Color[] o = new Color[w * alto];
            for (int y = 0; y < alto; y++)
                for (int x = 0; x < w; x++)
                {
                    int k = (Mathf.Min(h / 2 - 1, (alto - 1 - y) * (h / 2) / alto) * w + x) * 3;
                    // Curva suave: las nubes con sol conservan el detalle en vez de quemarse.
                    o[y * w + x] = new Color(Curva(px[k] * gana), Curva(px[k + 1] * gana), Curva(px[k + 2] * gana));
                }
            Guarda(Cielo + name + ".jpg", w, alto, o, 91);
            Debug.Log("[POLY] cielo " + name + ": sol en u " + (sx / (float)w).ToString("0.000") + ", altura " + (90f - sy * 180f / h).ToString("0.0") + "°, brillo " + (mejor / 4f / media).ToString("0") + " veces la media");
        }

        private static float Curva(float x) { return Mathf.Pow(1f - Mathf.Exp(-x), 1f / 2.2f); }

        private static float[] Hdr(string file, out int w, out int h)
        {
            byte[] b = File.ReadAllBytes(file);
            int p = 0;
            string linea;
            do
            {
                int q = p;
                while (b[p] != 10) p++;
                linea = System.Text.Encoding.ASCII.GetString(b, q, p - q);
                p++;
            }
            while (!linea.StartsWith("-Y"));
            string[] s = linea.Split(' ');
            h = int.Parse(s[1]);
            w = int.Parse(s[3]);
            float[] r = new float[w * h * 3];
            byte[] fila = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                if (b[p] != 2 || b[p + 1] != 2) throw new InvalidDataException("HDR sin la compresión esperada: " + file);
                p += 4;
                for (int c = 0; c < 4; c++)
                    for (int x = 0; x < w;)
                    {
                        int n = b[p++];
                        if (n > 128) { byte v = b[p++]; for (n -= 128; n > 0; n--) fila[c * w + x++] = v; }
                        else for (; n > 0; n--) fila[c * w + x++] = b[p++];
                    }
                for (int x = 0; x < w; x++)
                {
                    float f = fila[3 * w + x] == 0 ? 0f : Mathf.Pow(2f, fila[3 * w + x] - 136);
                    for (int c = 0; c < 3; c++) r[(y * w + x) * 3 + c] = fila[c * w + x] * f;
                }
            }
            return r;
        }
    }
}
