# Texturas propias de Arén: tres revocos, asfalto sin las grietas de la foto, hojas dibujadas una a una y chapa de vehículo.
# Todo sale de ruido y dibujo por código; el asfalto recoloca trozos lisos de la foto CC0 que ya estaba en el proyecto, y las
# hojas usan la silueta de las ramas anteriores solo para saber dónde caben.
# Uso: powershell -File tools\texturas\nuevas_aren.ps1 [-Que liso,tosco,viejo,asfalto,hojas,chapa]
param([string]$Sale = "$PSScriptRoot\..\..\game\Assets\Resources\Foto", [string[]]$Que = @('liso','tosco','viejo','asfalto','hojas','chapa'), [int]$Lado = 2048)
$fuente = @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Threading.Tasks;
public static class NuevasAren
{
    static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216f; } }
    static float L(float a, float b, float t) { return a + (b - a) * t; }
    static float C(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
    static float S(float a, float b, float v) { float t = C((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    static int M(int a, int n) { a %= n; return a < 0 ? a + n : a; }
    static float R(float u, float v, int nx, int ny, int s)
    {
        float x = u * nx, y = v * ny; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float f = x - i, g = y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g);
        int a = M(i, nx), b = (a + 1) % nx, c = M(j, ny), d = (c + 1) % ny;
        return L(L(H(a, c, s), H(b, c, s), f), L(H(a, d, s), H(b, d, s), f), g);
    }
    static float F(float u, float v, int nx, int ny, int s, int oct) { float t = 0, k = 0.5f, sum = 0; for (int o = 0; o < oct; o++) { t += R(u, v, nx, ny, s + o) * k; sum += k; k *= 0.5f; nx *= 2; ny *= 2; } return t / sum; }
    // Distancia al borde entre celdas: grietas que casan por los lados.
    static float Borde(float u, float v, int n, int s)
    {
        float x = u * n, y = v * n; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float a = 9, b = 9;
        for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++)
        {
            float dx = i + p + 0.1f + 0.8f * H(M(i + p, n), M(j + q, n), s) - x, dy = j + q + 0.1f + 0.8f * H(M(i + p, n), M(j + q, n), s + 7) - y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < a) { b = a; a = d; } else if (d < b) b = d;
        }
        return b - a;
    }
    static void Jpg(string f, int n, Func<int, int, float[]> px, long q0)
    {
        using (Bitmap b = new Bitmap(n, n, PixelFormat.Format24bppRgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb); byte[] q = new byte[d.Stride * n]; int st = d.Stride;
            Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float[] c = px(x, y); int k = y * st + x * 3; for (int e = 0; e < 3; e++) q[k + 2 - e] = (byte)C(c[e] * 255f + 0.5f, 0f, 255f); } });
            Marshal.Copy(q, 0, d.Scan0, q.Length); b.UnlockBits(d);
            EncoderParameters p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q0);
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") b.Save(f, c, p);
        }
    }
    static float[] Normal(float[] h, int n, int x, int y, float k)
    {
        float a = (h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n]) * k, b = (h[((y + n - 1) % n) * n + x] - h[((y + 1) % n) * n + x]) * k, l = (float)Math.Sqrt(a * a + b * b + 1f);
        return new[] { 0.5f - 0.5f * a / l, 0.5f - 0.5f * b / l, 0.5f + 0.5f / l };
    }
    // 0, cal lisa con brochazos; 1, mortero tosco de arena; 2, revoco viejo con remiendos y la capa de encima saltada.
    public static void Revoco(string dir, string nombre, int tipo, int n)
    {
        float[] h = new float[n * n], tono = new float[n * n], sucio = new float[n * n], junta = new float[n * n], calido = new float[n * n];
        int s = 100 + tipo * 50;
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n; int k = y * n + x;
                float wu = u + (F(u, v, 5, 5, s, 3) - 0.5f) * 0.09f, wv = v + (F(u, v, 5, 5, s + 9, 3) - 0.5f) * 0.09f;
                float grande = F(u, v, 3, 3, s + 1, 4), medio = F(u, v, 11, 11, s + 2, 4), grano = F(u, v, 300, 300, s + 3, 2), arena = R(u, v, 700, 700, s + 4);
                // La llana deja pasadas largas en abanico, unas encima de otras.
                float llana = F(wu * 1f, wv, 7, 34, s + 5, 3) * 0.5f + F(wv, wu, 9, 40, s + 6, 3) * 0.5f;
                float alto = 0.35f * medio + 0.3f * llana, t = 0.5f + (grande - 0.5f) * 0.32f + (medio - 0.5f) * 0.2f, su = 0f, cal = grande;
                if (tipo == 0) { float brocha = F(wu, v, 160, 5, s + 7, 2); alto += 0.10f * brocha + 0.05f * grano; t += (brocha - 0.5f) * 0.12f + (llana - 0.5f) * 0.16f; }
                if (tipo == 1) { float china = 1f - Borde(u, v, 190, s + 8); china = S(0.55f, 0.95f, china) * R(u, v, 95, 95, s + 11); alto += 0.42f * china + 0.28f * grano + 0.12f * arena; t += (china - 0.25f) * 0.2f + (grano - 0.5f) * 0.3f; }
                if (tipo == 2)
                {
                    // Capa de encima perdida a corros: escalón con canto, y debajo la más basta y tostada.
                    float falta = F(wu, wv, 4, 4, s + 12, 6) + (medio - 0.5f) * 0.25f, cae = S(0.585f, 0.597f, falta), canto = S(0.565f, 0.587f, falta) * (1 - cae);
                    alto += 0.10f * grano + (1f - cae) * 0.55f + cae * 0.3f * F(u, v, 170, 170, s + 13, 2);
                    t += (grano - 0.5f) * 0.14f + canto * 0.10f - cae * 0.17f; cal += cae * 1.7f;
                }
                // Remiendos: corros casi rectos de otra amasada.
                float rem = S(0.60f, 0.615f, F(wu, wv, 3, 5, s + 20, 2)); t += rem * (tipo == 0 ? 0.05f : -0.05f); alto += rem * 0.05f; cal -= rem * 0.05f;
                // Fisuras finas, solo a trechos.
                float hebra = Borde(u + (F(u, v, 14, 14, s + 14, 4) - 0.5f) * 0.075f, v + (F(u, v, 14, 14, s + 15, 4) - 0.5f) * 0.075f, 5, s + 16), donde = S(0.5f, 0.62f, F(u, v, 5, 5, s + 17, 3));
                float raja = (1f - S(0.004f, 0.016f, hebra)) * donde * (tipo == 1 ? 0.5f : 0.85f); alto -= raja * 0.4f; t -= raja * 0.2f; su += raja * 0.6f;
                // Agua que ha escurrido: hilos casi a plomo, y picado.
                float hilo = S(0.56f, 0.86f, F(u + (R(u, v, 9, 9, s + 18) - 0.5f) * 0.012f, v, 46, 2, s + 19, 3)) * S(0.35f, 0.7f, grande); t -= hilo * 0.10f; su += hilo * 0.3f;
                float pico = S(0.80f, 0.86f, R(u, v, 150, 150, s + 21)) * S(0.55f, 0.7f, R(u, v, 26, 26, s + 22)); alto -= pico * 0.22f; t -= pico * 0.10f;
                h[k] = alto; tono[k] = t; sucio[k] = C(su, 0, 1); junta[k] = raja; calido[k] = cal;
            }
        });
        Jpg(System.IO.Path.Combine(dir, nombre + ".jpg"), n, (x, y) => { int k = y * n + x; float t = L(0.60f, 0.90f, C(tono[k], 0, 1)), w = C(0.35f + (calido[k] - 0.5f) * 0.35f, 0f, 1.3f); return new[] { t * L(0.985f, 1.03f, w), t * L(0.985f, 0.975f, w), t * L(0.97f, 0.86f, w) }; }, 90L);
        Jpg(System.IO.Path.Combine(dir, "n_" + nombre + ".jpg"), n, (x, y) => Normal(h, n, x, y, tipo == 1 ? 5.5f : 6.5f), 90L);
        Jpg(System.IO.Path.Combine(dir, "m_" + nombre + ".jpg"), n, (x, y) => { int k = y * n + x; return new[] { 1f - 0.55f * junta[k], 0.82f + 0.1f * sucio[k], C(h[k], 0f, 1f) }; }, 88L);
    }
    static byte[] Lee(string f, out int n, out int st, PixelFormat p) { using (Bitmap b = new Bitmap(f)) { n = b.Width; BitmapData d = b.LockBits(new Rectangle(0, 0, n, b.Height), ImageLockMode.ReadOnly, p); st = d.Stride; byte[] q = new byte[st * b.Height]; Marshal.Copy(d.Scan0, q, 0, q.Length); b.UnlockBits(d); return q; } }
    // Se cubre todo con manchas irregulares traídas de la franja sin grietas de la foto; las tres imágenes, con el mismo reparto.
    public static void Asfalto(string dir)
    {
        int n = 0, st; string[] pre = { "", "n_", "m_" }; byte[][] a = new byte[3][]; int[] sts = new int[3], ns = new int[3];
        for (int i = 0; i < 3; i++) { a[i] = Lee(System.IO.Path.Combine(dir, pre[i] + "asfalto.jpg"), out ns[i], out st, PixelFormat.Format24bppRgb); sts[i] = st; }
        n = ns[0]; int total = 520; float[] cx = new float[total], cy = new float[total], sx = new float[total], sy = new float[total], ra = new float[total];
        for (int i = 0; i < total; i++) { cx[i] = H(i, 1, 5); cy[i] = H(i, 2, 5); ra[i] = 0.065f + 0.03f * H(i, 5, 5); sx[i] = 0.17f + ra[i] + (0.60f - 0.17f - 2 * ra[i]) * H(i, 3, 5); sy[i] = H(i, 4, 5); }
        float[][] sal = new float[3][];
        for (int e = 0; e < 3; e++)
        {
            int m = ns[e]; sal[e] = new float[m * m * 3]; byte[] o = a[e]; int s0 = sts[e]; float[] z = sal[e];
            float med = 0; if (e == 0) { for (int k = 0; k < o.Length; k += 97) med += o[k]; med /= (o.Length / 97); }
            float[] bajo = new float[total];
            for (int i = 0; i < total; i++) { float t = 0; int c = 0; for (int q = -6; q <= 6; q++) for (int p = -6; p <= 6; p++) { int X = M((int)((sx[i] + p * ra[i] / 7) * m), m), Y = M((int)((sy[i] + q * ra[i] / 7) * m), m); t += o[Y * s0 + X * 3 + 1]; c++; } bajo[i] = t / c; }
            Parallel.For(0, m, y => { for (int x = 0; x < m; x++) {
                float u = (x + 0.5f) / m, v = (y + 0.5f) / m, r = 0, g = 0, b = 0, w = 0; float on = (F(u, v, 24, 24, 3, 3) - 0.5f) * 0.05f;
                for (int i = 0; i < total; i++)
                {
                    float dx = u - cx[i], dy = v - cy[i]; dx -= (float)Math.Round(dx); dy -= (float)Math.Round(dy); if (Math.Abs(dx) > 0.1f || Math.Abs(dy) > 0.1f) continue;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy) + on; float k = 1f - S(ra[i] * 0.55f, ra[i] * 0.95f, d); if (k <= 0) continue; k *= (float)Math.Exp(22 * H(i, 9, 9));
                    int X = M((int)((sx[i] + dx) * m), m), Y = M((int)((sy[i] + dy) * m), m), q = Y * s0 + X * 3; float gan = e == 0 ? 70f / Math.Max(30f, bajo[i]) : 1f;
                    b += o[q] * k * gan; g += o[q + 1] * k * gan; r += o[q + 2] * k * gan; w += k;
                }
                if (w <= 0) { int q = y * s0 + (int)(L(0.2f, 0.55f, u) * m) * 3; b = o[q]; g = o[q + 1]; r = o[q + 2]; w = 1; }
                r /= w * 255; g /= w * 255; b /= w * 255;
                if (e == 0) { float h1 = F(u, v, 3, 3, 40, 4), pul = F(u, v, 90, 90, 41, 2), t = 0.86f + (h1 - 0.5f) * 0.42f + (pul - 0.5f) * 0.10f; float hebra = Borde(u + (F(u, v, 20, 20, 42, 4) - 0.5f) * 0.05f, v + (F(u, v, 20, 20, 43, 4) - 0.5f) * 0.05f, 6, 44); float raja = (1 - S(0.002f, 0.010f, hebra)) * S(0.54f, 0.64f, F(u, v, 4, 4, 45, 3)) * 0.35f; t *= (1 - raja) * 1.36f; r = r * t * 1.02f; g = g * t; b = b * t * 0.97f; }
                int kk = (y * m + x) * 3; z[kk] = r; z[kk + 1] = g; z[kk + 2] = b; } });
            Jpg(System.IO.Path.Combine(dir, pre[e] + "asfalto_aren.jpg"), m, (x, y) => { int k = (y * m + x) * 3; return new[] { z[k], z[k + 1], z[k + 2] }; }, 91L);
        }
    }
    // Forma de la hoja: medio ancho según lo recorrido.
    static float Ancho(int k, float s) { if (s <= 0 || s >= 1) return 0; if (k == 1) { return (float)(Math.Pow(s, 0.42) * Math.Pow(1 - s, 0.85) * 1.75) * 0.62f; } if (k == 2) return (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(s, 0.85)), 0.8) * 0.13f; return (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(s, 0.8)), 0.9) * (k == 0 ? 0.27f : 0.24f); }
    public static void Hojas(string dir)
    {
        int n0, st; byte[] old = Lee(System.IO.Path.Combine(dir, "hojas.png"), out n0, out st, PixelFormat.Format32bppArgb); int n = 4096, t = n / 2; float[] c = new float[n * n * 4];
        float[][] verde = { new[] { .31f, .355f, .20f }, new[] { .42f, .475f, .24f }, new[] { .41f, .45f, .33f }, new[] { .35f, .405f, .225f } };
        Parallel.For(0, 4, kind =>
        {
            int ox = kind % 2 * t, oy = kind / 2 * t, z = n0 / 2, bx = kind % 2 * z, by = kind / 2 * z; Random q = new Random(1936 + kind);
            // Tallos: los de antes, que ya están en su sitio, algo más oscuros.
            for (int y = 0; y < t; y++) for (int x = 0; x < t; x++)
            {
                int k = (by + y * z / t) * st + (bx + x * z / t) * 4; float a = old[k + 3] / 255f, r = old[k + 2] / 255f, g = old[k + 1] / 255f, b = old[k] / 255f; bool palo = a > 0.5f && r > g * 1.05f && g > b;
                if (!palo) continue; int o = ((oy + y) * n + ox + x) * 4; c[o] = 0.23f; c[o + 1] = 0.17f; c[o + 2] = 0.11f; c[o + 3] = 1f;
            }
            float[] den = new float[64 * 64]; for (int j = 0; j < 64; j++) for (int i = 0; i < 64; i++) { float m = 0; int w = z / 64; for (int y = 0; y < w; y += 2) for (int x = 0; x < w; x += 2) { int k = (by + j * w + y) * st + (bx + i * w + x) * 4; if (old[k + 3] > 128 && old[k + 1] >= old[k + 2] * 0.97f) m++; } den[j * 64 + i] = m * 4f / (w * w); }
            int cuantas = kind == 1 ? 780 : kind == 2 ? 1900 : 1500; float largo = kind == 1 ? 0.062f : kind == 2 ? 0.075f : 0.056f;
            for (int i = 0, tries = 0; i < cuantas && tries < 400000; tries++)
            {
                float px = (float)q.NextDouble(), py = (float)q.NextDouble(); float dd = den[Math.Min(63, (int)(py * 64)) * 64 + Math.Min(63, (int)(px * 64))]; if (dd < 0.12f || q.NextDouble() > dd * 1.1f + 0.05f) continue; i++;
                float hondo = i / (float)cuantas, len = largo * (0.75f + 0.5f * (float)q.NextDouble()) * t, ang = (float)(Math.Atan2(py - 0.75, px - 0.5) + (q.NextDouble() - 0.5) * 2.6), incl = 0.45f + 0.55f * (float)q.NextDouble(), ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                float X = px * t - ca * len / 2, Y = py * t - sa * len / 2, luz = L(0.42f, 1.12f, hondo) * (0.85f + 0.3f * (float)q.NextDouble()), am = (float)q.NextDouble(); am = am > 0.93f ? 0.5f : am * 0.16f; float enves = kind == 2 && q.NextDouble() < 0.3 ? 0.55f : 0f, comba = ((float)q.NextDouble() - 0.5f) * 0.35f, lado = q.NextDouble() < 0.5 ? 1f : -1f;
                int R0 = (int)(len * 1.25f); float som = len * 0.10f;
                for (int pas = 0; pas < 2; pas++) for (int dy = -R0; dy <= R0; dy++) for (int dx = -R0; dx <= R0; dx++)
                {
                    float gx = dx, gy = dy; int fx = (int)(X + dx), fy = (int)(Y + dy); if (fx < 6 || fy < 6 || fx >= t - 6 || fy >= t - 6) continue; if (pas == 0) { gy -= som; gx -= som * 0.4f; }
                    float s = (gx * ca + gy * sa) / len, w = (-gx * sa + gy * ca) / len; w -= comba * s * (1 - s); w /= incl; int o = ((oy + fy) * n + ox + fx) * 4;
                    if (pas == 0) { if (c[o + 3] <= 0) continue; float an = Ancho(kind, C(s, 0.02f, 0.98f)) + 0.03f, d = Math.Abs(w) - an + Math.Max(0, Math.Max(-s, s - 1)); float k = 1 - 0.42f * (1 - S(-0.05f, 0.05f, d)); if (k < 1) { c[o] *= k; c[o + 1] *= k; c[o + 2] *= k; } continue; }
                    // Peciolo.
                    if (s < 0.02f && s > -0.14f && Math.Abs(w * incl) < 0.012f) { c[o] = 0.35f * luz; c[o + 1] = 0.36f * luz; c[o + 2] = 0.17f * luz; c[o + 3] = 1; continue; }
                    float an2 = Ancho(kind, s); float dient = kind == 1 ? 0.018f * (float)Math.Abs(Math.Sin(s * 40)) : 0; if (Math.Abs(w) > an2 - dient || an2 <= 0) continue;
                    float rel = Math.Abs(w) / an2, l = luz * (w * lado > 0 ? 1.13f : 0.84f) * (1.06f - 0.2f * rel * rel); float nervio = 1 - S(0.004f, 0.012f, Math.Abs(w)); float sec = (float)Math.Pow(Math.Max(0, Math.Sin((s - Math.Abs(w) * 0.9f) * (kind == 1 ? 34 : 46))), 14) * 0.16f; l *= 1 - sec * 0.8f; l *= 1 + nervio * 0.35f;
                    float[] v0 = verde[kind]; float r = L(v0[0], 0.55f, am), g = L(v0[1], 0.50f, am * 0.8f), b = L(v0[2], 0.16f, am); r = L(r, 0.55f, enves); g = L(g, 0.58f, enves); b = L(b, 0.50f, enves);
                    c[o] = r * l; c[o + 1] = g * l; c[o + 2] = b * l; c[o + 3] = 1;
                }
            }
        });
        // A la mitad, sin mezclar el color con lo vacío; lo vacío toma el verde medio para que no salga halo.
        int nn = n / 2; using (Bitmap b = new Bitmap(nn, nn, PixelFormat.Format32bppArgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, nn, nn), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); byte[] qx = new byte[d.Stride * nn]; int s2 = d.Stride;
            Parallel.For(0, nn, y => { for (int x = 0; x < nn; x++) { float r = 0, g = 0, bb = 0, a = 0; for (int e = 0; e < 4; e++) { int o = ((y * 2 + e / 2) * n + x * 2 + e % 2) * 4; float w = c[o + 3]; r += c[o] * w; g += c[o + 1] * w; bb += c[o + 2] * w; a += w; } float[] v0 = verde[(x >= nn / 2 ? 1 : 0) + (y >= nn / 2 ? 2 : 0)]; if (a > 0) { r /= a; g /= a; bb /= a; } else { r = v0[0] * 0.8f; g = v0[1] * 0.8f; bb = v0[2] * 0.8f; } int k = y * s2 + x * 4; qx[k] = (byte)C(bb * 255, 0, 255); qx[k + 1] = (byte)C(g * 255, 0, 255); qx[k + 2] = (byte)C(r * 255, 0, 255); qx[k + 3] = (byte)(a / 4 * 255); } });
            Marshal.Copy(qx, 0, d.Scan0, qx.Length); b.UnlockBits(d); b.Save(System.IO.Path.Combine(dir, "hojas_aren.png"), ImageFormat.Png);
        }
    }
    // Chapa pintada, 1,6 m: relieve con piel de naranja, abolladuras y rayas; en los canales, raya, churrete y mota.
    public static void Chapa(string dir)
    {
        int n = 1024; float[] h = new float[n * n], ray = new float[n * n];
        Random q = new Random(36);
        for (int i = 0; i < 420; i++)
        {
            float x = q.Next(n), y = q.Next(n), a = (float)(q.NextDouble() * Math.PI * 2), l = 12 + (float)Math.Pow(q.NextDouble(), 3) * 190, f = 0.25f + 0.75f * (float)q.NextDouble(), cv = ((float)q.NextDouble() - 0.5f) * 0.012f;
            for (float p = 0; p < l; p += 0.5f) { a += cv * 0.5f; x += (float)Math.Cos(a) * 0.5f; y += (float)Math.Sin(a) * 0.5f; int k = M((int)y, n) * n + M((int)x, n); ray[k] = Math.Max(ray[k], f * (float)Math.Sin(Math.PI * p / l)); }
        }
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float u = (x + .5f) / n, v = (y + .5f) / n; float bollo = F(u, v, 5, 5, 71, 2), piel = F(u, v, 170, 170, 72, 2), colada = F(u, v, 40, 40, 73, 3); h[y * n + x] = bollo * 2.6f + piel * 0.10f + colada * 0.16f - ray[y * n + x] * 0.12f; } });
        Jpg(System.IO.Path.Combine(dir, "n_chapa.jpg"), n, (x, y) => Normal(h, n, x, y, 2.6f), 92L);
        Jpg(System.IO.Path.Combine(dir, "m_chapa.jpg"), n, (x, y) => { float u = (x + .5f) / n, v = (y + .5f) / n; float hilo = S(0.52f, 0.82f, F(u, v, 60, 3, 75, 3)), mota = S(0.60f, 0.78f, F(u, v, 60, 60, 76, 4)); return new[] { ray[y * n + x], hilo, mota }; }, 92L);
    }
}
'@
Add-Type -TypeDefinition $fuente -ReferencedAssemblies System.Drawing
$Sale = (Resolve-Path $Sale).Path
if ($Que -contains 'liso') { [NuevasAren]::Revoco($Sale, 'revoco_liso_aren', 0, $Lado) }
if ($Que -contains 'tosco') { [NuevasAren]::Revoco($Sale, 'revoco_tosco_aren', 1, $Lado) }
if ($Que -contains 'viejo') { [NuevasAren]::Revoco($Sale, 'revoco_viejo_aren', 2, $Lado) }
if ($Que -contains 'asfalto') { [NuevasAren]::Asfalto($Sale) }
if ($Que -contains 'hojas') { [NuevasAren]::Hojas($Sale) }
if ($Que -contains 'chapa') { [NuevasAren]::Chapa($Sale) }
