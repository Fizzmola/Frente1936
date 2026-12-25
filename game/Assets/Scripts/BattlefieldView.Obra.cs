using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Aspecto de los mapas que no son Arén: cada material sencillo se cambia por otro con foto y relieve que conserva su
    /// color, las copas pasan de bola a hojas y nace hierba donde el suelo es verde. Solo presentación.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float TrozoLado = 64f, FollajeLado = 40f;

        private struct Copete { public Vector3 Centro, Medida; public Quaternion Giro; public Color Tono; public bool Fuera; public int Semilla; }

        private readonly Dictionary<Material, Material> obrados = new Dictionary<Material, Material>();
        private readonly Dictionary<long, List<Copete>> copetes = new Dictionary<long, List<Copete>>();
        private Material follajeSuelto;
        /// <summary>Para medir cuánto cuesta cada parte (-apagar follaje, obra).</summary>
        private static readonly bool SinFollaje = Sin("follaje"), SinObra = Sin("obra"), SinTrozos = Sin("trozos");

        /// <summary>Se mira al arrancar: cuando la medida aplica lo suyo, el mapa ya está hecho.</summary>
        private static bool Sin(string parte)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-apagar");
            return i >= 0 && i + 1 < a.Length && System.Array.IndexOf(a[i + 1].Split(','), parte) >= 0;
        }
        private Shader obraShader;
        /// <summary>Color del suelo de este mapa y cómo se pasa de metros a su textura; nulo en Arén.</summary>
        private Texture2D sueloDibujo;
        private Color sueloLiso;
        private Vector4 sueloPaso;
        private bool praderaComun, mapaSencillo;

        // Foto, metros por repetición, cuánto manda y relieve.
        private struct Vestido { public string Foto; public float Metros, Fuerza, Relieve; public bool Propia, Suelo, Faldon; }

        private static Vestido Viste(string foto, float metros, float fuerza = 1f, float relieve = 1f) { return new Vestido { Foto = foto, Metros = metros, Fuerza = fuerza, Relieve = relieve }; }

        private readonly Dictionary<Material, string> oficios = new Dictionary<Material, string>();

        /// <summary>Pintura lisa que se sabe de qué es: rodadas y surcos, de tierra; una tapia, de mampostería.</summary>
        private Material De(string foto, Color c)
        {
            Material m = Paint(c);
            oficios[m] = foto;
            return m;
        }

        private bool Vestidura(Material m, out Vestido v)
        {
            string n = m.name.ToLowerInvariant(), t = m.mainTexture != null ? m.mainTexture.name.ToLowerInvariant() : "";
            v = Viste("cal_tierra", 3f, 0.55f, 0.5f);
            if (m == ground || m == dryGrass || m == galeriaGrass) { v = Viste("tierra", 2.9f); v.Suelo = true; return true; }
            if (m == campoGround || m == vegaGround || m == mediterraneanTerrain) { v = Viste("tierra", 2.9f); v.Suelo = v.Propia = true; return true; }
            string oficio;
            if (oficios.TryGetValue(m, out oficio)) { v = Viste(oficio, oficio == "corteza" ? 1.3f : 2.9f); v.Suelo = oficio == "tierra"; return true; }
            if (m == road || m == square || m == galeriaDirt) { v = Viste("tierra", 2.9f); return true; }
            string todo = n + " " + t;
            if (todo.Contains("teja") || todo.Contains("roof")) { v = Viste("teja", 2.6f, 1f, 1.2f); v.Faldon = true; }
            else if (todo.Contains("baldosa")) v = Viste("losa_aren", 1.7f, 0.8f);
            else if (todo.Contains("empedrado") || todo.Contains("cobbles") || todo.Contains("adoqu") || todo.Contains("losas")) v = Viste("empedrado", 3f, 1f, 1.2f);
            else if (todo.Contains("siller") || todo.Contains("caliza") || n.StartsWith("piedra")) v = Viste("sillarejo", 3.2f);
            else if (todo.Contains("mamposter")) v = Viste("mamposteria", 3f, 1f, 1.2f);
            else if (todo.Contains("madera") || todo.Contains("tablas") || todo.Contains("timber")) v = Viste("madera", 2f);
            else if (todo.Contains("paja")) v = Viste("paja", 2f);
            else if (todo.Contains("arpillera")) v = Viste("cal_tierra", 0.7f, 0.8f, 0.8f);
            else if (todo.Contains("revoco") || todo.Contains("cal ") || todo.Contains("cal_") || todo.Contains("encalado") || todo.Contains("plaster")) v = Viste("cal_blanca", 3.4f, 0.55f, 0.8f);
            else if (m.mainTexture != null) { v = Viste("cal_tierra", 2.5f, 0.35f, 0.4f); v.Propia = true; }
            else
            {
                Color c = m.color;
                // Pintura lisa: lo pardo es madera; lo gris oscuro, hierro; lo demás, algo de grano.
                bool pardo = c.r > c.g * 1.12f && c.g > c.b * 1.08f && c.r < 0.62f;
                if (pardo) v = Viste("madera", 1.6f, 0.85f, 0.8f);
                else if (c.maxColorComponent < 0.24f) v = Viste("cal_tierra", 2f, 0.25f, 0.2f);
            }
            return true;
        }

        /// <summary>El mismo material con foto y relieve. Los que llevan otro sombreador, brillan o se transparentan se quedan como están.</summary>
        private Material Obrado(Material m)
        {
            if (m == null || SinObra) return m;
            Material hecho;
            if (obrados.TryGetValue(m, out hecho) && hecho != null) return hecho;
            obrados[m] = m;
            if (obraShader == null) obraShader = Resources.Load<Shader>("Grafica/Obra");
            if (obraShader == null || !obraShader.isSupported || m.shader != Base().shader || m.renderQueue > 2100 || m.IsKeywordEnabled("_EMISSION")) return m;
            Vestido v;
            if (!Vestidura(m, out v)) return m;
            Material o = new Material(obraShader) { name = m.name, color = m.color, enableInstancing = m.enableInstancing };
            o.mainTexture = m.mainTexture;
            o.mainTextureScale = m.mainTextureScale;
            o.mainTextureOffset = m.mainTextureOffset;
            o.SetTexture("_Foto", Resources.Load<Texture2D>("Foto/" + v.Foto));
            o.SetTexture("_FotoN", Resources.Load<Texture2D>("Foto/n_" + v.Foto));
            o.SetTexture("_FotoM", Resources.Load<Texture2D>("Foto/m_" + v.Foto));
            o.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            o.SetFloat("_Metros", v.Metros);
            o.SetFloat("_Fuerza", v.Fuerza);
            o.SetFloat("_Relieve", v.Relieve);
            o.SetFloat("_Propia", v.Propia ? 1f : 0f);
            o.SetFloat("_Faldon", v.Faldon ? 1f : 0f);
            if (v.Suelo)
            {
                o.EnableKeyword("SUELO");
                // El suelo, después de las casas: lo que tapa un muro ya no se colorea.
                o.renderQueue = 2020;
                o.SetTexture("_Pasto", Resources.Load<Texture2D>("Foto/pasto"));
                o.SetTexture("_PastoN", Resources.Load<Texture2D>("Foto/n_pasto"));
            }
            return obrados[m] = o;
        }

        /// <summary>Viste lo que no pasa por las mallas agrupadas: modelos de casas, tapias, sacos. Lo que se mueve no, que la foto va fija al mundo.</summary>
        private void VisteObra()
        {
            PintaPavimento();
            HashSet<Transform> quietas = new HashSet<Transform>();
            if (flags != null) foreach (GameObject[] f in flags) if (f != null) foreach (GameObject g in f) if (g != null) quietas.Add(g.transform);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool deja = false;
                for (Transform t = r.transform; t != null && !deja; t = t.parent) deja = quietas.Contains(t);
                if (deja) continue;
                Material[] ms = r.sharedMaterials;
                bool cambia = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material o = Obrado(ms[i]);
                    if (ReferenceEquals(o, ms[i])) continue;
                    ms[i] = o;
                    cambia = true;
                }
                if (cambia) r.sharedMaterials = ms;
            }
        }

        /// <summary>Luz de los mapas sencillos, la misma receta que la de los pueblos de verdad: sol cálido y sombra azul.</summary>
        private void LuzObra()
        {
            sun.transform.rotation = Quaternion.Euler(36f, vegaPalette ? -38f : -32f, 0f);
            sun.color = new Color(1f, 0.925f, 0.81f);
            sun.intensity = 1.3f;
            sun.shadowStrength = 0.92f;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.60f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.56f, 0.57f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.33f, 0.27f);
            RenderSettings.fogColor = new Color(0.68f, 0.75f, 0.82f);
            Shader.SetGlobalFloat("_LuzFigura", 1f);
        }

        /// <summary>Lomas sin facetas: la normal de cada punto es la media de las caras que se juntan en él.</summary>
        private static void Alisa(Mesh mesh)
        {
            Vector3[] v = mesh.vertices, n = new Vector3[v.Length];
            int[] t = mesh.triangles;
            Dictionary<Vector2Int, Vector3> suma = new Dictionary<Vector2Int, Vector3>(v.Length / 3);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 cara = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                for (int k = 0; k < 3; k++)
                {
                    Vector2Int c = Esquina(v[t[i + k]]);
                    Vector3 s;
                    suma.TryGetValue(c, out s);
                    suma[c] = s + cara;
                }
            }
            for (int i = 0; i < v.Length; i++) n[i] = suma[Esquina(v[i])].normalized;
            mesh.normals = n;
        }

        private static Vector2Int Esquina(Vector3 p) { return new Vector2Int(Mathf.RoundToInt(p.x * 20f), Mathf.RoundToInt(p.z * 20f)); }

        // ---- copas de hojas ----------------------------------------------------------

        /// <summary>Una bola verde que hacía de copa o de mata se guarda para hacerla de hojas. Falso si no lo es.</summary>
        private bool ApuntaFollaje(Vector3 centro, Quaternion giro, Vector3 medida, Material m)
        {
            if (medida.x < 0.45f || medida.x > 12f || medida.y < 0.2f) return false;
            Color c = m == leaves ? new Color(0.36f, 0.41f, 0.27f) : m.mainTexture == null ? m.color : Color.black;
            if (c.g < c.r * 0.98f || c.g < c.b * 1.2f || c.g < 0.1f) return false;
            World world = session.Sim.World;
            bool fuera = centro.x < -25f || centro.z < -25f || centro.x > world.Width + 25.0 || centro.z > world.Height + 25.0;
            long key = ClaveMata(centro);
            List<Copete> l;
            if (!copetes.TryGetValue(key, out l)) copetes[key] = l = new List<Copete>();
            l.Add(new Copete { Centro = centro, Medida = medida, Giro = giro, Tono = c, Fuera = fuera });
            return true;
        }

        private void HazFollaje()
        {
            if (copetes.Count == 0 || SinFollaje) return;
            if (follajeSuelto == null)
            {
                follajeSuelto = Planta3D("hojas", 0.06f, 0f);
                follajeSuelto.name = "Hojas de los mapas";
                follajeSuelto.SetFloat("_Vario", 0f);
                follajeSuelto.SetVector("_Granate", Vector4.zero);
            }
            follajeSuelto.SetFloat("_Aren", 1f);
            System.Random dice = new System.Random(1936);
            foreach (KeyValuePair<long, List<Copete>> trozo in copetes)
            {
                Mata m = new Mata();
                foreach (Copete c in trozo.Value)
                {
                    Copete con = c;
                    con.Semilla = dice.Next();
                    m.Copas.Add(con);
                }
                matas[trozo.Key] = m;
                LevantaMata(m);
            }
            copetes.Clear();
        }

        private void LevantaMata(Mata m)
        {
            Lienzo cerca = new Lienzo(), lejos = new Lienzo();
            bool alguna = false;
            foreach (Copete c in m.Copas)
            {
                if (!c.Fuera) { Copa3D(cerca, c, new System.Random(c.Semilla), 0); alguna = true; }
                Copa3D(lejos, c, new System.Random(c.Semilla), c.Fuera ? 2 : 1);
                if (c.Fuera) Copa3D(cerca, c, new System.Random(c.Semilla), 2);
            }
            m.Cosa = new GameObject("Hojas");
            GameObject g = m.Cosa;
            g.transform.SetParent(root.transform, false);
            if (cerca.V.Count == 0) return;
            Renderer a = Hojas(g.transform, cerca);
            if (!alguna) return;
            Renderer b = Hojas(g.transform, lejos);
            // La sombra de cerca la da la copa ligera: en el suelo no se distingue y cuesta la mitad.
            a.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer sombra = Hojas(g.transform, lejos);
            sombra.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            LODGroup lod = g.AddComponent<LODGroup>();
            // A más de unos 40 m, la mitad de las hojas y más grandes.
            lod.SetLODs(new[] { new LOD(Mathf.Min(0.98f, 0.85f * QualitySettings.lodBias), new[] { a, sombra }), new LOD(0f, new[] { b }) });
            lod.RecalculateBounds();
        }

        private Renderer Hojas(Transform padre, Lienzo l)
        {
            GameObject g = new GameObject("Hojas");
            g.transform.SetParent(padre, false);
            g.AddComponent<MeshFilter>().sharedMesh = l.Malla("Hojas");
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = follajeSuelto;
            return r;
        }

        private static void Copa3D(Lienzo leaf, Copete c, System.Random dice, int nivel)
        {
            Vector3 radio = c.Medida * 0.5f;
            float ancho = Mathf.Min(radio.x, radio.z), alto = radio.y / Mathf.Max(0.1f, ancho);
            // Rama del atlas: chopo y ciprés, espigada; olivo, menuda; mata, baja; lo demás, encina.
            int kind = alto > 1.8f ? 1 : c.Medida.x < 1.3f ? 3 : c.Tono.b > 0.26f ? 2 : 0;
            float hoja = Mathf.Clamp(Mathf.Sqrt(ancho * Mathf.Min(radio.y, ancho * 2f)) * 0.95f, 0.3f, 1.5f) * (nivel == 0 ? 1f : nivel == 1 ? 1.6f : 1.9f);
            float piel = 4f * Mathf.PI * ancho * Mathf.Max(radio.y, ancho * 0.7f);
            int cuantas = Mathf.Clamp(Mathf.RoundToInt(piel / (hoja * hoja) * (nivel == 0 ? 1.6f : nivel == 1 ? 1.4f : 1.2f)), nivel == 0 ? 7 : 4, nivel == 0 ? 56 : nivel == 1 ? 20 : 12);
            // Verde de la foto llevado hacia el del árbol, con un matiz propio de cada uno.
            float mas = Mathf.Max(0.05f, Mathf.Max(c.Tono.r, c.Tono.g)), suerte = Next(dice, 0.88f, 1.08f);
            Color tinte = Color.Lerp(Color.white, new Color(c.Tono.r / mas, c.Tono.g / mas, c.Tono.b / mas * 1.1f), 0.42f) * new Color(1f, 0.9f, 0.86f) * (suerte * Mathf.Lerp(1.02f, 1.3f, Mathf.InverseLerp(0.2f, 0.5f, c.Tono.g)));
            float vuelta = Next(dice, 0f, 6.28f);
            Vector3[] bultos = new Vector3[6];
            for (int k = 0; k < bultos.Length; k++) bultos[k] = new Vector3(Mathf.Cos(vuelta + k * 2.4f), Next(dice, -0.6f, 0.9f), Mathf.Sin(vuelta + k * 2.4f)).normalized;
            float[] corte = Recorte[kind];
            for (int k = 0; k < cuantas; k++)
            {
                float y = 1f - 1.86f * (k + 0.5f) / cuantas, aro = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = vuelta + k * 2.39996f, bulto = 0f;
                Vector3 dir = new Vector3(Mathf.Cos(a) * aro, y, Mathf.Sin(a) * aro);
                foreach (Vector3 b in bultos) bulto = Mathf.Max(bulto, Vector3.Dot(b, dir));
                float hondo = (k % 3 == 0 ? 0.35f : Next(dice, 0.6f, 0.86f)) * Mathf.Lerp(0.74f, 1.1f, bulto);
                Vector3 at = c.Centro + c.Giro * Vector3.Scale(dir, radio) * hondo;
                Vector3 crece = (c.Giro * dir + Vector3.up * (kind == 1 ? 1.1f : 0.35f) + new Vector3(Next(dice, -0.5f, 0.5f), Next(dice, -0.35f, 0.35f), Next(dice, -0.5f, 0.5f))).normalized;
                Vector3 lado = Vector3.Cross(crece, new Vector3(Next(dice, -1f, 1f), Next(dice, -0.3f, 0.3f), Next(dice, -1f, 1f))).normalized;
                float s = hoja * Next(dice, 0.82f, 1.18f), luz = Mathf.Lerp(0.72f, 1.04f, hondo) * Mathf.Lerp(0.82f, 1f, y * 0.5f + 0.5f);
                at -= crece * (s * 0.4f);
                for (int cruz = 0; cruz < 2; cruz++)
                {
                    if (cruz == 1) lado = Vector3.Cross(crece, lado);
                    int n = leaf.V.Count;
                    for (int e = 0; e < corte.Length; e += 2)
                    {
                        float x = corte[e] - 0.5f, sube = corte[e + 1];
                        Vector3 p = at + lado * (x * s) + crece * (sube * s);
                        leaf.V.Add(p);
                        leaf.N.Add(((p - c.Centro).normalized + Vector3.up * 0.3f).normalized);
                        float sombra = luz * (0.88f + 0.12f * sube);
                        leaf.C.Add(new Color(Mathf.Clamp01(tinte.r * sombra), Mathf.Clamp01(tinte.g * sombra), Mathf.Clamp01(tinte.b * sombra), 0.35f + 0.65f * sube));
                        leaf.Uv.Add(new Vector2(kind % 2 * 0.5f + 0.004f + (x + 0.5f) * 0.492f, 0.504f - kind / 2 * 0.5f + sube * 0.492f));
                    }
                    for (int e = 2; e < corte.Length / 2; e++) { leaf.T.Add(n); leaf.T.Add(n + e - 1); leaf.T.Add(n + e); }
                }
            }
        }

        // ---- hierba ------------------------------------------------------------------

        /// <summary>Prepara la hierba cercana de un mapa sencillo: nace según el color de su suelo.</summary>
        private void PreparaPraderaComun(World world, Mesh terreno, Material suelo)
        {
            mapaSencillo = true;
            praderaComun = !flatRange;
            pradera = new Dictionary<long, Cuadro>();
            praderaOrden.Clear();
            praderaMundo = world;
            sueloDibujo = suelo == campoGround || suelo == vegaGround || suelo == mediterraneanTerrain ? suelo.mainTexture as Texture2D : null;
            // Con losa, lo que se pisa es la tierra y no el pasto del terreno de fuera.
            sueloLiso = suelo == galeriaGrass ? new Color(0.45f, 0.5f, 0.27f) : new Color(0.61f, 0.53f, 0.37f);
            if (sueloDibujo != null)
            {
                Vector3[] v = terreno.vertices;
                Vector2[] uv = terreno.uv;
                int a = 0, b = 0, c = 0, d = 0;
                for (int i = 1; i < v.Length; i++)
                {
                    if (v[i].x < v[a].x) a = i;
                    if (v[i].x > v[b].x) b = i;
                    if (v[i].z < v[c].z) c = i;
                    if (v[i].z > v[d].z) d = i;
                }
                float mx = (uv[b].x - uv[a].x) / (v[b].x - v[a].x), mz = (uv[d].y - uv[c].y) / (v[d].z - v[c].z);
                sueloPaso = new Vector4(mx, uv[a].x - v[a].x * mx, mz, uv[c].y - v[c].z * mz);
            }
            if (hierbaMallas == null)
            {
                hierbaMallas = new Mesh[4];
                for (int k = 0; k < 4; k++) hierbaMallas[k] = MallaMata(k);
            }
            if (hierbaInstancia == null) hierbaInstancia = Planta3D("hierba", 0.06f, PraderaRadio);
            hierbaInstancia.SetFloat("_Aren", 0f);
        }

        private void DibujaPraderaComun(Camera cam)
        {
            Vector3 eye = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, mirada);
            hierbaInstancia.SetShaderPassEnabled("Always", !SinPrevia);
            hierbaInstancia.SetFloat("_Escribe", SinPrevia ? 1f : 0f);
            DibujaPradera(eye);
        }

        private Cuadro SiembraComun(World world, int cellX, int cellZ)
        {
            System.Random dice = new System.Random(cellX * 7349 + cellZ * 911);
            List<Matrix4x4>[] found = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            float h = (float)world.Height, w = (float)world.Width;
            Cuadro result = new Cuadro();
            bool any = false;
            Vector3 medio = new Vector3((cellX + 0.5f) * PraderaCelda, 0f, (cellZ + 0.5f) * PraderaCelda);
            calleCerca.Clear();
            for (int i = 0; i + 1 < streets.Count; i += 2)
                if (AlTramo(streets[i], streets[i + 1], medio.x, medio.z) < 14f) { calleCerca.Add(streets[i]); calleCerca.Add(streets[i + 1]); }
            for (int n = 0; n < 380; n++)
            {
                float x = (cellX + (float)dice.NextDouble()) * PraderaCelda, z = (cellZ + (float)dice.NextDouble()) * PraderaCelda, y = h - z;
                float size = Next(dice, 0.34f, 0.72f), turn = Next(dice, 0f, 360f), tall = Next(dice, 0.7f, 1.4f), luck = (float)dice.NextDouble();
                if (x < 0.5f || y < 0.5f || x > w - 0.5f || y > h - 0.5f) continue;
                Color c = sueloDibujo != null ? sueloDibujo.GetPixelBilinear(x * sueloPaso.x + sueloPaso.y, z * sueloPaso.z + sueloPaso.w) : sueloLiso;
                float patch = Mathf.PerlinNoise(x * 0.11f + 7f, y * 0.11f + 3f), verde = Mathf.InverseLerp(0.84f, 1.02f, c.g / Mathf.Max(0.02f, c.r));
                if (luck > Mathf.Lerp(0.02f + Mathf.Max(0f, patch - 0.45f) * 0.55f, 0.3f + patch * 0.8f, verde)) continue;
                if (world.InCrater(x, y) || world.Collides(x, y) || world.InsideHouse(x, y) || world.RecintoAt(x, y) != Recinto.Exterior) continue;
                if (pavimento.Contains(Baldosa(x, z))) continue;
                bool calle = false;
                for (int i = 0; i + 1 < calleCerca.Count && !calle; i += 2) calle = AlTramo(calleCerca[i], calleCerca[i + 1], x, z) < 3.4f;
                if (calle || StreetAt(x, y)) continue;
                size *= Mathf.Lerp(0.6f, 1f, verde);
                bool dry = luck * 1.4f + patch * 0.5f + (1f - verde) * 0.45f > 0.72f;
                Vector3 foot = session.ToWorld(x, y);
                if (!any) result.Caja = new Bounds(foot, Vector3.zero);
                any = true;
                result.Caja.Encapsulate(foot - new Vector3(1f, 0.5f, 1f));
                result.Caja.Encapsulate(foot + new Vector3(1f, 1.5f, 1f));
                found[(dry ? 2 : 0) + n % 2].Add(Matrix4x4.TRS(foot, Quaternion.Euler(0f, turn, 0f), new Vector3(size, size * tall, size)));
            }
            for (int k = 0; k < 4; k++) result.Matas[k] = found[k].ToArray();
            return result;
        }

        /// <summary>Cuadros de medio metro con algo puesto encima del suelo: losas, firme, huerto, cráter. Ahí no nace hierba.</summary>
        private readonly HashSet<long> pavimento = new HashSet<long>();

        private static long Baldosa(float x, float z) { return (long)Mathf.FloorToInt(x * 2f + 20000f) * 100000L + Mathf.FloorToInt(z * 2f + 20000f); }

        private void PintaPavimento()
        {
            pavimento.Clear();
            World world = session.Sim.World;
            float w = (float)world.Width, h = (float)world.Height;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
            {
                Mesh m = f.sharedMesh;
                string n = f.gameObject.name;
                if (m == null || !m.isReadable || !n.StartsWith("Escenario:", System.StringComparison.Ordinal) && !n.StartsWith("Pueblo Mediterráneo", System.StringComparison.Ordinal)) continue;
                Vector3[] v = m.vertices;
                int[] t = m.triangles;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    if (a.x < 0f || a.z < 0f || a.x > w || a.z > h) continue;
                    float doble = (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z);
                    if (doble < 0.02f) continue;
                    float suelo = (float)world.Ground(a.x, h - a.z);
                    if (a.y > suelo + 0.3f || a.y < suelo - 0.3f || Mathf.Abs(b.y - a.y) + Mathf.Abs(c.y - a.y) > 0.6f * Mathf.Sqrt(doble)) continue;
                    int px = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(b.x - a.x) + Mathf.Abs(b.z - a.z), Mathf.Abs(c.x - a.x) + Mathf.Abs(c.z - a.z)) * 2.5f);
                    for (int p = 0; p <= px; p++)
                        for (int q = 0; q <= px - p; q++)
                        {
                            Vector3 s = a + (b - a) * (p / (float)px) + (c - a) * (q / (float)px);
                            if (s.x >= 0f && s.z >= 0f && s.x <= w && s.z <= h) pavimento.Add(Baldosa(s.x, s.z));
                        }
                }
            }
        }

        /// <summary>Las hojas del casco mediterráneo eran bolas de caras planas dentro de una sola malla: cada bola pasa a ser una mata de hojas.</summary>
        private Mesh SueltaHojas(Mesh m, Color tono)
        {
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            Dictionary<Vector3Int, int> ids = new Dictionary<Vector3Int, int>();
            int[] punto = new int[v.Length];
            List<int> padre = new List<int>();
            for (int i = 0; i < v.Length; i++)
            {
                Vector3Int k = new Vector3Int(Mathf.RoundToInt(v[i].x * 200f), Mathf.RoundToInt(v[i].y * 200f), Mathf.RoundToInt(v[i].z * 200f));
                if (!ids.TryGetValue(k, out punto[i])) { ids[k] = punto[i] = padre.Count; padre.Add(punto[i]); }
            }
            System.Func<int, int> raiz = a => { while (padre[a] != a) a = padre[a] = padre[padre[a]]; return a; };
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = raiz(punto[t[i]]);
                padre[raiz(punto[t[i + 1]])] = a;
                padre[raiz(punto[t[i + 2]])] = a;
            }
            Dictionary<int, Bounds> bolas = new Dictionary<int, Bounds>();
            for (int i = 0; i < v.Length; i++)
            {
                int a = raiz(punto[i]);
                Bounds b;
                if (bolas.TryGetValue(a, out b)) b.Encapsulate(v[i]); else b = new Bounds(v[i], Vector3.zero);
                bolas[a] = b;
            }
            HashSet<int> hechas = new HashSet<int>();
            Material verde = Paint(tono);
            foreach (KeyValuePair<int, Bounds> b in bolas)
                if (b.Value.size.z > 0.4f && ApuntaFollaje(b.Value.center, Quaternion.identity, b.Value.size * 1.08f, verde)) hechas.Add(b.Key);
            List<int> quedan = new List<int>();
            for (int i = 0; i + 2 < t.Length; i += 3)
                if (!hechas.Contains(raiz(punto[t[i]]))) { quedan.Add(t[i]); quedan.Add(t[i + 1]); quedan.Add(t[i + 2]); }
            Mesh resto = Instantiate(m);
            resto.name = m.name;
            resto.triangles = quedan.ToArray();
            return resto;
        }

        private readonly List<Vector3> calleCerca = new List<Vector3>();

        private static float AlTramo(Vector3 a, Vector3 b, float x, float z)
        {
            float dx = b.x - a.x, dz = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / Mathf.Max(0.01f, dx * dx + dz * dz));
            dx = a.x + dx * t - x;
            dz = a.z + dz * t - z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
