using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Tapias y trastos que se rompen. Van en mallas propias por cuadros de 84 m para rehacer solo el que cambia; una casa
    /// tocada enseña el tejado abierto y las brechas de la fachada antes de venirse abajo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float SueltoLado = 84f;

        private sealed class Suelto
        {
            public readonly List<int> Tapias = new List<int>(), Muebles = new List<int>();
            public readonly List<Pieza> Piezas = new List<Pieza>();
        }

        private readonly Dictionary<long, Suelto> sueltos = new Dictionary<long, Suelto>();
        private readonly List<Suelto> porRehacer = new List<Suelto>();
        private float rehaceEn;

        private Suelto SueltoDe(double x, double y)
        {
            long key = (long)Mathf.FloorToInt((float)x / SueltoLado) * 100000L + Mathf.FloorToInt((float)y / SueltoLado);
            Suelto s;
            if (!sueltos.TryGetValue(key, out s)) sueltos[key] = s = new Suelto();
            return s;
        }

        private Suelto SueltoDeTapia(Tapia t) { int k = t.Points.Length / 4 * 2; return SueltoDe(t.Points[k], t.Points[k + 1]); }

        private void PreparaSueltos(World world)
        {
            sueltos.Clear();
            porRehacer.Clear();
            for (int i = 0; i < world.Tapias.Length; i++) SueltoDeTapia(world.Tapias[i]).Tapias.Add(i);
            for (int i = 0; i < world.Muebles.Length; i++) if (world.Muebles[i].Breaks) SueltoDe(world.Muebles[i].X, world.Muebles[i].Y).Muebles.Add(i);
            foreach (Suelto s in sueltos.Values) LevantaSuelto(world, s);
        }

        private void LevantaSuelto(World world, Suelto s)
        {
            Obra general = obra;
            obra = ObraDeZona(world, arenTono > 0f);
            foreach (int i in s.Tapias) TapiaConRoturas(world, i);
            foreach (int i in s.Muebles)
            {
                Mueble m = world.Muebles[i];
                if (world.MuebleBroken(i)) { Astillas(world, m); continue; }
                obra.Fino = world.Covered(m.X, m.Y) || m.Kind == "espantajo";
                PuebloMueble(world, m);
                obra.Fino = false;
            }
            Levanta(true, s.Piezas);
            obra = general;
        }

        /// <summary>Lo entero se dibuja como siempre, por tramos; lo roto, con el muro a medias o por los suelos.</summary>
        private void TapiaConRoturas(World world, int i)
        {
            Tapia t = world.Tapias[i];
            double[] damage = world.TapiaDamage[i];
            bool whole = true;
            for (int k = 0; k < damage.Length; k++) whole &= world.TapiaState(i, k) == 0;
            if (whole) { PuebloTapia(world, t); return; }
            List<double> run = new List<double>();
            System.Action flush = () =>
            {
                if (run.Count >= 4) PuebloTapia(world, new Tapia(t.Height, run.ToArray(), t.Kind, t.Width));
                run.Clear();
            };
            for (int p = 0, piece = 0; p + 3 < t.Points.Length; p += 2)
            {
                int n = t.Pieces(p);
                double dx = (t.Points[p + 2] - t.Points[p]) / n, dy = (t.Points[p + 3] - t.Points[p + 1]) / n;
                for (int k = 0; k < n; k++, piece++)
                {
                    double x0 = t.Points[p] + dx * k, y0 = t.Points[p + 1] + dy * k, x1 = x0 + dx, y1 = y0 + dy;
                    int state = world.TapiaState(i, piece);
                    if (state > 0)
                    {
                        flush();
                        TapiaRota(world, t, new Vector2((float)x0, (float)y0), new Vector2((float)x1, (float)y1), state);
                        continue;
                    }
                    if (run.Count == 0) { run.Add(x0); run.Add(y0); }
                    run.Add(x1);
                    run.Add(y1);
                }
            }
            flush();
        }

        private void TapiaRota(World world, Tapia t, Vector2 a, Vector2 b, int state)
        {
            System.Random dice = new System.Random((int)(a.x * 91f) * 31 + (int)(a.y * 87f));
            float largo = (b - a).magnitude, grueso = (float)t.Width;
            Vector2 dir = (b - a) / Mathf.Max(0.01f, largo);
            Vector3 u = new Vector3(dir.x, 0f, -dir.y), v = new Vector3(-dir.y, 0f, -dir.x);
            Color tono = Shade(arenTono > 0f ? new Color(1.08f, 0.95f, 0.8f) : Color.white, 0.88f);
            int trozos = Mathf.Max(2, Mathf.RoundToInt(largo / 0.45f));
            for (int k = 0; k < trozos; k++)
            {
                float s = (k + 0.5f) / trozos, orilla = Mathf.Abs(s - 0.5f) * 2f;
                // La brecha es una V: queda más muro junto a lo que sigue en pie.
                float alto = state == 1 ? Mathf.Lerp(0.55f, (float)t.Height * 0.7f, orilla * orilla) * Next(dice, 0.75f, 1.15f) : Mathf.Lerp(0.08f, 0.6f, orilla * orilla * orilla) * Next(dice, 0.5f, 1.3f);
                Vector2 m = Vector2.Lerp(a, b, s);
                float g = Cota(world, m.x, m.y);
                obra.Box(1, obra.P(m.x, m.y, 0f), u, v, largo / trozos + 0.02f, grueso * Next(dice, 0.75f, 1f), g - 0.6f, g + alto, Shade(tono, Next(dice, 0.8f, 1.02f)));
            }
            Cascotes(world, dice, (a + b) / 2f, largo * 0.5f + 0.4f, 0.4f + (float)t.Height * 0.9f, Mathf.RoundToInt(largo * (float)t.Height * (state == 1 ? 3f : 5.5f)), dir, tono);
        }

        /// <summary>Piedras caídas, cada vez menos según se alejan del pie del muro.</summary>
        private void Cascotes(World world, System.Random dice, Vector2 centro, float largo, float ancho, int cuantas, Vector2 dir, Color tono)
        {
            for (int k = 0; k < Mathf.Min(70, cuantas); k++)
            {
                float lejos = Next(dice, -1f, 1f);
                Vector2 m = centro + dir * Next(dice, -largo, largo) + new Vector2(-dir.y, dir.x) * (lejos * Mathf.Abs(lejos) * ancho);
                float g = Cota(world, m.x, m.y), s = Next(dice, 0.09f, 0.34f), giro = Next(dice, 0f, 3.1f);
                Vector3 u = new Vector3(Mathf.Cos(giro), Next(dice, -0.4f, 0.4f), Mathf.Sin(giro)), w = new Vector3(-Mathf.Sin(giro), Next(dice, -0.2f, 0.2f), Mathf.Cos(giro));
                obra.Box(k % 3 == 0 ? 3 : 1, obra.P(m.x, m.y, 0f), u, w, s * 1.4f, s, g - 0.1f, g + s * 0.65f, Shade(tono, Next(dice, 0.7f, 1.05f)));
            }
        }

        private void Astillas(World world, Mueble m)
        {
            System.Random dice = new System.Random((int)(m.X * 77.0) * 31 + (int)(m.Y * 53.0));
            bool paja = m.Kind == "almiar" || m.Kind == "gavilla" || m.Kind == "espantajo", hierro = m.Kind == "verja" || m.Kind == "surtidor" || m.Kind == "hangar", saco = m.Kind == "sacos" || m.Kind == "tienda";
            Color tono = paja ? new Color(0.72f, 0.58f, 0.3f) : hierro ? new Color(0.3f, 0.3f, 0.31f) : saco ? new Color(0.6f, 0.52f, 0.38f) : new Color(0.62f, 0.5f, 0.4f);
            float radio = Mathf.Max(0.6f, (float)System.Math.Max(m.Width, m.Depth) * 0.6f);
            int cuantas = Mathf.Clamp(Mathf.RoundToInt(radio * 11f), 7, 60);
            for (int k = 0; k < cuantas; k++)
            {
                float a = Next(dice, 0f, 6.28f), r = Mathf.Sqrt((float)dice.NextDouble()) * radio * 1.25f, x = (float)m.X + Mathf.Cos(a) * r, y = (float)m.Y + Mathf.Sin(a) * r, g = Cota(world, x, y), giro = Next(dice, 0f, 3.1f);
                Vector3 u = new Vector3(Mathf.Cos(giro), Next(dice, -0.3f, 0.3f), Mathf.Sin(giro)), w = new Vector3(-Mathf.Sin(giro), 0f, Mathf.Cos(giro));
                float largo = saco ? Next(dice, 0.25f, 0.5f) : Next(dice, 0.25f, m.Kind == "hangar" ? 2.6f : 1.1f), fino = saco ? 0.24f : paja ? 0.2f : 0.08f;
                obra.Box(paja || hierro || saco ? 0 : 8, obra.P(x, y, 0f), u, w, largo, fino, g - 0.02f, g + (saco ? 0.12f : 0.07f), Shade(tono, Next(dice, 0.55f, 1f)));
            }
        }

        /// <summary>Un suceso del núcleo: polvo y cascotes ya, y el cuadro pendiente de rehacerse.</summary>
        private void SeRompe(GameEvent e)
        {
            World world = session.Sim.World;
            bool muro = e.A >= 0;
            if (muro ? e.A >= world.Tapias.Length : -1 - e.A >= world.Muebles.Length) return;
            Suelto s = muro ? SueltoDeTapia(world.Tapias[e.A]) : SueltoDe(world.Muebles[-1 - e.A].X, world.Muebles[-1 - e.A].Y);
            if (!porRehacer.Contains(s)) { porRehacer.Add(s); rehaceEn = Mathf.Max(rehaceEn, 0.05f); }
            Vector3 en = muro ? session.ToWorld(e.X, e.Y) : session.ToWorld(world.Muebles[-1 - e.A].X, world.Muebles[-1 - e.A].Y);
            if (particles != null)
                for (int i = 0; i < 7; i++) particles.Nube(en + new Vector3(Rand(-1.4f, 1.4f), Rand(0.2f, 1.3f), Rand(-1.4f, 1.4f)), new Vector3(Rand(-1.5f, 1.5f), Rand(0.3f, 1.6f), Rand(-1.5f, 1.5f)), Rand(1.4f, 3.2f), 0.7f, Rand(1.8f, 3.2f), new Color(0.7f, 0.64f, 0.54f), 0.5f);
            Vuelan(en, muro ? 9 : 6, muro ? new Color(0.68f, 0.6f, 0.48f) : new Color(0.42f, 0.32f, 0.22f), 1f);
        }

        /// <summary>Trozos que saltan y caen.</summary>
        private void Vuelan(Vector3 en, int cuantos, Color tono, float fuerza)
        {
            for (int i = 0; i < cuantos && effects.Count < 300; i++)
            {
                float size = Rand(0.1f, 0.32f), a = Rand(0f, 6.28f);
                Transform t = Part(Shapes.Cube, root.transform, en + new Vector3(Rand(-0.8f, 0.8f), Rand(0.2f, 1.2f), Rand(-0.8f, 0.8f)), new Vector3(size, size * 0.7f, size * 1.4f), Paint(tono));
                effects.Add(new Effect
                {
                    Item = t.gameObject, Born = Time.time, Until = Time.time + 5f, Fall = 12f, Floor = en.y,
                    Drift = new Vector3(Mathf.Cos(a) * Rand(1f, 6f), Rand(2f, 7f), Mathf.Sin(a) * Rand(1f, 6f)) * fuerza,
                    Spin = new Vector3(Rand(-300f, 300f), Rand(-300f, 300f), Rand(-300f, 300f))
                });
            }
        }

        /// <summary>Un cuadro por vez, con el taller parado: comparten la misma obra.</summary>
        private void RehazSueltos()
        {
            rehaceEn -= Time.unscaledDeltaTime;
            if (porRehacer.Count == 0 || rehaceEn > 0f || taller != null || enTaller != null) return;
            Suelto s = porRehacer[0];
            porRehacer.RemoveAt(0);
            rehaceEn = 0.12f;
            foreach (Pieza p in s.Piezas)
            {
                piezas.Remove(p);
                Destroy(p.Dibujo.GetComponent<MeshFilter>().sharedMesh);
                Destroy(p.Dibujo.gameObject);
            }
            s.Piezas.Clear();
            LevantaSuelto(session.Sim.World, s);
        }

        // ---- casa tocada ------------------------------------------------------------

        private void CasaTocada(GameEvent e)
        {
            World world = session.Sim.World;
            if (e.A < 0 || e.A >= world.Plantas.Length) return;
            porCaer.Add(e.A);
            Planta p = world.Plantas[e.A];
            Vector3 en = session.ToWorld(e.X, e.Y);
            Vuelan(en + Vector3.up * Mathf.Min(4f, (float)p.Eaves * 0.5f), 18, new Color(0.7f, 0.63f, 0.52f), 1.1f);
            Vuelan(en + Vector3.up * (float)p.Eaves * 0.8f, 8, new Color(0.62f, 0.34f, 0.24f), 1f);
            if (particles != null) particles.Derrumbe(Vector3.Lerp(en, session.ToWorld((p.X0 + p.X1) / 2.0, (p.Y0 + p.Y1) / 2.0), 0.5f), 2.5f, 2.5f, (float)p.Eaves);
        }

        /// <summary>Boquete en el tejado con las vigas al aire, brechas en las fachadas y cascotes al pie.</summary>
        private void Averias(World world, Planta p, Vector2[] ring, System.Func<Vector2, float> top)
        {
            System.Random dice = new System.Random((int)(p.X0 * 53.0) * 31 + (int)(p.Y0 * 71.0));
            bool antes = obra.Sencilla;
            obra.Sencilla = false;
            Vector2 centro = Vector2.zero;
            foreach (Vector2 q in ring) centro += q / ring.Length;
            float menor = Mathf.Min((float)(p.X1 - p.X0), (float)(p.Y1 - p.Y0)), radio = Mathf.Clamp(menor * 0.3f, 0.9f, 2.7f);
            Color negro = new Color(0.035f, 0.03f, 0.028f), piedra = new Color(1f, 0.92f, 0.8f), viga = new Color(0.36f, 0.27f, 0.2f);
            if (p.Contains(centro.x, centro.y))
            {
                const int lados = 15;
                Vector2[] borde = new Vector2[lados];
                for (int k = 0; k < lados; k++)
                {
                    float a = k * Mathf.PI * 2f / lados, r = radio * Next(dice, 0.62f, 1.15f);
                    borde[k] = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!p.Contains(borde[k].x, borde[k].y)) borde[k] = Vector2.Lerp(centro, borde[k], 0.45f);
                }
                System.Func<Vector2, float, Vector3> en = (q, sube) => obra.P(q.x, q.y, top(q) + sube);
                for (int k = 0; k < lados; k++)
                {
                    Vector2 a = borde[k], b = borde[(k + 1) % lados], ma = Vector2.Lerp(centro, a, 0.5f), mb = Vector2.Lerp(centro, b, 0.5f);
                    obra.Tri(0, en(centro, 0.1f), en(ma, 0.1f), en(mb, 0.1f), Vector3.up, negro);
                    obra.Quad(0, en(ma, 0.1f), en(a, 0.1f), en(b, 0.1f), en(mb, 0.1f), Vector3.up, negro);
                    // Tejas levantadas alrededor.
                    Vector3 u = (en(b, 0f) - en(a, 0f)).normalized, w = Vector3.Cross(Vector3.up, u);
                    Vector2 m = (a + b) / 2f;
                    for (int j = 0; j < 2; j++)
                    {
                        Vector2 q = Vector2.Lerp(a, b, 0.25f + 0.5f * j) + (m - centro).normalized * Next(dice, -0.12f, 0.35f);
                        if (!p.Contains(q.x, q.y)) continue;
                        float h = top(q);
                        obra.Box(3, obra.P(q.x, q.y, 0f), new Vector3(u.x, Next(dice, -0.5f, 0.5f), u.z), w, 0.42f, 0.24f, h + 0.06f, h + 0.13f, new Color(0.95f, 0.56f, 0.42f) * Next(dice, 0.6f, 1f));
                    }
                }
                float giro = Next(dice, 0f, 3.1f);
                Vector2 eje = new Vector2(Mathf.Cos(giro), Mathf.Sin(giro)), otro = new Vector2(-eje.y, eje.x);
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 a = centro + otro * (k * radio * 0.5f) - eje * radio * 0.92f, b = a + eje * radio * Next(dice, 0.7f, 1.85f);
                    if (!p.Contains(a.x, a.y) || !p.Contains(b.x, b.y)) continue;
                    obra.Tubo(8, en(a, 0.14f), en(b, 0.14f) - Vector3.up * Next(dice, 0f, 0.05f), 0.09f, 0.08f, 6, viga, true, Vector3.zero);
                }
            }
            for (int i = 0; i < p.Sides; i++)
            {
                double[] s = p.Side(i);
                float largo = (float)s[4];
                if (largo < 3f || dice.Next(3) == 0) continue;
                Vector2 dir = new Vector2((float)s[2], (float)s[3]), m = new Vector2((float)s[0], (float)s[1]) + dir * (largo * Next(dice, 0.25f, 0.75f)), fuera = new Vector2(-dir.y, dir.x);
                if (p.Contains(m.x + fuera.x * 0.2f, m.y + fuera.y * 0.2f)) fuera = -fuera;
                Vector2 pie = m + fuera * 0.6f;
                // Pared medianera: no se ve.
                if (world.InsideHouse(pie.x, pie.y)) continue;
                float g = Cota(world, m.x, m.y), h = Mathf.Lerp(g + 1.2f, (float)p.Eaves > 100f ? g + 4f : g + Mathf.Max(2.4f, top(m) - g - 1f), (float)dice.NextDouble()), r = Next(dice, 0.55f, 1.05f);
                Vector3 u = new Vector3(dir.x, 0f, -dir.y), v = new Vector3(fuera.x, 0f, -fuera.y), c = obra.P(m.x, m.y, h) + v * 0.035f;
                const int n = 13;
                float[] rr = new float[n];
                for (int k = 0; k < n; k++) rr[k] = r * Next(dice, 0.7f, 1.12f);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n, b = (k + 1) * Mathf.PI * 2f / n;
                    Vector3 da = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), db = u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    float ra = rr[k], rb = rr[(k + 1) % n];
                    obra.Tri(0, c + v * 0.02f, c + da * ra * 0.62f + v * 0.02f, c + db * rb * 0.62f + v * 0.02f, v, negro);
                    obra.Quad(1, c + da * ra * 0.6f + v * 0.025f, c + da * ra * 1.25f, c + db * rb * 1.25f, c + db * rb * 0.6f + v * 0.025f, v, Shade(piedra, Next(dice, 0.7f, 0.95f)));
                }
                Cascotes(world, dice, pie, 1.3f, 1f, 16, dir, Shade(piedra, 0.85f));
            }
            obra.Sencilla = antes;
        }
    }
}
