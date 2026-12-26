# Tela de saco de los mapas v2 (Foto/yute_v2, n_ y m_), dibujada por código.
# Uso: powershell -File tools\texturas\yute_v2.ps1
param([string]$Sale = "$PSScriptRoot\..\..\game\Assets\Resources\Foto")
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO;
public static class YuteV2
{
    // Arpillera de 25 cm: hilos que pasan por encima y por debajo, desiguales, con nudos y manchas de tierra.
    public static void Yute(string dir)
    {
        const int n = 1024, hilos = 64; Random q = new Random(77); float[] gu = new float[hilos], gv = new float[hilos], lu = new float[hilos], lv = new float[hilos];
        for (int i = 0; i < hilos; i++) { gu[i] = 0.72f + 0.28f * (float)q.NextDouble(); gv[i] = 0.72f + 0.28f * (float)q.NextDouble(); lu[i] = 0.92f + 0.14f * (float)q.NextDouble(); lv[i] = 0.92f + 0.14f * (float)q.NextDouble(); }
        float[] h = new float[n * n], luz = new float[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            double ox = x + 2.2 * Math.Sin(y * 2 * Math.PI * 3 / n) + 1.3 * Math.Sin(y * 2 * Math.PI * 11 / n), oy = y + 2.0 * Math.Sin(x * 2 * Math.PI * 4 / n) + 1.2 * Math.Sin(x * 2 * Math.PI * 9 / n);
            double u = (ox / n * hilos + hilos) % hilos, v = (oy / n * hilos + hilos) % hilos; int iu = (int)u, iv = (int)v; double fu = u - iu - 0.5, fv = v - iv - 0.5;
            double a = Math.Abs(fu) < 0.5 * gu[iu] ? Math.Sqrt(1 - Math.Pow(fu / (0.5 * gu[iu]), 2)) : -1, b = Math.Abs(fv) < 0.5 * gv[iv] ? Math.Sqrt(1 - Math.Pow(fv / (0.5 * gv[iv]), 2)) : -1;
            double sube = (iu + iv) % 2 == 0 ? 1 : -1; double ha = a < 0 ? -1 : a * 0.5 + 0.35 * sube * Math.Cos(fv * Math.PI), hb = b < 0 ? -1 : b * 0.5 - 0.35 * sube * Math.Cos(fu * Math.PI);
            double m = Math.Max(ha, hb); h[y * n + x] = (float)(m < -0.5 ? 0 : 0.35 + 0.6 * m); 
            double fibra = Math.Sin((ha > hb ? v : u) * 14 + (ha > hb ? fu : fv) * 9) * 0.06; luz[y * n + x] = (float)((ha > hb ? lu[iu] : lv[iv]) * (0.45 + 0.6 * h[y * n + x]) + fibra);
        }
        using (Bitmap c = new Bitmap(n, n, PixelFormat.Format24bppRgb)) using (Bitmap r = new Bitmap(n, n, PixelFormat.Format24bppRgb)) using (Bitmap e = new Bitmap(n, n, PixelFormat.Format24bppRgb))
        {
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float l = luz[y * n + x], z = h[y * n + x]; double w = 0.5 + 0.25 * Math.Sin(x * 2 * Math.PI / n * 2 + 1.7 * Math.Sin(y * 2 * Math.PI / n)) + 0.25 * Math.Sin(y * 2 * Math.PI / n * 3 + x * 2 * Math.PI / n);
                l *= (float)(0.88 + 0.2 * w); c.SetPixel(x, y, Color.FromArgb(T(l * 196), T(l * 170), T(l * 128)));
                float dx = h[y * n + (x + 1) % n] - h[y * n + (x + n - 1) % n], dy = h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]; float s = 2.2f, len = (float)Math.Sqrt(dx * dx * s * s + dy * dy * s * s + 1);
                r.SetPixel(x, y, Color.FromArgb(T((-dx * s / len * 0.5f + 0.5f) * 255), T((dy * s / len * 0.5f + 0.5f) * 255), T((1 / len * 0.5f + 0.5f) * 255)));
                e.SetPixel(x, y, Color.FromArgb(T((0.45f + 0.55f * z) * 255), 240, T(z * 255)));
            }
            c.Save(Path.Combine(dir, "yute_v2.jpg"), ImageFormat.Jpeg); r.Save(Path.Combine(dir, "n_yute_v2.jpg"), ImageFormat.Jpeg); e.Save(Path.Combine(dir, "m_yute_v2.jpg"), ImageFormat.Jpeg);
        }
    }
    static int T(double v) { return (int)Math.Max(0, Math.Min(255, v)); }
}
'@
$Sale = (Resolve-Path $Sale).Path
[YuteV2]::Yute($Sale)
