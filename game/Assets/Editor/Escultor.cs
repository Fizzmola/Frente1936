using System.Collections.Generic;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Cabeza, manos y botas de los soldados, esculpidas por código al importar en lugar de las cajas del modelo de Blender.
    /// Coordenadas de la malla: x a la derecha, -y hacia delante, z arriba, en metros. Caras inventadas, de nadie real.
    /// La «pintura» de cada punto va al alfa del color: 1 piel, 0,9 barba de dos días, 0,75 labio, 0,5 blanco del ojo, 0 iris.
    /// </summary>
    public static class Escultor
    {
        public sealed class Pieza
        {
            public readonly List<Vector3> Puntos = new List<Vector3>();
            public readonly List<float> Pintura = new List<float>();
            public readonly List<MallaFina.Cara> Caras = new List<MallaFina.Cara>();

            public int Punto(Vector3 p, float pintura = 1f)
            {
                Puntos.Add(p);
                Pintura.Add(pintura);
                return Puntos.Count - 1;
            }

            /// <summary>Cuadro a-b-c-d; se orienta hacia fuera respecto al centro dado.</summary>
            public void Cuadro(int a, int b, int c, int d, int sub, Vector3 centro)
            {
                Tri(a, b, c, sub, centro);
                Tri(a, c, d, sub, centro);
            }

            /// <summary>Triángulo en el orden dado: en la nariz y los labios la cara mira tan abajo que el centro engaña.</summary>
            public void Fijo(int a, int b, int c, int sub)
            {
                if (a != b && b != c && a != c) Caras.Add(new MallaFina.Cara { A = a, B = b, C = c, Sub = sub });
            }

            public void Tri(int a, int b, int c, int sub, Vector3 centro)
            {
                if (a == b || b == c || a == c) return;
                Vector3 n = Vector3.Cross(Puntos[b] - Puntos[a], Puntos[c] - Puntos[a]);
                if (Vector3.Dot(n, (Puntos[a] + Puntos[b] + Puntos[c]) / 3f - centro) < 0f) { int x = b; b = c; c = x; }
                Caras.Add(new MallaFina.Cara { A = a, B = b, C = c, Sub = sub });
            }
        }

        private static float G(float x, float z, float cx, float cz, float sx, float sz)
        {
            float a = (x - cx) / sx, b = (z - cz) / sz;
            return Mathf.Exp(-a * a - b * b);
        }

        private static float Suave(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ---- cabeza -------------------------------------------------------------------

        /// <param name="tipo">0, cara afeitada; 1, ancha y con bigote; 2, afilada y con perilla.</param>
        public static Pieza Cabeza(int tipo, int piel, int pelo)
        {
            Pieza p = new Pieza();
            const int lon = 96, lat = 84;
            float[] angulo = new float[lon], altura = new float[lat + 1];
            // Más puntos delante y entre la ceja y la barbilla, que es donde se mira.
            for (int i = 0; i < lon; i++)
            {
                float t = i * 2f / lon - 1f;
                angulo[i] = Mathf.PI * Mathf.Sign(t) * (0.42f * Mathf.Abs(t) + 0.58f * Mathf.Pow(Mathf.Abs(t), 2.6f));
            }
            for (int j = 0; j <= lat; j++)
            {
                float t = (float)j / lat;
                altura[j] = Mathf.PI * (t + 0.075f * Mathf.Sin(t * Mathf.PI * 2f + 0.35f) - 0.075f * Mathf.Sin(0.35f) * (1f - t) - 0.075f * Mathf.Sin(0.35f) * t);
            }
            int[,] id = new int[lat + 1, lon];
            float[,] capa = new float[lat + 1, lon];
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    if ((j == 0 || j == lat) && i > 0) { id[j, i] = id[j, 0]; capa[j, i] = capa[j, 0]; continue; }
                    Vector3 q = Cara(angulo[i], altura[j], tipo);
                    float mechon = Pelo(q, tipo);
                    capa[j, i] = mechon;
                    Vector3 fuera = new Vector3(q.x, q.y, q.z * 0.6f).normalized;
                    id[j, i] = p.Punto(q + fuera * 0.0065f * Suave(0.5f, 0.85f, mechon), Pintura(q, tipo));
                }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int k = (i + 1) % lon;
                    float m = (capa[j, i] + capa[j + 1, i] + capa[j, k] + capa[j + 1, k]) / 4f;
                    int sub = m > 0.5f ? pelo : piel;
                    p.Fijo(id[j, i], id[j + 1, k], id[j, k], sub);
                    p.Fijo(id[j, i], id[j + 1, i], id[j + 1, k], sub);
                }
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Ojo(p, lado, piel);
                Oreja(p, lado, piel);
                Ceja(p, lado, tipo, pelo);
            }
            if (tipo == 1) Bigote(p, pelo);
            return p;
        }

        /// <summary>Punto de la cara: elipsoide con mandíbula, y encima frente, cuencas, pómulos, nariz, boca y barbilla.</summary>
        private static Vector3 Cara(float a, float b, int tipo)
        {
            float z = 0.112f * Mathf.Cos(b), anillo = Mathf.Sin(b);
            float x = Mathf.Sin(a) * anillo, f = Mathf.Cos(a) * anillo;
            // Por delante y por debajo el cráneo no se cierra como una bola: baja recto hasta la barbilla.
            float bajo = Suave(0.01f, -0.07f, z), delante = Suave(-0.25f, 0.55f, Mathf.Cos(a));
            float recto = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(z) / 0.112f, 4.2f)), 1f / 4.2f);
            float lleno = Mathf.Lerp(anillo, recto, bajo * delante);
            x = Mathf.Sin(a) * lleno * 0.0765f;
            f = Mathf.Cos(a) * lleno * (Mathf.Cos(a) > 0f ? 0.088f : 0.095f);
            float quijada = tipo == 1 ? 0.8f : tipo == 2 ? 0.66f : 0.73f;
            x *= Mathf.Lerp(1f, quijada, Suave(-0.03f, -0.105f, z));
            // Nuca: se mete hacia el cuello.
            if (f < 0f) f *= Mathf.Lerp(1f, 0.72f, Suave(-0.03f, -0.1f, z));
            // Barbilla redonda vista desde abajo.
            f -= Mathf.Max(0f, f) * 0.16f * Suave(-0.092f, -0.112f, z);
            if (f > 0f)
            {
                float ax = Mathf.Abs(x), ancha = tipo == 1 ? 1.25f : tipo == 2 ? 0.85f : 1f;
                float d = 0f;
                d += 0.0055f * G(ax, z, 0.026f, 0.024f, 0.02f, 0.008f);
                d -= 0.0135f * G(ax, z, 0.031f, 0.003f, 0.0165f, 0.0095f);
                // Párpados: el de arriba, más grueso y caído.
                d += 0.0085f * G(ax, z, 0.031f, 0.0092f, 0.0145f, 0.0036f);
                d += 0.0055f * G(ax, z, 0.031f, -0.0042f, 0.0135f, 0.0032f);
                d += 0.0050f * G(ax, z, 0.046f, -0.020f, 0.015f, 0.013f);
                d -= 0.0040f * G(ax, z, 0.044f, -0.052f, 0.014f, 0.018f);
                // Nariz: caballete que sale poco a poco y punta con aletas.
                float baja = Mathf.InverseLerp(0.016f, -0.027f, z);
                float larga = z > 0.016f ? Suave(0.034f, 0.016f, z) * 0.004f : z < -0.027f ? 0.0245f * Suave(-0.041f, -0.029f, z) : Mathf.Lerp(0.004f, 0.0245f, Mathf.Pow(baja, 1.15f));
                float gruesa = Mathf.Lerp(0.0075f, 0.0105f, baja) * ancha;
                d += larga * Mathf.Exp(-Mathf.Pow(ax / gruesa, 2.4f));
                d += 0.0075f * G(ax, z, 0.0125f * ancha, -0.031f, 0.0058f, 0.0062f);
                // Boca.
                d += 0.0048f * G(ax, z, 0f, -0.0505f, 0.021f, 0.0045f);
                d -= 0.0058f * G(ax, z, 0f, -0.0562f, 0.024f, 0.0026f);
                d += 0.0058f * G(ax, z, 0f, -0.0625f, 0.018f, 0.0048f);
                d -= 0.0035f * G(ax, z, 0f, -0.0715f, 0.02f, 0.005f);
                d += (tipo == 2 ? 0.0085f : 0.0065f) * G(ax, z, 0f, -0.088f, 0.019f, 0.012f);
                // Surco de la nariz a la comisura.
                d -= 0.0022f * G(ax - (-0.034f - z) * 0.5f, z, 0.021f, -0.044f, 0.0045f, 0.013f);
                f += d * Suave(0f, 0.03f, f);
            }
            return new Vector3(x, -f, z);
        }

        /// <summary>1, dentro del pelo; 0, piel. La raya del pelo sube en las sienes y baja en patillas y nuca.</summary>
        private static float Pelo(Vector3 q, int tipo)
        {
            float f = -q.y, linea;
            if (f > 0.055f) linea = 0.071f;
            else if (f > 0.02f) linea = Mathf.Lerp(0.03f, 0.071f, Mathf.InverseLerp(0.02f, 0.055f, f));
            else if (f > 0.006f) linea = Mathf.Lerp(-0.022f, 0.03f, Mathf.InverseLerp(0.006f, 0.02f, f));
            else if (f > -0.026f) linea = 0.028f;
            else linea = Mathf.Lerp(0.028f, -0.058f, Mathf.InverseLerp(-0.026f, -0.045f, f));
            float cabello = Mathf.InverseLerp(-0.005f, 0.005f, q.z - linea);
            if (tipo == 2)
            {
                float perilla = G(Mathf.Abs(q.x), q.z, 0f, -0.093f, 0.026f, 0.022f) * (f > 0.02f ? 1f : 0f);
                cabello = Mathf.Max(cabello, Suave(0.35f, 0.65f, perilla));
            }
            return cabello;
        }

        private static float Pintura(Vector3 q, int tipo)
        {
            float ax = Mathf.Abs(q.x), f = -q.y;
            // Labio de arriba con su arco en el centro; el de abajo, más lleno y más corto.
            float fino = 1f - Mathf.Clamp01(ax / 0.0225f), sube = -0.0565f + 0.0068f * Mathf.Pow(fino, 0.55f) - 0.0016f * G(ax, 0f, 0f, 0f, 0.0035f, 1f), baja = -0.0565f - 0.0092f * Mathf.Pow(Mathf.Clamp01(1f - ax / 0.019f), 0.6f);
            if (f > 0.05f && q.z < sube && q.z > baja) return 0.75f;
            // La barba empieza poco a poco en la mejilla y se corta alrededor de la boca.
            float raya = -0.03f - 0.42f * Mathf.Max(0f, 0.046f - ax) * Suave(0.012f, 0.03f, ax);
            return Mathf.Lerp(1f, 0.9f, Suave(0.004f, 0.022f, f) * Suave(raya, raya - 0.018f, q.z));
        }

        private static void Ojo(Pieza p, int lado, int piel)
        {
            Vector3 c = new Vector3(lado * 0.031f, -0.0645f, 0.0025f);
            float[] anillo = { 0f, 13f, 24f, 29f, 52f, 88f };
            float[] pinta = { 0f, 0f, 0.12f, 0.5f, 0.5f, 0.5f };
            const int n = 24;
            int[] antes = null;
            for (int j = 0; j < anillo.Length; j++)
            {
                int[] fila = new int[n];
                for (int i = 0; i < n; i++)
                {
                    if (j == 0 && i > 0) { fila[i] = fila[0]; continue; }
                    float a = anillo[j] * Mathf.Deg2Rad, b = i * Mathf.PI * 2f / n;
                    fila[i] = p.Punto(c + new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * 0.0148f, -Mathf.Cos(a) * 0.0125f, Mathf.Sin(a) * Mathf.Sin(b) * 0.0125f), pinta[j]);
                }
                if (antes != null) for (int i = 0; i < n; i++) p.Cuadro(antes[i], antes[(i + 1) % n], fila[(i + 1) % n], fila[i], piel, c);
                antes = fila;
            }
        }

        private static void Oreja(Pieza p, int lado, int piel)
        {
            // Hoja ovalada, abierta hacia atrás, con el borde vuelto y la concha hundida.
            Vector3 c = new Vector3(lado * 0.079f, 0.006f, -0.006f);
            float[] radio = { 1f, 1.05f, 0.92f, 0.72f, 0.45f, 0f }, sale = { -0.006f, 0.005f, 0.0085f, 0.005f, 0.001f, 0f };
            const int n = 18;
            int[] antes = null;
            Vector3 dentro = c - new Vector3(lado * 0.02f, 0f, 0f);
            for (int j = 0; j < radio.Length; j++)
            {
                int[] fila = new int[n];
                for (int i = 0; i < n; i++)
                {
                    if (j == radio.Length - 1 && i > 0) { fila[i] = fila[0]; continue; }
                    float b = i * Mathf.PI * 2f / n, sz = Mathf.Sin(b), sy = Mathf.Cos(b);
                    // Lóbulo más estrecho que la parte de arriba.
                    float ancho = Mathf.Lerp(0.0115f, 0.018f, Mathf.InverseLerp(-1f, 0.6f, sz));
                    float atras = sy * ancho * radio[j];
                    fila[i] = p.Punto(c + new Vector3(lado * (sale[j] + Mathf.Max(0f, atras) * 0.45f), atras, sz * 0.031f * radio[j]));
                }
                if (antes != null) for (int i = 0; i < n; i++) p.Cuadro(antes[i], antes[(i + 1) % n], fila[(i + 1) % n], fila[i], piel, dentro);
                antes = fila;
            }
        }

        private static void Ceja(Pieza p, int lado, int tipo, int pelo)
        {
            float grosor = tipo == 1 ? 0.0052f : 0.004f;
            List<Vector3> eje = new List<Vector3>();
            List<float> r = new List<float>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f, x = Mathf.Lerp(0.0105f, 0.05f, t);
                float z = 0.0195f + 0.0055f * Mathf.Sin(t * Mathf.PI * 0.85f) - 0.003f * t;
                eje.Add(EnLaCara(lado * x, z, tipo, 0.0002f));
                r.Add(grosor * Mathf.Lerp(1f, 0.35f, t * t));
            }
            Tubo(p, eje, r, 6, 0.5f, pelo, Vector3.up);
        }

        private static void Bigote(Pieza p, int pelo)
        {
            List<Vector3> eje = new List<Vector3>();
            List<float> r = new List<float>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 6f - 1f;
                eje.Add(EnLaCara(t * 0.028f, -0.0445f - 0.0065f * t * t, 1, 0.001f));
                r.Add(0.0058f * Mathf.Lerp(1f, 0.3f, Mathf.Abs(t) * Mathf.Abs(t)));
            }
            Tubo(p, eje, r, 7, 0.7f, pelo, Vector3.up);
        }

        /// <summary>El punto de la cara con esa x y esa z, buscado sobre la superficie.</summary>
        private static Vector3 EnLaCara(float x, float z, int tipo, float fuera)
        {
            float b = Mathf.Acos(Mathf.Clamp(z / 0.112f, -1f, 1f)), a = 0f, d = 0.8f;
            for (int k = 0; k < 24; k++)
            {
                a += Cara(a, b, tipo).x < x ? d : -d;
                d *= 0.7f;
            }
            return Cara(a, b, tipo) + new Vector3(0f, -fuera, 0f);
        }

        // ---- manos y botas ----------------------------------------------------------------

        /// <summary>Mano medio cerrada, con la palma hacia abajo y los dedos hacia fuera; lado -1, izquierda.</summary>
        public static void Mano(Pieza p, int lado, int piel)
        {
            Tubo(p, new List<Vector3> { V(lado, 0.67f, 0f, 1.435f), V(lado, 0.72f, 0f, 1.435f), V(lado, 0.755f, -0.001f, 1.434f) }, new List<float> { 0.027f, 0.0265f, 0.029f }, 12, 0.78f, piel, Vector3.forward);
            Bola(p, V(lado, 0.79f, -0.002f, 1.432f), new Vector3(0.052f, 0.0415f, 0.0185f), 14, 10, 2.7f, piel);
            for (int d = 0; d < 4; d++)
            {
                float y = -0.0305f + d * 0.0192f, largo = d == 0 ? 0.92f : d == 1 ? 1.03f : d == 2 ? 0.97f : 0.78f;
                float grueso = d == 3 ? 0.0082f : 0.0095f;
                List<Vector3> eje = new List<Vector3>();
                List<float> r = new List<float>();
                Vector3 q = new Vector3(0.822f + (d == 3 ? -0.006f : 0f), y, 1.434f);
                float giro = 14f;
                float[] falange = { 0.018f, 0.018f, 0.0145f, 0.0145f, 0.011f, 0.009f };
                float[] dobla = { 8f, 34f, 8f, 36f, 10f, 12f };
                eje.Add(V(lado, q.x - 0.014f, q.y, q.z));
                r.Add(grueso);
                eje.Add(V(lado, q.x, q.y, q.z));
                r.Add(grueso * 1.08f);
                for (int k = 0; k < falange.Length; k++)
                {
                    giro += dobla[k];
                    q += new Vector3(Mathf.Cos(giro * Mathf.Deg2Rad), 0f, -Mathf.Sin(giro * Mathf.Deg2Rad)) * falange[k] * largo;
                    eje.Add(V(lado, q.x, q.y, q.z));
                    r.Add(grueso * (k % 2 == 1 && k < 4 ? 1.02f : 0.94f) * Mathf.Lerp(1f, 0.82f, k / 5f));
                }
                Tubo(p, eje, r, 9, 1f, piel, Vector3.up);
            }
            Tubo(p, new List<Vector3> { V(lado, 0.763f, -0.024f, 1.428f), V(lado, 0.785f, -0.046f, 1.42f), V(lado, 0.808f, -0.058f, 1.411f), V(lado, 0.828f, -0.061f, 1.401f), V(lado, 0.843f, -0.059f, 1.392f) },
                new List<float> { 0.0145f, 0.0135f, 0.0108f, 0.0108f, 0.0085f }, 9, 1f, piel, Vector3.forward);
        }

        private static Vector3 V(int lado, float x, float y, float z) { return new Vector3(lado * x, y, z); }

        /// <summary>Bota de cuero con puntera redonda, empeine y caña, y suela con tacón.</summary>
        public static void Bota(Pieza p, int lado, int cuero, int suela)
        {
            float cx = lado * 0.095f;
            float[] y = { -0.207f, -0.202f, -0.190f, -0.170f, -0.145f, -0.115f, -0.085f, -0.055f, -0.025f, 0.005f, 0.033f, 0.052f, 0.062f };
            float[] w = { 0.010f, 0.022f, 0.035f, 0.044f, 0.0485f, 0.0485f, 0.0455f, 0.042f, 0.040f, 0.0395f, 0.037f, 0.029f, 0.014f };
            float[] h = { 0.026f, 0.036f, 0.047f, 0.055f, 0.060f, 0.066f, 0.079f, 0.099f, 0.118f, 0.127f, 0.127f, 0.123f, 0.112f };
            const int n = 14;
            int[] antes = null;
            for (int j = 0; j < y.Length; j++)
            {
                int[] fila = new int[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    // El seno de pi sale un pelo negativo y su potencia no es un número: faltaba un lado entero de cada bota.
                    float a = i * Mathf.PI / n, c = Mathf.Cos(a), s = Mathf.Max(0f, Mathf.Sin(a));
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.72f), z = Mathf.Pow(s, 0.8f);
                    // El empeine es más estrecho que la planta.
                    float estrecha = Mathf.Lerp(1f, j > 5 ? 0.8f : 0.92f, z);
                    fila[i] = p.Punto(new Vector3(cx + x * w[j] * estrecha + lado * 0.004f * Suave(-0.05f, -0.19f, y[j]), y[j], 0.013f + (h[j] - 0.013f) * z));
                }
                Vector3 centro = new Vector3(cx, y[j], 0.03f);
                if (antes != null) for (int i = 0; i < n; i++) p.Cuadro(antes[i], antes[i + 1], fila[i + 1], fila[i], cuero, centro);
                else for (int i = 1; i < n; i++) p.Tri(fila[0], fila[i], fila[i + 1], cuero, new Vector3(cx, 0f, 0.03f));
                antes = fila;
            }
            for (int i = 1; i < n; i++) p.Tri(antes[0], antes[i], antes[i + 1], cuero, new Vector3(cx, 0f, 0.03f));
            // Suela: el contorno de la bota, un poco más ancho; el enfranque sube y deja ver el tacón.
            int m = y.Length;
            int[] arriba = new int[m * 2], abajo = new int[m * 2];
            for (int k = 0; k < m * 2; k++)
            {
                int j = k < m ? k : 2 * m - 1 - k;
                float s = k < m ? 1f : -1f, puente = y[j] > -0.06f && y[j] < 0f ? 0.009f : y[j] < -0.19f ? 0.003f : 0f;
                float x = cx + s * (w[j] + 0.0035f) + lado * 0.004f * Suave(-0.05f, -0.19f, y[j]), yy = y[j] + (j == 0 ? -0.004f : j == m - 1 ? 0.004f : 0f);
                arriba[k] = p.Punto(new Vector3(x, yy, 0.017f));
                abajo[k] = p.Punto(new Vector3(x, yy, puente));
            }
            Vector3 medio = new Vector3(cx, -0.07f, 0.01f);
            for (int k = 0; k < m * 2; k++)
            {
                int q = (k + 1) % (m * 2);
                p.Cuadro(arriba[k], arriba[q], abajo[q], abajo[k], suela, medio);
            }
            for (int j = 0; j < m - 1; j++)
            {
                p.Cuadro(arriba[j], arriba[j + 1], arriba[2 * m - 2 - j], arriba[2 * m - 1 - j], suela, medio + Vector3.back);
                p.Cuadro(abajo[j], abajo[j + 1], abajo[2 * m - 2 - j], abajo[2 * m - 1 - j], suela, medio + Vector3.forward);
            }
        }

        // ---- formas ------------------------------------------------------------------------

        /// <summary>Tubo por un eje, con los dos extremos redondeados.</summary>
        private static void Tubo(Pieza p, List<Vector3> eje, List<float> radio, int lados, float aplastado, int sub, Vector3 arriba)
        {
            int[] antes = null;
            int ultimo = eje.Count - 1;
            List<KeyValuePair<Vector3, float>> pasos = new List<KeyValuePair<Vector3, float>>();
            Vector3 entra = (eje[1] - eje[0]).normalized, sale = (eje[ultimo] - eje[ultimo - 1]).normalized;
            pasos.Add(new KeyValuePair<Vector3, float>(eje[0] - entra * radio[0] * 0.95f, 0f));
            pasos.Add(new KeyValuePair<Vector3, float>(eje[0] - entra * radio[0] * 0.65f, radio[0] * 0.75f));
            for (int i = 0; i <= ultimo; i++) pasos.Add(new KeyValuePair<Vector3, float>(eje[i], radio[i]));
            pasos.Add(new KeyValuePair<Vector3, float>(eje[ultimo] + sale * radio[ultimo] * 0.65f, radio[ultimo] * 0.75f));
            pasos.Add(new KeyValuePair<Vector3, float>(eje[ultimo] + sale * radio[ultimo] * 0.95f, 0f));
            for (int j = 0; j < pasos.Count; j++)
            {
                int a = Mathf.Clamp(j - 2, 0, ultimo), b0 = Mathf.Max(0, a - 1), b1 = Mathf.Min(ultimo, a + 1);
                Vector3 d = (eje[b1] - eje[b0]).normalized, u = Vector3.Cross(arriba, d);
                u = u.sqrMagnitude < 1e-6f ? Vector3.Cross(Vector3.right, d).normalized : u.normalized;
                Vector3 v = Vector3.Cross(d, u);
                int[] fila = new int[lados];
                for (int i = 0; i < lados; i++)
                {
                    if (pasos[j].Value <= 0f && i > 0) { fila[i] = fila[0]; continue; }
                    float g = i * Mathf.PI * 2f / lados;
                    fila[i] = p.Punto(pasos[j].Key + (u * Mathf.Cos(g) + v * Mathf.Sin(g) * aplastado) * pasos[j].Value);
                }
                if (antes != null)
                {
                    Vector3 centro = (pasos[j].Key + pasos[j - 1].Key) * 0.5f;
                    if (j == 1) centro = pasos[1].Key;
                    if (j == pasos.Count - 1) centro = pasos[j - 1].Key;
                    if (j == 1) centro += entra * radio[0];
                    if (j == pasos.Count - 1) centro -= sale * radio[ultimo];
                    for (int i = 0; i < lados; i++) p.Cuadro(antes[i], antes[(i + 1) % lados], fila[(i + 1) % lados], fila[i], sub, centro);
                }
                antes = fila;
            }
        }

        private static void Bola(Pieza p, Vector3 c, Vector3 medio, int lados, int tramos, float forma, int sub)
        {
            int[] antes = null;
            for (int j = 0; j <= tramos; j++)
            {
                int[] fila = new int[lados];
                for (int i = 0; i < lados; i++)
                {
                    if ((j == 0 || j == tramos) && i > 0) { fila[i] = fila[0]; continue; }
                    float b = j * Mathf.PI / tramos, a = i * Mathf.PI * 2f / lados;
                    Vector3 d = new Vector3(Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a), Mathf.Sin(b) * Mathf.Sin(a));
                    float n = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.x), forma) + Mathf.Pow(Mathf.Abs(d.y), forma) + Mathf.Pow(Mathf.Abs(d.z), forma), 1f / forma);
                    fila[i] = p.Punto(c + Vector3.Scale(d / n, medio));
                }
                if (antes != null) for (int i = 0; i < lados; i++) p.Cuadro(antes[i], antes[(i + 1) % lados], fila[(i + 1) % lados], fila[i], sub, c);
                antes = fila;
            }
        }
    }
}