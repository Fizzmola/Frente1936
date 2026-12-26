using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Lo propio de los mapas v2: luz y cielo según el clima, lluvia, casas que arden, puntos de reunión y agujeros de bala.
    /// Todo sale del estado del núcleo, así que una partida cargada se ve igual. Solo es imagen.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Sol, cielo y bruma de cada clima, en el orden de Weather.</summary>
        private struct Ambiente
        {
            public float Alto, Rumbo, Fuerza, Sombra, Nubes, Nublado, Tope, Fin;
            public Color Sol, Cielo, Lado, Suelo, Bruma, Cenit, Tono;
        }

        private static readonly Ambiente[] Climas =
        {
            new Ambiente { Alto = 27f, Rumbo = -42f, Fuerza = 1.55f, Sombra = 0.95f, Nubes = 0.46f, Nublado = 0.55f, Tope = 1.9f, Fin = 0f,
                Sol = new Color(1f, 0.885f, 0.73f), Cielo = new Color(0.49f, 0.57f, 0.72f), Lado = new Color(0.55f, 0.55f, 0.57f), Suelo = new Color(0.36f, 0.32f, 0.27f),
                Bruma = new Color(0.65f, 0.715f, 0.785f), Cenit = new Color(0.27f, 0.45f, 0.72f), Tono = Color.white },
            new Ambiente { Alto = 50f, Rumbo = -42f, Fuerza = 0.42f, Sombra = 0.35f, Nubes = 1.25f, Nublado = 0f, Tope = 1.5f, Fin = 900f,
                Sol = new Color(0.82f, 0.88f, 0.95f), Cielo = new Color(0.50f, 0.54f, 0.60f), Lado = new Color(0.47f, 0.49f, 0.52f), Suelo = new Color(0.30f, 0.29f, 0.28f),
                Bruma = new Color(0.52f, 0.555f, 0.59f), Cenit = new Color(0.40f, 0.45f, 0.52f), Tono = new Color(0.60f, 0.63f, 0.68f) },
            new Ambiente { Alto = 40f, Rumbo = -42f, Fuerza = 0.40f, Sombra = 0.30f, Nubes = 1.25f, Nublado = 0f, Tope = 1.3f, Fin = 210f,
                Sol = new Color(1f, 0.95f, 0.88f), Cielo = new Color(0.60f, 0.62f, 0.65f), Lado = new Color(0.57f, 0.58f, 0.60f), Suelo = new Color(0.38f, 0.37f, 0.35f),
                Bruma = new Color(0.68f, 0.70f, 0.72f), Cenit = new Color(0.62f, 0.66f, 0.70f), Tono = new Color(0.86f, 0.88f, 0.90f) },
            new Ambiente { Alto = 13f, Rumbo = -42f, Fuerza = 1.42f, Sombra = 0.90f, Nubes = 0.52f, Nublado = 0.35f, Tope = 1.7f, Fin = 0f,
                Sol = new Color(1f, 0.77f, 0.55f), Cielo = new Color(0.45f, 0.49f, 0.64f), Lado = new Color(0.53f, 0.485f, 0.49f), Suelo = new Color(0.32f, 0.27f, 0.24f),
                Bruma = new Color(0.69f, 0.63f, 0.60f), Cenit = new Color(0.25f, 0.36f, 0.60f), Tono = new Color(1f, 0.92f, 0.87f) },
            new Ambiente { Alto = 36f, Rumbo = -60f, Fuerza = 0.72f, Sombra = 0.80f, Nubes = 0.42f, Nublado = 0.4f, Tope = 1.9f, Fin = 900f,
                Sol = new Color(0.56f, 0.68f, 1f), Cielo = new Color(0.27f, 0.32f, 0.44f), Lado = new Color(0.235f, 0.265f, 0.345f), Suelo = new Color(0.16f, 0.16f, 0.185f),
                Bruma = new Color(0.12f, 0.155f, 0.225f), Cenit = new Color(0.06f, 0.09f, 0.18f), Tono = new Color(0.17f, 0.21f, 0.31f) }
        };

        private bool moderno;
        private int clima;
        private float brumaFin;

        /// <summary>Al levantar el mapa, después del tono de Arén. En los de siempre deja el cielo y la cámara como estaban.</summary>
        private void PonClima()
        {
            moderno = session.Sim.Modern;
            clima = moderno ? session.Sim.Climate : Weather.Clear;
            brumaFin = 0f;
            Shader.SetGlobalFloat("_ExposicionTope", 1.9f);
            Shader.SetGlobalFloat("_Lluvioso", 0f);
            Shader.SetGlobalFloat("_LluviaVista", 0f);
            Shader.SetGlobalFloat("_Guerra", moderno ? 1f : 0f);
            Acabado.V2 = 0f;
            Tocados.Activos = moderno;
            if (skybox != null)
            {
                skybox.SetColor("_Alto", new Color(0.31f, 0.49f, 0.74f));
                skybox.SetFloat("_Nubes", 0.48f);
                skybox.SetColor("_Tono", Color.white);
                skybox.SetFloat("_Estrellas", 0f);
                skybox.SetFloat("_Cubierto", 0f);
            }
            PonCielo();
            if (!moderno) return;
            Ambiente a = Climas[clima];
            sun.transform.rotation = Quaternion.Euler(a.Alto, a.Rumbo, 0f);
            sun.color = a.Sol;
            sun.intensity = a.Fuerza;
            sun.shadowStrength = a.Sombra;
            RenderSettings.ambientSkyColor = a.Cielo;
            RenderSettings.ambientEquatorColor = a.Lado;
            RenderSettings.ambientGroundColor = a.Suelo;
            RenderSettings.fogColor = a.Bruma;
            brumaFin = a.Fin;
            Shader.SetGlobalVector("_Nublado", new Vector4(a.Nublado, a.Nubes, clima == Weather.Rain ? 5f : 2f, 0f));
            Shader.SetGlobalFloat("_ExposicionTope", a.Tope);
            Shader.SetGlobalFloat("_Lluvioso", clima == Weather.Rain ? 1f : 0f);
            // La niebla y la lluvia aplanan; el contraste extra es para cuando hay sol.
            Acabado.V2 = clima == Weather.Fog ? 0.35f : clima == Weather.Rain ? 0.6f : 1f;
            if (skybox == null) return;
            skybox.SetColor("_Alto", a.Cenit);
            skybox.SetFloat("_Nubes", a.Nubes);
            skybox.SetColor("_Tono", a.Tono);
            skybox.SetFloat("_Cubierto", clima == Weather.Rain || clima == Weather.Fog ? 1f : 0f);
            skybox.SetFloat("_Estrellas", clima == Weather.Night ? 1f : 0f);
        }

        /// <summary>
        /// Los v2 llevan cielos fotografiados. Con sol, las nubes de la foto se abren sobre el azul; con lluvia o niebla la foto es el
        /// techo entero; de noche, la luna de la foto se gira hasta el sitio de donde viene la luz.
        /// </summary>
        private void PonCielo()
        {
            if (skybox == null) return;
            skybox.SetFloat("_FotoModo", 0f);
            if (!moderno) return;
            bool cerrado = clima == Weather.Rain || clima == Weather.Fog, noche = clima == Weather.Night, tarde = clima == Weather.Dusk;
            Texture2D nubes = Resources.Load<Texture2D>("Cielo/" + (noche ? "noche" : cerrado ? "cubierto" : "despejado"));
            if (nubes == null) return;
            skybox.SetTexture("_Foto", nubes);
            Shader.SetGlobalTexture("_VidrioCielo", nubes);
            Texture2D fondo = tarde ? Resources.Load<Texture2D>("Cielo/atardecer") : null;
            skybox.SetTexture("_Fondo", fondo);
            Vector3 sol = -(Quaternion.Euler(Climas[clima].Alto, Climas[clima].Rumbo, 0f) * Vector3.forward);
            float rumbo = Mathf.Atan2(sol.x, sol.z) / (2f * Mathf.PI);
            // Dónde está la luz de cada foto y qué parte de abajo se salta para que no asomen sus montes: lo dice PolyHavenImportador.
            skybox.SetVector("_FotoSitio", noche ? new Vector4(0.601f - rumbo, 0f, (Climas[clima].Alto - 30.2f) * Mathf.Deg2Rad, 0f) : cerrado ? new Vector4(0.467f - rumbo, 0.02f, 0f, 0f) : new Vector4(0.605f - rumbo, 0.11f, 0f, 0f));
            skybox.SetVector("_FondoSitio", new Vector4(0.602f - rumbo, 0.13f, fondo != null ? 1f : 0f, 0f));
            skybox.SetFloat("_FotoModo", noche ? 3f : cerrado ? 2f : 1f);
        }

        // ---- por fotograma ---------------------------------------------------

        private void AnimaModerno(Vector3 eye, float dt)
        {
            if (!moderno) return;
            CasasArdiendo(eye, dt);
            Rescoldos(eye, dt);
            if (clima == Weather.Rain)
            {
                bool techo = BajoTecho(eye);
                particles.Lluvia(eye, dt, techo);
                // Mirando muy arriba o muy abajo las rayas dejan de ser verticales: se apagan.
                Shader.SetGlobalFloat("_LluviaVista", techo ? 0f : Mathf.Clamp01(1.25f - 1.4f * Mathf.Abs(Camera.main.transform.forward.y)));
            }
            MuestraPuntos();
        }

        /// <summary>Solo para medir lo que cuestan.</summary>
        public static bool SinRescoldos;
        private Particulas humeando;

        /// <summary>Humo que sigue saliendo de casas caídas antes de empezar: columnas que se ven desde todo el valle.</summary>
        private void Rescoldos(Vector3 eye, float dt)
        {
            World world = session.Sim.World;
            int columna = 0;
            bool formada = humeando != particles;
            humeando = particles;
            foreach (double[] k in session.Scenario.War)
            {
                if (k[0] != 0.0 || columna++ % 6 != 0 || SinRescoldos) continue;
                Vector3 en = session.ToWorld(k[1], k[2]) + Vector3.up;
                float lejos = Vector3.Distance(en, eye);
                if (lejos > 1600f) continue;
                particles.Columna(en, 3f, formada, dt);
                if (lejos < 80f) particles.Hoguera(en - Vector3.up * 0.4f, 0.8f, 0.45f, 0.35f, dt);
            }
        }

        private bool BajoTecho(Vector3 at)
        {
            World world = session.Sim.World;
            double x = at.x, y = world.Height - at.z;
            return x > 0.0 && y > 0.0 && x < world.Width && y < world.Height && world.InsideHouse(x, y) && at.y < world.Ground(x, y) + 7.0;
        }

        /// <summary>Llamas por el tejado y los huecos, columna de humo que se ve desde todo el mapa y luz de las más cercanas.</summary>
        private void CasasArdiendo(Vector3 eye, float dt)
        {
            Simulation sim = session.Sim;
            int luces = 0;
            foreach (HouseFire f in sim.HouseFires)
            {
                Planta p = sim.World.Plantas[f.House];
                Vector3 centro = session.ToWorld((p.X0 + p.X1) / 2.0, (p.Y0 + p.Y1) / 2.0);
                float lejos = Vector3.Distance(centro, eye);
                if (lejos > 900f) continue;
                float edad = (sim.Tick - f.Since) / (float)HouseFire.BurnTicks, fuerza = Mathf.Clamp01(edad * 5f) * Mathf.Clamp01((f.Until - sim.Tick) / 300f);
                bool caida = sim.World.PlantaRuined[f.House];
                float alto = caida ? 0.6f : (float)p.Eaves, ancho = (float)(p.X1 - p.X0) * 0.36f, hondo = (float)(p.Y1 - p.Y0) * 0.36f;
                float detalle = Prefs.ParticleShare * Mathf.Clamp(45f / Mathf.Max(1f, lejos), 0.12f, 1f);
                for (int i = 0; i < 3; i++)
                {
                    // Los focos se quedan en su sitio: arde siempre por las mismas partes. En pie, las llamas salen por
                    // la fachada y lamen el alero (dentro las taparía el tejado); caída, arden los escombros.
                    float g = (f.House * 1.7f + i * 2.1f) % 6.2832f;
                    Vector3 en = centro + new Vector3(Mathf.Cos(g) * ancho, alto - 0.2f, Mathf.Sin(g) * hondo);
                    if (!caida)
                    {
                        int lado = LadoQueArde(p, i);
                        int a = lado * 2, b = (a + 2) % p.Points.Length;
                        double dx = p.Points[b] - p.Points[a], dy = p.Points[b + 1] - p.Points[a + 1], largo = System.Math.Sqrt(dx * dx + dy * dy);
                        double t = 0.3 + 0.4 * ((f.House * 7 + i * 5) % 10) / 9.0, x = p.Points[a] + dx * t, y = p.Points[a + 1] + dy * t, nx = dy / largo, ny = -dx / largo;
                        if (p.Contains(x + nx * 0.3, y + ny * 0.3)) { nx = -nx; ny = -ny; }
                        en = session.ToWorld(x + nx * 0.45, y + ny * 0.45);
                        en.y = Mathf.Max(en.y + 1.6f, centro.y + alto - 1.5f);
                        if (lejos < 260f) particles.Hoguera(en + new Vector3((float)nx * 0.4f, 1.7f, (float)-ny * 0.4f), 1.0f, fuerza, detalle * 0.6f, dt);
                    }
                    if (lejos < 260f) particles.Hoguera(en, caida ? 1.7f : 0.9f, fuerza, detalle * 0.7f, dt);
                    if (i == 0) particles.Humareda(en + Vector3.up * 1.2f, 9f * Mathf.Max(0.35f, detalle) * fuerza, 1f, 2.4f, dt);
                }
                if (lejos > 90f || luces >= fuegosCasa.Length) continue;
                if (fuegosCasa[luces] == null)
                {
                    GameObject g = new GameObject("Luz de incendio");
                    g.transform.SetParent(root.transform, false);
                    Light nueva = g.AddComponent<Light>();
                    nueva.type = LightType.Point;
                    nueva.color = new Color(1f, 0.52f, 0.20f);
                    nueva.range = 24f;
                    nueva.shadows = LightShadows.None;
                    fuegosCasa[luces] = nueva;
                }
                Light l = fuegosCasa[luces++];
                l.enabled = true;
                l.transform.position = centro + Vector3.up * (alto + 1.6f);
                l.intensity = 2.6f * fuerza * (0.78f + 0.22f * Mathf.Sin(Time.time * 23f + f.House) * Mathf.Sin(Time.time * 15f));
            }
            for (int i = luces; i < fuegosCasa.Length; i++) if (fuegosCasa[i] != null) fuegosCasa[i].enabled = false;
        }

        /// <summary>El lado número <paramref name="puesto"/> de más largo a más corto: ahí están las ventanas.</summary>
        private static int LadoQueArde(Planta p, int puesto)
        {
            int n = p.Points.Length / 2, elegido = 0;
            double tope = double.MaxValue;
            for (int k = 0; k <= System.Math.Min(puesto, n - 1); k++)
            {
                double mejor = -1.0;
                for (int e = 0; e < n; e++)
                {
                    int a = e * 2, b = (a + 2) % p.Points.Length;
                    double dx = p.Points[b] - p.Points[a], dy = p.Points[b + 1] - p.Points[a + 1], d = dx * dx + dy * dy + e * 1e-6;
                    if (d < tope && d > mejor) { mejor = d; elegido = e; }
                }
                tope = mejor;
            }
            return elegido;
        }

        private readonly Light[] fuegosCasa = new Light[3];

        // ---- puntos de reunión -----------------------------------------------

        private sealed class PuntoVisto
        {
            public Rally De;
            public Transform Obra, Hecho;
        }

        private readonly List<PuntoVisto> puntos = new List<PuntoVisto>();

        /// <summary>A medio hacer, solo las cajas; terminado, el toldo y el banderín del bando.</summary>
        private void MuestraPuntos()
        {
            List<Rally> hay = session.Sim.Rallies;
            for (int i = puntos.Count - 1; i >= 0; i--)
            {
                if (hay.Contains(puntos[i].De)) continue;
                Destroy(puntos[i].Obra.gameObject);
                puntos.RemoveAt(i);
            }
            foreach (Rally r in hay)
            {
                PuntoVisto v = puntos.Find(q => q.De == r);
                if (v == null)
                {
                    v = new PuntoVisto { De = r, Obra = Pivot("Punto de reunión", root.transform, session.ToWorld(r.X, r.Y)) };
                    v.Obra.rotation = Quaternion.Euler(0f, (r.Squad * 67f + (float)r.X * 13f) % 360f, 0f);
                    PiezaLigera("Reunión cajas", v.Obra, Vector3.zero, 0, ReunionCajas);
                    v.Hecho = Pivot("Hecho", v.Obra, Vector3.zero);
                    PiezaLigera("Reunión toldo", v.Hecho, Vector3.zero, 0, ReunionToldo);
                    int bando = r.Side;
                    PiezaLigera("Reunión banderín " + bando, v.Hecho, Vector3.zero, 0, k =>
                    {
                        k.De = bando == 0 ? Bermellon : Encalado;
                        k.Caja(P(0.27f, 2.42f, -0.62f), P(0.46f, 0.28f, 0.012f), 0f, 6f);
                    });
                    puntos.Add(v);
                }
                if (v.Hecho.gameObject.activeSelf != r.Built) v.Hecho.gameObject.SetActive(r.Built);
            }
        }

        private static void ReunionCajas(Chapista k)
        {
            k.De = Madera;
            k.Caja(P(-0.38f, 0.17f, -0.30f), P(0.72f, 0.34f, 0.40f), 0f, 8f);
            k.Caja(P(-0.34f, 0.46f, -0.32f), P(0.56f, 0.24f, 0.36f), 0f, -6f);
            k.Caja(P(0.44f, 0.13f, -0.24f), P(0.42f, 0.26f, 0.32f), 0f, 24f);
            k.De = AceroLigero;
            foreach (float x in new[] { -0.60f, -0.16f }) k.Caja(P(x, 0.175f, -0.30f), P(0.035f, 0.355f, 0.415f), 0f, 8f);
            k.Tubo(P(0.40f, 0.26f, -0.24f), P(0.40f, 0.44f, -0.24f), 0.085f, 0.085f, 16, true);
            k.De = Capota;
            // Mochilas y manta enrollada al pie.
            k.Casco(4f, true, -0.98f, 0.17f, 0.02f, 0.36f, -0.72f, 0.19f, 0.02f, 0.40f);
            k.Curva(0.075f, 10, P(0.12f, 0.08f, 0.22f), P(0.42f, 0.08f, 0.26f), P(0.72f, 0.08f, 0.22f));
        }

        private static void ReunionToldo(Chapista k)
        {
            k.De = Madera;
            foreach (int s in new[] { -1, 1 }) k.Tubo(P(s * 1.05f, 0f, -0.62f), P(s * 1.05f, 1.55f, -0.62f), 0.028f, 0.024f, 8, true);
            k.Tubo(P(0f, 0f, -0.62f), P(0f, 2.62f, -0.62f), 0.030f, 0.020f, 8, true);
            k.Tubo(P(-1.10f, 1.55f, -0.62f), P(1.10f, 1.55f, -0.62f), 0.020f, 0.020f, 8, true);
            k.De = Capota;
            // Lona de una sola agua, vencida en medio.
            const int n = 8;
            Vector3[][] f = new Vector3[5][];
            for (int j = 0; j < 5; j++)
            {
                f[j] = new Vector3[n + 1];
                float v = j / 4f;
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n;
                    f[j][i] = P(-1.15f + 2.3f * u, Mathf.Lerp(1.58f, 0.10f, v) - Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.13f, Mathf.Lerp(-0.64f, -1.95f, v));
                }
            }
            k.Tela(f, false);
            Vector3[][] dentro = new Vector3[5][];
            for (int j = 0; j < 5; j++) dentro[j] = System.Array.ConvertAll(f[4 - j], q => q - Vector3.up * 0.012f);
            k.Tela(dentro, false);
        }

        // ---- agujeros de bala --------------------------------------------------

        private const int MasAgujeros = 90;
        private readonly Transform[] agujeros = new Transform[MasAgujeros];
        private int agujero;

        /// <summary>Marca en la fachada donde pega la bala, tumbada sobre su muro. La más vieja se recicla.</summary>
        private void Agujero(double x, double y, float alto)
        {
            World world = session.Sim.World;
            double cerca = 0.6;
            Vector2 en = Vector2.zero, fuera = Vector2.zero;
            foreach (Planta p in world.Plantas)
            {
                if (x < p.X0 - 1.0 || y < p.Y0 - 1.0 || x > p.X1 + 1.0 || y > p.Y1 + 1.0) continue;
                for (int i = 0; i < p.Sides; i++)
                {
                    double[] s = p.Side(i);
                    double dx = x - s[0], dy = y - s[1], along = dx * s[2] + dy * s[3], off = -dx * s[3] + dy * s[2];
                    if (along < 0.1 || along > s[4] - 0.1 || System.Math.Abs(off) >= cerca) continue;
                    cerca = System.Math.Abs(off);
                    en = new Vector2((float)(s[0] + s[2] * along), (float)(s[1] + s[3] * along));
                    Vector2 n = new Vector2(-(float)s[3], (float)s[2]);
                    fuera = p.Contains(en.x + n.x * 0.3f, en.y + n.y * 0.3f) ? -n : n;
                }
            }
            if (fuera == Vector2.zero) return;
            Transform t = agujeros[agujero];
            if (t == null)
            {
                t = agujeros[agujero] = Part(Shapes.Cube, root.transform, Vector3.zero, Vector3.one, Paint(new Color(0.13f, 0.115f, 0.10f)));
                t.name = "Agujero de bala";
                t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            agujero = (agujero + 1) % MasAgujeros;
            Vector3 mira = new Vector3(fuera.x, 0f, -fuera.y);
            t.position = session.ToWorld(en.x, en.y) + Vector3.up * alto + mira * 0.012f;
            t.rotation = Quaternion.LookRotation(mira) * Quaternion.Euler(0f, 0f, Rand(0f, 90f));
            float size = Rand(0.035f, 0.075f);
            t.localScale = new Vector3(size, size, 0.012f);
        }

        private void OlvidaModerno()
        {
            moderno = Tocados.Activos = false;
            Shader.SetGlobalFloat("_Guerra", 0f);
            puntos.Clear();
            System.Array.Clear(agujeros, 0, agujeros.Length);
            System.Array.Clear(fuegosCasa, 0, fuegosCasa.Length);
        }

        /// <summary>De qué está hecho lo que toca la bala: tierra, empedrado, muro, madera o chapa.</summary>
        private int MateriaEn(double x, double y, bool wall)
        {
            World world = session.Sim.World;
            foreach (Vehicle v in world.Vehicles) if (System.Math.Abs(v.X - x) < 5.0 && v.DistanceTo(x, y) < 0.6) return Particulas.EnChapa;
            if (wall) return Particulas.EnMuro;
            foreach (double[] t in world.Trees) if (System.Math.Abs(t[0] - x) < 0.8 && System.Math.Abs(t[1] - y) < 0.8) return Particulas.EnMadera;
            return world.IsStreet(world.CellAt(x, y)) ? Particulas.EnPiedra : Particulas.EnTierra;
        }
    }
}
