using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Lo que las explosiones dejan en el sitio: hoyos en el suelo, casas venidas abajo y árboles partidos. El núcleo decide
    /// qué se rompe; aquí se levanta la ruina, se tumba el árbol y se pinta el hoyo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        // ---- hoyos ---------------------------------------------------------------

        private sealed class Hoyo { public Crater De; public float Radio; public GameObject Cosa; }

        private readonly List<Hoyo> hoyos = new List<Hoyo>();
        private Material hoyoMaterial;

        /// <summary>Iguala los hoyos dibujados con los del núcleo: vale también al cargar una partida.</summary>
        private void PonHoyos()
        {
            World world = session.Sim.World;
            List<Crater> hay = world.Craters;
            List<Vector3> cambian = null;
            for (int i = hoyos.Count - 1; i >= 0; i--)
            {
                if (hay.Contains(hoyos[i].De) && Mathf.Abs(hoyos[i].Radio - (float)hoyos[i].De.Radius) < 0.01f) continue;
                (cambian = cambian ?? new List<Vector3>()).Add(new Vector3((float)hoyos[i].De.X, (float)hoyos[i].De.Y, hoyos[i].Radio));
                QuitaHoyo(i);
            }
            if (hoyos.Count != hay.Count)
                foreach (Crater c in hay)
                {
                    bool puesto = false;
                    foreach (Hoyo h in hoyos) puesto |= h.De == c;
                    if (!puesto) (cambian = cambian ?? new List<Vector3>()).Add(new Vector3((float)c.X, (float)c.Y, (float)c.Radius));
                }
            if (cambian != null)
            {
                // La salpicadura de los vecinos baja por el hueco nuevo: se rehacen también.
                for (int i = hoyos.Count - 1; i >= 0; i--)
                    foreach (Vector3 k in cambian)
                        if ((new Vector2((float)hoyos[i].De.X, (float)hoyos[i].De.Y) - new Vector2(k.x, k.y)).magnitude < hoyos[i].Radio * 2.1f + k.z) { QuitaHoyo(i); break; }
                foreach (Crater c in hay)
                {
                    bool puesto = false;
                    foreach (Hoyo h in hoyos) puesto |= h.De == c;
                    if (!puesto) ArrancaMatas(session.ToWorld(c.X, c.Y), (float)c.Radius * 1.25f);
                    if (!puesto) hoyos.Add(new Hoyo { De = c, Radio = (float)c.Radius, Cosa = MallaHoyo(world, c) });
                }
            }
            AbreSuelo(world, cambian != null);
        }

        private void QuitaHoyo(int i)
        {
            foreach (MeshFilter f in hoyos[i].Cosa.GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh);
            Destroy(hoyos[i].Cosa);
            hoyos.RemoveAt(i);
        }

        // ---- el suelo se abre ----

        private const int MapaLado = 512;
        private Texture2D mapaHoyos;
        private Vector2[] mapaPuntos;
        private Vector2 mapaCentro;

        /// <summary>
        /// Plano de los hoyos a menos de 250 m de la cámara, un punto por metro: cuánto falta para el borde y a qué altura estaba el
        /// suelo. Con él, el sombreador del terreno y el de las calles dejan de pintar encima del cuenco.
        /// </summary>
        private void AbreSuelo(World world, bool cambian)
        {
            Vector3 ojo = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            Vector2 en = new Vector2(Mathf.Round(ojo.x), Mathf.Round(ojo.z));
            if (hoyos.Count == 0)
            {
                if (cambian || mapaHoyos == null) Shader.DisableKeyword("HOYOS");
                return;
            }
            if (!cambian && mapaHoyos != null && (en - mapaCentro).sqrMagnitude < 60f * 60f) return;
            if (mapaHoyos == null)
            {
                mapaHoyos = new Texture2D(MapaLado, MapaLado, TextureFormat.RGFloat, false, true) { name = "Hoyos", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                mapaPuntos = new Vector2[MapaLado * MapaLado];
            }
            mapaCentro = en;
            float x0 = en.x - MapaLado / 2, z0 = en.y - MapaLado / 2;
            for (int i = 0; i < mapaPuntos.Length; i++) mapaPuntos[i] = new Vector2(-9f, 0f);
            bool alguno = false;
            foreach (Hoyo h in hoyos)
            {
                float hx = (float)h.De.X, hz = (float)(world.Height - h.De.Y), r = h.Radio * 1.09f;
                int c0 = Mathf.Max(0, Mathf.FloorToInt(hx - r - 3f - x0)), c1 = Mathf.Min(MapaLado - 1, Mathf.CeilToInt(hx + r + 3f - x0));
                int f0 = Mathf.Max(0, Mathf.FloorToInt(hz - r - 3f - z0)), f1 = Mathf.Min(MapaLado - 1, Mathf.CeilToInt(hz + r + 3f - z0));
                for (int f = f0; f <= f1; f++)
                    for (int c = c0; c <= c1; c++)
                    {
                        float x = x0 + c + 0.5f, z = z0 + f + 0.5f, falta = r - Mathf.Sqrt((x - hx) * (x - hx) + (z - hz) * (z - hz));
                        int k = f * MapaLado + c;
                        double y = world.Height - z;
                        mapaPuntos[k] = new Vector2(Mathf.Max(mapaPuntos[k].x, falta), (float)(world.Ground(x, y) + world.PitAt(x, y)));
                        alguno = true;
                    }
            }
            mapaHoyos.SetPixelData(mapaPuntos, 0);
            mapaHoyos.Apply(false);
            Shader.SetGlobalTexture("_HoyosMapa", mapaHoyos);
            Shader.SetGlobalVector("_HoyosMarco", new Vector4(x0, z0, 1f / MapaLado, 0f));
            if (alguno) Shader.EnableKeyword("HOYOS"); else Shader.DisableKeyword("HOYOS");
        }

        /// <summary>Cuenco hundido en el terreno, con el borde levantado y la tierra saltada alrededor.</summary>
        private GameObject MallaHoyo(World world, Crater c)
        {
            if (hoyoMaterial == null)
            {
                Shader s = Resources.Load<Shader>("Grafica/Hoyo");
                hoyoMaterial = s != null ? new Material(s) : Paint(new Color(0.12f, 0.1f, 0.08f));
                hoyoMaterial.SetTexture("_Quemado", Resources.Load<Texture2D>("Foto/tierra"));
                hoyoMaterial.SetTexture("_QuemadoN", Resources.Load<Texture2D>("Foto/n_tierra"));
            }
            const int vueltas = 64;
            float[] aros = { 0f, 0.22f, 0.44f, 0.64f, 0.82f, 0.92f, 0.98f, 1.03f, 1.09f, 1.17f, 1.3f, 1.55f, 1.85f, 2.2f };
            float[] borde = { 0f, 0f, 0f, 0f, 0.01f, 0.035f, 0.075f, 0.115f, 0.12f, 0.10f, 0.06f, 0.025f, 0.008f, 0f };
            float r = (float)c.Radius, semilla = (float)(c.X * 1.7 + c.Y * 2.3);
            float sx = (float)(Cota(world, c.X + r, c.Y) - Cota(world, c.X - r, c.Y)) / (2f * r), sy = (float)(Cota(world, c.X, c.Y + r) - Cota(world, c.X, c.Y - r)) / (2f * r);
            Vector3 en = session.ToWorld(c.X, c.Y);
            Quaternion giro = Quaternion.FromToRotation(Vector3.up, new Vector3(-sx, 1f, sy).normalized), atras = Quaternion.Inverse(giro);
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i < aros.Length; i++)
                for (int j = 0; j < vueltas; j++)
                {
                    float a = j * Mathf.PI * 2f / vueltas, bulto = 0.8f + 0.5f * Mathf.PerlinNoise(semilla + Mathf.Cos(a) * 1.8f, semilla + Mathf.Sin(a) * 1.8f + i * 0.2f);
                    // El borde no es un círculo: se desmorona aquí y se amontona allá.
                    float ondula = (Mathf.PerlinNoise(semilla * 0.7f + Mathf.Cos(a) * 2.6f + 9f, semilla * 0.7f + Mathf.Sin(a) * 2.6f + 9f) - 0.5f) * 0.22f * Mathf.Clamp01(aros[i] * 2f - 0.6f);
                    float terron = (Mathf.PerlinNoise(semilla + Mathf.Cos(a) * aros[i] * 7f + 31f, semilla + Mathf.Sin(a) * aros[i] * 7f + 31f) - 0.5f) * Mathf.Min(0.16f, r * 0.075f) * (aros[i] > 1.6f ? 0.15f : aros[i] > 0.98f && aros[i] < 1.2f ? 0.55f : 1f);
                    float radio = aros[i] + ondula * (aros[i] > 0.95f && aros[i] < 1.2f ? 0.35f : 1f), x = Mathf.Cos(a) * radio, z = Mathf.Sin(a) * radio;
                    double px = c.X + x * r, py = c.Y - z * r;
                    // Cota ya viene hundida: por este hoyo y por los que lo pisan.
                    float g = Cota(world, px, py) + (aros[i] < 0.95f ? 0f : 0.035f) + (aros[i] > 1f && world.PitAt(px, py) > 0.05 ? 0f : borde[i] * r * bulto) + (aros[i] < 0.95f ? terron : Mathf.Max(0f, terron));
                    v.Add(atras * (new Vector3((float)px, g, (float)(world.Height - py)) - en));
                    uv.Add(new Vector2(x, z));
                }
            for (int i = 0; i + 1 < aros.Length; i++)
                for (int j = 0; j < vueltas; j++)
                {
                    int a = i * vueltas + j, b = i * vueltas + (j + 1) % vueltas;
                    t.Add(a); t.Add(b + vueltas); t.Add(a + vueltas);
                    t.Add(a); t.Add(b); t.Add(b + vueltas);
                }
            Mesh m = new Mesh { name = "Hoyo" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            GameObject go = new GameObject("Hoyo");
            go.transform.SetParent(root.transform, false);
            go.transform.position = en;
            go.transform.rotation = giro;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer d = go.AddComponent<MeshRenderer>();
            d.sharedMaterial = hoyoMaterial;
            d.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (moderno) Terrones(world, c, go.transform);
            // La hierba de ahí vuelve a sembrarse, ya sin las matas del hueco.
            if (pradera != null)
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        long key = (Mathf.FloorToInt((en.x + i * r * 1.3f) / PraderaCelda) + 4000L) * 10000L + Mathf.FloorToInt((en.z + j * r * 1.3f) / PraderaCelda) + 4000L;
                        if (pradera.Remove(key)) praderaOrden.Remove(key);
                    }
            return go;
        }

        /// <summary>Terrones y piedras saltadas: muchos en el borde y sueltos hasta tres radios. En una sola malla.</summary>
        private void Terrones(World world, Crater c, Transform hoyo)
        {
            if (terronMallas == null) CreaTerrones();
            if (terronMaterial == null) terronMaterial = new Material(PuebloMaterial(10)) { name = "Terrón" };
            System.Random dice = new System.Random((int)(c.X * 91.0) * 17 + (int)(c.Y * 37.0));
            float r = (float)c.Radius;
            int cuantos = Mathf.Clamp((int)(26f + r * 16f), 24, 74);
            CombineInstance[] junta = new CombineInstance[cuantos];
            Matrix4x4 atras = hoyo.worldToLocalMatrix;
            bool[] hundido = new bool[cuantos];
            for (int k = 0; k < cuantos; k++)
            {
                float a = Next(dice, 0f, 6.283f), q = (float)dice.NextDouble(), lejos = k % 7 == 0 ? Next(dice, 0.2f, 0.85f) : 0.98f + q * q * 1.9f, talla = Mathf.Lerp(0.42f, 0.12f, Mathf.Sqrt((float)dice.NextDouble())) * Mathf.Clamp(r * 0.55f, 0.5f, 1.25f) * (lejos > 1.6f ? 0.6f : 1f);
                double x = c.X + Mathf.Cos(a) * lejos * r, y = c.Y + Mathf.Sin(a) * lejos * r;
                if (world.Collides(x, y)) talla = 0f;
                float alto = lejos > 0.95f && lejos < 1.45f ? r * 0.09f * (1f - Mathf.Abs(lejos - 1.12f) / 0.35f) : 0f;
                Vector3 en = new Vector3((float)x, Cota(world, x, y) + Mathf.Max(0f, alto) - talla * 0.06f, (float)(world.Height - y));
                junta[k].mesh = terronMallas[k % 3];
                hundido[k] = lejos < 0.95f;
                junta[k].transform = atras * Matrix4x4.TRS(en, Quaternion.Euler(Next(dice, -35f, 35f), Next(dice, 0f, 360f), Next(dice, -35f, 35f)), new Vector3(talla, talla * Next(dice, 0.9f, 1.5f), talla));
            }
            Mesh m = new Mesh { name = "Terrones" };
            m.CombineMeshes(junta, true, true);
            Color[] tinte = new Color[cuantos * terronMallas[0].vertices.Length];
            int cada = tinte.Length / cuantos;
            for (int k = 0; k < tinte.Length; k++) tinte[k] = Shade(new Color(0.60f, 0.56f, 0.52f), (0.55f + 0.5f * Propio(k / cada * 1.37, c.X)) * (hundido[k / cada] ? 0.42f : 1f));
            m.colors = tinte;
            GameObject go = new GameObject("Terrones");
            go.transform.SetParent(hoyo, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = terronMaterial;
        }

        private Material terronMaterial;
        private static Mesh[] terronMallas;

        /// <summary>Terrones de caras planas y quebradas: con las normales suaves parecían huevos.</summary>
        private static void CreaTerrones()
        {
            terronMallas = new Mesh[3];
            for (int s = 0; s < 3; s++)
            {
                System.Random dice = new System.Random(411 + s);
                const int gajos = 7, aros = 4;
                Vector3[,] red = new Vector3[aros + 1, gajos];
                for (int j = 0; j <= aros; j++)
                    for (int i = 0; i < gajos; i++)
                    {
                        float a = (i + (j % 2) * 0.5f) * Mathf.PI * 2f / gajos, b = Mathf.PI * j / aros, r = j == 0 || j == aros ? 0.85f : Next(dice, 0.62f, 1.18f);
                        red[j, i] = Vector3.Scale(new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b)) * r, new Vector3(0.6f, 0.4f, 0.48f)) + Vector3.up * 0.12f;
                    }
                List<Vector3> v = new List<Vector3>();
                List<Vector2> uv = new List<Vector2>();
                List<int> t = new List<int>();
                System.Action<Vector3, Vector3, Vector3> cara = (a, b, c) =>
                {
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude < 1e-8f) return;
                    bool vuelta = Vector3.Dot(n, a + b + c - Vector3.up * 0.36f) < 0f;
                    foreach (Vector3 q in vuelta ? new[] { a, c, b } : new[] { a, b, c })
                    {
                        t.Add(v.Count);
                        v.Add(q);
                        uv.Add((Mathf.Abs(n.y) > Mathf.Abs(n.x) && Mathf.Abs(n.y) > Mathf.Abs(n.z) ? new Vector2(q.x, q.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(q.z, q.y) : new Vector2(q.x, q.y)) * 0.3f + new Vector2(s * 0.3f, s * 0.3f));
                    }
                };
                for (int j = 0; j < aros; j++)
                    for (int i = 0; i < gajos; i++)
                    {
                        int k = (i + 1) % gajos;
                        Vector3 a = red[j, i], b = red[j, k], c = red[j + 1, i], d = red[j + 1, k];
                        if (j % 2 == 0) { cara(a, b, c); cara(b, d, c); }
                        else { cara(a, b, d); cara(a, d, c); }
                    }
                // Las tres con los mismos vértices, para teñir por piezas la malla junta.
                while (v.Count < gajos * aros * 6) { t.Add(v.Count); v.Add(Vector3.zero); uv.Add(Vector2.zero); }
                Mesh m = new Mesh { name = "Terrón" };
                m.SetVertices(v);
                m.SetUVs(0, uv);
                m.SetUVs(1, v.ConvertAll(p => new Vector2(9f, 9f)));
                m.SetTriangles(t, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                terronMallas[s] = m;
            }
        }

        // ---- casas ---------------------------------------------------------------

        private readonly List<int> porCaer = new List<int>();
        private bool arenDeZonas, tocada;

        /// <summary>La casa entera o, si el núcleo la da por caída, lo que queda de ella.</summary>
        private void Casa(World world, int i)
        {
            System.Random dice = new System.Random(1936 + 7919 * i);
            if (i < world.PlantaRuined.Length && world.PlantaRuined[i]) Ruina(world, world.Plantas[i], dice);
            else
            {
                tocada = i < world.PlantaHurt.Length && world.PlantaHurt[i];
                PuebloEdificio(world, world.Plantas[i], dice);
                tocada = false;
            }
        }

        /// <summary>Arranque de los muros con las esquinas algo más altas, vigas partidas y un montón de cascotes dentro.</summary>
        private void Ruina(World world, Planta p, System.Random dice)
        {
            bool antes = obra.Sencilla;
            obra.Sencilla = false;
            bool aren = arenTono > 0f;
            Color cal = Shade(aren ? TonoCasa(p, Color.white) : new Color(1f, 0.96f, 0.88f), 0.72f), piedra = Shade(new Color(1f, 0.93f, 0.82f), 0.8f);
            // En los v2, donde hubo casa quedan esquinas en pie, ennegrecidas por el humo.
            bool negra = moderno && dice.Next(100) < 55;
            if (negra) { cal = Shade(cal, 0.62f); piedra = Shade(piedra, 0.72f); }
            float alero = 0f;
            if (moderno) alero = Mathf.Clamp((float)p.Eaves > 100f ? 4f : (float)p.Eaves, 2.4f, 6.5f);
            const float grueso = 0.5f;
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                Vector2 a = new Vector2((float)s[0], (float)s[1]), dir = new Vector2((float)s[2], (float)s[3]);
                float largo = (float)s[4];
                if (largo < 0.3f) continue;
                Vector3 u = new Vector3(dir.x, 0f, -dir.y), v = new Vector3(-dir.y, 0f, -dir.x);
                int trozos = Mathf.Max(1, Mathf.RoundToInt(largo / 0.75f));
                float previo = Next(dice, 0.8f, 1.3f);
                for (int k = 0; k < trozos; k++)
                {
                    float d = (k + 0.5f) / trozos * largo, esquina = Mathf.Min(d, largo - d);
                    if (i == p.DoorEdge && p.Hollow && Mathf.Abs(d - (float)p.DoorOffset) < (float)Planta.DoorWidth / 2f + 0.2f) continue;
                    previo = Mathf.Clamp(previo + Next(dice, -0.35f, 0.35f), 0.55f, 1.35f);
                    float alto = previo + Mathf.Max(0f, 1.6f - esquina) * Next(dice, 0.2f, 1.1f);
                    if (moderno && esquina < 1.15f && i % 2 == 0) alto = Mathf.Max(alto, alero * Mathf.Lerp(0.78f, 0.45f, esquina / 1.15f) * Next(dice, 0.8f, 1.05f));
                    // Dentro de la línea del muro: el grueso queda hacia el interior.
                    Vector2 m = a + dir * d;
                    float g = Cota(world, m.x, m.y), run = largo / trozos + 0.02f;
                    Vector3 en = obra.P(m.x, m.y, 0f);
                    Vector3 dentro = p.Contains(m.x + dir.y * -0.2f, m.y + dir.x * 0.2f) ? v : -v;
                    obra.Box(4, en + dentro * grueso * 0.5f, u, v, run, grueso, g - 1.2f, g + alto * 0.82f, Shade(cal, Next(dice, 0.85f, 1.05f)));
                    obra.Box(1, en + dentro * grueso * 0.5f, u, v, run * Next(dice, 0.6f, 0.95f), grueso * 0.85f, g + alto * 0.82f, g + alto, Shade(piedra, Next(dice, 0.85f, 1.05f)));
                    if (siluetas != null && sencillo) siluetas.Box(0, en + dentro * grueso * 0.5f, u, v, run, grueso * 0.8f, g - 0.5f, g + alto * 0.9f, Color.white);
                }
            }
            // Montón de cascotes: una alfombra irregular y, encima, piedras, tejas y vigas sueltas.
            const float celda = 1.1f;
            float cx = (float)(p.X0 + p.X1) / 2f, cy = (float)(p.Y0 + p.Y1) / 2f, semi = Mathf.Max(1f, (float)System.Math.Min(p.X1 - p.X0, p.Y1 - p.Y0) / 2f), sem = Next(dice, 0f, 90f);
            System.Func<float, float, float> monton = (x, y) =>
            {
                float centro = 1f - Mathf.Clamp01(new Vector2(x - cx, y - cy).magnitude / (semi * 1.5f));
                return Cota(world, x, y) + 0.05f + (0.15f + centro * 0.85f) * (0.35f + 1.2f * Mathf.PerlinNoise(x * 0.55f + sem, y * 0.55f + sem));
            };
            for (float x = (float)p.X0; x < p.X1; x += celda)
                for (float y = (float)p.Y0; y < p.Y1; y += celda)
                {
                    float x1 = x + celda, y1 = y + celda;
                    if (!p.Contains(x, y) || !p.Contains(x1, y) || !p.Contains(x, y1) || !p.Contains(x1, y1)) continue;
                    obra.Quad(moderno ? Cascote : 1, obra.P(x, y, monton(x, y)), obra.P(x1, y, monton(x1, y)), obra.P(x1, y1, monton(x1, y1)), obra.P(x, y1, monton(x, y1)), Vector3.up, Shade(piedra, 0.72f + 0.3f * Mathf.PerlinNoise(x, y)));
                }
            int sueltas = Mathf.Min(120, (int)((p.X1 - p.X0) * (p.Y1 - p.Y0) * 0.7));
            for (int k = 0; k < sueltas; k++)
            {
                float x = Next(dice, (float)p.X0 - 0.9f, (float)p.X1 + 0.9f), y = Next(dice, (float)p.Y0 - 0.9f, (float)p.Y1 + 0.9f);
                bool dentro = p.Contains(x, y);
                if (!dentro && dice.Next(3) != 0) continue;
                float g = dentro ? monton(x, y) : Cota(world, x, y), giro = Next(dice, 0f, 3.1f), t = Next(dice, 0.14f, 0.46f);
                Vector3 u = new Vector3(Mathf.Cos(giro), Next(dice, -0.35f, 0.35f), Mathf.Sin(giro)), w = new Vector3(-Mathf.Sin(giro), 0f, Mathf.Cos(giro));
                if (dentro && k % 9 == 0) obra.Box(Tabla, obra.P(x, y, 0f), new Vector3(u.x, u.y * 1.6f, u.z), w, Next(dice, 1.4f, 3.2f), 0.17f, g + 0.1f, g + 0.28f, Shade(new Color(0.62f, 0.5f, 0.4f), Next(dice, 0.5f, 0.9f)));
                else if (k % 4 == 0) obra.Box(3, obra.P(x, y, 0f), u, w, 0.42f, 0.2f, g - 0.02f, g + 0.06f, new Color(0.95f, 0.55f, 0.4f) * Next(dice, 0.7f, 1f));
                else if (moderno) obra.Canto(1, obra.P(x, y, g), t * 1.5f, dice, Shade(piedra, Next(dice, 0.75f, 1.05f)));
                else obra.Box(3, obra.P(x, y, 0f), u, w, t * 1.4f, t, g - 0.15f, g + t * 0.6f, Shade(piedra, Next(dice, 0.75f, 1.05f)));
            }
            obra.Sencilla = antes;
        }

        /// <summary>Polvareda y cascotes, y la zona pendiente de rehacerse con la ruina.</summary>
        private void Derrumbe(int casa)
        {
            World world = session.Sim.World;
            if (casa < 0 || casa >= world.Plantas.Length) return;
            porCaer.Add(casa);
            Planta p = world.Plantas[casa];
            float ancho = (float)(p.X1 - p.X0), hondo = (float)(p.Y1 - p.Y0);
            Vector3 centro = session.ToWorld((p.X0 + p.X1) / 2.0, (p.Y0 + p.Y1) / 2.0);
            if (particles != null) particles.Derrumbe(centro, ancho * 0.5f, hondo * 0.5f, (float)p.Eaves);
            Color tono = Shade(new Color(0.72f, 0.66f, 0.56f), 1f);
            for (int i = 0; i < 26 && effects.Count < 300; i++)
            {
                float size = Rand(0.15f, 0.5f), a = Rand(0f, 6.28f);
                Vector3 en = centro + new Vector3(Rand(-0.5f, 0.5f) * ancho, Rand(1f, (float)p.Eaves), Rand(-0.5f, 0.5f) * hondo);
                Transform t = Part(Shapes.Cube, root.transform, en, new Vector3(size, size * 0.7f, size * 1.3f), Paint(i % 4 == 0 ? new Color(0.62f, 0.36f, 0.26f) : tono));
                effects.Add(new Effect
                {
                    Item = t.gameObject, Born = Time.time, Until = Time.time + 7f, Fall = 12f, Floor = centro.y,
                    Drift = new Vector3(Mathf.Cos(a) * Rand(0.5f, 5f), Rand(-1f, 4f), Mathf.Sin(a) * Rand(0.5f, 5f)),
                    Spin = new Vector3(Rand(-200f, 200f), Rand(-200f, 200f), Rand(-200f, 200f))
                });
            }
        }

        /// <summary>Con el taller parado (usa la misma obra), rehace la versión sencilla de la zona; el detalle vuelve a pedirse solo.</summary>
        private void RehazCaidas()
        {
            if (porCaer.Count == 0 || taller != null || enTaller != null) return;
            int casa = porCaer[0];
            porCaer.RemoveAt(0);
            World world = session.Sim.World;
            foreach (Zona z in zonas)
            {
                if (!z.Casas.Contains(casa)) continue;
                foreach (int i in z.Casas) porCaer.Remove(i);
                SueltaZona(z);
                foreach (List<Pieza> l in new[] { z.Lejos, z.Siluetas })
                {
                    foreach (Pieza p in l)
                    {
                        piezas.Remove(p);
                        Destroy(p.Dibujo.GetComponent<MeshFilter>().sharedMesh);
                        Destroy(p.Dibujo.gameObject);
                    }
                    l.Clear();
                }
                Obra general = obra;
                LevantaLejos(z, world, arenDeZonas);
                siluetas = null;
                obra = general;
                break;
            }
            // Una casa caída ya no tapa lo de detrás.
            horizonte.QuitaMuros();
            PonMuros(world);
            mirarZonas = 0f;
        }

        // ---- árboles ---------------------------------------------------------------

        private struct Arbol { public Parcela En; public int Cual; }

        private sealed class Caida
        {
            public Transform Eje;
            public Vector3 Alrededor;
            public float Angulo, Rapidez, Hasta;
            public bool Quieto;
        }

        /// <summary>En el orden de los árboles del escenario.</summary>
        private readonly List<Arbol> arbolDe = new List<Arbol>();
        private readonly List<Caida> caidos = new List<Caida>();
        private Parcela ultimaParcela;

        /// <summary>Quita el árbol del bosque y pone en su sitio un tocón y el árbol suelto, que cae hacia ese rumbo.</summary>
        private void TalaArbol(int i, float rumbo, bool ya)
        {
            if (i < 0 || i >= arbolDe.Count) return;
            Arbol a = arbolDe[i];
            Matrix4x4 m = a.En.Sitio[a.Cual];
            Vector3 pie = a.En.Pie[a.Cual];
            int tipo = a.En.Tipo[a.Cual];
            Matrix4x4 nada = Matrix4x4.TRS(pie, Quaternion.identity, Vector3.zero);
            if (m.lossyScale.y < 0.01f) return;
            Quaternion giro = m.rotation;
            Vector3 talla = m.lossyScale;
            a.En.Sitio[a.Cual] = nada;
            if (bloques != null)
                foreach (Bloque b in bloques)
                {
                    if (!b.Celdas.Contains(a.En)) continue;
                    for (int k = 0; k < b.Pie[tipo].Length; k++) if (b.Pie[tipo][k] == pie) b.Sitio[tipo][k] = nada;
                }
            QuitaCopa(pie);
            World world = session.Sim.World;
            // Una mata no tiene tronco: ni deja tocón ni queda colgada sobre el hoyo que la arrancó.
            bool mata = troncoMallas[tipo, 0] == null, hundida = world.PitAt(pie.x, world.Height - pie.z) > 0.25;
            if (mata && hundida) return;
            float tronco = (float)World.Trunk(world.Trees[i][2]);
            Transform tocon = PiezaLigera("Tocón", root.transform, Vector3.zero, 0, k =>
            {
                k.De = Cuero;
                k.Tubo(P(0f, -0.4f, 0f), P(0f, 0.34f, 0f), 1.25f, 1f, 12);
                k.De = Madera;
                k.Tubo(P(0f, 0.34f, 0f), P(0.05f, 0.42f, 0f), 1f, 0.55f, 12, true);
            });
            tocon.position = pie;
            // Dentro del hoyo no queda ni el tocón.
            if (mata || hundida) tocon.gameObject.SetActive(false);
            tocon.localScale = new Vector3(tronco, 1f, tronco);
            Transform eje = Pivot("Árbol caído", root.transform, pie + Vector3.up * 0.4f);
            foreach (Mesh malla in new[] { hojasMallas[tipo, 0], troncoMallas[tipo, 0] })
            {
                if (malla == null) continue;
                Transform t = Part(malla, eje, Vector3.up * -0.4f, talla, malla == hojasMallas[tipo, 0] ? hojasInstancia : troncoInstancia);
                t.localRotation = giro;
            }
            Vector3 hacia = new Vector3(Mathf.Cos(rumbo), 0f, -Mathf.Sin(rumbo));
            TiraArbol(eje, hacia, ya);
            if (!ya && particles != null) particles.Impacto(pie + Vector3.up * 0.5f, -hacia, true);
        }

        /// <summary>Pone a caer hacia ese lado un árbol ya suelto, con el eje en el corte.</summary>
        private void TiraArbol(Transform eje, Vector3 hacia, bool ya)
        {
            World world = session.Sim.World;
            Vector3 pie = eje.position - Vector3.up * 0.4f;
            float cuesta = (session.ToWorld(pie.x + hacia.x * 4.0, world.Height - (pie.z + hacia.z * 4f)).y - pie.y) / 4f;
            Caida c = new Caida { Eje = eje, Alrededor = Vector3.Cross(Vector3.up, hacia), Hasta = Mathf.Clamp(82f - Mathf.Atan(cuesta) * Mathf.Rad2Deg, 45f, 118f), Rapidez = 14f };
            if (ya) { c.Angulo = c.Hasta; c.Quieto = true; eje.rotation = Quaternion.AngleAxis(c.Angulo, c.Alrededor); }
            caidos.Add(c);
            if (caidos.Count > 60)
            {
                Destroy(caidos[0].Eje.gameObject);
                caidos.RemoveAt(0);
            }
        }

        private void CaenArboles(float dt)
        {
            foreach (Caida c in caidos)
            {
                if (c.Quieto || c.Eje == null) continue;
                // Péndulo invertido: empieza despacio y golpea deprisa; al dar en el suelo rebota un poco.
                c.Rapidez += 95f * Mathf.Sin(Mathf.Max(6f, c.Angulo) * Mathf.Deg2Rad) * dt;
                c.Angulo += c.Rapidez * dt;
                if (c.Angulo >= c.Hasta)
                {
                    c.Angulo = c.Hasta;
                    bool fuerte = c.Rapidez > 40f;
                    c.Rapidez *= -0.16f;
                    if (!fuerte) c.Quieto = true;
                    else if (particles != null)
                    {
                        Vector3 hacia = Vector3.Cross(c.Alrededor, Vector3.up);
                        for (int i = 1; i < 6; i++) particles.Polvareda(c.Eje.position + hacia * i, hacia, 60f, 1.8f, 0.05f);
                    }
                }
                c.Eje.rotation = Quaternion.AngleAxis(c.Angulo, c.Alrededor);
            }
        }

        /// <summary>Las matas que crecían donde ahora hay un hoyo.</summary>
        private void ArrancaMatas(Vector3 en, float alcance)
        {
            if (bloques == null) return;
            foreach (Bloque b in bloques)
                for (int tipo = 0; tipo < b.Pie.Length; tipo++)
                    for (int k = 0; k < b.Pie[tipo].Length; k++)
                    {
                        Vector3 pie = b.Pie[tipo][k];
                        if ((pie.x - en.x) * (pie.x - en.x) + (pie.z - en.z) * (pie.z - en.z) > alcance * alcance) continue;
                        Matrix4x4 nada = Matrix4x4.TRS(pie, Quaternion.identity, Vector3.zero);
                        b.Sitio[tipo][k] = nada;
                        foreach (var celda in b.Celdas)
                            for (int n = 0; n < celda.Pie.Count; n++) if (celda.Pie[n] == pie) celda.Sitio[n] = nada;
                        QuitaCopa(pie);
                    }
        }

        private void QuitaCopa(Vector3 pie)
        {
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    List<Copa> l;
                    if (copas.TryGetValue(CopaClave(pie.x + i * CopaCelda, pie.z + j * CopaCelda), out l))
                        l.RemoveAll(c => Mathf.Abs(c.Centro.x - pie.x) < 0.05f && Mathf.Abs(c.Centro.z - pie.z) < 0.05f);
                }
        }

        /// <summary>Lo que ya estaba roto al empezar o al cargar la partida.</summary>
        private void PonLoRoto(World world)
        {
            CercaZonas(world);
            foreach (KeyValuePair<int, double> f in world.Fallen) TalaArbol(f.Key, (float)f.Value, true);
            foreach (Crater k in world.Craters) TumbaSueltos(session.ToWorld(k.X, k.Y), (float)k.Radius * 1.5f, true);
            PonHoyos();
        }
    }
}
