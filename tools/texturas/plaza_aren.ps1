# Prepara los materiales de la Plaza Mayor a partir de cinco texturas CC0 de Poly Haven a 4K (diff, nor_gl, arm y disp en -Origen).
# Salen {,n_,m_}NOMBRE.jpg: color; relieve; y oclusión, aspereza y altura en una sola imagen.
#   powershell -File tools\texturas\plaza_aren.ps1 -Origen CARPETA
param([string]$Origen, [string]$Sale = "$PSScriptRoot\..\..\game\Assets\Resources\Foto")
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Runtime.InteropServices; using System.Threading.Tasks;
public static class PlazaAren
{
    static byte[] Lee(string f, int n)
    {
        using (Image i = Image.FromFile(f)) using (Bitmap b = new Bitmap(n, n, PixelFormat.Format24bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; using (ImageAttributes a = new ImageAttributes()) { a.SetWrapMode(WrapMode.Tile); g.DrawImage(i, new Rectangle(0, 0, n, n), 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, a); } }
            BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb); byte[] q = new byte[n * n * 3]; for (int y = 0; y < n; y++) Marshal.Copy(d.Scan0 + y * d.Stride, q, y * n * 3, n * 3); b.UnlockBits(d); return q;
        }
    }
    static void Pon(string f, int n, byte[] q, long calidad)
    {
        using (Bitmap b = new Bitmap(n, n, PixelFormat.Format24bppRgb))
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb); for (int y = 0; y < n; y++) Marshal.Copy(q, y * n * 3, d.Scan0 + y * d.Stride, n * 3); b.UnlockBits(d);
            EncoderParameters p = new EncoderParameters(1); p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, calidad);
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") b.Save(f, c, p);
        }
    }
    static float C(float v) { return v < 0f ? 0f : v > 255f ? 255f : v; }
    /// media: luz media que se busca (0-1); viveza: 1 deja el color, 0 gris; r, g, b: tinte.
    public static string Haz(string de, string a, int n, float media, float viveza, float r, float g, float b, float contraste)
    {
        byte[] q = Lee(de + "_diff.jpg", n); double s = 0; for (int k = 0; k < q.Length; k += 3) s += q[k] * 0.11 + q[k + 1] * 0.59 + q[k + 2] * 0.3; float m = (float)(s / (n * n)), gana = media * 255f / m; float[] t = { b, g, r };
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { int k = (y * n + x) * 3; float l = q[k] * 0.11f + q[k + 1] * 0.59f + q[k + 2] * 0.3f, l2 = m + (l - m) * contraste; for (int e = 0; e < 3; e++) q[k + e] = (byte)C((l2 + (q[k + e] - l) * viveza) * gana * t[e]); } });
        int i = a.LastIndexOf('\\') + 1; string dir = a.Substring(0, i), name = a.Substring(i);
        Pon(dir + name + ".jpg", n, q, 88); Pon(dir + "n_" + name + ".jpg", n, Lee(de + "_nor_gl.jpg", n), 90);
        int h = n / 2; byte[] arm = Lee(de + "_arm.jpg", h), alto = Lee(de + "_disp.jpg", h), o = new byte[h * h * 3]; int lo = 255, hi = 0; for (int k = 0; k < alto.Length; k += 3 * 7) { lo = Math.Min(lo, alto[k]); hi = Math.Max(hi, alto[k]); }
        for (int k = 0; k < o.Length; k += 3) { o[k + 2] = arm[k + 2]; o[k + 1] = arm[k + 1]; o[k] = (byte)C((alto[k] - lo) * 255f / Math.Max(1, hi - lo)); }
        Pon(dir + "m_" + name + ".jpg", h, o, 88); return name + ": media original " + (m / 255f).ToString("0.00") + ", altura " + lo + "-" + hi;
    }
}
'@
$s = (Resolve-Path $Sale).Path; $o = (Resolve-Path $Origen).Path
[PlazaAren]::Haz("$o\stone_pathway", "$s\losa_aren", 2048, 0.40, 0.8, 1.0, 1.0, 0.97, 1.0)
[PlazaAren]::Haz("$o\pavement_04", "$s\adoquin_aren", 3072, 0.44, 0.3, 1.02, 1.0, 0.99, 0.72)
[PlazaAren]::Haz("$o\weathered_planks", "$s\tabla_aren", 2048, 0.42, 0.9, 1.04, 1.0, 0.94, 1.1)
[PlazaAren]::Haz("$o\rock_face_03", "$s\sillar_aren", 2048, 0.60, 0.7, 1.0, 1.0, 1.0, 0.8)
[PlazaAren]::Haz("$o\painted_plaster_wall", "$s\cal_plaza_aren", 2048, 0.82, 0.35, 1.02, 1.0, 0.955, 1.35)
