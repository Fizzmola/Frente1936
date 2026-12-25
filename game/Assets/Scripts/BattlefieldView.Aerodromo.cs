using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Lo que hay en la pista de aterrizaje: un caza monoplano, un carro ligero, el hangar de lona, la manga de viento y las balizas.
    /// Hechos aquí por código con el banco de chapista de los vehículos. Genéricos de los años treinta, sin marca, escudos ni
    /// matrículas. Los que se llevan están en BattlefieldView.Acorazados; aquí, sus piezas y los que solo adornan. Ejes de los modelos: z hacia delante, x a la derecha, y arriba.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Lo que levanta el morro el avión posado sobre la rueda de cola, y la altura de su eje.</summary>
        private const float AvionMorro = 14.5f, AvionAlto = 1.264f;

        /// <summary>Dibuja el objeto si es de los de este archivo.</summary>
        private bool Aerodromo(World world, Mueble m)
        {
            if (m.Kind != "avion" && m.Kind != "tanque" && m.Kind != "hangar" && m.Kind != "manga" && m.Kind != "baliza") return false;
            float a = (float)m.Turn * Mathf.Deg2Rad, medio = (float)m.Depth * 0.35f, lado = (float)m.Width * 0.35f;
            Vector3 frente = new Vector3(-Mathf.Sin(a), 0f, -Mathf.Cos(a));
            GameObject go = new GameObject(m.Kind);
            go.transform.SetParent(root.transform, false);
            Transform t = go.transform;
            // En el núcleo la y va hacia abajo: el frente es (-sen, cos).
            float delante = Cota(world, m.X - Mathf.Sin(a) * medio, m.Y + Mathf.Cos(a) * medio), detras = Cota(world, m.X + Mathf.Sin(a) * medio, m.Y - Mathf.Cos(a) * medio);
            float der = Cota(world, m.X - Mathf.Cos(a) * lado, m.Y - Mathf.Sin(a) * lado), izq = Cota(world, m.X + Mathf.Cos(a) * lado, m.Y + Mathf.Sin(a) * lado);
            Vector3 en = new Vector3((float)m.X, 0f, (float)(world.Height - m.Y));
            bool pesa = m.Kind == "avion" || m.Kind == "tanque";
            en.y = pesa ? (delante + detras) * 0.5f + (m.Kind == "tanque" ? 0.05f : 0.02f) : Cota(world, m.X, m.Y);
            t.localPosition = en;
            Quaternion giro = Quaternion.LookRotation(frente, Vector3.up);
            if (pesa) giro *= Quaternion.Euler(Mathf.Atan2(detras - delante, medio * 2f) * Mathf.Rad2Deg, 0f, Mathf.Atan2(der - izq, lado * 2f) * Mathf.Rad2Deg);
            t.localRotation = giro;
            float corte = 0.008f;
            switch (m.Kind)
            {
                case "avion":
                    Transform cuerpo = Pivot("Posado", t, P(0f, AvionAlto, 1.07f));
                    cuerpo.localRotation = Quaternion.Euler(-AvionMorro, 0f, 0f);
                    PiezaLigera("Avión célula", cuerpo, Vector3.zero, 0, AvionCelula);
                    PiezaLigera("Avión alas", cuerpo, Vector3.zero, 0, AvionAlas);
                    PiezaLigera("Avión motor", cuerpo, Vector3.zero, 0, AvionMotor);
                    PiezaLigera("Avión tren", cuerpo, Vector3.zero, 0, AvionTren);
                    PiezaLigera("Avión hélice", cuerpo, P(0f, 0f, 1.93f), 0, AvionHelice).localRotation = Quaternion.Euler(0f, 0f, 62f);
                    break;
                case "tanque":
                    PiezaLigera("Tanque casco", t, Vector3.zero, 0, TanqueCasco);
                    PiezaLigera("Tanque cadenas", t, Vector3.zero, 0, TanqueCadenas);
                    Transform torre = PiezaLigera("Tanque torre", t, TorreEn, 0, TanqueTorre);
                    torre.localRotation = Quaternion.Euler(0f, 14f, 0f);
                    PiezaLigera("Tanque cañón", torre, CanonEn, 0, TanqueCanon);
                    break;
                case "hangar":
                    float ancho = (float)m.Width, hondo = (float)m.Depth;
                    PiezaLigera("Hangar " + ancho + "x" + hondo, t, Vector3.zero, 0, k => Hangar(k, ancho, hondo));
                    corte = 0.004f;
                    break;
                case "manga":
                    PiezaLigera("Manga de viento", t, Vector3.zero, 0, Manga);
                    break;
                case "baliza":
                    PiezaLigera("Baliza", t, Vector3.zero, 0, k =>
                    {
                        foreach (int s in new[] { -1, 1 })
                        {
                            k.De = Encalado;
                            TablaLadeada(k, P(s * 0.17f, 0.22f, 0f), P(0.36f, 0.02f, 1.5f), s * -50f);
                            k.De = Bermellon;
                            TablaLadeada(k, P(s * 0.176f, 0.226f, 0f), P(0.365f, 0.02f, 0.5f), s * -50f);
                        }
                    });
                    break;
            }
            // Muy lejos no se ve: que no se dibuje.
            LODGroup lod = go.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(corte, go.GetComponentsInChildren<Renderer>()) });
            lod.RecalculateBounds();
            return true;
        }

        // ---- piezas comunes --------------------------------------------------

        /// <summary>Tabla ladeada alrededor del eje largo.</summary>
        private static void TablaLadeada(Chapista k, Vector3 c, Vector3 s, float ladeo)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, ladeo);
            Vector3 x = q * Vector3.right * s.x * 0.5f, y = q * Vector3.up * s.y * 0.5f, z = Vector3.forward * s.z * 0.5f;
            foreach (int e in new[] { -1, 1 })
            {
                Cara(k, e * x, c + e * x - y - z, c + e * x + y - z, c + e * x + y + z, c + e * x - y + z);
                Cara(k, e * y, c + e * y - x - z, c + e * y + x - z, c + e * y + x + z, c + e * y - x + z);
                Cara(k, e * z, c + e * z - x - y, c + e * z + x - y, c + e * z + x + y, c + e * z - x + y);
            }
        }

        /// <summary>Cara plana y convexa que mira hacia donde se dice.</summary>
        private static void Cara(Chapista k, Vector3 hacia, params Vector3[] p)
        {
            Vector3 medio = Vector3.zero;
            Vector3[] borde = new Vector3[p.Length + 1];
            for (int i = 0; i < p.Length; i++)
            {
                medio += p[i] / p.Length;
                borde[i] = p[i];
            }
            borde[p.Length] = p[0];
            Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
            k.Tapa(borde, medio, Vector3.Dot(n, hacia) < 0f ? -n : n);
        }

        /// <summary>Plancha doblada: un perfil convexo (z, y) llevado de un lado a otro, con las caras lisas.</summary>
        private static void Prisma(Chapista k, float x0, float x1, params float[] zy)
        {
            int n = zy.Length / 2;
            Vector3 medio = Vector3.zero;
            for (int i = 0; i < n; i++) medio += P(0f, zy[i * 2 + 1], zy[i * 2]) / n;
            Vector3[] a = new Vector3[n], b = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                a[i] = P(x0, zy[i * 2 + 1], zy[i * 2]);
                b[i] = P(x1, zy[i * 2 + 1], zy[i * 2]);
            }
            Cara(k, Vector3.right * (x0 - x1), a);
            Cara(k, Vector3.right * (x1 - x0), b);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 fuera = P(0f, (a[i].y + a[j].y) / 2f, (a[i].z + a[j].z) / 2f) - medio;
                Cara(k, fuera, a[i], a[j], b[j], b[i]);
            }
        }

        /// <summary>Parte de un casco por secciones (z, medio ancho, bajo, alto), entre dos ángulos: para pintar el vientre de otro color.</summary>
        private static void Cascara(Chapista k, float desde, float hasta, int lados, float[] s)
        {
            Vector3[] claves = new Vector3[s.Length / 4], altos = new Vector3[s.Length / 4];
            for (int i = 0; i < claves.Length; i++)
            {
                claves[i] = P(s[i * 4 + 1], s[i * 4 + 2], s[i * 4]);
                altos[i] = P(0f, s[i * 4 + 3], 0f);
            }
            List<Vector3[]> f = new List<Vector3[]>();
            for (int i = 0; i + 1 < claves.Length; i++)
                for (int j = 0; j < (i + 2 < claves.Length ? 4 : 5); j++)
                {
                    Vector3 c = Chapista.Pasa(claves, i, j / 4f);
                    float alto = Chapista.Pasa(altos, i, j / 4f).y;
                    Vector3[] r = new Vector3[lados + 1];
                    for (int q = 0; q <= lados; q++)
                    {
                        float g = Mathf.Lerp(desde, hasta, q / (float)lados) * Mathf.Deg2Rad;
                        r[q] = P(Mathf.Cos(g) * c.x, (c.y + alto) / 2f + Mathf.Sin(g) * (alto - c.y) / 2f, c.z);
                    }
                    f.Add(r);
                }
            k.Tela(f.ToArray(), false);
        }

        /// <summary>Medio grueso de un perfil de ala a una fracción de la cuerda.</summary>
        private static float Perfil(float u) { return 2.6f * (0.2969f * Mathf.Sqrt(u) - 0.126f * u - 0.3516f * u * u + 0.2843f * u * u * u - 0.1036f * u * u * u * u); }

        /// <summary>
        /// Ala, estabilizador o deriva: por sección, borde de ataque, cuerda y grueso. Las dos caras van aparte, cada una de su color.
        /// </summary>
        private static void Plano(Chapista k, Vector3 grueso, int arriba, int abajo, Vector3[] ataque, Vector2[] cuerda)
        {
            const int trozos = 12;
            foreach (int cara in new[] { 1, -1 })
            {
                k.De = cara > 0 ? arriba : abajo;
                List<Vector3[]> f = new List<Vector3[]>();
                Vector3[] c3 = System.Array.ConvertAll(cuerda, q => new Vector3(q.x, q.y, 0f));
                for (int i = 0; i + 1 < ataque.Length; i++)
                    for (int j = 0; j < (i + 2 < ataque.Length ? 4 : 5); j++)
                    {
                        Vector3 o = Chapista.Pasa(ataque, i, j / 4f), c = Chapista.Pasa(c3, i, j / 4f);
                        Vector3[] r = new Vector3[trozos + 1];
                        for (int q = 0; q <= trozos; q++)
                        {
                            float u = q / (float)trozos;
                            u *= u;
                            r[q] = o - Vector3.forward * (Mathf.Max(0.02f, c.x) * u) + grueso * (cara * Perfil(u) * Mathf.Max(0f, c.y));
                        }
                        f.Add(r);
                    }
                k.Tela(f.ToArray(), false);
            }
        }

        // ---- avión -------------------------------------------------------------

        private static readonly float[] AvionSecciones =
        {
            -4.08f, 0.03f, 0.02f, 0.20f, -3.60f, 0.12f, -0.10f, 0.30f, -2.80f, 0.26f, -0.29f, 0.43f, -1.80f, 0.42f, -0.48f, 0.55f,
            -0.90f, 0.51f, -0.58f, 0.61f, 0.00f, 0.55f, -0.61f, 0.60f, 0.98f, 0.57f, -0.57f, 0.57f
        };

        private static void AvionCelula(Chapista k)
        {
            k.De = AvionVerde;
            Cascara(k, -12f, 192f, 24, AvionSecciones);
            k.De = AvionVientre;
            Cascara(k, 192f, 348f, 16, AvionSecciones);
            // Carenado del reposacabezas, hasta la deriva.
            k.De = AvionVerde;
            k.Casco(2.2f, false, -3.30f, 0.03f, 0.20f, 0.40f, -2.60f, 0.10f, 0.20f, 0.62f, -1.90f, 0.17f, 0.25f, 0.82f, -1.45f, 0.20f, 0.30f, 0.93f, -1.32f, 0.17f, 0.32f, 0.92f);
            k.De = Cuero;
            k.Casco(2.4f, true, -1.33f, 0.155f, 0.60f, 0.90f, -1.25f, 0.13f, 0.62f, 0.88f);
            // Cabina abierta: hueco oscuro, reborde de cuero y parabrisas.
            Vector3[] hueco = new Vector3[25];
            for (int i = 0; i < 25; i++)
            {
                float g = i * Mathf.PI / 12f, x = Mathf.Cos(g) * 0.29f, z = -0.88f + Mathf.Sin(g) * 0.42f;
                float w = 0.51f, medio = 0.015f, alto = 0.60f;
                hueco[i] = P(x, medio + Mathf.Sqrt(1f - x * x / (w * w)) * alto + 0.004f, z);
            }
            k.De = Negro;
            k.Tapa(hueco, P(0f, 0.60f, -0.88f), Vector3.up);
            k.De = Cuero;
            k.Curva(0.022f, 6, hueco);
            k.De = Negro;
            Vector3[] marco = new Vector3[9];
            Vector3[][] luna = { new Vector3[9], new Vector3[9] };
            for (int i = 0; i < 9; i++)
            {
                float g = i * Mathf.PI / 8f, c = Mathf.Cos(g), s = Mathf.Sin(g);
                marco[i] = P(c * 0.25f, 0.55f + s * 0.36f, -0.44f);
                luna[0][i] = marco[i];
                luna[1][i] = P(c * 0.21f, 0.58f + s * 0.10f, -0.10f);
            }
            k.Curva(0.012f, 5, marco);
            foreach (int i in new[] { 2, 6 }) k.Tubo(luna[0][i], luna[1][i], 0.009f, 0.009f, 5);
            // Sin luna: el vidrio es opaco en este material y tapaba la vista del piloto.
            // Cola: estabilizador y deriva con su timón.
            foreach (int s in new[] { -1, 1 })
                Plano(k, Vector3.up, AvionVerde, AvionVientre,
                    new[] { P(s * 0.05f, 0.14f, -3.02f), P(s * 0.75f, 0.14f, -3.10f), P(s * 1.25f, 0.14f, -3.24f), P(s * 1.48f, 0.14f, -3.46f), P(s * 1.54f, 0.14f, -3.66f) },
                    new[] { new Vector2(1.02f, 0.10f), new Vector2(0.90f, 0.085f), new Vector2(0.68f, 0.06f), new Vector2(0.38f, 0.035f), new Vector2(0.04f, 0f) });
            Plano(k, Vector3.right, AvionVerde, AvionVerde,
                new[] { P(0f, 0.15f, -2.80f), P(0f, 0.60f, -3.12f), P(0f, 0.98f, -3.36f), P(0f, 1.20f, -3.60f), P(0f, 1.27f, -3.84f) },
                new[] { new Vector2(1.45f, 0.10f), new Vector2(1.13f, 0.085f), new Vector2(0.84f, 0.06f), new Vector2(0.48f, 0.035f), new Vector2(0.04f, 0f) });
            // Juntas del timón y de los timones de profundidad.
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Curva(0.006f, 4, P(s * 0.040f, 0.20f, -3.78f), P(s * 0.034f, 0.65f, -3.78f), P(s * 0.016f, 1.10f, -3.78f));
                foreach (int e in new[] { -1, 1 }) k.Curva(0.006f, 4, P(s * 0.16f, 0.14f + e * 0.045f, -3.64f), P(s * 0.80f, 0.14f + e * 0.036f, -3.64f), P(s * 1.36f, 0.14f + e * 0.014f, -3.64f));
            }
            // Juntas de las planchas, con sus remaches.
            foreach (float z in new[] { 0.72f, -0.30f, -1.70f, -2.30f })
            {
                Vector3[] junta = new Vector3[41];
                float tramo = 0f;
                int en = 0;
                while (en + 2 < AvionSecciones.Length / 4 && AvionSecciones[(en + 1) * 4] < z) en++;
                tramo = Mathf.InverseLerp(AvionSecciones[en * 4], AvionSecciones[(en + 1) * 4], z);
                float w = Mathf.Lerp(AvionSecciones[en * 4 + 1], AvionSecciones[(en + 1) * 4 + 1], tramo), y0 = Mathf.Lerp(AvionSecciones[en * 4 + 2], AvionSecciones[(en + 1) * 4 + 2], tramo), y1 = Mathf.Lerp(AvionSecciones[en * 4 + 3], AvionSecciones[(en + 1) * 4 + 3], tramo);
                for (int i = 0; i < 41; i++)
                {
                    float g = i % 40 * Mathf.PI / 20f;
                    junta[i] = P(Mathf.Cos(g) * (w + 0.004f), (y0 + y1) / 2f + Mathf.Sin(g) * ((y1 - y0) / 2f + 0.004f), z);
                }
                k.De = Negro;
                k.Curva(0.0045f, 4, junta);
            }
            // Registros del fuselaje, estribo, antena y sus cables.
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Negro;
                Vector3[] tapa = new Vector3[5];
                for (int i = 0; i < 5; i++) tapa[i] = P(s * (0.558f - (i % 4 < 2 ? 0f : 0.012f)), i % 4 == 0 || i == 3 ? -0.18f : 0.16f, i % 4 < 2 ? 0.15f : 0.62f);
                k.Curva(0.004f, 4, tapa);
                k.De = AceroLigero;
                k.Caja(P(s * 0.50f, -0.30f, -1.05f), P(0.10f, 0.02f, 0.16f));
            }
            k.De = Madera;
            k.Tubo(P(0f, 0.55f, 0.25f), P(0f, 1.18f, 0.18f), 0.022f, 0.012f, 7, true);
            k.De = Negro;
            k.Tubo(P(0f, 1.16f, 0.18f), P(0f, 1.24f, -3.84f), 0.004f, 0.004f, 4);
            // Rueda de cola.
            k.De = AceroLigero;
            foreach (int s in new[] { -1, 1 }) k.Tubo(P(s * 0.045f, -0.06f, -3.52f), P(s * 0.045f, -0.26f, -3.66f), 0.014f, 0.014f, 6);
            k.De = Goma;
            k.Aro(P(0f, -0.26f, -3.66f), 0.062f, 0.032f, 0.028f, 18, 8);
        }

        private static readonly Vector3[] AvionAtaque = { P(0.30f, -0.40f, 1.02f), P(1.40f, -0.34f, 0.97f), P(2.60f, -0.27f, 0.84f), P(3.60f, -0.21f, 0.64f), P(4.20f, -0.18f, 0.34f), P(4.47f, -0.165f, 0.02f), P(4.52f, -0.16f, -0.20f) };
        private static readonly Vector2[] AvionCuerda = { new Vector2(2.20f, 0.31f), new Vector2(2.06f, 0.27f), new Vector2(1.78f, 0.21f), new Vector2(1.38f, 0.145f), new Vector2(0.92f, 0.09f), new Vector2(0.46f, 0.045f), new Vector2(0.04f, 0f) };

        private static void AvionAlas(Chapista k)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Plano(k, Vector3.up, AvionVerde, AvionVientre, System.Array.ConvertAll(AvionAtaque, q => P(q.x * s, q.y, q.z)), AvionCuerda);
                Vector3[] c3 = System.Array.ConvertAll(AvionCuerda, q => new Vector3(q.x, q.y, 0f));
                // Un punto del ala: tramo, y fracción de la cuerda, por arriba o por abajo.
                System.Func<float, float, int, Vector3> en = (tramo, u, cara) =>
                {
                    int i = Mathf.Min((int)tramo, AvionAtaque.Length - 2);
                    Vector3 o = Chapista.Pasa(AvionAtaque, i, tramo - i), c = Chapista.Pasa(c3, i, tramo - i);
                    return P(o.x * s, o.y + cara * (Perfil(u) * c.y + 0.001f), o.z - c.x * u);
                };
                // Alerones, y costillas que se marcan bajo la tela.
                k.De = Negro;
                foreach (int cara in new[] { 1, -1 })
                {
                    k.Curva(0.005f, 4, en(1.5f, 0.78f, cara), en(2.4f, 0.78f, cara), en(3.2f, 0.78f, cara), en(3.9f, 0.78f, cara));
                    foreach (float tramo in new[] { 1.5f, 3.9f }) k.Curva(0.005f, 4, en(tramo, 0.78f, cara), en(tramo, 0.9f, cara), en(tramo, 0.985f, cara));
                }
                k.De = AvionVerde;
                for (int i = 0; i < 13; i++)
                {
                    float tramo = 0.45f + i * 0.28f;
                    k.Curva(0.0045f, 4, en(tramo, 0.10f, 1), en(tramo, 0.3f, 1), en(tramo, 0.52f, 1), en(tramo, 0.75f, 1));
                }
                // Ametralladora en el ala y, en la derecha, la toma de velocidad.
                k.De = AceroLigero;
                k.Tubo(P(s * 1.95f, -0.31f, 0.70f), P(s * 1.95f, -0.31f, 1.18f), 0.030f, 0.024f, 10, true);
                if (s > 0) k.Curva(0.009f, 5, P(3.45f, -0.22f, 0.55f), P(3.45f, -0.24f, 0.90f), P(3.45f, -0.24f, 1.12f));
                // Carenado de la raíz.
                k.De = AvionVerde;
                k.Tela(new[]
                {
                    Unido(s, 1.02f, 0.10f), Unido(s, 0.80f, 0.20f), Unido(s, 0.30f, 0.24f), Unido(s, -0.40f, 0.22f), Unido(s, -1.05f, 0.14f), Unido(s, -1.45f, 0.03f)
                }, true);
            }
        }

        /// <summary>Tira que une el costado con el ala en una z.</summary>
        private static Vector3[] Unido(int s, float z, float r)
        {
            float u = Mathf.Clamp01((1.02f - z) / 2.2f), alto = -0.40f + Perfil(u) * 0.31f;
            Vector3[] f = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float g = i / 5f * Mathf.PI * 0.5f;
                f[i] = P(s * (0.50f + r * (1f - Mathf.Cos(g))), alto + r * (1f - Mathf.Sin(g)) - 0.004f, z);
            }
            return f;
        }

        private static void AvionMotor(Chapista k)
        {
            // Capota redonda con su labio, abierta por delante, y salida de aire detrás.
            k.De = AvionVerde;
            k.Casco(2f, false, 0.90f, 0.585f, -0.585f, 0.585f, 1.10f, 0.61f, -0.61f, 0.61f, 1.50f, 0.61f, -0.61f, 0.61f, 1.70f, 0.585f, -0.585f, 0.585f, 1.79f, 0.54f, -0.54f, 0.54f,
                1.81f, 0.50f, -0.50f, 0.50f, 1.77f, 0.47f, -0.47f, 0.47f);
            k.De = Negro;
            Vector3[] fondo = new Vector3[33];
            for (int i = 0; i < 33; i++) fondo[i] = P(Mathf.Cos(i * Mathf.PI / 16f) * 0.60f, Mathf.Sin(i * Mathf.PI / 16f) * 0.60f, 1.36f);
            k.Tapa(fondo, P(0f, 0f, 1.36f), Vector3.forward);
            foreach (float z in new[] { 1.08f, 1.52f }) k.Tubo(P(0f, 0f, z - 0.006f), P(0f, 0f, z + 0.006f), 0.614f, 0.614f, 36);
            // Nueve cilindros con sus aletas, bujías y varillas.
            for (int i = 0; i < 9; i++)
            {
                float g = i * Mathf.PI * 2f / 9f + 0.2f;
                Vector3 o = P(Mathf.Sin(g), Mathf.Cos(g), 0f), c = P(0f, 0f, 1.55f), l = P(o.y, -o.x, 0f);
                k.De = AceroLigero;
                k.Tubo(c + o * 0.16f, c + o * 0.45f, 0.070f, 0.070f, 12, true);
                for (int j = 0; j < 7; j++) k.Tubo(c + o * (0.22f + j * 0.033f), c + o * (0.232f + j * 0.033f), 0.092f, 0.092f, 14, true);
                k.De = Cromo;
                foreach (int e in new[] { -1, 1 }) k.Tubo(c + o * 0.15f + l * (e * 0.045f) + P(0f, 0f, 0.09f), c + o * 0.45f + l * (e * 0.055f) + P(0f, 0f, 0.08f), 0.010f, 0.010f, 5);
            }
            k.De = AceroLigero;
            k.Casco(2f, false, 1.45f, 0.20f, -0.20f, 0.20f, 1.62f, 0.19f, -0.19f, 0.19f, 1.72f, 0.14f, -0.14f, 0.14f, 1.80f, 0.07f, -0.07f, 0.07f, 1.90f, 0.05f, -0.05f, 0.05f);
            // Tubos de escape y sus tiznones.
            foreach (int s in new[] { -1, 1 })
                foreach (float g in new[] { 12f, -22f, -52f })
                {
                    float r = g * Mathf.Deg2Rad;
                    Vector3 o = P(s * Mathf.Cos(r), Mathf.Sin(r), 0f);
                    k.De = Negro;
                    k.Tubo(o * 0.57f + P(0f, 0f, 1.02f), o * 0.645f + P(0f, 0f, 0.80f), 0.036f, 0.040f, 10, true);
                }
        }

        private static void AvionTren(Chapista k)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 alto = P(s * 0.98f, -0.40f, 0.62f), eje = P(s * 0.80f, -1.20f, 0.75f);
                k.De = AceroLigero;
                k.Tubo(alto, eje, 0.042f, 0.034f, 12);
                k.Tubo(Vector3.Lerp(alto, eje, 0.62f), P(s * 0.62f, -0.50f, 0.20f), 0.020f, 0.020f, 8);
                k.Tubo(eje - P(0.10f, 0f, 0f), eje + P(0.10f, 0f, 0f), 0.030f, 0.030f, 10, true);
                // Tapa de la pata y rueda baja con su disco.
                k.De = AvionVientre;
                Vector3 fuera = P(s * 0.075f, 0f, 0f);
                k.Tela(new[]
                {
                    new[] { alto + fuera + P(0f, 0f, 0.17f), alto + fuera + P(s * 0.03f, 0f, 0f), alto + fuera - P(0f, 0f, 0.17f) },
                    new[] { eje + fuera * 1.6f + P(0f, 0.30f, 0.15f), eje + fuera * 1.8f + P(0f, 0.30f, 0f), eje + fuera * 1.6f + P(0f, 0.30f, -0.15f) },
                    new[] { eje + fuera * 1.7f + P(0f, 0.02f, 0.12f), eje + fuera * 1.9f + P(0f, -0.02f, 0f), eje + fuera * 1.7f + P(0f, 0.02f, -0.12f) }
                }, true);
                k.De = Goma;
                k.Aro(eje, 0.225f, 0.078f, 0.075f, 32, 10);
                k.De = AceroLigero;
                k.Tubo(eje - P(0.045f, 0f, 0f), eje + P(0.045f, 0f, 0f), 0.175f, 0.175f, 24, true);
                k.De = Negro;
                k.Tubo(eje - P(0.055f, 0f, 0f), eje + P(0.055f, 0f, 0f), 0.045f, 0.045f, 12, true);
                k.Caja(P(s * 0.70f, -0.565f, 0.45f), P(0.42f, 0.03f, 0.62f));
            }
        }

        private static void AvionHelice(Chapista k)
        {
            k.De = AceroLigero;
            k.Casco(2f, false, -0.10f, 0.12f, -0.12f, 0.12f, 0.02f, 0.115f, -0.115f, 0.115f, 0.12f, 0.085f, -0.085f, 0.085f, 0.19f, 0.045f, -0.045f, 0.045f, 0.215f, 0.004f, -0.004f, 0.004f);
            foreach (int s in new[] { -1, 1 })
            {
                float[] radio = { 0.06f, 0.20f, 0.45f, 0.75f, 1.00f, 1.20f, 1.32f, 1.36f }, cuerda = { 0.10f, 0.11f, 0.17f, 0.20f, 0.185f, 0.15f, 0.085f, 0.01f };
                Vector3[][] f = new Vector3[radio.Length][];
                for (int i = 0; i < radio.Length; i++)
                {
                    float paso = Mathf.Lerp(62f, 20f, radio[i] / 1.36f) * Mathf.Deg2Rad, grueso = Mathf.Lerp(0.05f, 0.006f, Mathf.Sqrt(radio[i] / 1.36f));
                    Vector3 c = P(0f, Mathf.Cos(paso), Mathf.Sin(paso) * s), n = P(0f, -Mathf.Sin(paso) * s, Mathf.Cos(paso));
                    f[i] = new Vector3[13];
                    for (int j = 0; j < 13; j++)
                    {
                        float g = j % 12 * Mathf.PI / 6f;
                        f[i][j] = P(s * radio[i], 0f, 0f) + c * (Mathf.Cos(g) * cuerda[i] / 2f) + n * (Mathf.Sin(g) * grueso);
                    }
                }
                k.De = Negro;
                k.Tela(f, false);
            }
        }

        // ---- tanque ------------------------------------------------------------

        private static void TanqueCasco(Chapista k)
        {
            k.De = TanqueVerde;
            // Cuba entre las cadenas, con el morro en cuña.
            Prisma(k, -0.70f, 0.70f, 1.95f, 0.42f, 2.24f, 0.66f, 2.20f, 0.80f, 1.10f, 1.03f, -2.12f, 1.03f, -2.24f, 0.72f, -1.95f, 0.42f);
            // Caja de combate, que vuela sobre las cadenas, y puesto del conductor.
            Prisma(k, -1.02f, 1.02f, 0.98f, 1.03f, 0.90f, 1.50f, -0.55f, 1.50f, -0.55f, 1.03f);
            Prisma(k, 0.02f, 0.66f, 1.42f, 1.00f, 1.30f, 1.47f, 0.85f, 1.47f, 0.85f, 1.00f);
            // Motor: tapa inclinada hacia atrás.
            Prisma(k, -0.78f, 0.78f, -0.55f, 1.03f, -0.55f, 1.40f, -1.55f, 1.34f, -2.10f, 1.12f, -2.12f, 1.03f);
            // Guardabarros de punta a punta, con sus cartabones.
            foreach (int s in new[] { -1, 1 })
            {
                k.De = TanqueVerde;
                k.Caja(P(s * 0.96f, 1.02f, -0.05f), P(0.50f, 0.022f, 4.0f));
                k.Chapa(s * 0.71f, s * 1.21f, 0.01f, 1.93f, 1.02f, 2.15f, 0.98f, 2.30f, 0.86f);
                k.Chapa(s * 0.71f, s * 1.21f, 0.01f, -2.03f, 1.02f, -2.22f, 0.98f, -2.34f, 0.88f);
                for (int i = 0; i < 5; i++)
                {
                    float z = 1.7f - i * 0.85f;
                    Cara(k, Vector3.forward, P(s * 0.71f, 1.00f, z), P(s * 1.12f, 1.00f, z), P(s * 0.71f, 0.86f, z));
                    Cara(k, Vector3.back, P(s * 0.71f, 1.00f, z - 0.01f), P(s * 1.12f, 1.00f, z - 0.01f), P(s * 0.71f, 0.86f, z - 0.01f));
                }
                // Cajón de herramientas, y pala o palanca.
                k.Caja(P(s * 1.0f, 1.13f, -1.15f), P(0.30f, 0.20f, 0.80f));
                k.De = Negro;
                foreach (float z in new[] { -0.9f, -1.4f }) k.Caja(P(s * 1.156f, 1.16f, z), P(0.012f, 0.09f, 0.05f));
                k.De = Madera;
                k.Tubo(P(s * 1.13f, 1.055f, 0.95f), P(s * 1.13f, 1.055f, 1.85f), 0.018f, 0.018f, 8, true);
                k.De = AceroLigero;
                if (s > 0) k.Caja(P(1.13f, 1.055f, 0.86f), P(0.17f, 0.018f, 0.24f));
                else k.Tubo(P(-1.02f, 1.055f, 1.05f), P(-1.02f, 1.055f, 1.88f), 0.014f, 0.014f, 6, true);
                // Faros con su aro y ganchos de remolque.
                k.De = Negro;
                k.Tubo(P(s * 0.50f, 1.06f, 1.36f), P(s * 0.50f, 1.12f, 1.62f), 0.045f, 0.085f, 16, true);
                k.De = Faro;
                k.Tubo(P(s * 0.50f, 1.12f, 1.615f), P(s * 0.50f, 1.121f, 1.63f), 0.074f, 0.074f, 16, true);
                k.De = AceroLigero;
                k.Curva(0.022f, 6, P(s * 0.45f, 0.66f, 2.18f), P(s * 0.45f, 0.62f, 2.34f), P(s * 0.45f, 0.72f, 2.36f), P(s * 0.45f, 0.76f, 2.28f));
                k.Curva(0.022f, 6, P(s * 0.45f, 0.72f, -2.20f), P(s * 0.45f, 0.68f, -2.35f), P(s * 0.45f, 0.78f, -2.38f), P(s * 0.45f, 0.82f, -2.30f));
                // Roblones de la caja y de la cuba.
                k.De = TanqueVerde;
                for (int i = 0; i < 13; i++)
                    foreach (float y in new[] { 1.08f, 1.45f }) Roblon(k, P(s * 1.02f, y, 0.84f - i * 0.112f), Vector3.right * s);
                for (int i = 0; i < 7; i++) Roblon(k, P(s * (0.10f + i * 0.145f), 1.09f, 0.972f), P(0f, 0.17f, 1f));
            }
            // Trampillas y mirilla del conductor.
            k.De = TanqueVerde;
            PlacaPegada(k, P(0.34f, 1.25f, 1.366f), 0.44f, 0.30f, 0.03f, P(0f, 0.25f, 1f));
            k.De = Negro;
            PlacaPegada(k, P(0.34f, 1.30f, 1.372f), 0.20f, 0.025f, 0.012f, P(0f, 0.25f, 1f));
            foreach (float x in new[] { 0.16f, 0.52f }) k.Tubo(P(x - 0.03f, 1.41f, 1.345f), P(x + 0.03f, 1.41f, 1.345f), 0.018f, 0.018f, 8, true);
            // Rejillas del motor, silenciador y su salida.
            for (int i = 0; i < 11; i++) k.Caja(P(-0.34f, 1.392f - i * 0.0036f, -0.78f - i * 0.06f), P(0.62f, 0.016f, 0.030f), -25f);
            k.De = TanqueVerde;
            k.Caja(P(0.38f, 1.385f, -1.05f), P(0.56f, 0.03f, 0.62f), -3.4f);
            k.De = Negro;
            foreach (float z in new[] { -0.85f, -1.25f }) k.Tubo(P(0.64f, 1.40f, z - 0.04f), P(0.64f, 1.40f, z + 0.04f), 0.016f, 0.016f, 8, true);
            k.De = Oxido;
            k.Tubo(P(-0.52f, 1.31f, -1.86f), P(0.52f, 1.31f, -1.86f), 0.095f, 0.095f, 18, true);
            k.Curva(0.032f, 8, P(0.50f, 1.31f, -1.86f), P(0.64f, 1.31f, -1.88f), P(0.66f, 1.27f, -2.05f), P(0.66f, 1.25f, -2.22f));
            k.De = Negro;
            foreach (float x in new[] { -0.3f, 0.3f }) k.Tubo(P(x - 0.015f, 1.31f, -1.86f), P(x + 0.015f, 1.31f, -1.86f), 0.10f, 0.10f, 18, true);
            // Cable de remolque sobre el morro.
            k.De = AceroLigero;
            k.Curva(0.013f, 6, P(-0.45f, 0.77f, 2.27f), P(-0.58f, 0.92f, 1.75f), P(-0.30f, 0.99f, 1.42f), P(-0.12f, 0.93f, 1.70f), P(0.20f, 0.88f, 1.95f), P(0.45f, 0.78f, 2.27f));
            // Eslabones de repuesto en el morro, sujetos con una pletina.
            for (int i = 0; i < 5; i++)
            {
                k.De = Cadena;
                k.Caja(P(0f, 0.895f - i * 0.0189f, 1.86f + i * 0.086f), P(0.27f, 0.026f, 0.078f), 12.4f);
                k.Caja(P(0f, 0.915f - i * 0.0189f, 1.865f + i * 0.086f), P(0.27f, 0.020f, 0.022f), 12.4f);
            }
            k.De = AceroLigero;
            foreach (int s in new[] { -1, 1 }) k.Caja(P(s * 0.155f, 0.862f, 2.03f), P(0.03f, 0.02f, 0.48f), 12.4f);
            // Lona enrollada con sus correas, detrás de la torre, y un cubo colgado.
            k.De = Capota;
            Vector3[] rollo = new Vector3[9];
            for (int i = 0; i < 9; i++) rollo[i] = P(-0.72f + i * 0.18f, 1.475f - 0.012f * Mathf.Abs(Mathf.Sin(i * 2.1f)), -1.38f + 0.012f * Mathf.Sin(i * 1.7f));
            k.Curva(0.095f, 14, rollo);
            k.De = Cuero;
            foreach (float x in new[] { -0.46f, 0f, 0.46f }) k.Tubo(P(x - 0.016f, 1.468f, -1.38f), P(x + 0.016f, 1.468f, -1.38f), 0.102f, 0.102f, 16, true);
            k.De = AceroLigero;
            k.Tubo(P(-0.80f, 0.70f, -2.36f), P(-0.80f, 0.94f, -2.36f), 0.09f, 0.12f, 16, true);
            k.Curva(0.006f, 5, P(-0.92f, 0.93f, -2.36f), P(-0.90f, 1.02f, -2.32f), P(-0.80f, 1.06f, -2.29f), P(-0.70f, 1.02f, -2.32f), P(-0.68f, 0.93f, -2.36f));
            // Reja de los faros.
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
                for (int i = -1; i <= 1; i++)
                    k.Curva(0.0055f, 5, P(s * 0.50f + i * 0.045f, 1.205f - Mathf.Abs(i) * 0.02f, 1.60f), P(s * 0.50f + i * 0.045f, 1.19f - Mathf.Abs(i) * 0.02f, 1.665f), P(s * 0.50f + i * 0.045f, 1.12f, 1.685f), P(s * 0.50f + i * 0.045f, 1.05f + Mathf.Abs(i) * 0.02f, 1.665f), P(s * 0.50f + i * 0.045f, 1.035f + Mathf.Abs(i) * 0.02f, 1.60f));
        }

        private static void Roblon(Chapista k, Vector3 en, Vector3 hacia)
        {
            hacia = hacia.normalized;
            k.Tubo(en - hacia * 0.004f, en + hacia * 0.010f, 0.017f, 0.010f, 6, true);
        }

        /// <summary>Chapa plana pegada a otra que mira hacia un lado cualquiera, con el ancho en horizontal.</summary>
        private static void PlacaPegada(Chapista k, Vector3 c, float ancho, float alto, float grueso, Vector3 hacia)
        {
            hacia = hacia.normalized;
            Vector3 x = Vector3.Cross(Vector3.up, hacia).normalized, y = Vector3.Cross(hacia, x);
            x *= ancho / 2f;
            y *= alto / 2f;
            Vector3 z = hacia * (grueso / 2f);
            Cara(k, z, c + z - x - y, c + z + x - y, c + z + x + y, c + z - x + y);
            foreach (int e in new[] { -1, 1 })
            {
                Cara(k, e * x, c + e * x - y - z, c + e * x + y - z, c + e * x + y + z, c + e * x - y + z);
                Cara(k, e * y, c + e * y - x - z, c + e * y + x - z, c + e * y + x + z, c + e * y - x + z);
            }
        }

        private static void TanqueCadenas(Chapista k)
        {
            // Vuelta de la cadena: rueda motriz delante, tensora detrás y los rodillos por arriba, algo colgada entre ellos.
            List<Vector2> vuelta = new List<Vector2>();
            Vector2 motriz = new Vector2(1.86f, 0.64f), tensora = new Vector2(-1.90f, 0.60f);
            const float radio = 0.30f, suelo = 0.035f;
            for (int i = 0; i <= 10; i++)
            {
                float g = Mathf.Lerp(92f, -52f, i / 10f) * Mathf.Deg2Rad;
                vuelta.Add(motriz + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * radio);
            }
            vuelta.Add(new Vector2(1.42f, suelo));
            vuelta.Add(new Vector2(-1.46f, suelo));
            for (int i = 0; i <= 10; i++)
            {
                float g = Mathf.Lerp(-128f, -272f, i / 10f) * Mathf.Deg2Rad;
                vuelta.Add(tensora + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * radio);
            }
            float[] rodillos = { -1.05f, -0.35f, 0.35f, 1.05f };
            float antes = tensora.x;
            foreach (float z in rodillos)
            {
                vuelta.Add(new Vector2((antes + z) / 2f, 0.885f));
                vuelta.Add(new Vector2(z, 0.915f));
                antes = z;
            }
            vuelta.Add(new Vector2((antes + motriz.x) / 2f, 0.91f));
            vuelta.Add(vuelta[0]);
            float total = 0f;
            for (int i = 0; i + 1 < vuelta.Count; i++) total += Vector2.Distance(vuelta[i], vuelta[i + 1]);
            int eslabones = Mathf.RoundToInt(total / 0.095f);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.96f;
                int tramo = 0;
                float hecho = 0f;
                for (int i = 0; i < eslabones; i++)
                {
                    float quiere = total * i / eslabones;
                    while (tramo + 2 < vuelta.Count && hecho + Vector2.Distance(vuelta[tramo], vuelta[tramo + 1]) < quiere) hecho += Vector2.Distance(vuelta[tramo], vuelta[++tramo]);
                    Vector2 d = (vuelta[tramo + 1] - vuelta[tramo]).normalized, p = vuelta[tramo] + d * (quiere - hecho);
                    float cabeceo = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    k.De = Cadena;
                    k.Caja(P(x, p.y, p.x), P(0.27f, 0.024f, 0.080f), cabeceo);
                    // Garra por fuera y diente guía por dentro.
                    Vector2 fuera = new Vector2(d.y, -d.x);
                    if (Vector2.Dot(fuera, p - new Vector2(0f, 0.5f)) < 0f) fuera = -fuera;
                    k.Caja(P(x, p.y + fuera.y * 0.018f, p.x + fuera.x * 0.018f), P(0.27f, 0.020f, 0.022f), cabeceo);
                    if (i % 2 == 0) k.Caja(P(x, p.y - fuera.y * 0.030f, p.x - fuera.x * 0.030f), P(0.030f, 0.040f, 0.035f), cabeceo);
                }
                // Motriz con sus dientes y tensora con agujeros.
                k.De = TanqueVerde;
                k.Tubo(P(x - 0.09f, motriz.y, motriz.x), P(x + 0.09f, motriz.y, motriz.x), 0.245f, 0.245f, 28, true);
                k.Tubo(P(x - 0.09f, tensora.y, tensora.x), P(x + 0.09f, tensora.y, tensora.x), 0.26f, 0.26f, 28, true);
                k.De = AceroLigero;
                for (int i = 0; i < 18; i++)
                {
                    float g = i * 20f, r = g * Mathf.Deg2Rad;
                    foreach (int e in new[] { -1, 1 }) k.Caja(P(x + e * 0.075f, motriz.y + Mathf.Sin(r) * 0.262f, motriz.x + Mathf.Cos(r) * 0.262f), P(0.022f, 0.036f, 0.05f), -g);
                }
                k.De = Negro;
                for (int i = 0; i < 6; i++)
                {
                    float r = i * Mathf.PI / 3f;
                    foreach (Vector2 c in new[] { motriz, tensora })
                        k.Tubo(P(x - 0.094f, c.y + Mathf.Sin(r) * 0.15f, c.x + Mathf.Cos(r) * 0.15f), P(x + 0.094f, c.y + Mathf.Sin(r) * 0.15f, c.x + Mathf.Cos(r) * 0.15f), 0.036f, 0.036f, 10, true);
                }
                k.De = AceroLigero;
                foreach (Vector2 c in new[] { motriz, tensora }) k.Tubo(P(s * 0.68f, c.y, c.x), P(x + s * 0.12f, c.y, c.x), 0.065f, 0.055f, 14, true);
                // Ocho ruedas de rodaje, de dos en dos, con sus balancines y ballestas.
                for (int i = 0; i < 8; i++)
                {
                    float z = 1.27f - i * 0.367f;
                    k.De = Goma;
                    k.Aro(P(x, 0.205f, z), 0.128f, 0.075f, 0.026f, 22, 8);
                    k.De = TanqueVerde;
                    k.Tubo(P(x - 0.05f, 0.205f, z), P(x + 0.05f, 0.205f, z), 0.115f, 0.115f, 18, true);
                    k.De = AceroLigero;
                    k.Tubo(P(x - 0.08f, 0.205f, z), P(x + 0.10f, 0.205f, z), 0.035f, 0.030f, 10, true);
                    if (i % 2 != 0) continue;
                    k.De = TanqueVerde;
                    float medio = z - 0.1835f;
                    Prisma(k, x + s * 0.085f, x + s * 0.115f, medio + 0.22f, 0.17f, medio + 0.22f, 0.24f, medio + 0.05f, 0.38f, medio - 0.05f, 0.38f, medio - 0.22f, 0.24f, medio - 0.22f, 0.17f);
                    if (i % 4 != 0) continue;
                    float centro = z - 0.5505f;
                    k.De = AceroLigero;
                    for (int j = 0; j < 4; j++) k.Caja(P(x + s * 0.10f, 0.40f + j * 0.026f, centro), P(0.07f, 0.022f, 0.86f - j * 0.17f));
                    k.De = TanqueVerde;
                    k.Tubo(P(s * 0.68f, 0.46f, centro), P(x + s * 0.14f, 0.46f, centro), 0.055f, 0.050f, 12, true);
                }
                foreach (float z in rodillos)
                {
                    k.De = Goma;
                    k.Tubo(P(x - 0.075f, 0.80f, z), P(x + 0.075f, 0.80f, z), 0.098f, 0.098f, 18, true);
                    k.De = TanqueVerde;
                    k.Tubo(P(s * 0.68f, 0.80f, z), P(x + s * 0.09f, 0.80f, z), 0.034f, 0.034f, 10, true);
                }
            }
        }

        private static void TanqueTorre(Chapista k)
        {
            const int lados = 40;
            // Cilindro de chapa con techo algo inclinado hacia delante y un cajón detrás para munición.
            Vector3[][] f = { new Vector3[lados + 1], new Vector3[lados + 1] };
            for (int i = 0; i <= lados; i++)
            {
                float g = i % lados * Mathf.PI * 2f / lados, x = Mathf.Cos(g) * 0.70f, z = Mathf.Sin(g) * 0.70f;
                f[0][i] = P(x, 0f, z);
                f[1][i] = P(x, 0.56f - Mathf.Max(0f, z) * 0.10f, z);
            }
            k.De = Negro;
            k.Tubo(P(0f, -0.005f, 0f), P(0f, 0.030f, 0f), 0.745f, 0.745f, lados, true);
            k.De = TorreVerde;
            k.Tela(f, false);
            k.Tapa(f[1], P(0f, 0.555f, 0f), Vector3.up);
            Prisma(k, -0.44f, 0.44f, -0.50f, 0.10f, -0.50f, 0.56f, -1.08f, 0.56f, -1.08f, 0.16f);
            for (int i = 0; i < 26; i++)
            {
                float g = (i * 360f / 26f + 90f) * Mathf.Deg2Rad;
                Vector3 o = P(Mathf.Cos(g), 0f, Mathf.Sin(g));
                if (o.z > 0.72f || o.z < -0.74f) continue;
                foreach (float y in new[] { 0.09f, 0.45f }) Roblon(k, o * 0.70f + Vector3.up * y, o);
            }
            // Dos escotillas con bisagras, periscopio, mirillas y asas.
            foreach (int s in new[] { -1, 1 })
            {
                k.De = TorreVerde;
                k.Caja(P(s * 0.235f, 0.572f, -0.16f), P(0.40f, 0.03f, 0.50f));
                k.De = Negro;
                foreach (float z in new[] { -0.02f, -0.32f }) k.Tubo(P(s * 0.44f, 0.585f, z - 0.03f), P(s * 0.44f, 0.585f, z + 0.03f), 0.018f, 0.018f, 8, true);
                k.Curva(0.009f, 5, P(s * 0.12f, 0.585f, -0.26f), P(s * 0.12f, 0.63f, -0.22f), P(s * 0.12f, 0.63f, -0.10f), P(s * 0.12f, 0.585f, -0.06f));
                k.Caja(P(s * 0.697f, 0.36f, 0.12f), P(0.02f, 0.03f, 0.14f), 0f, s * -10f);
                k.Curva(0.012f, 6, P(s * 0.62f, 0.24f, -0.34f), P(s * 0.72f, 0.25f, -0.40f), P(s * 0.62f, 0.25f, -0.55f), P(s * 0.50f, 0.24f, -0.52f));
            }
            k.De = TorreVerde;
            k.Tubo(P(0.36f, 0.53f, 0.30f), P(0.36f, 0.68f, 0.30f), 0.055f, 0.055f, 14, true);
            k.De = Negro;
            k.Caja(P(0.36f, 0.645f, 0.35f), P(0.06f, 0.035f, 0.02f));
        }

        // ---- hangar, manga -----------------------------------------------------

        /// <summary>Cobertizo de lona sobre arcos de madera, abierto por delante. El choque lo ponen sus tres paredes en el núcleo.</summary>
        private static void Hangar(Chapista k, float ancho, float hondo)
        {
            float w = ancho / 2f - 0.15f, h = hondo / 2f - 0.15f;
            System.Func<float, float, float, Vector3> arco = (u, z, mas) =>
            {
                float g = u * Mathf.PI, c = Mathf.Cos(g), e = Mathf.Sin(g);
                return P(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.72f) * (w + mas), Mathf.Pow(Mathf.Abs(e), 0.72f) * (4.3f + mas) - 0.15f, z);
            };
            int vanos = Mathf.Max(3, Mathf.RoundToInt(hondo / 2.2f));
            k.De = Madera;
            for (int i = 0; i <= vanos; i++)
            {
                Vector3[] p = new Vector3[13];
                for (int j = 0; j < 13; j++) p[j] = arco(j / 12f, Mathf.Lerp(h, -h, i / (float)vanos), 0f);
                k.Curva(0.065f, 6, p);
            }
            foreach (float u in new[] { 0.16f, 0.33f, 0.5f, 0.67f, 0.84f }) k.Tubo(arco(u, h, -0.10f), arco(u, -h, -0.10f), 0.04f, 0.04f, 6, true);
            // Lona, algo hundida entre arco y arco.
            k.De = Capota;
            Vector3[][] f = new Vector3[vanos * 6 + 1][];
            for (int i = 0; i < f.Length; i++)
            {
                float v = i / (float)(f.Length - 1), hundido = Mathf.Abs(Mathf.Sin(v * vanos * Mathf.PI)) * 0.09f;
                f[i] = new Vector3[33];
                for (int j = 0; j < 33; j++) f[i][j] = arco(j / 32f, Mathf.Lerp(h + 0.1f, -h - 0.02f, v), 0.09f - hundido);
            }
            k.Tela(f, true);
            // Fondo de lona con sus postes.
            Vector3[] fondo = new Vector3[34];
            for (int j = 0; j < 33; j++) fondo[j] = arco(j / 32f, -h, 0.06f);
            fondo[33] = fondo[0];
            k.Tapa(fondo, P(0f, 1.6f, -h), Vector3.forward);
            for (int j = 0; j < 34; j++) fondo[j].z -= 0.03f;
            k.Tapa(fondo, P(0f, 1.6f, -h - 0.03f), Vector3.back);
            k.De = Madera;
            foreach (float x in new[] { -0.45f, 0f, 0.45f }) k.Tubo(P(x * w, -0.2f, -h + 0.08f), P(x * w, Mathf.Pow(Mathf.Sin(Mathf.Acos(Mathf.Pow(Mathf.Abs(x), 1f / 0.72f))), 0.72f) * 4.3f - 0.2f, -h + 0.08f), 0.07f, 0.06f, 7);
            // Vientos de cuerda y estacas.
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i <= vanos; i += 2)
                {
                    float z = Mathf.Lerp(h, -h, i / (float)vanos);
                    k.De = Cuero;
                    k.Tubo(arco(s > 0 ? 0.24f : 0.76f, z, 0.1f), P(s * (w + 1.3f), 0.05f, z), 0.012f, 0.012f, 5);
                    k.De = Madera;
                    k.Tubo(P(s * (w + 1.25f), -0.2f, z), P(s * (w + 1.36f), 0.22f, z), 0.035f, 0.03f, 6, true);
                }
        }

        private static void Manga(Chapista k)
        {
            k.De = Madera;
            k.Tubo(P(0f, -0.3f, 0f), P(0f, 6.2f, 0f), 0.075f, 0.045f, 10, true);
            k.De = Negro;
            k.Aro(P(0.42f, 5.95f, 0f), 0.30f, 0.012f, 0.012f, 24, 6);
            k.Tubo(P(0f, 5.95f, 0f), P(0.42f, 6.25f, 0f), 0.010f, 0.010f, 5);
            k.Tubo(P(0f, 5.95f, 0f), P(0.42f, 5.65f, 0f), 0.010f, 0.010f, 5);
            // Cono de tela a franjas, medio caído: poco viento.
            for (int i = 0; i < 5; i++)
            {
                Vector3[][] f = new Vector3[4][];
                for (int j = 0; j < 4; j++)
                {
                    float u = (i + j / 3f) / 5f, r = Mathf.Lerp(0.30f, 0.15f, u);
                    Vector3 c = P(0.42f + 1.95f * u, 5.95f - 0.55f * u * u, 0f), d = P(1.95f, -1.1f * u, 0f).normalized, y = P(-d.y, d.x, 0f);
                    f[j] = new Vector3[17];
                    for (int q = 0; q < 17; q++)
                    {
                        float g = q % 16 * Mathf.PI / 8f;
                        f[j][q] = c + y * (Mathf.Sin(g) * r * (1f - 0.15f * u)) + Vector3.forward * (Mathf.Cos(g) * r);
                    }
                }
                k.De = i % 2 == 0 ? Bermellon : Encalado;
                k.Tela(f, true);
            }
        }
    }
}
