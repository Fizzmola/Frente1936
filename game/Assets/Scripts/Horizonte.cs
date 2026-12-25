using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Qué tapan las casas y los montes desde un punto. Cada dirección guarda, de cerca a lejos, hasta qué altura tapa cada muro; como el
    /// suelo es macizo, lo que queda detrás y por debajo no se ve. No depende de hacia dónde se mire.
    /// </summary>
    public sealed class Horizonte
    {
        private const int Columnas = 4096, Escalones = 10;
        private const float Alcance = 320f;
        private static readonly float[] Cos = new float[Columnas], Sen = new float[Columnas];

        private struct Muro { public float Ax, Az, Bx, Bz, Alto; }

        private readonly List<Muro> muros = new List<Muro>();
        private readonly float[] lejos = new float[Columnas * Escalones], alza = new float[Columnas * Escalones];
        private readonly byte[] cuantos = new byte[Columnas];
        private Vector3 ojo;
        private bool hecho;

        static Horizonte()
        {
            for (int i = 0; i < Columnas; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / Columnas;
                Cos[i] = Mathf.Cos(a);
                Sen[i] = Mathf.Sin(a);
            }
        }

        public bool Vacio { get { return muros.Count == 0 && suelo == null; } }

        public void Limpia() { muros.Clear(); hecho = false; suelo = null; mirado = false; }

        /// <summary>Olvida las casas y conserva los montes, que cuesta medirlos.</summary>
        public void QuitaMuros() { muros.Clear(); hecho = false; }

        /// <summary>Paño macizo, sin puertas, desde el suelo hasta 'alto'.</summary>
        public void Pon(Vector3 a, Vector3 b, float alto) { muros.Add(new Muro { Ax = a.x, Az = a.z, Bx = b.x, Bz = b.z, Alto = alto }); }

        /// <summary>Sube cada vez que cambia el punto de vista.</summary>
        public int Vuelta { get; private set; }

        /// <summary>Prepara las preguntas desde ese punto.</summary>
        public void Mira(Vector3 desde)
        {
            if (hecho && desde.Equals(ojo)) return;
            hecho = true;
            Vuelta++;
            ojo = desde;
            if (suelo != null && (!mirado || (ojo - cima).sqrMagnitude > Holgura * Holgura)) MiraSuelo();
            System.Array.Clear(cuantos, 0, Columnas);
            for (int i = 0; i < muros.Count; i++)
            {
                Muro m = muros[i];
                float ax = m.Ax - ojo.x, az = m.Az - ojo.z, dx = m.Bx - m.Ax, dz = m.Bz - m.Az;
                float cruce = ax * dz - az * dx, largo = dx * dx + dz * dz;
                if (largo < 0.01f || cruce * cruce > Alcance * Alcance * largo) continue;
                float t = Mathf.Clamp01(-(ax * dx + az * dz) / largo), nx = ax + dx * t, nz = az + dz * t;
                float cerca = nx * nx + nz * nz;
                // Pegado al muro, el ángulo no es de fiar.
                if (cerca < 0.04f || cerca > Alcance * Alcance) continue;
                float p = Angulo(ax, az), q = Angulo(ax + dx, az + dz), giro = q - p;
                if (giro > Columnas / 2) giro -= Columnas;
                else if (giro < -Columnas / 2) giro += Columnas;
                float de = giro < 0f ? p + giro : p, a = de + Mathf.Abs(giro);
                for (int c = Mathf.CeilToInt(de - 0.5f); c + 0.5f <= a; c++)
                {
                    int col = c & (Columnas - 1);
                    float bajo = Cos[col] * dz - Sen[col] * dx;
                    if (bajo < 1e-5f && bajo > -1e-5f) continue;
                    float r = cruce / bajo;
                    if (r > 0.1f) Apunta(col, r, (m.Alto - ojo.y) / r);
                }
            }
        }

        private static float Angulo(float x, float z)
        {
            float a = Mathf.Atan2(z, x) * (Columnas / (Mathf.PI * 2f));
            return a < 0f ? a + Columnas : a;
        }

        private void Apunta(int col, float r, float tan)
        {
            int de = col * Escalones, n = cuantos[col], k = 0;
            while (k < n && lejos[de + k] <= r) k++;
            if (k > 0 && alza[de + k - 1] >= tan) return;
            int fin = k;
            while (fin < n && alza[de + fin] <= tan) fin++;
            int quedan = n - fin;
            if (fin == k)
            {
                // Sin sitio se olvida el más lejano: se dibuja de más, nunca de menos.
                if (k == Escalones) return;
                if (n == Escalones) quedan--;
                for (int i = quedan - 1; i >= 0; i--)
                {
                    lejos[de + k + 1 + i] = lejos[de + k + i];
                    alza[de + k + 1 + i] = alza[de + k + i];
                }
            }
            else
                for (int i = 0; i < quedan; i++)
                {
                    lejos[de + k + 1 + i] = lejos[de + fin + i];
                    alza[de + k + 1 + i] = alza[de + fin + i];
                }
            lejos[de + k] = r;
            alza[de + k] = tan;
            cuantos[col] = (byte)(k + 1 + quedan);
        }

        // ---- montes ------------------------------------------------------------

        private const int Rumbos = 1024, Pasos = 110;
        /// <summary>Metros que se puede mover el ojo sin volver a mirar los montes.</summary>
        private const float Holgura = 1.5f;
        private static readonly float[] Radio = new float[Pasos];
        private float[] suelo;
        private int sueloAncho, sueloAlto;
        private float sueloCelda;
        private readonly float[] cresta = new float[Rumbos * Pasos];
        private Vector3 cima;
        private bool mirado;

        /// <summary>
        /// Altura del terreno por celdas, de sur a norte. Cada celda lleva la cota más baja de su alrededor (una celda a cada
        /// lado): así una loma nunca tapa más de lo que tapa.
        /// </summary>
        public void PonSuelo(float[] bajas, int ancho, int alto, float celda)
        {
            suelo = bajas;
            sueloAncho = ancho;
            sueloAlto = alto;
            sueloCelda = celda;
            mirado = false;
            for (int k = 0; k < Pasos; k++) Radio[k] = k < 50 ? 14f + k * 8f : 414f + (k - 50) * 16f;
        }

        private void MiraSuelo()
        {
            mirado = true;
            cima = ojo;
            for (int c = 0; c < Rumbos; c++)
            {
                int col = c * (Columnas / Rumbos) + Columnas / Rumbos / 2, de = c * Pasos;
                float cos = Cos[col] / sueloCelda, sen = Sen[col] / sueloCelda, x = cima.x / sueloCelda, z = cima.z / sueloCelda, tope = -1e9f;
                for (int k = 0; k < Pasos; k++)
                {
                    float r = Radio[k], i = x + cos * r, j = z + sen * r;
                    if (i >= 0f && j >= 0f && i < sueloAncho && j < sueloAlto)
                    {
                        float tan = (suelo[(int)j * sueloAncho + (int)i] - cima.y - Holgura) / r;
                        if (tan > tope) tope = tan;
                    }
                    cresta[de + k] = tope;
                }
            }
        }

        private bool TapaMonte(Bounds caja)
        {
            Vector3 min = caja.min, max = caja.max;
            float x0 = min.x - cima.x, x1 = max.x - cima.x, z0 = min.z - cima.z, z1 = max.z - cima.z;
            float nx = x0 > 0f ? x0 : x1 < 0f ? x1 : 0f, nz = z0 > 0f ? z0 : z1 < 0f ? z1 : 0f, cerca = Mathf.Sqrt(nx * nx + nz * nz) - Holgura;
            if (cerca < 40f) return false;
            // El último paso que queda delante de la caja, con el ancho de su celda.
            float hasta = cerca - sueloCelda * 1.5f;
            int k = hasta < 406f ? Mathf.FloorToInt((hasta - 14f) / 8f) : Mathf.Min(Pasos - 1, hasta < 414f ? 49 : 50 + Mathf.FloorToInt((hasta - 414f) / 16f));
            if (k < 0) return false;
            float alto = max.y - cima.y + Holgura + 0.3f, tan;
            if (alto >= 0f) tan = alto / cerca;
            else
            {
                float fx = Mathf.Max(-x0, x1), fz = Mathf.Max(-z0, z1);
                tan = alto / Mathf.Sqrt(fx * fx + fz * fz);
            }
            float medio = Angulo((x0 + x1) * 0.5f, (z0 + z1) * 0.5f), menos = 0f, mas = 0f;
            for (int e = 0; e < 4; e++)
            {
                float d = Angulo((e & 1) == 0 ? x0 : x1, e < 2 ? z0 : z1) - medio;
                if (d > Columnas / 2) d -= Columnas;
                else if (d < -Columnas / 2) d += Columnas;
                if (d < menos) menos = d;
                if (d > mas) mas = d;
            }
            int fin = Mathf.FloorToInt((medio + mas) * Rumbos / Columnas) + 1;
            for (int c = Mathf.FloorToInt((medio + menos) * Rumbos / Columnas) - 1; c <= fin; c++)
                if (cresta[(c & (Rumbos - 1)) * Pasos + k] <= tan) return false;
            return true;
        }

        /// <summary>La caja entera queda detrás de muros o de un monte.</summary>
        public bool Tapa(Bounds caja)
        {
            return suelo != null && mirado && TapaMonte(caja) || muros.Count > 0 && TapaMuro(caja);
        }

        private bool TapaMuro(Bounds caja)
        {
            Vector3 min = caja.min, max = caja.max;
            float x0 = min.x - ojo.x - 0.05f, x1 = max.x - ojo.x + 0.05f, z0 = min.z - ojo.z - 0.05f, z1 = max.z - ojo.z + 0.05f;
            float nx = x0 > 0f ? x0 : x1 < 0f ? x1 : 0f, nz = z0 > 0f ? z0 : z1 < 0f ? z1 : 0f;
            float cerca = Mathf.Sqrt(nx * nx + nz * nz);
            if (cerca < 0.5f) return false;
            float alto = max.y - ojo.y + 0.05f, tan;
            if (alto >= 0f) tan = alto / cerca;
            else
            {
                float fx = Mathf.Max(-x0, x1), fz = Mathf.Max(-z0, z1);
                tan = alto / Mathf.Sqrt(fx * fx + fz * fz);
            }
            // Las cuatro esquinas, medidas desde la dirección del centro: la caja no rodea al ojo, así que no pasan de media vuelta.
            float medio = Angulo((x0 + x1) * 0.5f, (z0 + z1) * 0.5f), menos = 0f, mas = 0f;
            for (int k = 0; k < 4; k++)
            {
                float d = Angulo((k & 1) == 0 ? x0 : x1, k < 2 ? z0 : z1) - medio;
                if (d > Columnas / 2) d -= Columnas;
                else if (d < -Columnas / 2) d += Columnas;
                if (d < menos) menos = d;
                if (d > mas) mas = d;
            }
            int hasta = Mathf.FloorToInt(medio + mas) + 1;
            for (int c = Mathf.FloorToInt(medio + menos) - 1; c <= hasta; c++)
            {
                int col = c & (Columnas - 1), de = col * Escalones, n = cuantos[col], k = 0;
                while (k < n && alza[de + k] < tan) k++;
                if (k == n || lejos[de + k] > cerca) return false;
            }
            return true;
        }
    }
}