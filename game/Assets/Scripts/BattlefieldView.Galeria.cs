using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Edificios de la galería en un escenario de batalla ('edificio clave x y ancho fondo giro'). El núcleo los trata
    /// como un muro alto macizo sobre su huella; aquí se pone encima el modelo de Resources/Galeria/Edificios, girado
    /// y centrado en esa huella, apoyado en el suelo. Si falta el FBX se dibuja la casa procedural de siempre.
    /// 'decorado' pone el mismo tipo de modelo sin cuerpo en el núcleo: empedrados, acequias, puentes y arbolado.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const string GaleriaPrefix = "edificio:";
        private const string DecoradoPrefix = "decorado:";
        private readonly Dictionary<string, GameObject> galeriaModels = new Dictionary<string, GameObject>();

        private GameObject GaleriaModel(string clave)
        {
            GameObject model;
            if (galeriaModels.TryGetValue(clave, out model)) return model;
            int pieza = clave.IndexOf('#');
            model = Resources.Load<GameObject>("Galeria/Edificios/" + (pieza < 0 ? clave : clave.Substring(0, pieza)));
            if (model != null) model = pieza < 0 ? SinHojas(clave, model) : SoloPiezas(model, clave.Substring(pieza + 1).Split('+'));
            galeriaModels[clave] = model;
            return model;
        }

        private Transform Plantillas()
        {
            if (galeriaPlantillas == null)
            {
                GameObject h = new GameObject("Plantillas de la galería");
                h.transform.SetParent(root.transform, false);
                h.SetActive(false);
                galeriaPlantillas = h.transform;
            }
            return galeriaPlantillas;
        }

        /// <summary>
        /// Plantilla con solo las piezas de un kit cuyo nombre empieza por alguno de los prefijos ('clave#Via_Recta_6m_'):
        /// los kits de Blender traen sus piezas separadas como en un muestrario y el mapa las monta una a una.
        /// </summary>
        private GameObject SoloPiezas(GameObject prefab, string[] prefijos)
        {
            GameObject copia = Instantiate(prefab, Plantillas());
            copia.name = prefab.name;
            List<GameObject> fuera = new List<GameObject>();
            foreach (Renderer r in copia.GetComponentsInChildren<Renderer>(true))
            {
                bool vale = false;
                for (Transform t = r.transform; t != null && t != copia.transform && !vale; t = t.parent)
                    foreach (string p in prefijos) if (p.Length > 0 && t.name.StartsWith(p, System.StringComparison.Ordinal)) { vale = true; break; }
                if (!vale) fuera.Add(r.gameObject);
            }
            foreach (GameObject g in fuera) DestroyImmediate(g);
            return copia;
        }

        private Dictionary<string, List<Bounds>> galeriaHojas;
        private Transform galeriaPlantillas;

        /// <summary>
        /// Copia del modelo sin las hojas de puerta (colisiones_edificios.txt, líneas H): el núcleo deja pasar por
        /// esos huecos y la vista tiene que enseñarlos abiertos. Se hace una vez por modelo y sirve de plantilla.
        /// </summary>
        private GameObject SinHojas(string clave, GameObject prefab)
        {
            if (galeriaHojas == null)
            {
                galeriaHojas = new Dictionary<string, List<Bounds>>();
                TextAsset t = Resources.Load<TextAsset>("Galeria/colisiones_edificios");
                if (t != null)
                    foreach (string linea in t.text.Split('\n'))
                    {
                        string[] p = linea.Trim().Split('|');
                        if (p.Length != 8 || p[0] != "H") continue;
                        float[] f = new float[6];
                        bool ok = true;
                        for (int i = 0; i < 6; i++)
                            ok &= float.TryParse(p[2 + i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f[i]);
                        if (!ok) continue;
                        Bounds caja = new Bounds();
                        caja.SetMinMax(new Vector3(f[0], f[1], f[2]) - Vector3.one * 0.03f, new Vector3(f[3], f[4], f[5]) + Vector3.one * 0.03f);
                        List<Bounds> l;
                        if (!galeriaHojas.TryGetValue(p[1], out l)) galeriaHojas[p[1]] = l = new List<Bounds>();
                        l.Add(caja);
                    }
            }
            List<Bounds> hojas;
            if (!galeriaHojas.TryGetValue(clave, out hojas)) return prefab;
            GameObject copia = Instantiate(prefab, Plantillas());
            copia.name = prefab.name;
            Transform raiz = copia.transform;
            foreach (MeshFilter mf in copia.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null) continue;
                Mesh m = mf.sharedMesh;
                if (m == null || !m.isReadable) continue;
                Vector3[] v = m.vertices;
                Vector3[] local = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) local[i] = raiz.InverseTransformPoint(mf.transform.TransformPoint(v[i]));
                Mesh nueva = Instantiate(m);
                bool cambia = false;
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    int[] tri = m.GetTriangles(sub);
                    List<int> quedan = new List<int>(tri.Length);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        Vector3 c = (local[tri[i]] + local[tri[i + 1]] + local[tri[i + 2]]) / 3f;
                        bool dentro = false;
                        foreach (Bounds caja in hojas) if (caja.Contains(c)) { dentro = true; break; }
                        if (dentro) { cambia = true; continue; }
                        quedan.Add(tri[i]); quedan.Add(tri[i + 1]); quedan.Add(tri[i + 2]);
                    }
                    nueva.SetTriangles(quedan, sub);
                }
                if (!cambia) { Destroy(nueva); continue; }
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                bool vacia = true;
                for (int sub = 0; sub < nueva.subMeshCount && vacia; sub++) vacia = nueva.GetTriangles(sub).Length == 0;
                if (vacia)
                {
                    // La pieza era solo la hoja: fuera entera (un colisionador sin triángulos da error en PhysX).
                    Destroy(nueva);
                    DestroyImmediate(mf.gameObject);
                    continue;
                }
                mf.sharedMesh = nueva;
                if (mc != null) mc.sharedMesh = nueva;
            }
            return copia;
        }

        /// <summary>El muro macizo de un edificio de la galería no se dibuja: lo cubre su modelo.</summary>
        private bool DrawnByGaleria(Obstacle o)
        {
            // Paredes reales de un edificio hueco: las dibuja su modelo.
            if (o.Unseen) return true;
            if (!o.Tall) return false;
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix)) continue;
                if (d.X0 != o.X0 || d.Y0 != o.Y0 || d.X1 != o.X1 || d.Y1 != o.Y1) continue;
                return GaleriaModel(d.Kind.Substring(GaleriaPrefix.Length)) != null;
            }
            return false;
        }

        /// <summary>Hay calles en el escenario y edificios de la galería: el trazado lo da el escenario.</summary>
        private bool HasGaleriaStreets(World world)
        {
            if (world.Streets.Length == 0) return false;
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Kind.StartsWith(GaleriaPrefix)) return true;
            return false;
        }

        /// <summary>
        /// Calles del escenario con su firme (carretera, camino o plaza) y orillas en las carreteras. Cada tramo se
        /// recorta en sus uniones como lo hace el núcleo y la unión se cierra con un disco: así el firme no sobresale
        /// por la parte exterior de una curva y no se mete en las casas de la esquina.
        /// </summary>
        private void GaleriaStreets(World world)
        {
            streets.Clear();
            // Empedrado de canto rodado en calles y plaza; tierra apisonada con orilla gastada en los caminos.
            if (galeriaCobbles == null)
                galeriaCobbles = ImportedSurface("Empedrado de la comarca", "Belchite/PolyHavenCobbles", new Color(0.97f, 0.90f, 0.78f)) ?? road;
            if (galeriaDirt == null)
                galeriaDirt = Textured("Camino de tierra", new Color(0.58f, 0.49f, 0.35f), new Color(0.49f, 0.41f, 0.29f), 1.4f, 0.12f, 47);
            Material verge = Paint(new Color(0.47f, 0.42f, 0.30f));
            foreach (StreetSegment segment in world.Streets)
            {
                if (segment.Area == "interior") continue;
                Material surface = segment.Kind == "path" ? galeriaDirt : galeriaCobbles;
                streets.Add(session.ToWorld(segment.Ax, segment.Ay));
                streets.Add(session.ToWorld(segment.Bx, segment.By));
                // Sin disco en las uniones: cada tramo llega hasta la unión y se alarga lo justo para cerrar
                // la esquina de fuera del codo (medio ancho por la tangente de medio ángulo).
                double ux = segment.Bx - segment.Ax, uy = segment.By - segment.Ay, len = System.Math.Max(0.01, System.Math.Sqrt(ux * ux + uy * uy));
                ux /= len; uy /= len;
                double e0 = segment.JoinStart ? JointReach(world, segment, true, ux, uy) : 0.0;
                double e1 = segment.JoinEnd ? JointReach(world, segment, false, ux, uy) : 0.0;
                double ax = segment.Ax - ux * e0, ay = segment.Ay - uy * e0, bx = segment.Bx + ux * e1, by = segment.By + uy * e1;
                StreetSegment ancho = new StreetSegment(ax, ay, bx, by, segment.Width + 0.55, segment.Kind);
                Static(Shapes.Ribbon(world, ancho, 0.007f), Vector3.zero, Quaternion.identity, Vector3.one, verge);
                StreetSegment firme = new StreetSegment(ax, ay, bx, by, segment.Width, segment.Kind);
                Static(Shapes.Ribbon(world, firme, 0.015f), Vector3.zero, Quaternion.identity, Vector3.one, surface);
            }
        }

        /// <summary>Cuánto alargar un tramo en una unión para cerrar el codo con el tramo vecino de la cadena.</summary>
        private static double JointReach(World world, StreetSegment s, bool start, double ux, double uy)
        {
            double jx = start ? s.Ax : s.Bx, jy = start ? s.Ay : s.By;
            foreach (StreetSegment o in world.Streets)
            {
                if (o == s) continue;
                bool other = start ? (System.Math.Abs(o.Bx - jx) < 0.01 && System.Math.Abs(o.By - jy) < 0.01)
                                   : (System.Math.Abs(o.Ax - jx) < 0.01 && System.Math.Abs(o.Ay - jy) < 0.01);
                if (!other) continue;
                double vx = o.Bx - o.Ax, vy = o.By - o.Ay, l = System.Math.Max(0.01, System.Math.Sqrt(vx * vx + vy * vy));
                double cos = System.Math.Max(-1.0, System.Math.Min(1.0, (ux * vx + uy * vy) / l));
                double half = System.Math.Acos(cos) / 2.0;
                return System.Math.Min(s.Width / 2.0, s.Width / 2.0 * System.Math.Tan(half) + 0.1);
            }
            return 0.0;
        }

        private Material galeriaCobbles, galeriaDirt;

        /// <summary>Suelo verde de secano con regadío para los mapas de la galería, en lugar de la tierra parda.</summary>
        private Material galeriaGrass;
        private Material GaleriaGround()
        {
            if (galeriaGrass == null)
                galeriaGrass = Textured("Pasto verde", new Color(0.40f, 0.47f, 0.25f), new Color(0.50f, 0.54f, 0.30f), 2.0f, 0.1f, 31);
            return galeriaGrass;
        }

        /// <summary>
        /// Campiña alrededor de los mapas de la galería: bosquetes, hileras de árboles y parcelas de cultivo en las
        /// lomas de fuera del campo de batalla. Solo imagen; se agrupa por material como el resto del escenario.
        /// </summary>
        private void GaleriaCountryside(float w, float h)
        {
            Material trunk = Paint(new Color(0.30f, 0.24f, 0.18f));
            Material crown = Paint(new Color(0.24f, 0.36f, 0.17f));
            Material crownLight = Paint(new Color(0.33f, 0.43f, 0.20f));
            Material cypress = Paint(new Color(0.15f, 0.25f, 0.14f));
            Material olive = Paint(new Color(0.42f, 0.48f, 0.32f));
            Material[] soils =
            {
                Paint(new Color(0.36f, 0.50f, 0.20f)),  // cereal verde
                Paint(new Color(0.74f, 0.64f, 0.34f)),  // cereal maduro
                Paint(new Color(0.45f, 0.34f, 0.22f)),  // barbecho arado
                Paint(new Color(0.30f, 0.42f, 0.18f)),  // alfalfa
            };
            Material furrow = Paint(new Color(0.38f, 0.29f, 0.19f));
            System.Func<float, float, Vector3> at = (x, z) => new Vector3(x, Shapes.TerrainHeight(w, h, x, z, 7), z);
            System.Func<float, float, bool> inside = (x, z) => x > -10f && x < w + 10f && z > -10f && z < h + 10f;
            // Parcelas: teselas de 2,5 m que siguen la loma, con surcos en el barbecho y cepas o olivos en algunas.
            for (int f = 0; f < 240; f++)
            {
                float cx = Rand(-230f, w + 230f), cz = Rand(-200f, h + 200f);
                float fw = Rand(18f, 46f), fd = Rand(12f, 30f), turn = Rand(-25f, 25f);
                Quaternion q = Quaternion.Euler(0f, turn, 0f);
                int kind = f % 6;
                Material soil = soils[kind % soils.Length];
                bool clash = false;
                for (float u = -fw / 2f; u <= fw / 2f && !clash; u += fw / 4f)
                    for (float v = -fd / 2f; v <= fd / 2f && !clash; v += fd / 4f)
                    {
                        Vector3 p = new Vector3(cx, 0f, cz) + q * new Vector3(u, 0f, v);
                        if (inside(p.x, p.z)) clash = true;
                    }
                if (clash) continue;
                for (float u = -fw / 2f; u < fw / 2f; u += 2.5f)
                    for (float v = -fd / 2f; v < fd / 2f; v += 2.5f)
                    {
                        Vector3 p = new Vector3(cx, 0f, cz) + q * new Vector3(u + 1.25f, 0f, v + 1.25f);
                        Vector3 g = at(p.x, p.z);
                        Static(Shapes.Cube, g + Vector3.up * 0.01f, q, new Vector3(2.7f, 0.05f, 2.7f), soil);
                        if (kind == 2) Static(Shapes.Cube, g + Vector3.up * 0.09f, q, new Vector3(2.6f, 0.06f, 0.35f), furrow);
                        if (kind == 4 && Mathf.Repeat(u, 5f) < 2.5f && Mathf.Repeat(v, 5f) < 2.5f)
                        {
                            Static(Shapes.Hex, g + Vector3.up * 0.7f, Quaternion.identity, new Vector3(0.22f, 1.4f, 0.22f), trunk);
                            Static(Shapes.Ico, g + Vector3.up * 1.7f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(2.2f, 1.4f, 2.2f), olive);
                        }
                        else if (kind == 5)
                            Static(Shapes.Cube, g + Vector3.up * 0.35f, q, new Vector3(2.4f, 0.6f, 0.45f), crown);
                    }
            }
            // Bosquetes: grupos apretados de encinas con algún ciprés, pino o chopo.
            for (int c = 0; c < 320; c++)
            {
                float cx = Rand(-300f, w + 300f), cz = Rand(-280f, h + 280f);
                if (inside(cx, cz)) continue;
                int n = Mathf.RoundToInt(Rand(6f, 18f));
                for (int i = 0; i < n; i++)
                {
                    float x = cx + Rand(-14f, 14f), z = cz + Rand(-14f, 14f);
                    if (inside(x, z)) continue;
                    float r = (float)random.NextDouble();
                    CampoTree(at(x, z), r < 0.68f ? 0 : r < 0.8f ? 2 : r < 0.9f ? 3 : 1, Rand(0.8f, 1.4f));
                }
            }
            // Árboles sueltos por las lomas.
            for (int i = 0; i < 1300; i++)
            {
                float x = Rand(-300f, w + 300f), z = Rand(-280f, h + 280f);
                if (inside(x, z)) continue;
                CampoTree(at(x, z), random.NextDouble() < 0.6 ? 0 : 4, Rand(0.8f, 1.3f));
            }
            // Tramos sueltos de 40 a 70 m con huecos entre ellos: una fila corrida parecía una tapia.
            for (float x = -60f; x < w + 60f; x += 7f)
                for (int side = 0; side < 2; side++)
                {
                    if (Mathf.Repeat(x + side * 55f, 110f) > 60f) continue;
                    float z = (side == 0 ? -16f : h + 16f) + Rand(-1.5f, 1.5f);
                    Vector3 g = at(x, z);
                    CampoTree(g, 1, Rand(0.85f, 1.15f));
                }
        }

        private bool IsGaleriaMap()
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Kind.StartsWith(GaleriaPrefix)) return true;
            return false;
        }

        private void GaleriaBuildings()
        {
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix) && !d.Kind.StartsWith(DecoradoPrefix)) continue;
                string clave = d.Kind.Substring(GaleriaPrefix.Length);
                GameObject prefab = GaleriaModel(clave);
                if (prefab == null) continue;
                GameObject holder = new GameObject("Edificio (" + clave + ")");
                holder.transform.SetParent(root.transform, false);
                GameObject m = Instantiate(prefab, holder.transform);
                m.transform.localPosition = Vector3.zero;
                // El núcleo invierte y (ToWorld): un giro antihorario en el plano es horario en Unity.
                holder.transform.localRotation = Quaternion.Euler(0f, (float)d.Turn, 0f);
                Bounds b;
                if (!GaleriaBounds(holder, out b)) { Destroy(holder); continue; }
                double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
                // Se apoya en el punto más bajo de la huella para que no quede flotando en una pendiente.
                float suelo = Mathf.Min(Mathf.Min(session.ToWorld(d.X0, d.Y0).y, session.ToWorld(d.X1, d.Y1).y),
                    Mathf.Min(session.ToWorld(d.X0, d.Y1).y, session.ToWorld(d.X1, d.Y0).y));
                Vector3 centro = session.ToWorld(cx, cy);
                // Las piezas sueltas de un kit (acequias, andén, puente) bajan del suelo de Blender: se hunden como
                // mucho 15 cm, para que el cauce no quede encima del terreno como un cajón ni desaparezca bajo él.
                float apoyo = b.min.y;
                if (clave.IndexOf('#') >= 0) apoyo = Mathf.Min(holder.transform.position.y, b.min.y + 0.15f);
                holder.transform.position += new Vector3(centro.x - b.center.x, suelo - apoyo, centro.z - b.center.z);
                foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        private static bool GaleriaBounds(GameObject g, out Bounds b)
        {
            b = new Bounds(g.transform.position, Vector3.zero);
            bool hay = false;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!hay) { b = r.bounds; hay = true; }
                else b.Encapsulate(r.bounds);
            }
            return hay;
        }
    }
}
