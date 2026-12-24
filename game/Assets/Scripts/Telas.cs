using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Viste soldados, armas y equipo con el material «Figura»: cada material de Blender, que solo trae un color, recibe
    /// por su nombre el grano de su materia (tela, cuero, metal, madera, piel…). Las texturas se generan aquí al empezar;
    /// no hay archivos de imagen. Sin el shader, los modelos conservan el material importado.
    /// </summary>
    public static class Telas
    {
        private enum Materia { Tela, Cuero, Metal, Madera, Piel, Pelo, Pintura, Liso }

        private static readonly Dictionary<string, Material> hechos = new Dictionary<string, Material>();
        private static readonly Texture2D[] finos = new Texture2D[8], grandes = new Texture2D[8];
        private static Shader shader;
        private static bool buscado;
        private static MaterialPropertyBlock bloque;

        /// <summary>Cambia los materiales importados de un modelo recién creado. No toca vidrios ni líquidos.</summary>
        public static void Vestir(GameObject modelo)
        {
            if (modelo == null || !Hay()) return;
            // Hay modelos con la cabeza de una piel y el cuello y las manos de otra: manda la de la cabeza.
            Material rostro = null;
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("Cabeza"))
                    foreach (Material m in r.sharedMaterials) if (m != null && m.name.StartsWith("Soldado_Piel")) rostro = m;
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool cambia = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null || ms[i].shader == shader) continue;
                    Material m = Para(rostro != null && ms[i].name.StartsWith("Soldado_Piel") ? rostro : ms[i]);
                    if (m == ms[i]) continue;
                    ms[i] = m;
                    cambia = true;
                }
                if (cambia) r.sharedMaterials = ms;
            }
        }

        /// <summary>Cada soldado, su tono de ropa y sus manchas: la escuadra no parece copiada.</summary>
        public static void Variar(GameObject modelo, int semilla)
        {
            if (modelo == null || !Hay()) return;
            if (bloque == null) bloque = new MaterialPropertyBlock();
            float a = Mathf.Repeat(semilla * 0.618034f, 1f), b = Mathf.Repeat(semilla * 0.381966f + 0.3f, 1f);
            float claro = Mathf.Lerp(0.78f, 1.2f, a);
            bloque.SetVector("_Variante", new Vector4(claro * Mathf.Lerp(0.95f, 1.06f, b), claro, claro * Mathf.Lerp(1.07f, 0.92f, b), a * 3.7f));
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                if (!r.name.Contains("Piel") && !r.name.Contains("Cabeza")) r.SetPropertyBlock(bloque);
            // La cara, el cuello y las manos de una misma persona, con el mismo tono; de una a otra cambia un poco.
            float tez = Mathf.Lerp(0.8f, 1.16f, Mathf.Repeat(semilla * 0.754878f, 1f));
            bloque.SetVector("_Variante", new Vector4(tez, tez * Mathf.Lerp(0.96f, 1.03f, a), tez * Mathf.Lerp(0.92f, 1.05f, b), b));
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
                if (r.name.Contains("Piel") || r.name.Contains("Cabeza")) r.SetPropertyBlock(bloque);
        }

        public static Material Piel(Color color) { return Hay() ? Hacer("mano", color, Materia.Piel) : null; }
        public static Material Chapa(Color color) { return Hay() ? Hacer("chapa", color, Materia.Pintura) : null; }
        public static Material Hierro(Color color) { return Hay() ? Hacer("hierro", color, Materia.Metal) : null; }
        public static Material Lona(Color color) { return Hay() ? Hacer("toldo", color, Materia.Tela) : null; }
        public static Material Manga(Color color) { return Hay() ? Hacer("manga", color, Materia.Tela) : null; }

        private static bool Hay()
        {
            if (!buscado)
            {
                buscado = true;
                shader = Resources.Load<Shader>("Grafica/Figura");
                if (shader != null && !shader.isSupported) shader = null;
            }
            return shader != null;
        }

        private static Material Para(Material de)
        {
            string n = de.name;
            int corte = n.IndexOf('.');
            if (corte > 0) n = n.Substring(0, corte);
            n = n.Replace(" (Instance)", "");
            if (n.StartsWith("jeringa_vidrio") || n.StartsWith("jeringa_liquido")) return de;
            // La madera de los útiles trae foto y color blanco: aquí lleva el color de esa foto.
            Color c = de.HasProperty("_Color") ? de.color : Color.white;
            if (n == "madera") c = new Color(0.46f, 0.31f, 0.19f);
            return Hacer(n, c, MateriaDe(n));
        }

        private static Materia MateriaDe(string n)
        {
            if (n.StartsWith("arma_madera") || n.StartsWith("madera")) return Materia.Madera;
            if (n.StartsWith("arma_") || n == "laton" || n == "hierro" || n.StartsWith("jeringa_")) return Materia.Metal;
            if (n.StartsWith("Soldado_Piel")) return Materia.Piel;
            if (n.StartsWith("Soldado_Pelo")) return Materia.Pelo;
            if (n.StartsWith("cuero") || n == "Soldado_Botas" || n == "Soldado_Cuero") return Materia.Cuero;
            if (n.StartsWith("Soldado_Casco") || n.StartsWith("granada") || n == "pintura_caja" || n == "baquelita") return Materia.Pintura;
            if (n == "hueco" || n == "mira_blanca" || n == "banda_clara" || n == "papel") return Materia.Liso;
            return Materia.Tela;
        }

        private static Material Hacer(string nombre, Color c, Materia t)
        {
            string clave = nombre + "/" + ColorUtility.ToHtmlStringRGB(c);
            Material m;
            if (hechos.TryGetValue(clave, out m) && m != null) return m;
            m = new Material(shader) { name = nombre, color = c };
            m.SetTexture("_Fino", Fino(t));
            m.SetTexture("_Grande", Grande(t));
            switch (t)
            {
                case Materia.Tela:
                    // Lana y algodón de campaña: el tinte nuevo se apaga con el sol y los lavados.
                    float gris = c.grayscale;
                    c = Color.Lerp(c, new Color(gris * 1.05f, gris, gris * 0.88f), 0.2f) * 0.95f;
                    c.a = 1f;
                    m.color = c;
                    Pon(m, 0.05f, 0.5f, 0.5f, 0.95f, 0.3f, 0.2f, 0.9f, 0f, 0.2f, Color.Lerp(c, new Color(0.75f, 0.7f, 0.6f), 0.25f), 1f);
                    m.SetFloat("_Pelusa", 0.7f);
                    break;
                case Materia.Cuero:
                    Pon(m, 0.05f, 0.35f, 0.7f, 0.25f, 0.3f, 0.45f, 0.52f, 0f, 0.7f, Color.Lerp(c, new Color(0.62f, 0.43f, 0.27f), 0.6f), 0.8f);
                    break;
                case Materia.Metal:
                    // El pavonado es casi negro: se le da el acero que tiene debajo para que refleje algo.
                    Color acero = nombre == "laton" ? c : Color.Lerp(c, new Color(0.36f, 0.38f, 0.42f), 0.42f);
                    m.color = acero;
                    Pon(m, 0.12f, 0.4f, 0.12f, 0.1f, 0.18f, 0.4f, 0.4f, 1f, 0.9f, nombre == "laton" ? new Color(0.93f, 0.76f, 0.42f) : new Color(0.68f, 0.68f, 0.67f), 0.45f);
                    break;
                case Materia.Madera:
                    m.color = Color.Lerp(c, new Color(0.36f, 0.22f, 0.12f), 0.35f);
                    Pon(m, 0.13f, 0.26f, 0.3f, 0.1f, 0.4f, 0.38f, 0.42f, 0f, 0.6f, Color.Lerp(c, new Color(0.6f, 0.44f, 0.28f), 0.55f), 0.5f);
                    break;
                case Materia.Piel:
                    // Piel curtida: menos naranja y más apagada que la del catálogo.
                    float tono = c.grayscale;
                    c = Color.Lerp(c, new Color(tono * 1.04f, tono, tono * 0.95f), 0.22f) * 0.86f;
                    c.a = 1f;
                    m.color = c;
                    Pon(m, 0.035f, 0.16f, 0.35f, 0.2f, 0.12f, 0.2f, 0.62f, 0f, 0f, c, 0.35f);
                    m.SetFloat("_Piel", 1f);
                    break;
                case Materia.Pelo:
                    Pon(m, 0.05f, 0.2f, 0.9f, 0.3f, 0.6f, 0.4f, 0.55f, 0f, 0f, c, 0f);
                    break;
                case Materia.Pintura:
                    Pon(m, 0.12f, 0.4f, 0.12f, 0.08f, 0.15f, 0.4f, 0.55f, 0f, 0.9f, new Color(0.3f, 0.27f, 0.24f), 0.6f);
                    break;
                default:
                    Pon(m, 0.1f, 0.4f, 0f, 0f, 0f, 0.1f, 0.85f, 0f, 0f, c, 0f);
                    break;
            }
            return hechos[clave] = m;
        }

        private static void Pon(Material m, float talla, float tallaGrande, float relieve, float pliegue, float grano, float mancha,
            float aspereza, float metal, float desgaste, Color gastado, float polvo)
        {
            m.SetVector("_Talla", new Vector4(talla, tallaGrande, 0f, 0f));
            m.SetVector("_Fuerza", new Vector4(relieve, pliegue, grano, mancha));
            m.SetFloat("_Aspereza", aspereza);
            m.SetFloat("_Metal", metal);
            m.SetFloat("_Desgaste", desgaste);
            m.SetColor("_Gastado", gastado);
            m.SetFloat("_Polvo", polvo);
        }

        // ---- texturas ---------------------------------------------------------------

        private static Texture2D Fino(Materia t)
        {
            int i = (int)t;
            if (finos[i] != null) return finos[i];
            switch (t)
            {
                case Materia.Tela:
                    // Sarga: hilos en diagonal, cada uno con su grosor. 48 hilos en 5 cm.
                    return finos[i] = Textura("Sarga", 512, 2.6f, (x, y) =>
                    {
                        float a = x * 48f, b = y * 48f;
                        float diagonal = Mathf.Repeat((Mathf.Floor(a) + Mathf.Floor(b)) / 4f, 1f) < 0.5f ? 1f : 0f;
                        float hilo = diagonal > 0.5f ? Mathf.Sin(Mathf.Repeat(b, 1f) * Mathf.PI) : Mathf.Sin(Mathf.Repeat(a, 1f) * Mathf.PI);
                        return hilo * 0.55f + diagonal * 0.2f + Ruido(x, y, 24, 3) * 0.25f;
                    });
                case Materia.Cuero:
                    return finos[i] = Textura("Cuero", 512, 3.6f, (x, y) => Mathf.Clamp01(Celdas(x, y, 22) * 1.5f) * 0.75f + Ruido(x, y, 32, 2) * 0.25f);
                case Materia.Metal:
                case Materia.Pintura:
                    // Rayas finas a lo largo y picado.
                    return finos[i] = finos[i == (int)Materia.Metal ? (int)Materia.Pintura : (int)Materia.Metal]
                        ?? Textura("Metal", 256, 1.2f, (x, y) => Vetas(x, y, 3, 96) * 0.6f + Ruido(x, y, 48, 2) * 0.4f);
                case Materia.Madera:
                    return finos[i] = Textura("Fibra", 256, 1.6f, (x, y) => Vetas(x, y, 5, 64) * 0.7f + Vetas(x, y, 9, 120) * 0.3f);
                case Materia.Pelo:
                    return finos[i] = Textura("Pelo", 128, 2f, (x, y) => Vetas(x, y, 4, 40));
                default:
                    return finos[i] = Textura("Poros", 512, 2.6f, (x, y) => Mathf.Clamp01(Celdas(x, y, 40) * 2f) * 0.7f + Ruido(x, y, 16, 3) * 0.3f);
            }
        }

        private static Texture2D Grande(Materia t)
        {
            int i = (int)t;
            if (grandes[i] != null) return grandes[i];
            if (t == Materia.Tela)
                // Arrugas a través de la manga y de la pernera: lomos redondos que nacen y mueren.
                return grandes[i] = Textura("Pliegues", 512, 15f, (x, y) =>
                {
                    float tuerce = (Ruido(x, y, 2, 3) - 0.5f) * 0.42f, u = x + tuerce, v = y + (Ruido(y, x, 3, 2) - 0.5f) * 0.16f;
                    float a = Mathf.SmoothStep(0f, 1f, Malla(u * 7f, v * 2f, 7, 2)), b = Mathf.SmoothStep(0f, 1f, Malla(u * 13f + 0.37f, v * 3f, 13, 3));
                    float donde = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Ruido(x, y, 3, 2) * 2.4f - 0.7f));
                    return Mathf.Pow(a, 1.5f) * 0.5f + Mathf.Pow(b, 1.7f) * 0.32f * donde + Ruido(x, y, 6, 4) * 0.18f;
                });
            if (t == Materia.Madera)
                // Aguas de la madera: anillos estirados a lo largo de la culata.
                return grandes[i] = Textura("Aguas", 512, 1f, (x, y) =>
                {
                    float onda = Ruido(x, y, 2, 3) * 3f + y * 9f;
                    return Mathf.Pow(0.5f + 0.5f * Mathf.Sin(onda * Mathf.PI * 2f), 1.6f) * 0.65f + Vetas(x, y, 4, 40) * 0.35f;
                });
            for (int k = 0; k < grandes.Length; k++)
                if (grandes[k] != null && grandes[k].name == "Manchas") return grandes[i] = grandes[k];
            return grandes[i] = Textura("Manchas", 256, 3f, (x, y) => Ruido(x, y, 4, 5));
        }

        /// <summary>De una altura 0..1 que se repite, su relieve, su claridad y su aspereza (lo hondo, más mate).</summary>
        private static Texture2D Textura(string nombre, int lado, float fuerza, Func<float, float, float> altura)
        {
            float[] h = new float[lado * lado];
            float min = float.MaxValue, max = float.MinValue;
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float a = altura((float)x / lado, (float)y / lado);
                    h[y * lado + x] = a;
                    min = Mathf.Min(min, a);
                    max = Mathf.Max(max, a);
                }
            float ancho = Mathf.Max(0.0001f, max - min);
            Color32[] c = new Color32[h.Length];
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    float a = (h[y * lado + x] - min) / ancho;
                    float dx = (h[y * lado + (x + 1) % lado] - h[y * lado + (x + lado - 1) % lado]) / ancho;
                    float dy = (h[(y + 1) % lado * lado + x] - h[(y + lado - 1) % lado * lado + x]) / ancho;
                    c[y * lado + x] = new Color(Mathf.Clamp01(0.5f - dx * fuerza * 0.5f), Mathf.Clamp01(0.5f - dy * fuerza * 0.5f), a, 1f - a);
                }
            Texture2D t = new Texture2D(lado, lado, TextureFormat.RGBA32, true, true) { name = nombre, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, filterMode = FilterMode.Trilinear };
            t.SetPixels32(c);
            t.Apply(true, true);
            return t;
        }

        private static float Azar(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        private static int Vuelta(int a, int n) { a %= n; return a < 0 ? a + n : a; }

        private static float Malla(float x, float y, int px, int py)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x0 = Vuelta(ix, px), x1 = Vuelta(ix + 1, px), y0 = Vuelta(iy, py), y1 = Vuelta(iy + 1, py);
            int s = px * 31 + py * 17;
            return Mathf.Lerp(Mathf.Lerp(Azar(x0 + s, y0), Azar(x1 + s, y0), fx), Mathf.Lerp(Azar(x0 + s, y1), Azar(x1 + s, y1), fx), fy);
        }

        private static float Ruido(float x, float y, int periodo, int octavas)
        {
            float suma = 0f, peso = 0.5f, total = 0f;
            for (int o = 0; o < octavas; o++)
            {
                suma += Malla(x * periodo, y * periodo, periodo, periodo) * peso;
                total += peso;
                peso *= 0.5f;
                periodo *= 2;
            }
            return suma / total;
        }

        /// <summary>Ruido estirado a lo largo de u: fibras, rayas y pelo.</summary>
        private static float Vetas(float x, float y, int largo, int fino)
        {
            return Malla(x * largo, y * fino, largo, fino) * 0.6f + Malla(x * largo * 3f, y * fino * 2f, largo * 3, fino * 2) * 0.4f;
        }

        /// <summary>Distancia al centro de la celda más próxima al borde: poros y grano del cuero.</summary>
        private static float Celdas(float x, float y, int n)
        {
            x *= n;
            y *= n;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float a = 9f, b = 9f;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int cx = Vuelta(ix + i, n), cy = Vuelta(iy + j, n);
                    float dx = ix + i + Azar(cx, cy + 71) - x, dy = iy + j + Azar(cx + 113, cy) - y;
                    float d = dx * dx + dy * dy;
                    if (d < a) { b = a; a = d; }
                    else if (d < b) b = d;
                }
            return Mathf.Sqrt(b) - Mathf.Sqrt(a);
        }
    }
}