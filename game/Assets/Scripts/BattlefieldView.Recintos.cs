using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// La fuente vieja con su balsa, el cementerio y el polideportivo de Arén. Formas propias hechas a ojo tras mirar
    /// fotografías; el contorno del cementerio, la pista y las piscinas es el de OpenStreetMap (ODbL).
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private static readonly Color PiedraVieja = new Color(1.12f, 0.94f, 0.76f), SillarViejo = new Color(1.05f, 0.94f, 0.8f), AguaVerde = new Color(0.16f, 0.22f, 0.15f), HierroViejo = new Color(0.07f, 0.07f, 0.08f);

        private bool PuebloRecinto(World world, Mueble m, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            System.Action<int, float, float, float, float, float, float, Color> box = (s, x, y, bw, bd, from, to, color) => obra.Box(s, c + u * x + v * y, u, v, bw, bd, g + from, g + to, color);
            float suerte = Propio(m.X * 1.31, m.Y * 0.77);
            switch (m.Kind)
            {
                case "fuente_vieja": FuenteVieja(c, u, v, w, d, g); return true;
                case "balsa": Balsa(box, c, u, v, w, d, g); return true;
                case "nichos": Nichos(box, c, u, v, w, d, g, suerte); return true;
                case "tumba": Tumba(box, c, u, v, w, d, g, suerte); return true;
                case "panteon": Panteon(box, c, u, v, w, d, g); return true;
                case "cancela":
                    foreach (float e in new[] { -1f, 1f })
                    {
                        float x = e * (w / 2f + 0.25f);
                        box(1, x, 0f, 0.62f, 0.62f, -0.5f, 2.9f, PiedraVieja);
                        box(3, x, 0f, 0.8f, 0.8f, 2.9f, 3.06f, SillarViejo);
                        obra.Drum(3, c + u * x, 4, 0.4f, 0.05f, g + 3.06f, g + 3.6f, SillarViejo, false);
                        // Las dos hojas, abiertas hacia dentro.
                        Vector3 gozne = c + u * (e * (w / 2f - 0.08f)), hoja = (-v + u * (e * -0.22f)).normalized;
                        for (int k = 0; k <= 9; k++) obra.Box(0, gozne + hoja * (k * w / 20f), hoja, Vector3.Cross(hoja, Vector3.up), 0.03f, 0.03f, g + 0.08f, g + 2.1f + 0.35f * Mathf.Sin(k / 9f * 1.57f), HierroViejo);
                        foreach (float h in new[] { 0.2f, 1.1f, 2f }) obra.Box(0, gozne + hoja * (w / 4f), hoja, Vector3.Cross(hoja, Vector3.up), w * 0.45f, 0.04f, g + h, g + h + 0.05f, HierroViejo);
                    }
                    // Arco de hierro con su cruz.
                    for (int k = 0; k < 10; k++)
                    {
                        System.Func<int, Vector3> p = i => c + u * ((i / 10f - 0.5f) * w) + Vector3.up * (g + 2.8f + 0.9f * Mathf.Sin(i / 10f * Mathf.PI));
                        obra.Tubo(0, p(k), p(k + 1), 0.03f, 0.03f, 6, HierroViejo, false, Vector3.zero);
                    }
                    box(0, 0f, 0f, 0.05f, 0.05f, 3.7f, 4.5f, HierroViejo);
                    box(0, 0f, 0f, 0.4f, 0.05f, 4.18f, 4.23f, HierroViejo);
                    return true;
                case "cipres": Cipres(c, w, g, suerte); return true;
                case "piscina": Piscina(box, c, u, v, w, d, g); return true;
                case "pista": Pista(world, c, u, v, w, d); return true;
                case "porteria":
                    // Marco a franjas rojas y blancas, con su red.
                    for (int k = 0; k < 8; k++)
                    {
                        Color tono = k % 2 == 0 ? Blanco : new Color(0.72f, 0.08f, 0.07f);
                        foreach (float e in new[] { -1f, 1f }) if (k < 6) box(0, e * w / 2f, d / 2f, 0.08f, 0.08f, k * 0.35f, (k + 1) * 0.35f, tono);
                        box(0, ((k + 0.5f) / 8f - 0.5f) * w, d / 2f, w / 8f, 0.08f, 2.02f, 2.1f, tono);
                    }
                    Color red = new Color(0.8f, 0.8f, 0.78f);
                    for (int k = 0; k <= 12; k++)
                    {
                        Vector3 alto = c + u * ((k / 12f - 0.5f) * w) + v * (d / 2f) + Vector3.up * (g + 2.05f), bajo = alto - v * d - Vector3.up * 2.03f;
                        obra.Tubo(0, alto, bajo, 0.008f, 0.008f, 3, red, false, Vector3.zero);
                    }
                    for (int k = 1; k < 8; k++)
                    {
                        Vector3 en = c + v * (d / 2f - d * k / 8f) + Vector3.up * (g + 2.05f - 2.03f * k / 8f);
                        obra.Tubo(0, en - u * (w / 2f), en + u * (w / 2f), 0.008f, 0.008f, 3, red, false, Vector3.zero);
                    }
                    return true;
                case "grada":
                    for (int k = 0; k < 3; k++)
                    {
                        float hondo = d / 3f, y = d / 2f - hondo * (k + 0.5f);
                        box(6, 0f, y, w, hondo, -0.5f, 0.42f * (k + 1), new Color(0.82f, 0.81f, 0.78f));
                        box(3, 0f, y + hondo * 0.12f, w + 0.06f, hondo * 0.8f, 0.42f * (k + 1), 0.42f * (k + 1) + 0.06f, new Color(0.95f, 0.94f, 0.9f));
                    }
                    return true;
                case "foco":
                    obra.Drum(0, c, 8, 0.12f, 0.07f, g - 0.3f, g + 8.4f, Shade(Chapa, 0.8f), true);
                    box(0, 0f, 0f, 1.5f, 0.1f, 8.2f, 8.3f, Shade(Chapa, 0.6f));
                    foreach (float e in new[] { -0.55f, 0f, 0.55f })
                    {
                        box(0, e, 0.12f, 0.42f, 0.18f, 8.3f, 8.65f, Shade(Chapa, 0.45f));
                        box(0, e, 0.22f, 0.36f, 0.03f, 8.33f, 8.62f, new Color(1.2f, 1.2f, 1.1f));
                    }
                    return true;
            }
            return false;
        }

        // ---- fuente vieja ----------------------------------------------------------

        /// <summary>
        /// Muro de contención alto de mampostería con barandilla, y en él un arco rebajado de dovelas que abre una hornacina honda:
        /// al fondo, la pila baja con sus dos caños. Encima del arco, la losa grabada.
        /// </summary>
        private void FuenteVieja(Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            const float vano = 2.2f, arranque = 1.35f, flecha = 1.55f, alto = 3.62f, hondo = 1.8f, rosca = 0.46f;
            const int dovelas = 15;
            float frente = d / 2f;
            System.Func<float, float, float, Vector3> P3 = (x, y, z) => c + u * x + v * y + Vector3.up * (g + z);
            System.Func<int, float, Vector2> curva = (k, fuera) =>
            {
                float a = Mathf.PI * (1f - k / (float)dovelas);
                return new Vector2(Mathf.Cos(a) * (vano + fuera), arranque + Mathf.Sin(a) * (flecha + fuera));
            };
            // Paños a los lados, por delante y por los cantos.
            foreach (float e in new[] { -1f, 1f })
            {
                float ancho = w / 2f - vano;
                obra.Box(1, c + u * (e * (vano + ancho / 2f)), u, v, ancho, d, g - 0.9f, g + alto, PiedraVieja);
                // Jamba de sillares, alternando largos y cortos.
                for (int k = 0; k < 4; k++)
                {
                    float largo = k % 2 == 0 ? 0.62f : 0.4f;
                    obra.Box(Sillar, c + u * (e * (vano + largo / 2f - 0.02f)) + v * (frente - 0.3f), u, v, largo, 0.68f, g + arranque * k / 4f, g + arranque * (k + 1) / 4f - 0.015f, Shade(SillarViejo, 0.9f + 0.12f * Propio(k + e, c.x)));
                }
            }
            obra.Box(1, c - v * (hondo / 2f), u, v, vano * 2f, d - hondo, g - 0.9f, g + alto, Shade(PiedraVieja, 0.8f));
            for (int k = 0; k < dovelas; k++)
            {
                Vector2 a = curva(k, 0f), b = curva(k + 1, 0f), a1 = curva(k, rosca), b1 = curva(k + 1, rosca);
                float corta = 0.012f;
                Vector2 junta = (b - a).normalized * corta;
                // Muro por encima de la rosca y techo de la bóveda.
                obra.Quad(1, P3(a.x, frente, a.y), P3(b.x, frente, b.y), P3(b.x, frente, alto), P3(a.x, frente, alto), v, PiedraVieja);
                obra.Quad(1, P3(a.x, frente, a.y), P3(b.x, frente, b.y), P3(b.x, frente - hondo, b.y), P3(a.x, frente - hondo, a.y), new Vector3(0f, -1f, 0f) - u * (a.x * 0.2f), Shade(PiedraVieja, 0.72f));
                Color tono = Shade(SillarViejo, 0.84f + 0.2f * Propio(k * 3.1, c.z));
                float sale = frente + 0.07f + (k == dovelas / 2 ? 0.05f : 0f);
                a += junta; a1 += junta; b -= junta; b1 -= junta;
                obra.Quad(Sillar, P3(a.x, sale, a.y), P3(b.x, sale, b.y), P3(b1.x, sale, b1.y), P3(a1.x, sale, a1.y), v, tono);
                obra.Quad(Sillar, P3(a1.x, frente, a1.y), P3(b1.x, frente, b1.y), P3(b1.x, sale, b1.y), P3(a1.x, sale, a1.y), Vector3.up + u * a.x * 0.2f, tono);
                obra.Quad(Sillar, P3(a.x, frente - 0.3f, a.y), P3(b.x, frente - 0.3f, b.y), P3(b.x, sale, b.y), P3(a.x, sale, a.y), Vector3.down - u * a.x * 0.2f, Shade(tono, 0.9f));
            }
            // Coronación enlosada, a ras del terreno de arriba, y la barandilla de hierro.
            for (int k = 0; k < 9; k++) obra.Box(3, c + u * (((k + 0.5f) / 9f - 0.5f) * w) + v * (frente - 0.32f), u, v, w / 9f - 0.015f, 0.8f, g + alto, g + alto + 0.13f, Shade(SillarViejo, 0.88f + 0.14f * Propio(k, c.x)));
            obra.Box(Adoquin, c - v * 0.4f, u, v, w, d - 0.8f, g + alto - 0.1f, g + alto + 0.02f, SillarViejo);
            int barrotes = Mathf.RoundToInt(w / 0.16f);
            for (int k = 0; k <= barrotes; k++)
            {
                bool pie = k % 12 == 0;
                obra.Box(Forja, c + u * ((k / (float)barrotes - 0.5f) * (w - 0.2f)) + v * (frente - 0.3f), u, v, pie ? 0.05f : 0.018f, pie ? 0.05f : 0.018f, g + alto + 0.1f, g + alto + (pie ? 1.14f : 1.05f), HierroViejo);
            }
            foreach (float h in new[] { 0.22f, 1.05f }) obra.Box(Forja, c + v * (frente - 0.3f), u, v, w - 0.15f, 0.045f, g + alto + h, g + alto + h + 0.04f, HierroViejo);
            // Losa grabada sobre la clave.
            obra.Box(3, c + v * (frente + 0.02f), u, v, 1.25f, 0.1f, g + arranque + flecha + rosca + 0.05f, g + alto - 0.04f, Shade(SillarViejo, 0.86f));
            for (int k = 0; k < 2; k++) obra.Box(0, c + v * (frente + 0.072f), u, v, 0.9f - 0.25f * k, 0.004f, g + alto - 0.13f - 0.06f * k, g + alto - 0.11f - 0.06f * k, new Color(0.3f, 0.26f, 0.2f));
            // Dentro: pila baja contra el fondo, dos caños y la portezuela del registro.
            float fondo = frente - hondo;
            Color mojada = Shade(SillarViejo, 0.62f);
            obra.Box(3, c + v * (fondo + 0.82f), u, v, 3.3f, 0.2f, g - 0.3f, g + 0.5f, Shade(SillarViejo, 0.85f));
            foreach (float e in new[] { -1f, 1f }) obra.Box(3, c + u * (e * 1.55f) + v * (fondo + 0.41f), u, v, 0.2f, 0.82f, g - 0.3f, g + 0.5f, Shade(SillarViejo, 0.82f));
            obra.Box(0, c + v * (fondo + 0.41f), u, v, 2.95f, 0.72f, g + 0.05f, g + 0.4f, Remanso);
            obra.Box(3, c + v * (fondo + 0.03f), u, v, 1.9f, 0.08f, g + 0.7f, g + 1.3f, mojada);
            foreach (float e in new[] { -0.5f, 0.5f })
            {
                Vector3 boca = P3(e, fondo + 0.07f, 1.02f), punta = boca + v * 0.24f - Vector3.up * 0.02f;
                obra.Tubo(0, boca, punta, 0.034f, 0.028f, 8, new Color(0.34f, 0.25f, 0.14f), true, Vector3.zero);
                Color chorro = new Color(0.74f, 0.82f, 0.84f);
                obra.Tubo(0, punta, punta + v * 0.09f - Vector3.up * 0.22f, 0.02f, 0.024f, 6, chorro, false, Vector3.zero);
                obra.Tubo(0, punta + v * 0.09f - Vector3.up * 0.22f, punta + v * 0.13f - Vector3.up * 0.62f, 0.024f, 0.034f, 6, chorro, false, Vector3.zero);
            }
            obra.Box(0, c + v * (fondo + 0.04f), u, v, 0.42f, 0.06f, g + 1.5f, g + 2.05f, new Color(0.13f, 0.11f, 0.09f));
            // Verdín y humedad al pie.
            foreach (float e in new[] { -1f, 1f })
            {
                Color verdin = new Color(0.32f, 0.38f, 0.2f, 0.55f);
                Vector3 p0 = P3(e * vano, frente + 0.012f, -0.05f), p1 = P3(e * w / 2f, frente + 0.012f, -0.05f);
                obra.Parche(Mancha, p0, p1, p1 + Vector3.up * 0.8f, p0 + Vector3.up * 0.8f, v, verdin);
            }
        }

        /// <summary>Balsa del lavadero: rectángulo a cielo abierto, borde ancho de sillares gastados y agua verdosa.</summary>
        private void Balsa(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            const float borde = 0.62f, alto = 0.5f;
            foreach (float e in new[] { -1f, 1f })
            {
                box(1, 0f, e * (d / 2f - borde / 2f), w, borde - 0.08f, -0.8f, alto - 0.14f, PiedraVieja);
                box(1, e * (w / 2f - borde / 2f), 0f, borde - 0.08f, d, -0.8f, alto - 0.14f, PiedraVieja);
                int largos = Mathf.RoundToInt(w / 0.95f), cortos = Mathf.RoundToInt((d - borde * 2f) / 0.9f);
                for (int k = 0; k < largos; k++)
                {
                    float x = ((k + 0.5f) / largos - 0.5f) * w, s = Propio(k * 1.7, c.x + e);
                    // Las losas donde se frotaba caen hacia el agua.
                    Vector3 en = c + u * x + v * (e * (d / 2f - borde / 2f)) + Vector3.up * g, a = u * (w / largos / 2f - 0.012f), b = v * (e * borde / 2f);
                    float fuera = alto + 0.03f * s, dentro = alto - 0.13f;
                    Color tono = Shade(SillarViejo, 0.84f + 0.2f * s);
                    obra.Quad(3, en - a + b + Vector3.up * fuera, en + a + b + Vector3.up * fuera, en + a - b + Vector3.up * dentro, en - a - b + Vector3.up * dentro, Vector3.up, tono);
                    obra.Quad(3, en - a + b + Vector3.up * (alto - 0.16f), en + a + b + Vector3.up * (alto - 0.16f), en + a + b + Vector3.up * fuera, en - a + b + Vector3.up * fuera, b, tono);
                    obra.Quad(3, en - a - b, en + a - b, en + a - b + Vector3.up * dentro, en - a - b + Vector3.up * dentro, -b, Shade(tono, 0.6f));
                }
                for (int k = 0; k < cortos; k++) box(3, e * (w / 2f - borde / 2f), ((k + 0.5f) / cortos - 0.5f) * (d - borde * 2f), borde, (d - borde * 2f) / cortos - 0.02f, alto - 0.16f, alto + 0.03f * Propio(k, e), Shade(SillarViejo, 0.86f + 0.15f * Propio(k * 2.3, c.z)));
            }
            box(0, 0f, 0f, w - borde * 2f + 0.02f, d - borde * 2f + 0.02f, -0.2f, 0.27f, AguaVerde);
            // Rebosadero y manchas de algas.
            foreach (float e in new[] { -0.3f, 0.25f })
            {
                Vector3 p = c + u * (e * w) + v * (e * d * 0.4f) + Vector3.up * (g + 0.277f);
                obra.Parche(Mancha, p - u * 0.9f - v * 0.5f, p + u * 0.9f - v * 0.5f, p + u * 0.9f + v * 0.5f, p - u * 0.9f + v * 0.5f, Vector3.up, new Color(0.3f, 0.42f, 0.16f, 0.6f));
            }
        }

        // ---- cementerio --------------------------------------------------------------

        /// <summary>Bloque de nichos: cuatro alturas encaladas con lápidas de mármol, flores y tejadillo.</summary>
        private void Nichos(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g, float suerte)
        {
            const int alturas = 4;
            const float hueco = 0.72f, zocalo = 0.3f;
            float alto = zocalo + alturas * hueco + 0.12f;
            Color cal = new Color(0.98f, 0.95f, 0.88f);
            box(4, 0f, 0f, w, d, -0.9f, alto, cal);
            box(3, 0f, 0.05f, w + 0.02f, d + 0.12f, -0.2f, zocalo - 0.04f, Shade(SillarViejo, 0.8f));
            // Tejadillo a un agua.
            Vector3 a = c - u * (w / 2f + 0.1f) + Vector3.up * (g + alto), b = a + u * (w + 0.2f), va = v * (d / 2f + 0.35f), vb = v * (-d / 2f - 0.1f);
            obra.Quad(7, a + va, b + va, b + vb + Vector3.up * 0.5f, a + vb + Vector3.up * 0.5f, Vector3.up + v * 0.3f, Color.white);
            obra.Quad(8, a + va - Vector3.up * 0.09f, b + va - Vector3.up * 0.09f, b + va, a + va, v, new Color(0.6f, 0.5f, 0.42f));
            obra.Quad(8, a + va - Vector3.up * 0.09f, b + va - Vector3.up * 0.09f, b + v * (d / 2f) - Vector3.up * 0.09f, a + v * (d / 2f) - Vector3.up * 0.09f, Vector3.down, new Color(0.5f, 0.42f, 0.35f));
            foreach (float e in new[] { 0f, 1f })
            {
                Vector3 q = Vector3.Lerp(a, b, e);
                obra.Tri(4, q + v * (d / 2f), q + vb, q + vb + Vector3.up * 0.5f, u * (e - 0.5f), cal);
            }
            int n = Mathf.RoundToInt(w / 0.86f);
            for (int j = 0; j < alturas; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = ((i + 0.5f) / n - 0.5f) * (w - 0.1f), y = zocalo + j * hueco, s = Propio(i * 3.7 + j * 1.9 + suerte * 50.0, c.x + j);
                    Color marmol = s < 0.12f ? new Color(0.2f, 0.18f, 0.17f) : s < 0.3f ? new Color(0.2f, 0.2f, 0.22f) : s < 0.55f ? new Color(0.66f, 0.66f, 0.68f) : new Color(1.02f, 1f, 0.96f);
                    obra.Fino = false;
                    Vector3 en = c + u * x + v * (d / 2f + 0.012f);
                    obra.Box(3, en, u, v, 0.7f, 0.03f, g + y + 0.05f, g + y + hueco - 0.05f, marmol);
                    obra.Fino = true;
                    if (s < 0.12f) continue;
                    Color letra = s < 0.3f ? new Color(0.75f, 0.62f, 0.3f) : new Color(0.28f, 0.27f, 0.26f);
                    Vector3 cara = en + v * 0.018f;
                    obra.Box(0, cara - u * 0.2f, u, v, 0.02f, 0.006f, g + y + 0.36f, g + y + 0.56f, letra);
                    obra.Box(0, cara - u * 0.2f, u, v, 0.1f, 0.006f, g + y + 0.48f, g + y + 0.5f, letra);
                    for (int k = 0; k < 3; k++) obra.Box(0, cara + u * 0.08f, u, v, 0.32f - 0.07f * k, 0.006f, g + y + 0.5f - 0.09f * k, g + y + 0.525f - 0.09f * k, letra);
                    if (s > 0.55f)
                    {
                        Color flor = s > 0.85f ? new Color(0.75f, 0.12f, 0.12f) : s > 0.7f ? new Color(0.92f, 0.75f, 0.2f) : new Color(0.9f, 0.86f, 0.9f);
                        for (int k = 0; k < 4; k++) obra.Box(0, en + u * (0.22f + 0.05f * (k % 2)) + v * 0.05f, u, v, 0.07f, 0.07f, g + y + 0.08f + 0.05f * k, g + y + 0.15f + 0.05f * k, k == 0 ? new Color(0.2f, 0.32f, 0.12f) : flor);
                    }
                    obra.Fino = false;
                }
        }

        /// <summary>Sepultura en tierra: losa o túmulo con bordillo, y cruz de piedra, de hierro o estela.</summary>
        private void Tumba(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g, float suerte)
        {
            Color piedra = Shade(new Color(1f, 0.97f, 0.9f), 0.72f + 0.34f * suerte);
            float cabeza = -d / 2f + 0.12f;
            if (suerte < 0.3f)
            {
                foreach (float e in new[] { -1f, 1f }) box(3, e * (w / 2f - 0.06f), 0f, 0.12f, d, -0.3f, 0.16f, piedra);
                box(3, 0f, d / 2f - 0.06f, w, 0.12f, -0.3f, 0.16f, piedra);
                box(12, 0f, 0f, w - 0.2f, d - 0.1f, -0.2f, 0.12f, new Color(0.85f, 0.75f, 0.62f));
            }
            else
            {
                box(3, 0f, 0f, w, d, -0.4f, 0.2f, Shade(piedra, 0.85f));
                box(3, 0f, 0f, w - 0.14f, d - 0.14f, 0.2f, 0.3f, piedra);
            }
            if (suerte < 0.45f)
            {
                // Cruz de forja.
                box(Forja, 0f, cabeza, 0.045f, 0.045f, 0f, 1.35f, HierroViejo);
                box(Forja, 0f, cabeza, 0.56f, 0.045f, 0.98f, 1.025f, HierroViejo);
                foreach (float e in new[] { -1f, 1f }) obra.Tubo(0, c + u * (e * 0.24f) + v * cabeza + Vector3.up * (g + 0.98f), c + v * cabeza + Vector3.up * (g + 1.24f), 0.012f, 0.012f, 5, HierroViejo, false, Vector3.zero);
            }
            else if (suerte < 0.8f)
            {
                box(3, 0f, cabeza, 0.44f, 0.24f, 0.2f, 0.46f, piedra);
                box(3, 0f, cabeza, 0.16f, 0.13f, 0.46f, 1.4f, piedra);
                box(3, 0f, cabeza, 0.62f, 0.13f, 1f, 1.16f, piedra);
            }
            else
            {
                box(3, 0f, cabeza, w * 0.8f, 0.14f, 0.2f, 0.95f, piedra);
                obra.Tubo(3, c + v * (cabeza - 0.07f) + Vector3.up * (g + 0.95f), c + v * (cabeza + 0.07f) + Vector3.up * (g + 0.95f), w * 0.4f, w * 0.4f, 16, piedra, true, Vector3.zero);
            }
            if (Propio(suerte * 91.0, c.x) > 0.5f)
                for (int k = 0; k < 6; k++)
                {
                    float x = -0.18f + 0.07f * k;
                    box(0, x, cabeza + 0.34f + 0.05f * (k % 2), 0.07f, 0.07f, 0.3f, 0.42f + 0.05f * (k % 3), k % 2 == 0 ? new Color(0.2f, 0.32f, 0.12f) : suerte > 0.6f ? new Color(0.78f, 0.16f, 0.14f) : new Color(0.9f, 0.82f, 0.4f));
                }
        }

        /// <summary>Capillita del cementerio: cuatro muros de mampostería, puerta en arco, tejado a dos aguas y cruz.</summary>
        private void Panteon(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            const float alto = 3f, pico = 1.5f;
            box(1, 0f, 0f, w, d, -0.9f, alto, PiedraVieja);
            foreach (float ex in new[] { -1f, 1f })
                foreach (float ey in new[] { -1f, 1f })
                    for (int k = 0; k < 6; k++) box(Sillar, ex * (w / 2f - (k % 2 == 0 ? 0.24f : 0.16f)), ey * (d / 2f - (k % 2 == 0 ? 0.16f : 0.24f)), k % 2 == 0 ? 0.54f : 0.38f, k % 2 == 0 ? 0.38f : 0.54f, k * 0.5f, k * 0.5f + 0.485f, Shade(SillarViejo, 0.88f + 0.12f * Propio(k, ex + ey)));
            Vector3 cima = Vector3.up * (g + alto + pico), alero = Vector3.up * (g + alto);
            foreach (float e in new[] { -1f, 1f })
            {
                Vector3 lado = u * (e * (w / 2f + 0.3f)), f = v * (d / 2f + 0.25f);
                Vector3 baja = Vector3.up * (g + alto - 0.3f * pico / (w / 2f));
                obra.Quad(7, c + lado - f + baja, c + lado + f + baja, c + f + cima, c - f + cima, Vector3.up + u * e, Color.white);
                obra.Quad(8, c + lado - f + baja - Vector3.up * 0.1f, c + lado + f + baja - Vector3.up * 0.1f, c + lado + f + baja, c + lado - f + baja, u * e, new Color(0.6f, 0.5f, 0.42f));
                obra.Tri(1, c - u * (w / 2f) + v * (e * d / 2f) + alero, c + u * (w / 2f) + v * (e * d / 2f) + alero, c + v * (e * d / 2f) + cima, v * e, PiedraVieja);
            }
            box(8, 0f, d / 2f + 0.02f, 1.1f, 0.06f, 0f, 2f, new Color(0.5f, 0.38f, 0.3f));
            obra.Tubo(8, c + v * (d / 2f) + Vector3.up * (g + 2f), c + v * (d / 2f + 0.05f) + Vector3.up * (g + 2f), 0.55f, 0.55f, 18, new Color(0.45f, 0.34f, 0.27f), true, Vector3.zero);
            for (int k = 0; k < 9; k++)
            {
                float a = Mathf.PI * (k + 0.5f) / 9f;
                Vector3 r = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), t = Vector3.Cross(v, r), o = c + v * (d / 2f + 0.08f) + Vector3.up * (g + 2f);
                obra.Quad(Sillar, o + r * 0.57f - t * 0.092f, o + r * 0.57f + t * 0.092f, o + r * 0.86f + t * 0.14f, o + r * 0.86f - t * 0.14f, v, Shade(SillarViejo, 0.9f + 0.12f * Propio(k, 3.0)));
            }
            box(3, 0f, d / 2f + 0.3f, 1.7f, 0.6f, -0.4f, 0.12f, SillarViejo);
            box(3, 0f, d / 2f, 0.14f, 0.14f, alto + pico - 0.1f, alto + pico + 1f, SillarViejo);
            box(3, 0f, d / 2f, 0.56f, 0.14f, alto + pico + 0.5f, alto + pico + 0.64f, SillarViejo);
        }

        /// <summary>Ciprés: huso de ramas apretadas en espiral, más oscuro por dentro.</summary>
        private void Cipres(Vector3 c, float w, float g, float suerte)
        {
            float alto = 7f + 4f * suerte, r = Mathf.Max(0.55f, w * 0.75f);
            obra.Drum(8, c, 7, 0.16f, 0.12f, g - 0.4f, g + 0.8f, new Color(0.5f, 0.42f, 0.36f), false);
            System.Func<float, float> perfil = t => r * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t * 0.96f + 0.03f), 0.62f)), 0.75f);
            Color verde = new Color(0.1f, 0.15f, 0.075f);
            for (int k = 0; k < 9; k++) obra.Drum(0, c, 10, perfil(k / 9f) * 0.86f, perfil((k + 1) / 9f) * 0.86f, g + 0.4f + alto * k / 9f, g + 0.4f + alto * (k + 1) / 9f, Shade(verde, 0.7f), k == 8);
            // Manojos hacia arriba: rompen la silueta y dan luces y sombras.
            const int ramas = 190;
            for (int k = 0; k < ramas; k++)
            {
                float t = (k + 0.5f) / ramas, a = k * 2.39996f, s = Propio(k * 1.3, suerte * 77.0), rr = perfil(t);
                Vector3 fuera = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), lado = new Vector3(-fuera.z, 0f, fuera.x);
                Vector3 pie = c + fuera * (rr * 0.7f) + Vector3.up * (g + 0.35f + alto * t), punta = pie + fuera * (rr * (0.32f + 0.3f * s)) + Vector3.up * (0.62f + 0.4f * s);
                float ancho = 0.13f + 0.1f * s;
                Color tono = Shade(verde, 0.95f + 0.75f * s);
                Vector3 lomo = pie + fuera * (0.16f + 0.1f * s) + Vector3.up * 0.2f;
                obra.Tri(0, pie - lado * ancho, lomo, punta, fuera - lado * 0.6f, tono);
                obra.Tri(0, lomo, pie + lado * ancho, punta, fuera + lado * 0.6f, Shade(tono, 0.86f));
            }
        }

        // ---- polideportivo -------------------------------------------------------------

        /// <summary>Piscina llena: andén de losas, coronación, agua clara con las calles del fondo y escalerillas.</summary>
        private void Piscina(System.Action<int, float, float, float, float, float, float, Color> box, Vector3 c, Vector3 u, Vector3 v, float w, float d, float g)
        {
            Color losa = new Color(1.02f, 0.97f, 0.88f), azulejo = new Color(0.16f, 0.46f, 0.56f);
            foreach (float e in new[] { -1f, 1f })
            {
                box(Losa, 0f, e * (d / 2f + 0.7f), w + 2.8f, 1.4f, -0.9f, 0.05f, losa);
                box(Losa, e * (w / 2f + 0.7f), 0f, 1.4f, d, -0.9f, 0.05f, losa);
                box(0, 0f, e * (d / 2f - 0.12f), w, 0.24f, -0.6f, 0.11f, Blanco);
                box(0, e * (w / 2f - 0.12f), 0f, 0.24f, d, -0.6f, 0.11f, Blanco);
            }
            // El agua, más oscura hacia lo hondo y con luces movidas.
            int nx = Mathf.Max(3, Mathf.RoundToInt(w)), ny = Mathf.Max(3, Mathf.RoundToInt(d));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float iw = w - 0.4f, id = d - 0.4f;
                    Vector3 p = c + u * ((i / (float)nx - 0.5f) * iw) + v * ((j / (float)ny - 0.5f) * id) + Vector3.up * (g + 0.03f);
                    bool calle = d > 7f && Mathf.Abs((j + 0.5f) / ny * 4f % 1f - 0.5f) < 0.13f && i > 0 && i < nx - 1;
                    Color agua = Color.Lerp(azulejo, new Color(0.06f, 0.26f, 0.38f), w > 8f ? i / (float)nx : 0f) * (0.9f + 0.28f * Mathf.PerlinNoise(i * 0.63f + 5f, j * 0.71f));
                    obra.Quad(0, p, p + u * (iw / nx), p + u * (iw / nx) + v * (id / ny), p + v * (id / ny), Vector3.up, calle ? Shade(agua, 0.62f) : agua);
                }
            foreach (float e in new[] { -1f, 1f })
                foreach (float s in new[] { -0.25f, 0.25f })
                {
                    Vector3 pie = c + u * (e * (w / 2f - (w > 8f ? 1.6f : 0.8f)) + s) + v * (e * (d / 2f + 0.35f)) + Vector3.up * g;
                    Color tubo = new Color(0.86f, 0.88f, 0.9f);
                    obra.Tubo(0, pie, pie + Vector3.up * 0.85f, 0.022f, 0.022f, 7, tubo, true, Vector3.zero);
                    obra.Tubo(0, pie + Vector3.up * 0.85f, pie + Vector3.up * 0.7f - v * (e * 0.55f), 0.022f, 0.022f, 7, tubo, true, Vector3.zero);
                    obra.Tubo(0, pie + Vector3.up * 0.7f - v * (e * 0.55f), pie - v * (e * 0.6f), 0.022f, 0.022f, 7, tubo, true, Vector3.zero);
                }
        }

        /// <summary>Pista polideportiva pintada, pegada al suelo: fondo verde, área roja y líneas.</summary>
        private void Pista(World world, Vector3 c, Vector3 u, Vector3 v, float w, float d)
        {
            System.Func<float, float, float, Vector3> en = (x, y, sube) =>
            {
                Vector3 p = c + u * x + v * y;
                p.y = Cota(world, p.x, world.Height - p.z) + sube;
                return p;
            };
            Color verde = new Color(0.17f, 0.31f, 0.22f), rojo = new Color(0.47f, 0.17f, 0.12f);
            System.Action<float, float, float, float, float, Color> mancha = (x0, y0, x1, y1, sube, tono) =>
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 2f)), ny = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / 2f));
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                    {
                        float a = Mathf.Lerp(x0, x1, i / (float)nx), b = Mathf.Lerp(x0, x1, (i + 1f) / nx), p = Mathf.Lerp(y0, y1, j / (float)ny), q = Mathf.Lerp(y0, y1, (j + 1f) / ny);
                        obra.Quad(0, en(a, p, sube), en(b, p, sube), en(b, q, sube), en(a, q, sube), Vector3.up, tono * (nx * ny > 4 ? 0.92f + 0.16f * Mathf.PerlinNoise(a * 0.21f + 9f, p * 0.23f) : 1f));
                    }
            };
            float hw = w / 2f, hd = d / 2f, lw = hw - 1f, ld = hd - 1f;
            mancha(-hw, -hd, hw, hd, 0.06f, verde);
            foreach (float e in new[] { -1f, 1f }) mancha(e > 0f ? lw - 6f : -lw, -7.5f, e > 0f ? lw : -lw + 6f, 7.5f, 0.075f, rojo);
            Color cal = new Color(1f, 1f, 0.97f);
            foreach (float e in new[] { -1f, 1f })
            {
                mancha(-lw, e * ld - 0.04f, lw, e * ld + 0.04f, 0.09f, cal);
                mancha(e * lw - 0.04f, -ld, e * lw + 0.04f, ld, 0.09f, cal);
                mancha(e * (lw - 6f) - 0.04f, -7.5f, e * (lw - 6f) + 0.04f, 7.5f, 0.09f, cal);
                foreach (float s in new[] { -1f, 1f }) mancha(e > 0f ? lw - 6f : -lw, s * 7.5f - 0.04f, e > 0f ? lw : -lw + 6f, s * 7.5f + 0.04f, 0.09f, cal);
            }
            mancha(-0.04f, -ld, 0.04f, ld, 0.09f, cal);
            for (int k = 0; k < 40; k++)
            {
                float a = k * Mathf.PI / 20f, b = (k + 1) * Mathf.PI / 20f;
                obra.Quad(0, en(Mathf.Cos(a) * 2.96f, Mathf.Sin(a) * 2.96f, 0.09f), en(Mathf.Cos(b) * 2.96f, Mathf.Sin(b) * 2.96f, 0.09f), en(Mathf.Cos(b) * 3.04f, Mathf.Sin(b) * 3.04f, 0.09f), en(Mathf.Cos(a) * 3.04f, Mathf.Sin(a) * 3.04f, 0.09f), Vector3.up, cal);
            }
        }
    }
}
