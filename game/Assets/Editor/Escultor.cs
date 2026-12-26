using System.Collections.Generic;
using UnityEngine;

namespace Frente.Editor
{
    /// <summary>
    /// Cabeza, manos y botas de los soldados, esculpidas por código al importar en lugar de las cajas del modelo de Blender.
    /// Coordenadas de la malla: x a la derecha, -y hacia delante, z arriba, en metros. Caras inventadas, de nadie real.
    /// El «vello» de cada punto (cejas, bigote, barba, pestañas) va al azul. La «pintura» va al alfa del color: 1 piel, 0,9 barba de dos días, 0,75 labio, 0,5 blanco del ojo, 0 iris.
    /// </summary>
    public static class Escultor
    {
        public sealed class Pieza
        {
            public readonly List<Vector3> Puntos = new List<Vector3>();
            public readonly List<float> Pintura = new List<float>(), Vello = new List<float>();
            public readonly List<MallaFina.Cara> Caras = new List<MallaFina.Cara>();

            public int Punto(Vector3 p, float pintura = 1f, float vello = 0f)
            {
                Puntos.Add(p);
                Pintura.Add(pintura);
                Vello.Add(vello);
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

        /// <summary>Lo que distingue una cara de otra. Todas inventadas.</summary>
        public sealed class Rasgos
        {
            public float Quijada, Ancho, Nariz, Aletas, Caballete, Pomulo, Barbilla, Ceja, Labio, Edad, Hundido;
            /// <summary>0, afeitado; 1, bigote; 2, perilla; 3, barba corrida de varios días.</summary>
            public int Vello;

            /// <param name="tipo">De la piel del modelo: 0, media; 1, morena y ancha; 2, clara y afilada.</param>
            public static Rasgos De(int tipo, int semilla)
            {
                System.Random d = new System.Random(semilla * 7919 + tipo * 31 + 5);
                System.Func<float, float, float> e = (x, y) => Mathf.Lerp(x, y, (float)d.NextDouble());
                Rasgos r = new Rasgos
                {
                    Quijada = (tipo == 1 ? 0.86f : tipo == 2 ? 0.76f : 0.81f) + e(-0.035f, 0.035f), Ancho = e(0.965f, 1.03f), Nariz = e(0.88f, 1.16f),
                    Aletas = (tipo == 1 ? 1.1f : 0.97f) * e(0.92f, 1.08f), Caballete = e(-0.4f, 1f), Pomulo = e(0.6f, 1.5f), Barbilla = e(0.75f, 1.35f),
                    Ceja = e(0.8f, 1.25f), Labio = e(0.75f, 1.15f), Edad = e(0f, 1f), Hundido = e(0.4f, 1.3f),
                };
                double v = d.NextDouble();
                r.Vello = v < 0.32 ? 0 : v < 0.62 ? 1 : v < 0.72 ? 2 : 3;
                return r;
            }
        }

        private const float Alto = 0.112f;

        public static Pieza Cabeza(int tipo, int piel, int pelo, int semilla = 0, bool lejos = false)
        {
            Pieza p = new Pieza();
            Rasgos r = Rasgos.De(tipo, semilla);
            int lon = lejos ? 28 : 120, arriba = lejos ? 3 : 12, centro = lejos ? 18 : 84, abajo = lejos ? 2 : 8, lat = arriba + centro + abajo;
            float[] angulo = new float[lon], altura = new float[lat + 1];
            // Más puntos delante, y entre la ceja y la barbilla: es donde se mira. Lo de arriba lo tapa el casco.
            for (int i = 0; i < lon; i++)
            {
                float t = i * 2f / lon - 1f;
                angulo[i] = Mathf.PI * Mathf.Sign(t) * (lejos ? 0.36f * Mathf.Abs(t) + 0.64f * Mathf.Pow(Mathf.Abs(t), 2.6f) : 0.46f * Mathf.Abs(t) + 0.54f * Mathf.Pow(Mathf.Abs(t), 2.2f));
            }
            float b0 = Mathf.Acos(0.036f / Alto), b1 = Mathf.Acos(-0.1f / Alto);
            for (int j = 0; j <= lat; j++)
                altura[j] = j <= arriba ? b0 * j / arriba : j <= arriba + centro ? Mathf.Acos(Mathf.Lerp(0.036f, -0.1f, (j - arriba) / (float)centro) / Alto) : Mathf.Lerp(b1, Mathf.PI, (j - arriba - centro) / (float)abajo);
            int[,] id = new int[lat + 1, lon];
            float[,] capa = new float[lat + 1, lon];
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    if ((j == 0 || j == lat) && i > 0) { id[j, i] = id[j, 0]; capa[j, i] = capa[j, 0]; continue; }
                    Vector3 q = Cara(angulo[i], altura[j], r);
                    float mechon = Pelo(q);
                    capa[j, i] = mechon;
                    Vector3 fuera = new Vector3(q.x, q.y, q.z * 0.6f).normalized;
                    id[j, i] = p.Punto(q + fuera * (lejos ? 0.0055f : 0.0062f) * (lejos ? Suave(0.5f, 0.85f, mechon) : Suave(-0.012f, 0.022f, Raya(q))), Pintura(q, r), lejos ? Mathf.Max(Vello(q, r), -q.y > 0.03f ? 0.8f * G(Mathf.Abs(q.x), q.z, 0.031f, 0.001f, 0.012f, 0.006f) : 0f) : Vello(q, r));
                }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int k = (i + 1) % lon;
                    float m = (capa[j, i] + capa[j + 1, i] + capa[j, k] + capa[j + 1, k]) / 4f;
                    // De cerca, el pelo se pinta punto a punto sobre la piel: por caras salía a escalones.
                    int sub = lejos && m > 0.5f ? pelo : piel;
                    p.Fijo(id[j, i], id[j + 1, k], id[j, k], sub);
                    p.Fijo(id[j, i], id[j + 1, i], id[j + 1, k], sub);
                }
            for (int lado = -1; lado <= 1 && !lejos; lado += 2)
            {
                Ojo(p, lado, piel, r);
                Oreja(p, lado, piel);
            }
            return p;
        }

