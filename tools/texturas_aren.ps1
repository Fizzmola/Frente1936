# Fabrica la mampostería, el revoco y el ladrillo de Arén: dibujo propio (piedras repartidas por hiladas) con el grano de dos
# fotos CC0 que ya están en el proyecto (roca y caliza). No sale nada de Google: allí solo se miró qué aspecto tienen.
# Uso: powershell -File tools\texturas_aren.ps1      (tarda alrededor de un minuto; solo Windows)
param([string]$Sale = "$PSScriptRoot\..\game\Assets\Resources\Foto", [int]$Lado = 4096, [switch]$SoloLadrillo)
$fuente = @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Threading.Tasks;
public static class TexturasAren
{
    static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216f; } }
    static float L(float a, float b, float t) { return a + (b - a) * t; }
    static float C(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    static float S(float a, float b, float v) { float t = C((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    // Ruido que casa por los bordes: u y v de 0 a 1, 'n' celdas.
    static float R(float u, float v, int nx, int ny, int s)
    {
        float x = u * nx, y = v * ny; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
        int a = ((i % nx) + nx) % nx, b = (a + 1) % nx, c = ((j % ny) + ny) % ny, d = (c + 1) % ny;
        return L(L(H(a, c, s), H(b, c, s), f), L(H(a, d, s), H(b, d, s), f), g);
    }
    static float F(float u, float v, int n, int s, int oct) { float t = 0, k = 0.5f, sum = 0; for (int o = 0; o < oct; o++) { t += R(u, v, n, n, s + o) * k; sum += k; k *= 0.5f; n *= 2; } return t / sum; }
    class Grano { public int W; public float[] V; public float At(float x, float y) { int i = (((int)Math.Floor(x)) % W + W) % W, j = (((int)Math.Floor(y)) % W + W) % W, k = (i + 1) % W, l = (j + 1) % W; float f = x - (float)Math.Floor(x), g = y - (float)Math.Floor(y); return L(L(V[j * W + i], V[j * W + k], f), L(V[l * W + i], V[l * W + k], f), g); } }
    static float[] Borra(float[] h, int n, int r)
    {
        float[] a = new float[n * n], b = new float[n * n]; float w = 1f / (2 * r + 1);
        Parallel.For(0, n, y => { float s = 0; for (int k = -r; k <= r; k++) s += h[y * n + (k + n) % n]; for (int x = 0; x < n; x++) { a[y * n + x] = s * w; s += h[y * n + (x + r + 1) % n] - h[y * n + (x - r + n) % n]; } });
        Parallel.For(0, n, x => { float s = 0; for (int k = -r; k <= r; k++) s += a[((k + n) % n) * n + x]; for (int y = 0; y < n; y++) { b[y * n + x] = s * w; s += a[((y + r + 1) % n) * n + x] - a[((y - r + n) % n) * n + x]; } });
        return b;
    }
    // Relieve de una foto: su luz partida por la de alrededor, para quedarse solo con el grano.
    static Grano Lee(string f)
    {
        using (Bitmap b = new Bitmap(f))
        {
            int n = b.Width; BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb); byte[] q = new byte[d.Stride * n]; Marshal.Copy(d.Scan0, q, 0, q.Length); b.UnlockBits(d);
            float[] v = new float[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int k = y * d.Stride + x * 3; v[y * n + x] = (q[k] * 0.11f + q[k + 1] * 0.59f + q[k + 2] * 0.3f) / 255f; }
            float[] m = Borra(v, n, 40); for (int k = 0; k < v.Length; k++) v[k] = C(v[k] / Math.Max(0.05f, m[k]), 0.55f, 1.5f); return new Grano { W = n, V = v };
        }
    }
    static void Guarda(string f, int n, Func<int, int, float[]> px)
    {
        using (Bitmap b = new Bitmap(n, n, PixelFormat.Format24bppRgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb); byte[] q = new byte[d.Stride * n]; int st = d.Stride;
            Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float[] c = px(x, y); int k = y * st + x * 3; for (int e = 0; e < 3; e++) q[k + 2 - e] = (byte)C(c[e] * 255f + 0.5f, 0f, 255f); } });
            Marshal.Copy(q, 0, d.Scan0, q.Length); b.UnlockBits(d);
            EncoderParameters p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L);
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") b.Save(f, c, p);
        }
    }
    static float[] Normal(float[] h, int n, int x, int y, float k)
    {
        float a = (h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n]) * k, b = (h[((y + n - 1) % n) * n + x] - h[((y + 1) % n) * n + x]) * k, l = (float)Math.Sqrt(a * a + b * b + 1f);
        return new[] { 0.5f - 0.5f * a / l, 0.5f - 0.5f * b / l, 0.5f + 0.5f / l };
    }
    class Piedra { public float X, Y, W, H, R, Cs, Sn, Alto, Ox, Oy, Luz; public float[] A, B; }
    static readonly float[][] Tonos = {
        new[]{.74f,.59f,.39f}, new[]{.78f,.66f,.47f}, new[]{.70f,.54f,.35f}, new[]{.72f,.63f,.50f}, new[]{.80f,.71f,.56f},
        new[]{.64f,.42f,.29f}, new[]{.58f,.38f,.30f}, new[]{.57f,.53f,.47f}, new[]{.62f,.59f,.54f}, new[]{.69f,.50f,.36f} };
    static readonly int[] Reparto = { 0,0,0,1,1,1,2,2,3,3,3,4,4,5,5,6,7,7,8,9,9 };

    /// Mampostería: 5 x 5 m, piedras de 10 a 55 cm por hiladas y argamasa clara casi a ras.
    public static void Mamposteria(string dir, int n)
    {
        const float M = 500f; Grano g = Lee(dir + "/roca.jpg"), cal = Lee(dir + "/caliza.jpg"); Random r = new Random(1936); Func<float, float, float> E = (a, b) => a + (float)r.NextDouble() * (b - a);
        List<float> alto = new List<float>(); float suma = 0; while (suma < M - 14f) { float a = r.NextDouble() < 0.25 ? E(8f, 12f) : E(12f, 23f); alto.Add(a); suma += a; } for (int k = 0; k < alto.Count; k++) alto[k] *= M / suma;
        List<Piedra>[] filas = new List<Piedra>[alto.Count]; float[] pie = new float[alto.Count]; float y0 = 0;
        for (int f = 0; f < alto.Count; f++)
        {
            pie[f] = y0; filas[f] = new List<Piedra>(); float h = alto[f], run = 0, start = E(0f, 40f); List<float> anchos = new List<float>();
            while (run < M - 12f) { float w = C(h * E(0.95f, 2.9f), 11f, 56f); anchos.Add(w); run += w; }
            float x = start;
            foreach (float w0 in anchos)
            {
                float w = w0 * M / run; int partes = h > 16f && w < 34f && r.NextDouble() < 0.4 ? 2 : 1; float corte = partes == 2 ? E(0.38f, 0.62f) : 1f;
                for (int k = 0; k < partes; k++)
                {
                    float ph = partes == 1 ? h : k == 0 ? h * corte : h * (1f - corte), py = y0 + (k == 0 ? ph / 2f : h * corte + ph / 2f), gap = E(0.7f, 1.7f), giro = E(-0.07f, 0.07f);
                    Piedra p = new Piedra { X = x + w / 2f + E(-0.8f, 0.8f), Y = py, W = Math.Max(2.5f, w / 2f - gap), H = Math.Max(2f, ph / 2f - gap * 0.85f), Cs = (float)Math.Cos(giro), Sn = (float)Math.Sin(giro), Alto = E(0.72f, 1f), Ox = E(0f, 1024f), Oy = E(0f, 1024f), Luz = E(0.84f, 1.1f), A = Tonos[Reparto[r.Next(Reparto.Length)]], B = Tonos[Reparto[r.Next(Reparto.Length)]] };
                    p.R = Math.Min(p.W, p.H) * E(0.35f, 0.85f); filas[f].Add(p);
                }
                x += w;
            }
            y0 += h;
        }
        float[] alt = new float[n * n], d0 = new float[n * n]; int[] cual = new int[n * n]; List<Piedra> todas = new List<Piedra>(); foreach (List<Piedra> f in filas) todas.AddRange(f);
        Dictionary<Piedra, int> ids = new Dictionary<Piedra, int>(); for (int k = 0; k < todas.Count; k++) ids[todas[k]] = k;
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float px = u * M + (R(u, v, 30, 30, 5) - 0.5f) * 7f + (R(u, v, 110, 110, 6) - 0.5f) * 1.7f, py = v * M + (R(u, v, 7, 9, 7) - 0.5f) * 17f + (R(u, v, 24, 30, 8) - 0.5f) * 6.5f + (R(u, v, 120, 120, 9) - 0.5f) * 1.5f;
                float best = 99f; int id = -1;
                for (int f = 0; f < filas.Length; f++)
                {
                    float dy = py - (pie[f] + alto[f] / 2f); dy -= M * (float)Math.Round(dy / M); if (Math.Abs(dy) > alto[f] / 2f + 5f) continue;
                    foreach (Piedra p in filas[f])
                    {
                        float ax = px - p.X; ax -= M * (float)Math.Round(ax / M); if (Math.Abs(ax) > p.W + 5f) continue;
                        float ay = py - p.Y; ay -= M * (float)Math.Round(ay / M);
                        float bx = Math.Abs(ax * p.Cs + ay * p.Sn) - p.W + p.R, by = Math.Abs(ay * p.Cs - ax * p.Sn) - p.H + p.R, mx = Math.Max(bx, 0f), my = Math.Max(by, 0f);
                        float d = (float)Math.Sqrt(mx * mx + my * my) + Math.Min(Math.Max(bx, by), 0f) - p.R; if (d < best) { best = d; id = ids[p]; }
                    }
                }
                best += (F(u, v, 260, 21, 2) - 0.5f) * 1.1f;
                int q = y * n + x; d0[q] = best; cual[q] = id; Piedra s = todas[Math.Max(0, id)];
                float grano = g.At(x * 0.62f + s.Ox, y * 0.62f + s.Oy), arena = F(u, v, 900, 31, 2);
                float dentro = 0.46f + 0.5f * s.Alto * (1f - (float)Math.Exp(Math.Min(0f, best) / 1.5f)) + (grano - 1f) * 0.26f * S(0f, -2f, best) + (R(u, v, 60, 60, 12) - 0.5f) * 0.14f;
                float junta = 0.4f + (F(u, v, 70, 41, 3) - 0.5f) * 0.22f + (arena - 0.5f) * 0.07f;
                alt[q] = C(L(junta, dentro, S(0.35f, -0.45f, best)), 0f, 1f);
            }
        });
        float[] cerca = Borra(alt, n, 7), lejos = Borra(alt, n, 30);
        Guarda(dir + "/mamposteria_aren.jpg", n, (x, y) =>
        {
            int q = y * n + x; float u = (x + 0.5f) / n, v = (y + 0.5f) / n, d = d0[q]; Piedra s = todas[Math.Max(0, cual[q])];
            float grano = g.At(x * 0.62f + s.Ox, y * 0.62f + s.Oy), veta = S(0.42f, 0.7f, F(u, v, 46, 51, 4)), gris = S(0.56f, 0.76f, F(u, v, 30, 61, 5)) * 0.5f;
            float arena = F(u, v, 900, 31, 2), w = S(0.3f, -0.3f, d), polvo = S(-2.2f, 0f, d) * S(0.45f, 0.62f, F(u, v, 90, 71, 3)) * 0.55f; float[] c = new float[3]; float[] mort = { .83f, .75f, .63f };
            for (int e = 0; e < 3; e++)
            {
                float st = L(s.A[e], s.B[e], veta * 0.45f) * s.Luz; st = L(st, (e == 0 ? .50f : e == 1 ? .48f : .44f), gris); st *= L(1f, grano, 0.95f) * (0.95f + 0.1f * arena);
                float mo = mort[e] * (0.84f + 0.2f * F(u, v, 24, 81, 4)) * (0.86f + 0.28f * arena) * L(1f, cal.At(x * 0.9f, y * 0.9f), 0.4f);
                st = L(st, mo, polvo); c[e] = L(mo, st, w) * C(1f + (alt[q] - cerca[q]) * 0.7f, 0.72f, 1.15f);
            }
            // Colores de tierra: nada de ladrillo vivo.
            float gr = c[0] * 0.3f + c[1] * 0.59f + c[2] * 0.11f; for (int e = 0; e < 3; e++) c[e] = L(c[e], gr * (e == 0 ? 1.05f : e == 1 ? 1f : 0.9f), 0.34f) * 1.06f;
            return c;
        });
        Guarda(dir + "/n_mamposteria_aren.jpg", n, (x, y) => Normal(alt, n, x, y, 9f * n / 4096f));
        Guarda(dir + "/m_mamposteria_aren.jpg", n / 2, (x, y) => { int q = y * 2 * n + x * 2; float ao = C(1f - Math.Max(0f, lejos[q] - alt[q]) * 1.25f - Math.Max(0f, cerca[q] - alt[q]) * 1.2f, 0.35f, 1f); return new[] { ao, d0[q] < 0f ? 0.84f : 0.95f, alt[q] }; });
    }

    /// Ladrillo viejo de la iglesia: 40 hiladas a rompejuntas en 2,32 x 2,32 m, con la junta clara y algo comida.
    public static void Ladrillo(string dir, int n)
    {
        const int F0 = 40, C0 = 8; Grano g = Lee(dir + "/roca.jpg"); float[] alt = new float[n * n], tono = new float[n * n], en = new float[n * n];
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n, wu = u + (F(u, v, 40, 201, 3) - 0.5f) * 0.004f, wv = v + (F(u, v, 34, 205, 3) - 0.5f) * 0.006f;
                float fy = wv * F0; int j = (int)Math.Floor(fy); int jj = ((j % F0) + F0) % F0; float fx = wu * C0 + (jj % 2) * 0.5f + (H(jj, 3, 207) - 0.5f) * 0.12f; int i = (int)Math.Floor(fx), ii = ((i % C0) + C0) % C0;
                float px = fx - i, py = fy - j, bx = Math.Min(px, 1f - px) * 29f, by = Math.Min(py, 1f - py) * 5.8f, d = Math.Min(bx, by) - 0.34f - 0.25f * H(ii, jj, 209) + (F(u, v, 150, 211, 2) - 0.5f) * 0.7f;
                float w = S(-0.15f, 0.3f, d), gr = g.At(x * 0.7f + ii * 97, y * 0.7f + jj * 53); int q = y * n + x;
                en[q] = w; tono[q] = H(ii, jj, 213); alt[q] = C(L(0.36f + (F(u, v, 200, 215, 2) - 0.5f) * 0.2f, 0.62f + 0.2f * H(ii, jj, 217) + (gr - 1f) * 0.3f, w), 0f, 1f);
            }
        });
        float[] cerca = Borra(alt, n, 5);
        float[][] tierra = { new[]{.62f,.30f,.20f}, new[]{.68f,.35f,.24f}, new[]{.55f,.26f,.19f}, new[]{.70f,.41f,.29f}, new[]{.49f,.27f,.21f} };
        Guarda(dir + "/ladrillo_aren.jpg", n, (x, y) =>
        {
            int q = y * n + x; float u = (x + 0.5f) / n, v = (y + 0.5f) / n; float[] b = tierra[Math.Min(4, (int)(tono[q] * 5f))]; float[] mo = { .60f, .46f, .37f }; float[] c = new float[3];
            float sucio = 0.86f + 0.26f * F(u, v, 6, 221, 5), polvo = S(0.52f, 0.7f, F(u, v, 26, 223, 4)) * 0.4f, gr = L(1f, g.At(x * 0.7f, y * 0.7f), 0.6f);
            for (int e = 0; e < 3; e++) c[e] = L(mo[e], L(b[e], mo[e], polvo) * gr, en[q]) * sucio * C(1f + (alt[q] - cerca[q]) * 0.8f, 0.7f, 1.15f);
            return c;
        });
        Guarda(dir + "/n_ladrillo_aren.jpg", n, (x, y) => Normal(alt, n, x, y, 5f * n / 2048f));
        Guarda(dir + "/m_ladrillo_aren.jpg", n / 2, (x, y) => { int q = y * 2 * n + x * 2; return new[] { C(1f - Math.Max(0f, cerca[q] - alt[q]) * 1.6f, 0.4f, 1f), 0.9f, alt[q] }; });
    }

    /// Revoco de cal alisado a llana, casi blanco: el color de cada casa lo ponen los vértices. 4 x 4 m.
    public static void Revoco(string dir, int n)
    {
        Grano g = Lee(dir + "/caliza.jpg"); float[] alt = new float[n * n], raja = new float[n * n];
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n, wu = u + (R(u, v, 9, 9, 3) - 0.5f) * 0.05f, wv = v + (R(u, v, 9, 9, 4) - 0.5f) * 0.05f;
                float llana = R(wu, wv, 26, 90, 11) * 0.5f + R(wu, wv, 70, 34, 12) * 0.3f + F(u, v, 420, 13, 2) * 0.35f, linea = Math.Abs(F(wu, wv, 7, 91, 5) - 0.5f);
                float r = (1f - S(0f, 0.0022f, linea)) * S(0.55f, 0.66f, F(u, v, 5, 92, 2));
                raja[y * n + x] = r; alt[y * n + x] = C(0.55f + (llana - 0.57f) * 0.42f + (g.At(x * 0.5f, y * 0.5f) - 1f) * 0.12f - raja[y * n + x] * 0.35f, 0f, 1f);
            }
        });
        float[] cerca = Borra(alt, n, 5);
        Guarda(dir + "/revoco_aren.jpg", n, (x, y) =>
        {
            int q = y * n + x; float u = (x + 0.5f) / n, v = (y + 0.5f) / n, a = F(u, v, 4, 101, 5), b = F(u, v, 18, 102, 4), l = 0.83f + (a - 0.5f) * 0.16f + (b - 0.5f) * 0.1f + (alt[q] - cerca[q]) * 0.5f;
            l *= 1f - raja[q] * 0.42f; float t = S(0.4f, 0.75f, F(u, v, 6, 103, 4)) * 0.05f; return new[] { l, l * (0.972f - t * 0.4f), l * (0.925f - t) };
        });
        Guarda(dir + "/n_revoco_aren.jpg", n, (x, y) => Normal(alt, n, x, y, 3.4f * n / 2048f));
        Guarda(dir + "/m_revoco_aren.jpg", n / 2, (x, y) => { int q = y * 2 * n + x * 2; return new[] { C(1f - raja[q] * 0.5f - Math.Max(0f, cerca[q] - alt[q]) * 1.5f, 0.4f, 1f), 0.9f, alt[q] }; });
    }
}
'@
Add-Type -TypeDefinition $fuente -ReferencedAssemblies System.Drawing
$d = (Resolve-Path $Sale).Path
if (-not $SoloLadrillo) {
    [TexturasAren]::Mamposteria($d, $Lado)
    [TexturasAren]::Revoco($d, [int]($Lado / 2))
}
[TexturasAren]::Ladrillo($d, [int]($Lado / 2))
Get-ChildItem $d -Filter *_aren.jpg | ForEach-Object { "$($_.Name) $([int]($_.Length / 1kb)) KB" }