        /// <summary>Punto de la cara: cráneo con sienes y mandíbula, y encima frente, cuencas, pómulos, nariz, boca y barbilla.</summary>
        private static Vector3 Cara(float a, float b, Rasgos r)
        {
            float z = Alto * Mathf.Cos(b), anillo = Mathf.Sin(b), sen = Mathf.Sin(a), cos = Mathf.Cos(a);
            // Por delante y por debajo el cráneo no se cierra como una bola: baja recto hasta la barbilla.
            float bajo = Suave(0.01f, -0.07f, z), delante = Suave(-0.25f, 0.55f, cos);
            float recto = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(z) / Alto, 4.2f)), 1f / 4.2f);
            float lleno = Mathf.Lerp(anillo, recto, bajo * delante);
            // Visto desde arriba tampoco es un óvalo: la cara tiene un plano delante y otro a cada lado.
            float n = 2f + 0.55f * Suave(-0.1f, 0.6f, cos) * Suave(0.06f, 0.02f, z), plano = Mathf.Pow(Mathf.Pow(Mathf.Abs(sen), n) + Mathf.Pow(Mathf.Abs(cos), n), -1f / n);
            float x = sen * plano * lleno * 0.0745f * r.Ancho;
            float f = cos * plano * lleno * (cos > 0f ? 0.0865f : 0.097f);
            x *= Mathf.Lerp(1f, r.Quijada, Suave(-0.03f, -0.1f, z));
            x *= Mathf.Lerp(1f, 0.74f, Suave(-0.078f, -0.112f, z));
            float lado = Mathf.Sign(x), ax = Mathf.Abs(x);
            // Sienes metidas, arco del pómulo y ángulo de la mandíbula.
            ax -= 0.0048f * G(f, z, 0.05f, 0.022f, 0.024f, 0.022f) * Suave(0.02f, 0.05f, ax);
            ax += 0.0032f * r.Pomulo * G(f, z, 0.036f, -0.014f, 0.024f, 0.012f) * Suave(0.02f, 0.05f, ax);
            ax -= 0.0036f * r.Hundido * G(f, z, 0.036f, -0.046f, 0.02f, 0.015f) * Suave(0.02f, 0.05f, ax);
            ax += 0.0042f * G(f, z, 0.004f, -0.068f, 0.02f, 0.016f) * Suave(0.02f, 0.045f, ax);
            x = ax * lado;
            // Nuca: se mete hacia el cuello.
            if (f < 0f) f *= Mathf.Lerp(1f, 0.66f, Suave(-0.005f, -0.092f, z));
            // Barbilla redonda vista desde abajo.
            f -= Mathf.Max(0f, f) * 0.2f * Suave(-0.09f, -0.112f, z);
            if (f > 0f)
            {
                float d = 0f;
                // Arco de la ceja, más marcado hacia fuera, y entrecejo.
                d += 0.0078f * G(ax, z, 0.030f, 0.0185f, 0.022f, 0.0078f);
                d += 0.0032f * G(ax, z, 0f, 0.018f, 0.011f, 0.008f);
                // Cuenca, más honda junto a la nariz.
                d -= 0.0125f * G(ax, z, 0.031f, 0.002f, 0.0175f, 0.0115f);
                d -= 0.0042f * G(ax, z, 0.0165f, 0.004f, 0.0065f, 0.009f);
                // Bolsa bajo el ojo y su surco, con los años.
                d += 0.0005f * r.Edad * G(ax, z, 0.029f, -0.0135f, 0.012f, 0.0032f);
                d -= 0.0005f * (0.4f + r.Edad) * G(ax, z + (ax - 0.028f) * 0.35f, 0.028f, -0.0185f, 0.014f, 0.0028f);
                d += 0.0040f * r.Pomulo * G(ax, z, 0.045f, -0.021f, 0.015f, 0.012f);
                d -= 0.0042f * r.Hundido * G(ax, z, 0.045f, -0.052f, 0.014f, 0.017f);
                // Nariz: caballete que sale poco a poco, punta y aletas; por debajo vuelve en seco.
                float baja = Mathf.InverseLerp(0.015f, -0.028f, z), sale = 0.0195f * r.Nariz;
                float larga = z > 0.015f ? Suave(0.03f, 0.015f, z) * 0.0055f : z < -0.028f ? sale * Suave(-0.0405f, -0.0275f, z) : Mathf.Lerp(0.0055f, sale, Mathf.Pow(baja, 1.2f)) + 0.0022f * r.Caballete * Campana(baja, 0.42f, 0.2f);
                float gruesa = Mathf.Lerp(0.0055f, 0.0092f, baja * baja) * r.Aletas;
                d += larga * Mathf.Exp(-Mathf.Pow(ax / gruesa, 2.6f));
                d += 0.0020f * G(ax, z, 0.011f, -0.008f, 0.0075f, 0.017f);
                d += 0.0080f * G(ax, z, 0.0133f * r.Aletas, -0.0305f, 0.0048f, 0.0056f);
                d -= 0.0032f * G(ax, z, 0.0195f * r.Aletas, -0.0295f, 0.0028f, 0.006f);
                d -= 0.0058f * G(ax, z, 0.0068f * r.Aletas, -0.0365f, 0.0034f, 0.0022f);
                // Surco del labio de arriba, boca y hoyo de la barbilla.
                d -= 0.0016f * G(ax, z, 0f, -0.0435f, 0.003f, 0.005f);
                d += 0.0030f * G(ax, z, 0f, -0.053f, 0.027f, 0.017f);
                d += 0.0036f * r.Labio * G(ax, z, 0.005f, -0.0515f, 0.0145f, 0.0036f);
                d -= 0.0052f * G(ax, z + 0.05f * Mathf.Max(0f, ax - 0.014f), 0f, -0.0562f, 0.0225f, 0.0017f);
                d += 0.0048f * r.Labio * G(ax, z, 0f, -0.0612f, 0.0145f, 0.0040f);
                d -= 0.0030f * G(ax, z, 0.0255f, -0.0568f, 0.0045f, 0.005f);
                d -= 0.0042f * G(ax, z, 0f, -0.0715f, 0.02f, 0.0046f);
                d += 0.0075f * r.Barbilla * G(ax, z, 0f, -0.0885f, 0.0185f, 0.0115f);
                d += 0.0022f * G(ax, z, 0.03f, -0.084f, 0.014f, 0.012f);
                // Surco de la nariz a la comisura y, con los años, frente arrugada.
                d -= (0.0009f + 0.0012f * r.Edad) * G(ax - (-0.034f - z) * 0.55f, z, 0.0215f, -0.044f, 0.0036f, 0.013f);
                // Lo de delante, hacia delante; en la mejilla, algo hacia fuera.
                f += d * Suave(0f, 0.03f, f);
            }
            // La quijada sube de la barbilla a la oreja.
            z += 0.034f * Suave(0.062f, 0f, f) * Suave(-0.045f, -0.112f, z);
            return new Vector3(x, -f, z);
        }

        /// <summary>
        /// Da forma de cuerpo a los tubos del modelo: cuello que baja a los hombros, hombro caído, pecho, cintura, riñones,
        /// nalgas, gemelo atrás y antebrazo que se estrecha en la muñeca. Solo mira el sitio, así que ropa, correas y piel van juntas.
        /// </summary>
        public static Vector3 Cuerpo(Vector3 q, bool prenda)
        {
            if (prenda && q.y < 0f && q.z > 1.07f && q.z < 1.5f && Mathf.Abs(q.x) < 0.17f)
            {
                // Bolsillos, tapeta, botones y solapas eran tablas separadas del pecho: se pegan a él.
                float hondo = q.z < 1.19f ? Mathf.Lerp(0.108f, 0.118f, (q.z - 1.05f) / 0.14f) : q.z < 1.31f ? Mathf.Lerp(0.118f, 0.136f, (q.z - 1.19f) / 0.12f) : q.z < 1.4f ? Mathf.Lerp(0.136f, 0.124f, (q.z - 1.31f) / 0.09f) : Mathf.Lerp(0.124f, 0.095f, (q.z - 1.4f) / 0.075f);
                hondo = hondo * Mathf.Sqrt(1f - Mathf.Pow(q.x / 0.19f, 2f)) + 0.002f;
                if (-q.y > hondo) q.y = -hondo - (-q.y - hondo) * 0.3f;
            }
            float ax = Mathf.Abs(q.x), lado = q.x < 0f ? -1f : 1f, tronco = 1f - Suave(0.2f, 0.27f, ax), brazo = Suave(0.2f, 0.27f, ax) * Suave(1.2f, 1.3f, q.z), z = q.z;
            if (z > 0.98f)
            {
                float alto = Suave(1.40f, 1.465f, z);
                // Cuello de la guerrera: más bajo, abierto por delante y pegado a la nuca.
                if (prenda && ax < 0.1f && z > 1.478f)
                {
                    float s = Mathf.InverseLerp(1.478f, 1.55f, z);
                    q.z = 1.478f + (z - 1.478f) * 0.72f - s * 0.009f * Mathf.Clamp01(0.5f - q.y / 0.13f);
                    q.x *= 1f + 0.03f * s;
                    q.y = q.y * (1f + 0.07f * s) + 0.002f * s;
                }
                q.z += (0.030f * Campana(ax, 0.074f, 0.05f) * (z > 1.478f && ax < 0.1f ? 0.4f : 1f) - 0.013f * Suave(0.12f, 0.2f, ax) * (1f - Suave(0.26f, 0.36f, ax))) * alto;
                q.x += q.x * tronco * (0.035f * Campana(z, 1.34f, 0.07f) - 0.065f * Campana(z, 1.135f, 0.06f));
                if (q.y < 0f) q.y -= tronco * (0.011f * Campana(z, 1.32f, 0.06f) * Campana(ax, 0.07f, 0.07f) - 0.008f * Campana(z, 1.13f, 0.05f));
                else q.y += tronco * (0.012f * Campana(z, 1.37f, 0.08f) * Campana(ax, 0.08f, 0.08f) - 0.012f * Campana(z, 1.12f, 0.05f));
                float r = 1f + brazo * (0.07f * Campana(ax, 0.29f, 0.06f) - 0.07f * Campana(ax, 0.475f, 0.04f) + 0.06f * Campana(ax, 0.56f, 0.05f) - 0.17f * Campana(ax, 0.71f, 0.05f));
                if (ax > 0.2f) { q.y *= r; q.z = 1.435f + (q.z - 1.435f) * r; }
                return q;
            }
            if (q.y > 0f) q.y += 0.015f * Campana(z, 0.9f, 0.055f) * Suave(0.01f, 0.05f, ax) + 0.012f * Campana(z, 0.385f, 0.065f);
            float pierna = Suave(0.85f, 0.75f, z), g = 1f + pierna * (0.05f * Campana(z, 0.70f, 0.08f) - 0.05f * Campana(z, 0.47f, 0.04f) + 0.05f * Campana(z, 0.37f, 0.06f) - 0.07f * Campana(z, 0.2f, 0.06f));
            q.x = lado * 0.095f + (q.x - lado * 0.095f) * g;
            q.y *= g;
            return q;
        }

        private static float Campana(float x, float c, float ancho) { x = (x - c) / ancho; return Mathf.Exp(-x * x); }

        /// <summary>1, dentro del pelo; 0, piel. La raya del pelo sube en las sienes y baja en patillas y nuca.</summary>
        private static float Pelo(Vector3 q) { return Mathf.InverseLerp(-0.005f, 0.007f, Raya(q)); }

        /// <summary>Metros por encima de la raya del pelo.</summary>
        private static float Raya(Vector3 q)
        {
            float f = -q.y, linea;
            // Frente, sien, patilla delante de la oreja, arco por encima de ella y nuca corta: todo en curva.
            if (f > 0.02f) linea = Mathf.Lerp(0.024f, 0.068f, Suave(0.02f, 0.062f, f));
            else if (f > 0.008f) linea = Mathf.Lerp(-0.014f, 0.024f, Suave(0.010f, 0.020f, f));
            else if (f > -0.030f) linea = Mathf.Lerp(0.026f, -0.014f, Suave(0.002f, 0.012f, f));
            else linea = Mathf.Lerp(0.026f, -0.052f, Suave(-0.026f, -0.060f, f));
            return q.z - linea;
        }

        private static float Pintura(Vector3 q, Rasgos r)
        {
            float ax = Mathf.Abs(q.x), f = -q.y;
            // Labio de arriba con su arco en el centro; el de abajo, más lleno y más corto.
            float fino = 1f - Mathf.Clamp01(ax / 0.0235f), sube = -0.0562f + 0.0066f * r.Labio * Mathf.Pow(fino, 0.55f) - 0.0014f * G(ax, 0f, 0f, 0f, 0.0035f, 1f), baja = -0.0562f - 0.0088f * r.Labio * Mathf.Pow(Mathf.Clamp01(1f - ax / 0.02f), 0.6f);
            if (f > 0.05f && q.z < sube && q.z > baja) return 0.75f;
            // La barba empieza poco a poco en la mejilla y se corta alrededor de la boca.
            float raya = -0.03f - 0.42f * Mathf.Max(0f, 0.046f - ax) * Suave(0.012f, 0.03f, ax);
            return Mathf.Lerp(1f, 0.9f, Suave(0.004f, 0.022f, f) * Suave(raya, raya - 0.018f, q.z));
        }

        /// <summary>Densidad del pelo de la cara: cejas, bigote, perilla o barba. El sombreador la reparte en hebras.</summary>
        private static float Vello(Vector3 q, Rasgos r)
        {
            float ax = Mathf.Abs(q.x), f = -q.y, h = 0f;
            // El borde del pelo se deshace en hebras sobre la piel.
            float raiz = Mathf.InverseLerp(-0.022f, 0.018f, Raya(q));
            if (f < 0.01f) return raiz;
            // Ceja: más tupida junto a la nariz, sube y acaba en punta.
            float t = Mathf.InverseLerp(0.0105f, 0.0525f, ax), eje = 0.0165f + 0.0036f * Mathf.Sin(t * Mathf.PI * 0.8f) - 0.0030f * t * t;
            float medio = 0.0043f * r.Ceja * Mathf.Lerp(1f, 0.5f, t * t);
            h = 0.66f * Mathf.Exp(-Mathf.Pow(Mathf.Abs(q.z - eje) / medio, 2f)) * Suave(0.0070f, 0.0165f, ax) * Suave(0.054f, 0.046f, ax);
            // Aletas de la nariz por dentro.
            h = Mathf.Max(h, 0.85f * G(ax, q.z, 0.0068f * r.Aletas, -0.0366f, 0.0028f, 0.0016f));
            // Bigote: nace bajo la nariz con una raya en medio, se afina y cae hacia las comisuras.
            float punta = Mathf.Clamp01(ax / 0.036f), centro = -0.0452f - 5.5f * ax * ax, grueso = Mathf.Lerp(0.0050f, 0.0014f, punta * punta);
            if (r.Vello == 1 || r.Vello >= 2)
                h = Mathf.Max(h, (r.Vello == 3 ? 0.5f : 0.72f) * Mathf.Exp(-Mathf.Pow(Mathf.Abs(q.z - centro) / grueso, 2.6f)) * Suave(0.037f, 0.03f, ax) * (1f - 0.55f * G(ax, 0f, 0f, 0f, 0.0028f, 1f)) * Suave(0.03f, 0.05f, f));
            if (r.Vello == 2)
                h = Mathf.Max(h, 0.85f * Mathf.Exp(-Mathf.Pow(ax / 0.02f, 4f)) * Suave(-0.0695f, -0.0745f, q.z));
            if (r.Vello == 3)
            {
                float raya = -0.034f - 0.5f * Mathf.Max(0f, 0.046f - ax) * Suave(0.012f, 0.03f, ax), boca = G(ax, q.z, 0f, -0.057f, 0.024f, 0.011f);
                h = Mathf.Max(h, 0.62f * Suave(raya, raya - 0.02f, q.z) * Suave(0.008f, 0.02f, f) * (1f - Suave(0.3f, 0.6f, boca)));
            }
            return Mathf.Clamp01(Mathf.Max(h, raiz));
        }

        /// <summary>
        /// Globo con iris y pupila, y encima dos párpados: cascos algo mayores que el globo que se abren en almendra y se
        /// pierden bajo la ceja y la mejilla. El de arriba tapa el borde del iris; sin eso la mirada era de susto.
        /// </summary>
        private static void Ojo(Pieza p, int lado, int piel, Rasgos r)
        {
            Vector3 c = new Vector3(lado * 0.0312f, -0.0640f, 0.0010f);
            const float globo = 0.0114f;
            // La mirada, un poco alta: la cabeza va algo agachada sobre el arma y parecía que miraba al suelo.
            Quaternion mirada = Quaternion.AngleAxis(-13f, Vector3.right);
            float[] anillo = { 0f, 9f, 12f, 29f, 33f, 50f, 88f }, pinta = { 0f, 0f, 0.2f, 0.24f, 0.5f, 0.5f, 0.5f };
            const int n = 24;
            int[] antes = null;
            for (int j = 0; j < anillo.Length; j++)
            {
                int[] fila = new int[n];
                for (int i = 0; i < n; i++)
                {
                    if (j == 0 && i > 0) { fila[i] = fila[0]; continue; }
                    float a = anillo[j] * Mathf.Deg2Rad, b = i * Mathf.PI * 2f / n;
                    fila[i] = p.Punto(c + mirada * new Vector3(Mathf.Sin(a) * Mathf.Cos(b), -Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * globo, pinta[j]);
                }
                if (antes != null) for (int i = 0; i < n; i++) p.Cuadro(antes[i], antes[(i + 1) % n], fila[(i + 1) % n], fila[i], piel, c);
                antes = fila;
            }
            const int tramos = 26, filas = 9;
            float caido = Mathf.Lerp(9.5f, 5.5f, r.Edad);
            for (int arriba = 0; arriba < 2; arriba++)
            {
                antes = null;
                for (int j = 0; j < filas; j++)
                {
                    int[] fila = new int[tramos + 1];
                    for (int i = 0; i <= tramos; i++)
                    {
                        float yaw = Mathf.Lerp(-78f, 78f, i / (float)tramos), t = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Abs(yaw + 3f) / 56f, 2f));
                        // La comisura de fuera queda un poco más alta que el lagrimal.
                        float linea = 0.045f * yaw - 2f + (arriba == 1 ? (caido + 3f) * Mathf.Pow(t, 0.62f) : -11.5f * Mathf.Pow(t, 0.8f));
                        float s = Mathf.Max(0f, (j - 1) / (float)(filas - 2)), alza = Mathf.Lerp(linea, arriba == 1 ? 82f : -78f, s * s * 0.6f + s * 0.4f);
                        // Canto con grueso, y pliegue del párpado de arriba.
                        float radio = j == 0 ? globo * 0.985f : globo * 1.06f + (arriba == 1 ? 0.0011f * Campana(s, 0.42f, 0.16f) : 0.0006f * Campana(s, 0.3f, 0.2f));
                        float ya = (yaw * lado) * Mathf.Deg2Rad, al = alza * Mathf.Deg2Rad;
                        fila[i] = p.Punto(c + new Vector3(Mathf.Sin(ya) * Mathf.Cos(al), -Mathf.Cos(ya) * Mathf.Cos(al), Mathf.Sin(al)) * radio, 1f, j < 2 ? (arriba == 1 ? 0.8f : 0.3f) * (t > 0f ? 1f : 0f) : 0f);
                    }
                    if (antes != null) for (int i = 0; i < tramos; i++) p.Cuadro(antes[i], antes[i + 1], fila[i + 1], fila[i], piel, j == 1 ? c + (arriba == 1 ? Vector3.forward : Vector3.back) * 0.012f + Vector3.up * 0.002f : c);
                    antes = fila;
                }
            }
        }

        private static void Oreja(Pieza p, int lado, int piel)
        {
            // Pabellón con hélix, canal, antihélix, concha hundida, trago y lóbulo, abierto hacia atrás y algo inclinado.
            Vector3 c = new Vector3(lado * 0.0712f, 0.011f, -0.006f);
            float[] radio = { 0.98f, 1.04f, 1.06f, 0.99f, 0.90f, 0.81f, 0.70f, 0.58f, 0.46f, 0.34f, 0.18f, 0f };
            const int n = 30;
            int[] antes = null;
            Vector3 dentro = c - new Vector3(lado * 0.02f, 0f, 0f);
            for (int j = 0; j < radio.Length; j++)
            {
                int[] fila = new int[n];
                for (int i = 0; i < n; i++)
                {
                    if (j == radio.Length - 1 && i > 0) { fila[i] = fila[0]; continue; }
                    float b = i * Mathf.PI * 2f / n, sz = Mathf.Sin(b), sy = Mathf.Cos(b), q = radio[j];
                    // Lóbulo más estrecho que la parte de arriba, que se ensancha hacia atrás.
                    float ancho = Mathf.Lerp(0.0095f, 0.0178f, Suave(-1f, 0.5f, sz)) * (sy < 0f ? 0.86f : 1f);
                    // 1 en el borde de arriba y de atrás; 0 delante, donde la oreja nace de la cara, y en el lóbulo.
                    float detras = Suave(-0.75f, 0.1f, sy + 0.55f * sz), lobulo = Suave(-0.55f, -0.9f, sz);
                    float alto = 0.0032f + 0.0052f * Campana(q, 0.96f, 0.075f) * detras * (1f - lobulo) - 0.0012f * Campana(q, 0.80f, 0.06f) * detras + 0.0040f * Campana(q, 0.62f, 0.10f) * detras * (1f - lobulo);
                    alto -= 0.0078f * Suave(0.55f, 0.2f, q) * (1f - 0.6f * lobulo);
                    // Trago: la lengüeta que tapa el agujero por delante.
                    alto += 0.0040f * Campana(q, 0.62f, 0.16f) * Suave(-0.72f, -0.97f, sy) * Suave(0.45f, 0.1f, Mathf.Abs(sz + 0.12f));
                    alto = Mathf.Lerp(alto, 0.0045f - 0.0012f * q, lobulo);
                    if (j == 0) alto = -0.011f;
                    else if (j == 1) alto = -0.0005f;
                    float atras = sy * ancho * q - 0.0025f * (1f - q);
                    fila[i] = p.Punto(c + new Vector3(lado * (alto + Mathf.Max(-0.006f, atras) * 0.36f), atras + sz * 0.0055f, sz * 0.0285f * q - 0.0025f * (1f - q)), q < 0.3f ? 0.93f : 1f);
                }
                if (antes != null) for (int i = 0; i < n; i++) p.Cuadro(antes[i], antes[(i + 1) % n], fila[(i + 1) % n], fila[i], piel, dentro);
                antes = fila;
            }
        }

        /// <summary>
        /// Cuello de persona en lugar del tubo del modelo: se ensancha hacia los hombros, se marcan los músculos que van de detrás de
        /// la oreja al esternón, la nuez y el hueco de la garganta. 't', 0 abajo y 1 arriba; en metros.
        /// </summary>
        public static Vector3 Cuello(Vector3 q, float t, float cy)
        {
            float x = q.x, y = q.y - cy, a = Mathf.Abs(Mathf.Atan2(x, -y)) * Mathf.Rad2Deg;
            float k = 1f - 0.075f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) + 0.17f * Mathf.Pow(1f - t, 3f) * Suave(35f, 95f, a);
            float musculo = Mathf.Lerp(16f, 118f, Mathf.Pow(t, 0.85f));
            k += 0.050f * Campana(a, musculo, 13f) - 0.040f * Campana(a, musculo - 24f, 13f) * Suave(0f, 0.3f, t) - 0.055f * Campana(a, 0f, 16f) * Suave(0.28f, 0.05f, t);
            k += 0.060f * Campana(a, 0f, 13f) * Campana(t, 0.52f, 0.13f);
            // La nuca, algo más llena por los lados de la columna.
            k += 0.025f * Campana(a, 158f, 16f);
            // Por detrás sube casi a plomo hasta el nacimiento del pelo.
            k += 0.20f * Suave(95f, 150f, a) * Suave(0.25f, 0.9f, t);
            return new Vector3(x * k, cy + y * k, q.z);
        }

        // ---- manos y botas ----------------------------------------------------------------

        /// <summary>Mano medio cerrada, con la palma hacia abajo y los dedos hacia fuera; lado -1, izquierda.</summary>
        public static void Mano(Pieza p, int lado, int piel)
        {
            Tubo(p, new List<Vector3> { V(lado, 0.67f, 0f, 1.435f), V(lado, 0.72f, 0f, 1.435f), V(lado, 0.755f, -0.001f, 1.434f) }, new List<float> { 0.027f, 0.0265f, 0.029f }, 12, 0.78f, piel, Vector3.forward);
            Bola(p, V(lado, 0.79f, -0.002f, 1.432f), new Vector3(0.050f, 0.0395f, 0.0158f), 16, 12, 2.5f, piel);
            for (int d = 0; d < 4; d++)
            {
                float y = -0.0292f + d * 0.0184f, largo = d == 0 ? 0.92f : d == 1 ? 1.03f : d == 2 ? 0.97f : 0.78f;
                float grueso = d == 3 ? 0.0076f : 0.0088f;
                List<Vector3> eje = new List<Vector3>();
                List<float> r = new List<float>();
                Vector3 q = new Vector3(0.822f + (d == 3 ? -0.006f : 0f), y, 1.434f);
                float giro = 14f;
                float[] falange = { 0.018f, 0.018f, 0.0145f, 0.0145f, 0.011f, 0.009f };
                float[] dobla = { 9f, 36f, 9f, 37f, 10f, 12f };
                eje.Add(V(lado, q.x - 0.014f, q.y, q.z));
                r.Add(grueso);
                eje.Add(V(lado, q.x, q.y, q.z));
                r.Add(grueso * 1.08f);
                for (int k = 0; k < falange.Length; k++)
                {
                    giro += dobla[k];
                    q += new Vector3(Mathf.Cos(giro * Mathf.Deg2Rad), 0f, -Mathf.Sin(giro * Mathf.Deg2Rad)) * falange[k] * largo;
                    eje.Add(V(lado, q.x, q.y, q.z));
                    r.Add(grueso * (k % 2 == 1 && k < 4 ? 1.02f : 0.94f) * Mathf.Lerp(1f, 0.76f, k / 5f));
                }
                Tubo(p, eje, r, 10, 0.92f, piel, Vector3.up);
            }
            Tubo(p, new List<Vector3> { V(lado, 0.762f, -0.022f, 1.428f), V(lado, 0.774f, -0.042f, 1.415f), V(lado, 0.781f, -0.050f, 1.396f), V(lado, 0.786f, -0.050f, 1.377f), V(lado, 0.793f, -0.046f, 1.361f) },
                new List<float> { 0.0135f, 0.0115f, 0.0090f, 0.0094f, 0.0068f }, 9, 1f, piel, Vector3.forward);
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
            if (eje.Count > 4)
            {
                // Dedos: un paso intermedio en curva por cada tramo, para que el nudillo no haga pico.
                List<Vector3> e2 = new List<Vector3>();
                List<float> r2 = new List<float>();
                for (int i = 0; i < eje.Count; i++)
                {
                    e2.Add(eje[i]);
                    r2.Add(radio[i]);
                    if (i == eje.Count - 1) break;
                    Vector3 a = eje[Mathf.Max(0, i - 1)], b = eje[i], c = eje[i + 1], d = eje[Mathf.Min(eje.Count - 1, i + 2)];
                    e2.Add((b + c) * 0.5625f - (a + d) * 0.0625f);
                    r2.Add((radio[i] + radio[i + 1]) * 0.5f);
                }
                eje = e2;
                radio = r2;
            }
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