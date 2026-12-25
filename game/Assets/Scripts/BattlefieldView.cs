using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Dibuja el estado del núcleo en low-poly. Solo lee: nada de lo que hay aquí cambia la batalla.
    /// La geometría provisional se genera por código y puede incluir atrezo externo acreditado.
    /// </summary>
    public sealed partial class BattlefieldView : MonoBehaviour
    {
        /// <summary>Colores de bando para marcadores e interfaz.</summary>
        public static Color[] SideColor { get { return Look.Side; } }

        private sealed class Figure
        {
            public GameObject Root;
            public Transform Pose;
            public Transform Hips;
            public Transform Torso;
            public Transform ThighL, ThighR, ShinL, ShinR;
            public Transform Weapon;
            public Transform Head;
            /// <summary>Brazo derecho y brazo izquierdo: tramo superior, antebrazo y mano.</summary>
            public Transform[] Arms;
            public GunModel Gun;
            /// <summary>Pistola (F03-033), creada la primera vez que el soldado la saca; null si no la lleva.</summary>
            public GunModel Side;
            /// <summary>Modelo que se ve ahora: el arma larga o la pistola.</summary>
            public GunModel Showing;
            public bool ArmsVisible = true;
            public float Stride;
            public float Crouch;
            public float Prone;
            public float Raise;
            public float Run;
            public float Flinch;
            /// <summary>Instante (Time.time) del último lanzamiento de granada, para el gesto del brazo.</summary>
            public float ThrowAt = -10f;
            /// <summary>Modelo de Blender animado que se ve en lugar de los cubos; null si se usan los cubos.</summary>
            public FiguraAnimada Animated;
            /// <summary>Brazos en alto de la figura de cubos: 0 a 1.</summary>
            public float HandsUp;
            /// <summary>Ya ha soltado el arma en esta rendición.</summary>
            public bool Yielded;
        }

        private sealed class Effect
        {
            public GameObject Item;
            public float Born;
            public float Until;
            public float Grow;
            public Vector3 Size;
            public Vector3 Drift;
            /// <summary>Gravedad (m/s²) de un escombro; con ella el objeto vuela, gira y reposa en el suelo.</summary>
            public float Fall;
            /// <summary>Altura del suelo donde reposa el escombro.</summary>
            public float Floor;
            public Vector3 Spin;
            public bool Billboard;
        }

        private const int HatAdrian = 0, HatGorrillo = 1, HatCap = 2, HatTrubia = 3, HatBoina = 4;

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly List<Effect> effects = new List<Effect>();
        private readonly List<(int SoldierId, GameObject Model)> fallen = new List<(int SoldierId, GameObject Model)>();
        private Transform[] aidCrates;
        /// <summary>Revisión 5: caja de munición del Apoyo, una por soldado como la de curas.</summary>
        private Transform[] ammoCrates;
        private readonly Dictionary<Material, List<CombineInstance>> batches = new Dictionary<Material, List<CombineInstance>>();
        private GameSession session;
        private GameObject root;
        private Figure[] figures;
        private GameObject[][] flags;
        private Material baseMaterial;
        private Material ground;
        private Material plaster;
        private Material stone;
        private Material tiles;
        private Material road;
        private Material burlap;
        private Material wood;
        private Material leaves;
        private Material dryGrass;
        private Material skybox;
        private Material square;
        private Material innerPlaster;
        private Material tileFloor;
        private Mesh crateMesh;
        private Material crateMaterial;
        private Material belchitePlaster;
        private Material belchitePaving;
        private Material fieldPropsMaterial;
        private readonly Dictionary<string, Material> civicSigns = new Dictionary<string, Material>();
        private Mesh civicSignMesh;
        /// <summary>Tramos del camino principal en coordenadas de Unity: pares a, b.</summary>
        private readonly List<Vector3> streets = new List<Vector3>();
        private sealed class FrontHouse
        {
            public Vector3 Center;
            public float Sx, Sz;
            /// <summary>Dirección horizontal desde la casa hacia el camino o la plaza más cercanos.</summary>
            public Vector3 Toward;
        }
        private readonly List<FrontHouse> frontHouses = new List<FrontHouse>();
        private Light sun;
        private Transform[] grenades;
        private float[] grenadeSmoke;
        private const int GrenadePool = 8;
        private bool listening;
        private System.Random random;

        // ---- materiales y texturas --------------------------------------------

        private Material Base()
        {
            if (baseMaterial != null) return baseMaterial;
            // Se parte del material de una primitiva: siempre existe, también en la build.
            GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = new Material(probe.GetComponent<Renderer>().sharedMaterial);
            Destroy(probe);
            baseMaterial.SetFloat("_Glossiness", 0.06f);
            baseMaterial.SetFloat("_Metallic", 0f);
            return baseMaterial;
        }

        public Material Paint(Color color)
        {
            Material m;
            if (!materials.TryGetValue(color, out m))
            {
                m = new Material(Base());
                m.color = color;
                m.enableInstancing = true;
                materials[color] = m;
            }
            return m;
        }

        private readonly Dictionary<int, Material> gunMaterials = new Dictionary<int, Material>();
        private readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();

        /// <summary>
        /// Materiales de las armas: 0 madera aceitada, 1 acero pavonado, 2 piezas oscuras, 3 latón.
        /// La madera cambia un poco de un modelo a otro.
        /// </summary>
        public Material GunMaterial(int part, int model)
        {
            int key = part == 0 ? model : 100 + part;
            Material m;
            if (gunMaterials.TryGetValue(key, out m)) return m;
            m = new Material(Base());
            m.enableInstancing = true;
            switch (part)
            {
                case 0:
                    Color[] woods = { new Color(0.42f, 0.25f, 0.13f), new Color(0.5f, 0.33f, 0.17f), new Color(0.38f, 0.24f, 0.14f), new Color(0.46f, 0.29f, 0.15f), new Color(0.55f, 0.36f, 0.2f), new Color(0.33f, 0.2f, 0.11f) };
                    Texture2D grain = Resources.Load<Texture2D>("PolyHavenGunstock");
                    m.mainTexture = grain;
                    Color tint = woods[model % woods.Length];
                    m.color = grain == null ? tint : Color.Lerp(tint, Color.white, 0.72f);
                    m.SetFloat("_Glossiness", 0.32f);
                    break;
                case 1:
                    m.color = new Color(0.17f, 0.18f, 0.2f);
                    m.SetFloat("_Glossiness", 0.55f);
                    m.SetFloat("_Metallic", 0.65f);
                    break;
                case 2:
                    m.color = new Color(0.09f, 0.09f, 0.1f);
                    m.SetFloat("_Glossiness", 0.35f);
                    m.SetFloat("_Metallic", 0.5f);
                    break;
                default:
                    m.color = new Color(0.78f, 0.6f, 0.3f);
                    m.SetFloat("_Glossiness", 0.6f);
                    m.SetFloat("_Metallic", 0.8f);
                    break;
            }
            gunMaterials[key] = m;
            return m;
        }

        /// <summary>Material que brilla por sí mismo: fogonazos y trazadores.</summary>
        public Material Glow(Color color)
        {
            Material m;
            if (glows.TryGetValue(color, out m)) return m;
            m = new Material(Base());
            m.color = color;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 2.2f);
            m.enableInstancing = true;
            glows[color] = m;
            return m;
        }

        // ---- ambiente -----------------------------------------------------------

        private Transform[] birds;
        private float[] birdPhase;

        /// <summary>Motas de polvo que flotan cerca de la cámara y pájaros que planean a lo lejos.</summary>
        private void Ambient(float dt)
        {
            Camera cam = Camera.main;
            if (cam == null || root == null) return;
            if (birds == null || birds[0] == null)
            {
                birds = new Transform[7];
                birdPhase = new float[birds.Length];
                Material feather = Paint(new Color(0.12f, 0.11f, 0.1f));
                for (int i = 0; i < birds.Length; i++)
                {
                    birds[i] = Pivot("Pájaro", root.transform, Vector3.zero);
                    Part(Shapes.Ala, birds[i], Vector3.zero, new Vector3(0.62f, 1f, 0.24f), feather).name = "Ala";
                    Part(Shapes.Ala, birds[i], Vector3.zero, new Vector3(-0.62f, 1f, 0.24f), feather).name = "Ala";
                    Part(Shapes.Redondo, birds[i], Vector3.zero, new Vector3(0.1f, 0.09f, 0.42f), feather);
                    Part(Shapes.Ala, birds[i], new Vector3(0f, 0f, -0.2f), new Vector3(0.1f, 1f, 0.3f), feather);
                    Part(Shapes.Ala, birds[i], new Vector3(0f, 0f, -0.2f), new Vector3(-0.1f, 1f, 0.3f), feather);
                    birdPhase[i] = i * 0.9f;
                }
            }
            Vector3 eye = cam.transform.position;
            float time = Time.time;
            // El polvo en suspensión son láminas blandas con el humo: antes eran cubos y se veían como cuadrados flotando.
            if (Time.deltaTime > 0f && Random.value < Time.deltaTime * 3f)
                if (particles != null) particles.Nube(eye + cam.transform.forward * Random.Range(3f, 9f) + Random.insideUnitSphere * 3f, new Vector3(0.15f, 0.03f, 0.05f), 5f, 0.35f, 0.9f, new Color(0.8f, 0.76f, 0.68f), 0.035f);
            World world = session.Sim.World;
            Vector3 center = new Vector3((float)world.Width / 2f, 0f, (float)world.Height / 2f);
            for (int i = 0; i < birds.Length; i++)
            {
                float angle = time * 0.08f + birdPhase[i];
                float radius = 90f + i * 9f;
                Vector3 at = center + new Vector3(Mathf.Cos(angle) * radius, 38f + i * 3f + Mathf.Sin(time * 0.3f + i) * 2f, Mathf.Sin(angle) * radius);
                Vector3 ahead = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                birds[i].position = at;
                birds[i].rotation = Quaternion.LookRotation(ahead);
                float flap = Mathf.Sin(time * 6f + i) > 0.6f ? Mathf.Sin(time * 14f + i) * 25f : 4f;
                birds[i].localScale = Vector3.one * 1.2f;
                int wing = 0;
                foreach (Renderer r in birds[i].GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name != "Ala") continue;
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, wing == 0 ? flap : -flap);
                    wing++;
                }
            }
        }

        /// <summary>Textura de ruido entre dos colores, con motas. Se repite sin costuras visibles.</summary>
        private Material Textured(string name, Color a, Color b, float scale, float speckle, int seed)
        {
            const int size = 128;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            System.Random r = new System.Random(seed);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Ruido periódico: se muestrea sobre un toro para que cada borde case con el opuesto.
                    float u = x / (float)size * Mathf.PI * 2f;
                    float v = y / (float)size * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(seed + Mathf.Cos(u) * scale, seed + Mathf.Sin(u) * scale + Mathf.Cos(v) * scale) * 0.6f
                            + Mathf.PerlinNoise(seed * 2f + Mathf.Sin(v) * scale * 2f, Mathf.Cos(u) * scale * 2f) * 0.4f;
                    Color c = Color.Lerp(a, b, Mathf.Clamp01(n * 1.4f - 0.2f));
                    float mote = (float)r.NextDouble();
                    if (mote < speckle) c = c * 0.82f;
                    else if (mote > 1f - speckle) c = Color.Lerp(c, Color.white, 0.12f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }
            t.SetPixels(pixels);
            t.Apply(true);
            Material m = new Material(Base());
            m.name = name;
            m.mainTexture = t;
            m.color = Color.white;
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Tejas árabes en hileras, de barro cocido.</summary>
        private Material Tiles()
        {
            const int size = 64;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float row = (y % 16) / 16f;
                    int shift = (y / 16) % 2 == 0 ? 0 : 8;
                    float col = ((x + shift) % 16) / 16f;
                    float shade = 0.75f + 0.25f * Mathf.Sin(col * Mathf.PI) - row * 0.18f;
                    float n = Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.15f;
                    pixels[y * size + x] = new Color(0.62f * shade + n, 0.32f * shade + n * 0.5f, 0.2f * shade, 1f);
                }
            }
            t.SetPixels(pixels);
            t.Apply(true);
            Material m = new Material(Base());
            m.name = "Tejas";
            m.mainTexture = t;
            m.color = Color.white;
            return m;
        }

        private void PrepareMaterials()
        {
            if (ground != null) return;
            ground = Textured("Tierra pisada", new Color(0.56f, 0.46f, 0.32f), new Color(0.66f, 0.6f, 0.42f), 1.6f, 0.08f, 11);
            dryGrass = Textured("Pasto seco", new Color(0.55f, 0.5f, 0.3f), new Color(0.42f, 0.42f, 0.25f), 2.2f, 0.1f, 23);
            plaster = Textured("Encalado", new Color(0.86f, 0.82f, 0.72f), new Color(0.75f, 0.68f, 0.56f), 3f, 0.03f, 31);
            stone = Textured("Mampostería", new Color(0.58f, 0.53f, 0.45f), new Color(0.45f, 0.4f, 0.34f), 5f, 0.2f, 47);
            road = Textured("Camino", new Color(0.76f, 0.66f, 0.48f), new Color(0.67f, 0.58f, 0.41f), 4f, 0.15f, 53);
            square = Textured("Plaza apisonada", new Color(0.8f, 0.74f, 0.6f), new Color(0.71f, 0.66f, 0.53f), 5f, 0.2f, 97);
            burlap = Textured("Arpillera", new Color(0.62f, 0.55f, 0.4f), new Color(0.5f, 0.44f, 0.31f), 6f, 0.25f, 61);
            wood = ImportedSurface("Tablas envejecidas", "PolyHavenTimber", new Color(0.75f, 0.68f, 0.58f))
                ?? Textured("Madera", new Color(0.42f, 0.3f, 0.18f), new Color(0.33f, 0.23f, 0.14f), 8f, 0.1f, 71);
            leaves = Textured("Hojas de olivo", new Color(0.4f, 0.44f, 0.3f), new Color(0.3f, 0.35f, 0.24f), 6f, 0.2f, 83);
            innerPlaster = Textured("Encalado interior", new Color(0.7f, 0.66f, 0.58f), new Color(0.6f, 0.55f, 0.47f), 3f, 0.06f, 37);
            tileFloor = Textured("Baldosa de barro", new Color(0.58f, 0.37f, 0.25f), new Color(0.5f, 0.31f, 0.21f), 4f, 0.12f, 89);
            tiles = Tiles();
        }

        internal Material ImportedSurface(string name, string resource, Color tint)
        {
            Texture2D texture = Resources.Load<Texture2D>(resource);
            if (texture == null) return null;
            Material surface = new Material(Base());
            surface.name = name;
            surface.mainTexture = texture;
            surface.color = tint;
            surface.enableInstancing = true;
            return surface;
        }

        // ---- piezas -----------------------------------------------------------

        /// <summary>Pieza animada: un objeto con malla propia, sin colisiones (son del núcleo).</summary>
        private Transform Part(Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = new GameObject(mesh.name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 position)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent, false);
            p.transform.localPosition = position;
            return p.transform;
        }

        /// <summary>Caja suelta con un color. La usa el arma en primera persona.</summary>
        public Renderer Box(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            return Part(Shapes.Cube, parent, position, scale, Paint(color)).GetComponent<Renderer>();
        }

        /// <summary>Pieza estática: se acumula y al final se funde con las demás de su material.</summary>
        private void Static(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            if (mapaSencillo && ReferenceEquals(mesh, Shapes.Ico) && ApuntaFollaje(position, rotation, scale, material))
            {
                if (scale.x > 1.4f && scale.y > 1f) ApuntaCopa(position, scale);
                return;
            }
            if (ApuntaPalo(mesh, position, rotation, scale, material)) return;
            List<CombineInstance> list;
            if (!batches.TryGetValue(material, out list))
            {
                list = new List<CombineInstance>();
                batches[material] = list;
            }
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
            // Las copas son icosaedros de más de metro y medio; lo mayor de 12 m es monte del horizonte.
            if (scale.x > 1.4f && scale.x < 12f && scale.y > 1f && ReferenceEquals(mesh, Shapes.Ico)) ApuntaCopa(position, scale);
        }

        /// <summary>Una malla por material: cientos de piezas en unas pocas llamadas de dibujo.</summary>
        private void Flush()
        {
            foreach (KeyValuePair<Material, List<CombineInstance>> pair in batches)
            {
                // Por trozos: lo que queda a la espalda no se dibuja.
                Dictionary<Vector2Int, List<CombineInstance>> trozos = new Dictionary<Vector2Int, List<CombineInstance>>();
                foreach (CombineInstance pieza in pair.Value)
                {
                    Vector3 c = pieza.transform.MultiplyPoint3x4(pieza.mesh.bounds.center);
                    Vector2Int k = mapaSencillo && !SinTrozos && pair.Value.Count > 12 ? new Vector2Int(Mathf.FloorToInt(c.x / TrozoLado), Mathf.FloorToInt(c.z / TrozoLado)) : Vector2Int.zero;
                    List<CombineInstance> l;
                    if (!trozos.TryGetValue(k, out l)) trozos[k] = l = new List<CombineInstance>();
                    l.Add(pieza);
                }
                foreach (List<CombineInstance> trozo in trozos.Values)
                {
                    Mesh combined = new Mesh();
                    combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    combined.CombineMeshes(trozo.ToArray(), true, true);
                    WorldUv(combined, TileOf(pair.Key));
                    combined.RecalculateBounds();
                    GameObject holder = new GameObject("Escenario: " + pair.Key.name);
                    holder.transform.SetParent(root.transform, false);
                    holder.AddComponent<MeshFilter>().sharedMesh = combined;
                    holder.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
                }
            }
            batches.Clear();
        }

        /// <summary>Metros que ocupa una repetición de la textura de cada material.</summary>
        private float TileOf(Material m)
        {
            if (m == warmStucco || m == vegaAdobe) return 2.5f;
            if (m == belchitePlaster || m == vegaLime || vegaTones.ContainsValue(m)) return 2.3f;
            if (m == belchitePaving) return 2.4f;
            if (m == ground) return 7f;
            if (m == road) return 4f;
            if (m == plaster || m == innerPlaster || m == warmStucco) return m == warmStucco ? 2.3f : 3f;
            if (m == oldTimber) return 1.5f;
            if (m == tileFloor) return 0.8f;
            if (m == stone) return 1.6f;
            if (m == vegaTiles && m != tiles) return 4f;
            if (m == tiles) return 1.2f;
            if (m == burlap) return 0.6f;
            if (m == wood) return 1.5f;
            if (m == leaves) return 1.5f;
            return 2f;
        }

        /// <summary>Coordenadas de textura en metros, según hacia dónde mira cada cara: nada se estira.</summary>
        private static void WorldUv(Mesh mesh, float tile)
        {
            Vector3[] v = mesh.vertices;
            Vector3[] n = mesh.normals;
            Vector2[] uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float ax = Mathf.Abs(n[i].x);
                float ay = Mathf.Abs(n[i].y);
                float az = Mathf.Abs(n[i].z);
                if (ay >= ax && ay >= az) uv[i] = new Vector2(v[i].x / tile, v[i].z / tile);
                else if (ax >= az) uv[i] = new Vector2(v[i].z / tile, v[i].y / tile);
                else uv[i] = new Vector2(v[i].x / tile, v[i].y / tile);
            }
            mesh.uv = uv;
        }

        /// <summary>Manchas de tierra de 5 a 14 m a lo largo del perímetro, a distintas distancias, y matas
        /// de pasto que entran en la tierra: el campo acaba en un contorno quebrado, sin esquinas rectas.</summary>
        private void FrayedEdge(float w, float h)
        {
            float perimeter = 2f * (w + h);
            for (float d = 0f; d < perimeter; d += Rand(4f, 7f))
            {
                Vector3 edge;
                Vector3 outward;
                if (d < w) { edge = new Vector3(d, 0f, 0f); outward = -Vector3.forward; }
                else if (d < w + h) { edge = new Vector3(w, 0f, d - w); outward = Vector3.right; }
                else if (d < 2f * w + h) { edge = new Vector3(2f * w + h - d, 0f, h); outward = Vector3.forward; }
                else { edge = new Vector3(0f, 0f, perimeter - d); outward = -Vector3.right; }
                Vector3 at = edge + outward * Rand(-1f, 6f);
                Static(Shapes.Disc, at + Vector3.up * -0.045f, Quaternion.Euler(0f, Rand(0f, 360f), 0f),
                    new Vector3(Rand(5f, 14f), 0.1f, Rand(4f, 9f)), ground);
                // Un salpicón más pequeño, algo más fuera, para que el contorno no sea una línea de discos.
                if (random.NextDouble() < 0.55)
                    Static(Shapes.Disc, edge + outward * Rand(6f, 11f) + Vector3.up * -0.05f, Quaternion.Euler(0f, Rand(0f, 360f), 0f),
                        new Vector3(Rand(2f, 5f), 0.1f, Rand(2f, 4f)), ground);
            }
        }

        private float Rand(float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        // ---- montaje ----------------------------------------------------------

        public void Build(GameSession owner)
        {
            session = owner;
            Clear();
            PrepareMaterials();
            root = new GameObject("Campo de batalla");
            if (!listening) session.Happened += OnEvent;
            listening = true;
            World world = session.Sim.World;
            random = new System.Random(world.Obstacles.Length * 7919 + (int)world.Width);
            float w = (float)world.Width;
            float h = (float)world.Height;
            bool belchite = session.Scenario.Name.StartsWith("Belchite - sector provisional", System.StringComparison.Ordinal);
            bool vega = GameSession.MainVillage(session.Scenario);
            bool mediterranean = GameSession.MediterraneanVillage(session.Scenario);
            bool village = vega || session.Scenario.Name.StartsWith("Pueblo de pruebas", System.StringComparison.Ordinal);
            vegaPalette = vega || mediterranean;
            flatRange = IsFlatRange(session.Scenario);
            if (vega) VegaMaterials();
            if (belchite || village)
            {
                if (belchitePlaster == null) belchitePlaster = ImportedSurface("Cal envejecida", "Belchite/PolyHavenPlaster", new Color(0.98f, 0.94f, 0.88f));
                if (belchitePaving == null) belchitePaving = ImportedSurface("Adoquín de la plaza", "Belchite/PolyHavenCobbles", new Color(0.90f, 0.87f, 0.80f));
            }

            Sky();
            valle = null;
            bosque = null;
            praderaComun = mapaSencillo = false;
            copetes.Clear();
            if (IsPuebloReal(world))
            {
                PuebloReal(world);
                galeriaMap = true;
                flags = new GameObject[world.Sectors.Length][];
                for (int i = 0; i < world.Sectors.Length; i++) Flagpole(i, world.Sectors[i]);
                FinishBuild(world);
                return;
            }
            GameObject land = new GameObject("Terreno");
            land.transform.SetParent(root.transform, false);
            Mesh terrain = world.Mesas.Length == 0 ? Shapes.Terrain(w, h, TerrainMargin, 9f, 7)
                : Shapes.Relief(world, TerrainMargin, mediterranean ? MediterraneanTerrainStep : (float)World.CellSize, 7);
            FindStream(world);
            CarveStream(terrain, w, h);
            land.AddComponent<MeshFilter>().sharedMesh = terrain;
            Alisa(terrain);
            LuzObra();
            Material suelo = mediterranean ? MediterraneanGround(terrain, world)
                : vega ? VegaGround(terrain, world)
                : IsGaleriaMap() ? CampoGround(terrain, world)
                : world.Mesas.Length == 0 ? dryGrass : ground;
            land.AddComponent<MeshRenderer>().sharedMaterial = suelo;
            PreparaPraderaComun(world, terrain, suelo);
            // Sin relieve se mantiene la losa original; con relieve, la malla es el suelo de todos los objetos.
            if (world.Mesas.Length == 0)
            {
                Static(Shapes.Cube, new Vector3(w / 2f, -0.04f, h / 2f), Quaternion.identity, new Vector3(w + 2f, 0.1f, h + 2f), ground);
                FrayedEdge(w, h);
            }
            galeriaMap = IsGaleriaMap();
            ScenarioDressing(world);
            bool importedLandscape = mediterranean && DrawRuralLandscape(world);
            bool importedVillage = importedLandscape && DrawMediterraneanVillage(world);
            if (importedVillage) DrawMediterraneanDetail(world);
            foreach (Obstacle water in world.Obstacles)
            {
                if (water.Water && stream.Count == 0) Water(water, mediterranean);
            }
            DrawStream(w);

            // La Vega tiene su propio trazado (calles mayores, callejones y caminos); los demás, un camino por los sectores.
            if (vega) VegaRoadsAndFields();
            else if (mediterranean) DrawMediterraneanStreets(world);
            // L0-01: el campo de pruebas no lleva camino entre sectores.
            // Los mapas con edificios de la galería traen su trazado: se dibujan sus calles, no un camino por los sectores.
            else if (!flatRange && HasGaleriaStreets(world)) GaleriaStreets(world);
            else if (!flatRange) Roads(world);
            if (vega) VegaSectorSurfaces(world);
            // En los mapas de la galería la bandera se planta en el suelo del pueblo, sin disco ni mojones.
            else if (!importedVillage && !galeriaMap) CaptureZones(world, belchite || village ? belchitePaving : null);
            List<Obstacle> houseWalls = new List<Obstacle>();
            foreach (House hs in world.Houses) houseWalls.AddRange(hs.Walls());
            foreach (Obstacle o in world.Obstacles)
            {
                // Paredes sacadas de los modelos de la galería: las dibuja el propio modelo.
                if (o.Unseen) continue;
                // Los muros de las casas huecas se dibujan con House(): la misma planta que el núcleo.
                if (o.Tall && IsHouseWall(o, houseWalls)) continue;
                // P3: la escalera, la cadiera y la fuente vienen con su pieza de Blender.
                if (DrawnByAragonese(o)) continue;
                // Edificios de la galería: su modelo de Blender va encima de la huella (BattlefieldView.Galeria).
                if (DrawnByGaleria(o)) continue;
                // Tapias de corral de los mapas de la galería (BattlefieldView.Campo).
                if (galeriaMap && System.Math.Min(o.X1 - o.X0, o.Y1 - o.Y0) < 1.0) { CampoTapia(o); continue; }
                // L0-01: muro, parapeto, escalón y ventana de medidas fijas (BattlefieldView.FlatRange).
                if (flatRange && DrawnByFlatRange(o)) continue;
                // Las barricadas tienen su propio objeto (BuildBarricades): no son una tapia estática.
                if (IsBarricadeBody(world, o)) continue;
                // F03-034: los sacos del Ingeniero también tienen el suyo (BuildSandbags): aparecen al levantarlos.
                if (IsSandbagBody(world, o)) continue;
                // Revisión 5: muros y vallas destructibles, con sus variantes por estado (BuildBreakables).
                if (IsBreakableBody(world, o)) continue;
                // El agua se dibuja aparte, con sus pasos recortados por el núcleo.
                if (o.Water) continue;
                if (importedVillage && IsMediterraneanFootprint(o)) continue;
                if (importedLandscape && ruralFootprints.Contains(MediterraneanFootprint(o))) continue;
                if (mediterranean && o.Tall && System.Math.Min(o.X1 - o.X0, o.Y1 - o.Y0) < 1.5)
                {
                    DrawMediterraneanWall(o);
                    continue;
                }
                double cx = (o.X0 + o.X1) / 2.0, cy = (o.Y0 + o.Y1) / 2.0;
                // El campanario de la Vega es un 'wall' con ropaje 'tall': lo dibuja VegaChurch sobre esa huella.
                if (vega && o.Tall && VegaBody(o, "tall")) continue;
                if (vega && !o.Tall && VegaBody(o, "well"))
                    VegaWell(o);
                else if (vega && !o.Tall && VegaCoverProp(world, o))
                    continue;
                else if (o.Tall && !belchite && DressingAt(cx, cy, "chapel"))
                    Church(session.ToWorld(cx, cy), (float)(o.X1 - o.X0), (float)(o.Y1 - o.Y0));
                else if (o.Tall && ((vega && LandmarkAt(cx, cy) == "Iglesia")
                    || (village && o.X0 == 74 && o.Y0 == 70 && o.X1 == 90 && o.Y1 == 90)))
                    Church(session.ToWorld(cx, cy), (float)(o.X1 - o.X0), (float)(o.Y1 - o.Y0));
                else if (o.Tall && belchite) BelchiteBuilding(o);
                else if (o.Tall && !SolidDressingAt(cx, cy)) Building(o, village ? belchitePlaster : null);
                else if (!o.Tall && !SolidDressingAt(cx, cy)) Cover(o);
            }
            GaleriaBuildings();
            Countryside(w, h);
            if (galeriaMap)
            {
                GaleriaCountryside(w, h);
                CampoGreenery(world);
            }
            // Campos, bosquetes e hileras de árboles hasta el horizonte también alrededor de la Vega.
            else if (vega) GaleriaCountryside(w, h);
            // L0-01: el campo de pruebas queda despejado, sin matorral, cráteres ni ropa tendida.
            if (!flatRange) Scrub(world);
            if (!mediterranean && !flatRange)
            {
                Dressing(world);
                if (!vega) Cobbles(world);
                Laundry();
            }
            flags = new GameObject[world.Sectors.Length][];
            for (int i = 0; i < world.Sectors.Length; i++) Flagpole(i, world.Sectors[i]);
            // En la Vega: cal en las casas, revoco pétreo en la Plaza y sillería en la iglesia.
            Material houseExterior = belchite || village ? (belchitePlaster ?? plaster) : plaster;
            Mesh bench = LoadPropMesh("KenneyBench");
            Mesh cupboard = LoadPropMesh("KenneyCupboard");
            Mesh table = village ? LoadPropMesh("KenneyTable") : null;
            foreach (House hs in world.Houses)
            {
                if (AragoneseHouse(hs)) continue;
                string role = vega ? LandmarkAt((hs.X0 + hs.X1) / 2.0, (hs.Y0 + hs.Y1) / 2.0) : "";
                Material exterior = vega ? VegaFacade(hs, role) : houseExterior;
                bool furnish = !vega || (role.Length == 0 && hs.Doors.Length > 0 && !VegaHasPassage(world, hs));
                Material floor = vega ? VegaInteriorFloor(role) : tileFloor;
                BuildHouse(hs, exterior, floor, bench, cupboard, vega ? null : table, furnish, !vega);
                if (vega)
                {
                    houseLevel = HouseLevel(hs);
                    VegaHouseDetails(hs, role);
                    houseLevel = float.NaN;
                }
            }
            if (village)
            {
                if (!vega) PlaceVillageProps(world, table != null);
                PlaceCivicInteriors(world, bench, table, vega);
                if (vega)
                {
                    TownDressing(world, VegaProps, session.Scenario.Mirror);
                    VegaLandscape(world);
                    VegaInteriorDetails(world, table, bench);
                }
            }
            if (village && bench != null)
            {
                Quaternion alongWall = Quaternion.Euler(0f, 90f, 0f);
                Vector3 benchSize = new Vector3(1.7f, 0.62f, 0.36f);
                // En la Vega, el primero queda fuera de la Ronda y de la cobertura del patio.
                if (!vega || VegaFurnitureFits(world, 102.5, 82.6, 0.36, 1.7))
                    Static(bench, session.ToWorld(vega ? 102.5 : 111.2, vega ? 82.6 : 88.4), alongWall, benchSize, wood);
                if (!vega || VegaFurnitureFits(world, 111, 67, 0.36, 1.7))
                    Static(bench, session.ToWorld(vega ? 111 : 128.8, vega ? 67 : 71.6), alongWall, benchSize, wood);
            }
            if (belchite) BelchitePatio();
            FinishBuild(world);
        }

        /// <summary>Lo común a todos los mapas: mallas agrupadas, piezas que cambian en la partida y soldados.</summary>
        private void FinishBuild(World world)
        {
            EmparejaArboles();
            Flush();
            BuildBarricades(world);
            BuildSandbags(world);
            BuildBreakables(world);
            if (!IsPuebloReal(world))
            {
                HazFollaje();
                VisteObra();
            }
            BuildTrucks(world);
            FiguraAnimada.Vista = this;

            figures = new Figure[session.Sim.Soldiers.Length];
            aidCrates = session.Sim.FieldKits ? new Transform[figures.Length] : null;
            ammoCrates = new Transform[figures.Length];
            foreach (Soldier s in session.Sim.Soldiers)
            {
                figures[s.Id] = IsTrainingTarget(s) ? CreateTrainingTarget(s) : CreateFigure(s);
            }
            BuildGrenadePool();
            BuildParticles();
            PonLoRoto(world);
            ApplyDistance();
        }

        public void Clear()
        {
            CierraZonas();
            OlvidaAcorazados();
            OlvidaModerno();
            if (root != null) Destroy(root);
            root = null;
            figures = null;
            aidCrates = null;
            ammoCrates = null;
            trucks = null;
            grenades = null;
            particles = null;
            barricades = null;
            effects.Clear();
            fallen.Clear();
            ClearPrisoners();
            batches.Clear();
            copas.Clear();
            streets.Clear();
            frontHouses.Clear();
        }

        private ReflectionProbe reflejoCielo;

        /// <summary>Luz de tarde neutra en la Vega; los otros mapas conservan su ambiente.</summary>
        private void Sky()
        {
            bool vega = vegaPalette;
            GameObject light = new GameObject("Sol");
            light.transform.SetParent(root.transform);
            // Sol bajo, casi blanco: sombras largas sin lavar la cal y la tierra de amarillo.
            light.transform.rotation = Quaternion.Euler(vega ? 34f : 42f, vega ? -38f : -32f, 0f);
            sun = light.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = vega ? new Color(1f, 0.95f, 0.86f) : new Color(1f, 0.97f, 0.92f);
            sun.intensity = vega ? 1f : 1.06f;
            sun.shadowStrength = vega ? 0.74f : 0.82f;
            RenderSettings.sun = sun;
            if (skybox == null)
            {
                Shader procedural = Resources.Load<Shader>("Grafica/Cielo");
                if (procedural != null)
                {
                    skybox = new Material(procedural);
                    skybox.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
                }
            }
            if (skybox != null) skybox.SetFloat("_Aren", 0f);
            Acabado.Cine = 0f;
            // Las nubes del cielo dan sombra en el campo, y lo que brilla refleja ese mismo cielo.
            Shader.SetGlobalTexture("_NubeRuido", Resources.Load<Texture2D>("Acabados/ruido"));
            Shader.SetGlobalVector("_Nublado", new Vector4(0.6f, 0.48f, 2f, 0f));
            GameObject espejo = new GameObject("Reflejo del cielo");
            espejo.transform.SetParent(root.transform);
            reflejoCielo = espejo.AddComponent<ReflectionProbe>();
            reflejoCielo.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            reflejoCielo.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            reflejoCielo.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            reflejoCielo.cullingMask = 0;
            reflejoCielo.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            reflejoCielo.resolution = 128;
            reflejoCielo.hdr = true;
            reflejoCielo.size = Vector3.one * 20000f;
            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
            Shader.SetGlobalFloat("_LuzFigura", 0.55f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.32f, 0.29f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = vega ? new Color(0.70f, 0.76f, 0.80f) : new Color(0.74f, 0.76f, 0.77f);
            RenderSettings.fogMode = FogMode.Linear;
        }

        /// <summary>La distancia de dibujado decide también hasta dónde llega la bruma. Lo llama la cámara.</summary>
        public void ApplyDistance()
        {
            RenderSettings.fogStartDistance = ViewDistance * 0.22f;
            RenderSettings.fogEndDistance = Horizon;
            if (brumaFin > 0f && brumaFin < Horizon)
            {
                RenderSettings.fogStartDistance = brumaFin * 0.04f;
                RenderSettings.fogEndDistance = brumaFin;
            }
            if (skybox != null)
            {
                // El horizonte del cielo se iguala con la bruma, para que montes y campos se fundan.
                skybox.SetColor("_GroundColor", RenderSettings.fogColor);
            }
            if (reflejoCielo != null) reflejoCielo.RenderProbe();
            // La resolución por defecto depende de la pantalla y se queda corta en Alta y Ultra.
            if (sun != null) sun.shadowCustomResolution = Prefs.Quality >= 3 ? 8192 : Prefs.Quality == 2 ? 4096 : -1;
            if (sun != null) sun.shadows = Prefs.Shadows == 0 ? LightShadows.None : Prefs.Shadows == 1 ? LightShadows.Hard : LightShadows.Soft;
        }

        /// <summary>Final de la bruma. En Alta y Ultra, el valle de Arén se ve hasta Berganuy: tan lejos solo hay suelo y casas.</summary>
        public float Horizon { get { return valle != null && Prefs.Quality >= 2 ? Mathf.Max(3900f, ViewDistance) : ViewDistance; } }

        /// <summary>Hasta dónde se ve: lo elegido en ajustes o más del doble si el mapa trae su valle, que son pocas piezas.</summary>
        public float ViewDistance { get { return valle != null ? Prefs.DrawDistance * 2.2f : Prefs.DrawDistance; } }

        public bool HasSky { get { return skybox != null; } }

        /// <summary>
        /// Camino de tierra que une los sectores por el eje en que más se separan: de oeste a este si se reparten en x
        /// (mapas abiertos) y de norte a sur si se reparten en y (calle principal del Pueblo). Sale por los bordes del mapa.
        /// </summary>
        private void Roads(World world)
        {
            streets.Clear();
            List<Vector3> points = new List<Vector3>();
            foreach (Sector s in world.Sectors) points.Add(session.ToWorld(s.X, s.Y));
            if (points.Count == 0) return;
            float minX = points[0].x, maxX = points[0].x, minZ = points[0].z, maxZ = points[0].z;
            foreach (Vector3 q in points)
            {
                minX = Mathf.Min(minX, q.x);
                maxX = Mathf.Max(maxX, q.x);
                minZ = Mathf.Min(minZ, q.z);
                maxZ = Mathf.Max(maxZ, q.z);
            }
            bool northSouth = maxZ - minZ > maxX - minX;
            if (northSouth)
            {
                points.Sort((a, b) => a.z.CompareTo(b.z));
                points.Insert(0, new Vector3(points[0].x, 0f, -6f));
                points.Add(new Vector3(points[points.Count - 1].x, 0f, (float)world.Height + 6f));
            }
            else
            {
                points.Sort((a, b) => a.x.CompareTo(b.x));
                points.Insert(0, new Vector3(-6f, 0f, points[0].z));
                points.Add(new Vector3((float)world.Width + 6f, 0f, points[points.Count - 1].z));
            }
            Material rut = De("tierra", new Color(0.5f, 0.41f, 0.3f));
            Material verge = De("tierra", new Color(0.46f, 0.38f, 0.27f));
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                streets.Add(a);
                streets.Add(b);
                Vector3 mid = (a + b) / 2f;
                mid.y += 0.015f;
                float length = Vector3.Distance(a, b);
                Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, 0f);
                Static(Shapes.Cube, mid, turn, new Vector3(6.4f, 0.04f, length + 4f), road);
                // Orillas pisoteadas y rodadas de carro, más oscuras.
                Static(Shapes.Cube, mid + turn * new Vector3(-3.05f, 0.006f, 0f), turn, new Vector3(0.5f, 0.04f, length + 4f), verge);
                Static(Shapes.Cube, mid + turn * new Vector3(3.05f, 0.006f, 0f), turn, new Vector3(0.5f, 0.04f, length + 4f), verge);
                Static(Shapes.Cube, mid + turn * new Vector3(-1.2f, 0.012f, 0f), turn, new Vector3(0.38f, 0.04f, length + 4f), rut);
                Static(Shapes.Cube, mid + turn * new Vector3(1.2f, 0.012f, 0f), turn, new Vector3(0.38f, 0.04f, length + 4f), rut);
            }
        }

        /// <summary>Tramo de calle o camino de tierra entre dos puntos del núcleo, con orillas; queda en 'streets'.</summary>
        private void Street(double ax, double ay, double bx, double by, float width, Material surface, Material verge)
        {
            Vector3 a = session.ToWorld(ax, ay);
            Vector3 b = session.ToWorld(bx, by);
            streets.Add(a);
            streets.Add(b);
            Vector3 mid = (a + b) / 2f;
            float length = Vector3.Distance(a, b);
            if (session.Sim.World.HasRelief)
            {
                Static(Shapes.Ribbon(session.Sim.World, ax, ay, bx, by, width, 0.015f), Vector3.zero, Quaternion.identity, Vector3.one, surface);
                return;
            }
            mid.y = 0.015f;
            Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, 0f);
            Static(Shapes.Cube, mid, turn, new Vector3(width, 0.04f, length + width * 0.6f), surface);
            Static(Shapes.Cube, mid + turn * new Vector3(-width / 2f + 0.2f, 0.006f, 0f), turn, new Vector3(0.4f, 0.04f, length + width * 0.6f), verge);
            Static(Shapes.Cube, mid + turn * new Vector3(width / 2f - 0.2f, 0.006f, 0f), turn, new Vector3(0.4f, 0.04f, length + width * 0.6f), verge);
        }

        /// <summary>
        /// Revisión 7: el tramo de la entrada a la Huerta se dibuja sobre los huecos reales.
        /// Las calzadas son solo imagen; las colisiones y rutas las decide el núcleo.
        /// </summary>
        private void VegaRoadsAndFields()
        {
            streets.Clear();
            Material verge = De("tierra", new Color(0.43f, 0.38f, 0.28f));
            Material path = Paint(new Color(0.57f, 0.50f, 0.38f));
            // La única fuente es el escenario: escena, plano y pruebas usan los mismos tramos.
            foreach (StreetSegment segment in session.Sim.World.Streets)
            {
                Material surface = segment.Kind == "plaza" ? square : segment.Kind == "path" ? path : road;
                // Los pasillos interiores quedarían bajo el suelo de la casa: los marca VegaRouteMarks.
                if (segment.Area == "interior") continue;
                if (segment.Kind == "road")
                    Static(Shapes.Ribbon(session.Sim.World, segment.Ax, segment.Ay, segment.Bx, segment.By,
                        (float)segment.Width + 0.55f, 0.007f), Vector3.zero, Quaternion.identity, Vector3.one, verge);
                Street(segment.Ax, segment.Ay, segment.Bx, segment.By, (float)segment.Width, surface, verge);
            }
            VegaRouteMarks(session.Sim.World);
        }

        /// <summary>
        /// Zona de captura de cada sector: disco de tierra apisonada más claro (a ras de suelo, 4,5 cm) del radio del sector
        /// del núcleo, con un borde de piedras y cal. Es solo visual: no tapa ni protege a nadie.
        /// </summary>
        private void CaptureZones(World world, Material plazaPaving)
        {
            Material chalk = Paint(new Color(0.92f, 0.9f, 0.83f));
            Material rim = Paint(new Color(0.5f, 0.47f, 0.41f));
            foreach (Sector s in world.Sectors)
            {
                Vector3 c = session.ToWorld(s.X, s.Y);
                float r = (float)s.Radius;
                Material surface = s.Name == "Plaza" && plazaPaving != null ? plazaPaving
                    : s.Name == "Era" ? De("tierra", new Color(0.74f, 0.66f, 0.45f))
                    : s.Name == "Huerta" ? De("tierra", new Color(0.33f, 0.25f, 0.17f))
                    : square;
                // El adoquín queda por encima de las rodadas del camino central.
                float depth = surface == plazaPaving ? 0.056f : 0.045f;
                Static(Shapes.Disc, c + Vector3.up * (depth / 2f), Quaternion.identity, new Vector3(r * 2f, depth, r * 2f), surface);
                int stones = Mathf.Max(16, Mathf.RoundToInt(Mathf.PI * 2f * r / 0.95f));
                for (int k = 0; k < stones; k++)
                {
                    float a = k * Mathf.PI * 2f / stones;
                    double px = s.X + Mathf.Cos(a) * (r - 0.2f);
                    double py = s.Y + Mathf.Sin(a) * (r - 0.2f);
                    if (px < 0 || py < 0 || px > world.Width || py > world.Height || world.Collides(px, py)) continue;
                    float yaw = Mathf.Atan2(-Mathf.Sin(a), -Mathf.Cos(a)) * Mathf.Rad2Deg;
                    bool white = k % 2 == 0;
                    Static(Shapes.Cube, session.ToWorld(px, py) + Vector3.up * 0.04f, Quaternion.Euler(0f, yaw, 0f), new Vector3(white ? 0.3f : 0.34f, 0.08f, white ? 0.62f : 0.5f), white ? chalk : rim);
                }
                if (s.Name == "Era") ThreshingFloor(world, s);
                else if (s.Name == "Huerta") Furrows(world, s);
            }
        }

        /// <summary>Era empedrada: anillo de losas y paja suelta. Todo a ras de suelo; se cruza sin tropezar.</summary>
        private void ThreshingFloor(World world, Sector s)
        {
            Material slab = Paint(new Color(0.6f, 0.57f, 0.5f));
            Material straw = Paint(new Color(0.86f, 0.76f, 0.48f));
            float r = (float)s.Radius;
            for (float ring = r * 0.35f; ring < r - 0.8f; ring += r * 0.3f)
            {
                int n = Mathf.Max(10, Mathf.RoundToInt(Mathf.PI * 2f * ring / 1.1f));
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    double px = s.X + Mathf.Cos(a) * ring, py = s.Y + Mathf.Sin(a) * ring;
                    if (world.Collides(px, py)) continue;
                    Static(Shapes.Cube, session.ToWorld(px, py) + Vector3.up * 0.05f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.9f, 0.03f, 0.5f), slab);
                }
            }
            for (int i = 0; i < 40; i++)
            {
                float a = Rand(0f, Mathf.PI * 2f);
                float d = Mathf.Sqrt(Rand(0f, 1f)) * r;
                double px = s.X + Mathf.Cos(a) * d, py = s.Y + Mathf.Sin(a) * d;
                if (world.Collides(px, py)) continue;
                Static(Shapes.Disc, session.ToWorld(px, py) + Vector3.up * 0.06f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.8f, 2.2f), 0.02f, Rand(0.5f, 1.2f)), straw);
            }
        }

        /// <summary>Huerta: surcos que siguen la pendiente y no fingen coberturas.</summary>
        private void Furrows(World world, Sector s)
        {
            Material ridge = De("tierra", new Color(0.42f, 0.31f, 0.2f));
            Material leaf = Paint(new Color(0.33f, 0.47f, 0.22f));
            float r = (float)s.Radius;
            for (float off = -r + 1f; off < r - 0.5f; off += 1.6f)
            {
                float half = Mathf.Sqrt(Mathf.Max(0f, r * r - off * off)) - 0.6f;
                if (half <= 0f) continue;
                Static(Shapes.Ribbon(world, s.X - half, s.Y + off, s.X + half, s.Y + off, 1.15f, 0.07f), Vector3.zero, Quaternion.identity, Vector3.one, ridge);
                for (float t = -half; t < half; t += 1.1f)
                {
                    double px = s.X + t, py = s.Y + off;
                    if (world.Collides(px, py)) continue;
                    Vector3 at = session.ToWorld(px, py);
                    if (random.NextDouble() < 0.7)
                        Static(Shapes.Ico, at + Vector3.up * 0.2f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(0.45f, 0.26f, 0.45f), leaf);
                }
            }
        }

        /// <summary>Distancia horizontal de un rectángulo a los tramos del camino y dirección hacia el punto más cercano.</summary>
        private float DistanceToStreet(Vector3 center, float sx, float sz, out Vector3 toward)
        {
            float best = float.MaxValue;
            toward = Vector3.zero;
            for (int i = 0; i + 1 < streets.Count; i += 2)
            {
                Vector3 a = streets[i];
                Vector3 b = streets[i + 1];
                int steps = Mathf.Max(1, (int)(Vector3.Distance(a, b) / 2f));
                for (int k = 0; k <= steps; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)steps);
                    float dx = Mathf.Max(0f, Mathf.Max(center.x - sx / 2f - p.x, p.x - center.x - sx / 2f));
                    float dz = Mathf.Max(0f, Mathf.Max(center.z - sz / 2f - p.z, p.z - center.z - sz / 2f));
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d >= best) continue;
                    best = d;
                    Vector3 v = p - center;
                    v.y = 0f;
                    // Hacia el lado en que el camino queda más lejos del centro: la fachada que da a la calle.
                    toward = Mathf.Abs(v.x) / Mathf.Max(0.01f, sx) >= Mathf.Abs(v.z) / Mathf.Max(0.01f, sz)
                        ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));
                }
            }
            return best;
        }

        /// <summary>La casa da al camino principal o a una plaza: a menos de 10,5 m del eje o dentro de un sector más 3 m.</summary>
        private bool FacesStreet(Vector3 center, float sx, float sz, out Vector3 toward)
        {
            bool near = DistanceToStreet(center, sx, sz, out toward) <= 10.5f;
            foreach (Sector q in session.Sim.World.Sectors)
            {
                Vector3 c = session.ToWorld(q.X, q.Y);
                float dx = Mathf.Max(0f, Mathf.Max(center.x - sx / 2f - c.x, c.x - center.x - sx / 2f));
                float dz = Mathf.Max(0f, Mathf.Max(center.z - sz / 2f - c.z, c.z - center.z - sz / 2f));
                if (Mathf.Sqrt(dx * dx + dz * dz) > (float)q.Radius + 3f) continue;
                if (!near)
                {
                    Vector3 v = c - center;
                    toward = Mathf.Abs(v.x) / Mathf.Max(0.01f, sx) >= Mathf.Abs(v.z) / Mathf.Max(0.01f, sz)
                        ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));
                }
                near = true;
            }
            return near;
        }

        /// <summary>
        /// Una pieza alta del núcleo: casa encalada con tejado, casa en ruinas o tapia de piedra.
        /// La planta es exactamente la del núcleo; la altura es solo visual.
        /// </summary>
        private void Building(Obstacle o, Material streetPlaster)
        {
            Vector3 center = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0);
            float sx = (float)(o.X1 - o.X0);
            float sz = (float)(o.Y1 - o.Y0);
            if (Mathf.Min(sx, sz) < 2.5f)
            {
                const float wall = 2.4f;
                Static(Shapes.Footprint(session.Sim.World, o.X0, o.Y0, o.X1, o.Y1, -0.12f, wall), Vector3.zero, Quaternion.identity, Vector3.one, stone);
                Static(Shapes.Footprint(session.Sim.World, o.X0 - 0.06, o.Y0 - 0.06, o.X1 + 0.06, o.Y1 + 0.06, wall, wall + 0.16f), Vector3.zero, Quaternion.identity, Vector3.one, Paint(new Color(0.5f, 0.45f, 0.38f)));
                return;
            }
            // Las casas que dan a la calle principal o a la plaza son más encaladas: menos ruinas y menos piedra.
            Vector3 toward;
            bool front = FacesStreet(center, sx, sz, out toward);
            bool ruined = random.NextDouble() < (front ? 0.08 : 0.3);
            int floors = sx * sz > 180f ? 2 : 1;
            float height = floors * 3.1f + 0.5f;
            Material facing = front && streetPlaster != null ? streetPlaster : plaster;
            Material walls = random.NextDouble() < (front ? 0.04 : 0.25) ? stone : facing;
            // Toda la huella se apoya en el relieve, no una caja a la altura del centro.
            Static(Shapes.Footprint(session.Sim.World, o.X0, o.Y0, o.X1, o.Y1, -0.18f, walls == stone ? 0.8f : 0.9f), Vector3.zero, Quaternion.identity, Vector3.one, walls == stone ? stone : facing);
            if (front && !ruined) frontHouses.Add(new FrontHouse { Center = center, Sx = sx, Sz = sz, Toward = toward });
            if (!ruined)
            {
                Static(Shapes.Footprint(session.Sim.World, o.X0, o.Y0, o.X1, o.Y1, 0.9f, height), Vector3.zero, Quaternion.identity, Vector3.one, walls);
                Roof(center + Vector3.up * height, sx, sz);
            }
            else
            {
                // Muros desmochados a distintas alturas, escombros y una viga a la vista.
                const int pieces = 4;
                for (int i = 0; i < pieces; i++)
                {
                    float hh = height * Rand(0.35f, 1f);
                    float f0 = (i + 0.5f) / pieces;
                    if (sx >= sz) Static(Shapes.Cube, new Vector3(center.x - sx / 2f + sx * f0, hh / 2f, center.z), Quaternion.identity, new Vector3(sx / pieces + 0.02f, hh, sz), walls);
                    else Static(Shapes.Cube, new Vector3(center.x, hh / 2f, center.z - sz / 2f + sz * f0), Quaternion.identity, new Vector3(sx, hh, sz / pieces + 0.02f), walls);
                }
                for (int i = 0; i < 5; i++)
                {
                    Vector3 at = center + new Vector3(Rand(-sx * 0.6f, sx * 0.6f), 0f, Rand(-sz * 0.6f, sz * 0.6f));
                    float r = Rand(0.6f, 1.4f);
                    Static(Shapes.Ico, at + Vector3.up * r * 0.25f, Quaternion.Euler(Rand(0f, 90f), Rand(0f, 360f), 0f), new Vector3(r * 1.6f, r * 0.8f, r * 1.4f), stone);
                }
                Static(Shapes.Cube, center + Vector3.up * (height * 0.8f), Quaternion.Euler(0f, 0f, Rand(-8f, 8f)), new Vector3(sx * 0.9f, 0.22f, 0.22f), wood);
            }
            Openings(center, sx, sz, floors, height, ruined, front ? toward : Vector3.zero);
        }

        private void BelchiteBuilding(Obstacle wall)
        {
            Vector3 center = session.ToWorld((wall.X0 + wall.X1) / 2.0, (wall.Y0 + wall.Y1) / 2.0);
            float sx = (float)(wall.X1 - wall.X0);
            float sz = (float)(wall.Y1 - wall.Y0);
            // Es la huella reservada en belchite_plaza.scenario. La pieza simétrica recibe el acabado de ruina.
            if (wall.X0 == 92 && wall.Y0 == 44 && sx == 16f && sz == 6f)
            {
                Church(center, sx, sz);
                return;
            }

            bool alongX = sx >= sz;
            Vector3 axis = alongX ? Vector3.right : Vector3.forward;
            Vector3 normal = alongX ? Vector3.forward : Vector3.right;
            float length = alongX ? sx : sz;
            float depth = alongX ? sz : sx;
            int segments = Mathf.Max(2, Mathf.RoundToInt(length / 2.1f));
            float span = length / segments;
            Material paleStone = Paint(new Color(0.65f, 0.57f, 0.46f));
            for (int i = 0; i < segments; i++)
            {
                Vector3 p = center + axis * ((i + 0.5f) * span - length / 2f);
                float height = Rand(2.2f, 4.1f);
                Vector3 size = new Vector3(alongX ? span : depth, height, alongX ? depth : span);
                Static(Shapes.Cube, p + Vector3.up * (height / 2f), Quaternion.identity, size, stone);
                Static(Shapes.Wedge, p + Vector3.up * (height + 0.1f), Quaternion.Euler(0f, alongX ? 90f : 0f, 0f),
                    new Vector3(depth, 0.48f, span * 0.92f), paleStone);
                Vector3 debris = p + normal * ((depth / 2f + 0.13f) * (i % 2 == 0 ? 1f : -1f));
                Static(Shapes.Ico, debris + Vector3.up * 0.11f, Quaternion.Euler(0f, Rand(0f, 360f), 0f),
                    new Vector3(0.64f, 0.24f, 0.48f), paleStone);
            }
        }

        private void Church(Vector3 center, float width, float depth)
        {
            const float naveHeight = 5.2f;
            Material trim = Paint(new Color(0.70f, 0.60f, 0.46f));
            Material shade = Paint(new Color(0.22f, 0.18f, 0.14f));
            Static(Shapes.Cube, center + Vector3.up * (naveHeight / 2f), Quaternion.identity, new Vector3(width, naveHeight, depth), belchitePlaster ?? stone);
            Static(Shapes.Prism, center + Vector3.up * naveHeight, Quaternion.Euler(0f, 90f, 0f), new Vector3(depth, 1.6f, width), tiles);
            Vector3 facade = center - Vector3.forward * (depth / 2f + 0.012f);
            Static(Shapes.Cube, facade + Vector3.up * 1.13f, Quaternion.identity, new Vector3(1.75f, 2.26f, 0.02f), shade);
            Static(Shapes.Disc, facade + Vector3.up * 2.24f, Quaternion.Euler(90f, 0f, 0f), new Vector3(1.75f, 0.021f, 1.75f), shade);
            Static(Shapes.Cube, facade + Vector3.up * 3.9f, Quaternion.identity, new Vector3(width - 0.2f, 0.28f, 0.021f), trim);

            Vector3 tower = center - Vector3.right * (width / 2f - 2.35f);
            Static(Shapes.Cube, tower + Vector3.up * 4.1f, Quaternion.identity, new Vector3(4.4f, 8.2f, 4.4f), stone);
            Static(Shapes.Cube, tower + Vector3.up * 8.15f, Quaternion.identity, new Vector3(4.6f, 0.28f, 4.6f), trim);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 pillar = tower + new Vector3(x * 1.83f, 9.35f, z * 1.83f);
                    Static(Shapes.Cube, pillar, Quaternion.identity, new Vector3(0.74f, 2.4f, 0.74f), stone);
                }
            }
            Static(Shapes.Cube, tower + Vector3.up * 10.55f, Quaternion.identity, new Vector3(4.65f, 0.38f, 4.65f), trim);
            Static(Shapes.Prism, tower + Vector3.up * 10.74f, Quaternion.identity, new Vector3(4.65f, 1.35f, 4.65f), tiles);
            Static(Shapes.Hex, tower + Vector3.up * 9.43f, Quaternion.identity, new Vector3(0.95f, 0.8f, 0.95f), shade);
        }

        private static Mesh LoadPropMesh(string resource)
        {
            GameObject model = Resources.Load<GameObject>(resource);
            MeshFilter filter = model == null ? null : model.GetComponentInChildren<MeshFilter>();
            return filter == null ? null : filter.sharedMesh;
        }

        private Material FieldPropsMaterial()
        {
            if (fieldPropsMaterial == null)
                fieldPropsMaterial = ImportedSurface("Atrezo de campaña", "FieldPropsPalette", Color.white);
            return fieldPropsMaterial;
        }

        private string LandmarkAt(double x, double y)
        {
            foreach (var landmark in session.Scenario.Landmarks)
                if (landmark.X == x && landmark.Y == y) return landmark.Name;
            return "";
        }

        private void PlaceVillageProps(World world, bool hasTables)
        {
            Material material = FieldPropsMaterial();
            if (material == null) return;
            Mesh barrel = LoadPropMesh("WoodenBarrel");
            Mesh lantern = hasTables ? LoadPropMesh("TableLantern") : null;
            Mesh trough = LoadPropMesh("WaterTrough");
            foreach (House h in world.Houses)
            {
                double middleX = (h.X0 + h.X1) / 2.0;
                bool west = middleX < world.Width / 2.0;
                double backY = west ? h.Y0 + House.WallThickness + 0.45 : h.Y1 - House.WallThickness - 0.45;
                if (lantern != null)
                    Part(lantern, root.transform, session.ToWorld(middleX + (west ? 0.5 : -0.5), backY) + Vector3.up * 0.86f,
                        new Vector3(0.23f, 0.41f, 0.26f), material);
                if (barrel != null)
                    Part(barrel, root.transform, session.ToWorld(west ? h.X0 + 1.1 : h.X1 - 1.1, backY) + Vector3.up * 0.03f,
                        new Vector3(0.57f, 0.87f, 0.57f), material);
            }
            if (trough != null)
            {
                Vector3 size = new Vector3(1.7f, 0.62f, 0.6f);
                Part(trough, root.transform, session.ToWorld(109.5, 76.45), size, material);
                Part(trough, root.transform, session.ToWorld(130.5, 83.55), size, material).localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        private void PlaceCivicInteriors(World world, Mesh bench, Mesh table, bool vega)
        {
            Material paleLinen = Paint(new Color(0.82f, 0.79f, 0.68f));
            Material slate = Paint(new Color(0.14f, 0.2f, 0.17f));
            foreach (House h in world.Houses)
            {
                double cx = (h.X0 + h.X1) / 2.0;
                bool west = cx < world.Width / 2.0;
                string landmark = LandmarkAt(cx, (h.Y0 + h.Y1) / 2.0);
                if (landmark == "Escuela" || (!vega && west && h.Y0 == 14))
                {
                    if (vega) VegaCivicSign(h, "SchoolSign", "Era");
                    else CivicSign(h, "SchoolSign", true);
                    Static(Shapes.Cube, session.ToWorld(cx, h.Y0 + 0.49) + Vector3.up * 1.65f,
                        Quaternion.identity, new Vector3(3.2f, 1.05f, 0.06f), slate);
                    for (int row = 0; row < 2; row++)
                    {
                        double y = h.Y0 + 2.7 + row * 2.2;
                        if (table != null)
                            Static(table, session.ToWorld(cx, y) + Vector3.up * 0.03f, Quaternion.identity, new Vector3(2.6f, 0.72f, 0.72f), wood);
                        if (bench != null)
                            Static(bench, session.ToWorld(cx, y + 0.7) + Vector3.up * 0.03f,
                                Quaternion.Euler(0f, 180f, 0f), new Vector3(2f, 0.65f, 0.38f), wood);
                    }
                }
                else if (landmark == "Puesto de Socorro" || (!vega && !west && h.Y1 == world.Height - 14))
                {
                    if (vega) VegaCivicSign(h, "ClinicSign", "Huerta");
                    else CivicSign(h, "ClinicSign", false);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 bed = session.ToWorld(cx + side * 2f, h.Y1 - 2f);
                        if (table != null)
                            Static(table, bed + Vector3.up * 0.03f, Quaternion.identity, new Vector3(2.05f, 0.60f, 0.72f), wood);
                        Static(Shapes.Cube, bed + Vector3.up * 0.67f, Quaternion.identity, new Vector3(2.05f, 0.08f, 0.72f), paleLinen);
                        Static(Shapes.Cube, bed + new Vector3(-0.74f, 0.74f, 0f), Quaternion.identity, new Vector3(0.38f, 0.08f, 0.58f), paleLinen);
                    }
                }
                else if (landmark == "Ayuntamiento" || (!vega && west && h.Y0 == 102))
                {
                    // La Vega lo coloca sobre la puerta de la Plaza y usa la cobertura del escenario como mostrador.
                    if (vega) continue;
                    CivicSign(h, "TownHallSign", true);
                    Vector3 counter = session.ToWorld(cx, h.Y0 + 3f);
                    Static(Shapes.Cube, counter + Vector3.up * 0.58f, Quaternion.identity, new Vector3(4.2f, 1.1f, 0.7f), wood);
                    Static(Shapes.Cube, counter + Vector3.up * 1.15f, Quaternion.identity, new Vector3(4.45f, 0.14f, 0.88f), wood);
                }
            }
        }

        private void CivicSign(House h, string resource, bool west)
        {
            int edge = west ? 1 : 0;
            foreach (Door door in h.Doors)
            {
                if (door.Edge != edge) continue;
                Vector3 center = session.ToWorld(west ? h.X1 + 0.02 : h.X0 - 0.02, h.Y0 + door.Offset);
                PlaceSign(resource, center + Vector3.up * 2.79f, Quaternion.Euler(0f, west ? -90f : 90f, 0f));
                return;
            }
        }

        /// <summary>Placa de 3,3 × 0,825 m; su cara visible es la -z local, girada por 'rotation'.</summary>
        private void PlaceSign(string resource, Vector3 center, Quaternion rotation)
        {
            if (!civicSigns.TryGetValue(resource, out Material sign))
            {
                sign = ImportedSurface(resource, resource, Color.white);
                if (sign == null) return;
                civicSigns.Add(resource, sign);
            }
            if (civicSignMesh == null)
            {
                civicSignMesh = new Mesh { name = "Placa" };
                civicSignMesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                civicSignMesh.uv = new[] { new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 1f) };
                civicSignMesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
                civicSignMesh.RecalculateNormals();
                civicSignMesh.RecalculateBounds();
            }
            Transform plaque = Part(civicSignMesh, root.transform, center, new Vector3(3.3f, 0.825f, 1f), sign);
            plaque.localRotation = rotation;
        }

        private Transform WoodenCrate(Transform parent, Vector3 bottom, Vector3 size)
        {
            if (crateMaterial == null)
            {
                crateMesh = Resources.Load<Mesh>("Belchite/KenneyBox");
                if (crateMesh != null)
                {
                    crateMaterial = ImportedSurface("Caja de madera", "Belchite/KenneySurvivalPalette", new Color(0.78f, 0.70f, 0.59f));
                }
                if (crateMaterial == null) crateMaterial = wood;
            }
            // La caja de Kenney mide 0,25 m y su origen está en la base. Part conserva las UV originales.
            if (crateMesh != null) return Part(crateMesh, parent, bottom, size * 4f, crateMaterial);
            return Part(Shapes.Cube, parent, bottom + Vector3.up * (size.y / 2f), size, crateMaterial);
        }

        private void BelchitePatio()
        {
            WoodenCrate(root.transform, session.ToWorld(58.5, 50.55), Vector3.one * 0.5f).localRotation = Quaternion.Euler(0f, 12f, 0f);
            WoodenCrate(root.transform, session.ToWorld(59.16, 50.54), Vector3.one * 0.3875f).localRotation = Quaternion.Euler(0f, -21f, 0f);
        }

        /// <summary>
        /// Ventanas con contraventanas y una puerta en cada fachada, con marco. En la fachada que da a la calle
        /// (toward distinto de cero) se añaden alféizares con macetas, farol junto a la puerta y balcón de hierro en
        /// las casas de dos plantas. Todo queda a menos de 0,3 m de la pared.
        /// </summary>
        private void Openings(Vector3 center, float sx, float sz, int floors, float height, bool ruined, Vector3 toward)
        {
            Material frame = Paint(new Color(0.52f, 0.47f, 0.4f));
            Material iron = Paint(new Color(0.1f, 0.1f, 0.11f));
            Material pot = Paint(new Color(0.65f, 0.34f, 0.2f));
            Material plant = Paint(new Color(0.28f, 0.45f, 0.22f));
            Material lamp = Glow(new Color(1f, 0.8f, 0.45f));
            Material dark = Paint(new Color(0.12f, 0.1f, 0.09f));
            Material door = Paint(new Color(0.3f, 0.2f, 0.12f));
            Material shutter = Paint(random.NextDouble() < 0.5 ? new Color(0.25f, 0.33f, 0.28f) : new Color(0.38f, 0.26f, 0.16f));
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float length = alongX ? sx : sz;
                float sign = side % 2 == 0 ? 1f : -1f;
                Vector3 normal = alongX ? new Vector3(0f, 0f, sign) : new Vector3(sign, 0f, 0f);
                Vector3 along = alongX ? Vector3.right : Vector3.forward;
                float depth = alongX ? sz / 2f : sx / 2f;
                int windows = Mathf.Max(1, (int)(length / 3.2f));
                for (int f = 0; f < floors; f++)
                {
                    for (int k = 0; k < windows; k++)
                    {
                        float offset = (k + 0.5f) / windows * length - length / 2f;
                        float y = f * 3.1f + 1.9f;
                        if (ruined && y > height * 0.4f) continue;
                        bool isDoor = f == 0 && k == windows / 2;
                        Vector3 at = center + along * offset + normal * (depth + 0.02f) + Vector3.up * (isDoor ? 1.1f : y);
                        float wide = isDoor ? 1.1f : 0.85f;
                        float tall = isDoor ? 2.2f : 1.15f;
                        Vector3 size = alongX ? new Vector3(wide, tall, 0.08f) : new Vector3(0.08f, tall, wide);
                        Static(Shapes.Cube, at, Quaternion.identity, size, isDoor ? door : dark);
                        bool street = toward != Vector3.zero && Vector3.Dot(normal, toward) > 0.5f;
                        if (isDoor)
                        {
                            // Marco de piedra: dos jambas y dintel de 0,1 m de fondo.
                            Vector3 jamb = alongX ? new Vector3(0.12f, tall, 0.1f) : new Vector3(0.1f, tall, 0.12f);
                            Static(Shapes.Cube, at + along * (wide / 2f + 0.06f), Quaternion.identity, jamb, frame);
                            Static(Shapes.Cube, at - along * (wide / 2f + 0.06f), Quaternion.identity, jamb, frame);
                            Static(Shapes.Cube, at + Vector3.up * (tall / 2f + 0.06f), Quaternion.identity, alongX ? new Vector3(wide + 0.36f, 0.12f, 0.1f) : new Vector3(0.1f, 0.12f, wide + 0.36f), frame);
                            if (street)
                            {
                                // Farol de pared junto a la puerta: ménsula de hierro y cuerpo luminoso.
                                Vector3 hang = at + along * (wide / 2f + 0.6f) + Vector3.up * 1.4f;
                                Static(Shapes.Cube, hang + normal * 0.1f, Quaternion.identity, alongX ? new Vector3(0.05f, 0.05f, 0.22f) : new Vector3(0.22f, 0.05f, 0.05f), iron);
                                Static(Shapes.Cube, hang + normal * 0.21f - Vector3.up * 0.1f, Quaternion.identity, new Vector3(0.14f, 0.22f, 0.14f), lamp);
                            }
                            continue;
                        }
                        if (street)
                        {
                            // Alféizar con maceta en una de cada tres ventanas.
                            Vector3 sill = at - Vector3.up * 0.62f + normal * 0.08f;
                            Static(Shapes.Cube, sill, Quaternion.identity, alongX ? new Vector3(1.05f, 0.07f, 0.2f) : new Vector3(0.2f, 0.07f, 1.05f), frame);
                            if ((k + f + side) % 3 == 0)
                            {
                                Static(Shapes.Cube, sill + Vector3.up * 0.14f, Quaternion.identity, alongX ? new Vector3(0.3f, 0.2f, 0.16f) : new Vector3(0.16f, 0.2f, 0.3f), pot);
                                Static(Shapes.Ico, sill + Vector3.up * 0.32f, Quaternion.identity, new Vector3(0.3f, 0.2f, 0.18f), plant);
                            }
                            // Balcón de hierro en el ventanal central de la planta alta.
                            if (floors == 2 && f == 1 && k == windows / 2 && !ruined)
                            {
                                Vector3 b0 = center + along * offset + normal * (depth + 0.15f) + Vector3.up * (f * 3.1f + 1.32f);
                                Static(Shapes.Cube, b0, Quaternion.identity, alongX ? new Vector3(1.9f, 0.06f, 0.3f) : new Vector3(0.3f, 0.06f, 1.9f), iron);
                                Static(Shapes.Cube, b0 + normal * 0.13f + Vector3.up * 0.85f, Quaternion.identity, alongX ? new Vector3(1.9f, 0.04f, 0.04f) : new Vector3(0.04f, 0.04f, 1.9f), iron);
                                for (int post = -3; post <= 3; post++)
                                {
                                    Static(Shapes.Cube, b0 + normal * 0.13f + along * (post * 0.3f) + Vector3.up * 0.43f, Quaternion.identity, new Vector3(0.03f, 0.84f, 0.03f), iron);
                                }
                            }
                        }
                        Vector3 flap = alongX ? new Vector3(0.35f, 1.15f, 0.06f) : new Vector3(0.06f, 1.15f, 0.35f);
                        Static(Shapes.Cube, at + along * 0.62f + normal * 0.03f, Quaternion.identity, flap, shutter);
                        Static(Shapes.Cube, at - along * 0.62f + normal * 0.03f, Quaternion.identity, flap, shutter);
                    }
                }
            }
        }

        /// <summary>Tejado a dos aguas con la cumbrera en el lado largo, alero y chimenea.</summary>
        private void Roof(Vector3 top, float sx, float sz)
        {
            bool alongX = sx >= sz;
            float span = (alongX ? sz : sx) + 0.7f;
            float length = (alongX ? sx : sz) + 0.7f;
            float rise = span * 0.32f;
            Quaternion turn = Quaternion.Euler(0f, alongX ? 90f : 0f, 0f);
            Static(Shapes.Prism, top, turn, new Vector3(span, rise, length), tiles);
            Vector3 chimney = top + turn * new Vector3(span * 0.18f, rise * 0.55f, length * 0.25f);
            Static(Shapes.Cube, chimney, Quaternion.identity, new Vector3(0.6f, rise * 0.9f + 0.6f, 0.6f), plaster);
        }

        // ---- casas huecas (F03-018) ------------------------------------------------

        private const float HouseWallHeight = 3.6f;
        /// <summary>Paso libre bajo el dintel; el valor vive en el núcleo para que las pruebas lo comparen.</summary>
        private const float DoorClear = (float)FlatRange.DoorClear;

        private static bool IsHouseWall(Obstacle o, List<Obstacle> walls)
        {
            foreach (Obstacle w in walls)
            {
                if (System.Math.Abs(w.X0 - o.X0) < 1e-6 && System.Math.Abs(w.Y0 - o.Y0) < 1e-6
                    && System.Math.Abs(w.X1 - o.X1) < 1e-6 && System.Math.Abs(w.Y1 - o.Y1) < 1e-6) return true;
            }
            return false;
        }

        /// <summary>Caja con la planta dada en coordenadas del núcleo (x0,y0,x1,y1) entre dos alturas.</summary>
        /// <summary>
        /// Cota de la casa que se está construyendo (su esquina más alta) o NaN. Con ella, lo que arranca del suelo
        /// baja hasta el terreno y todo termina en horizontal; lo que está en alto va a cota fija.
        /// </summary>
        private float houseLevel = float.NaN;

        private float HouseLevel(House h)
        {
            World w = session.Sim.World;
            return (float)System.Math.Max(System.Math.Max(w.Ground(h.X0, h.Y0), w.Ground(h.X1, h.Y0)), System.Math.Max(w.Ground(h.X1, h.Y1), w.Ground(h.X0, h.Y1)));
        }

        /// <summary>Punto de la casa a la altura de su cota (para piezas sueltas: chimeneas, balcones, letreros).</summary>
        private Vector3 AtLevel(double x, double y)
        {
            Vector3 p = session.ToWorld(x, y);
            if (!float.IsNaN(houseLevel)) p.y = houseLevel;
            return p;
        }

        private void Slab(double x0, double y0, double x1, double y1, float from, float to, Material m)
        {
            if (to <= from || x1 <= x0 || y1 <= y0) return;
            if (session.Sim.World.HasRelief && !float.IsNaN(houseLevel))
            {
                Static(Shapes.LevelFootprint(session.Sim.World, x0, y0, x1, y1, from, to, houseLevel, from <= 0.05f), Vector3.zero, Quaternion.identity, Vector3.one, m);
                return;
            }
            // En pendiente el suelo y los zócalos siguen cada esquina, no solo el centro.
            if (session.Sim.World.HasRelief)
            {
                Static(Shapes.Footprint(session.Sim.World, x0, y0, x1, y1, from, to), Vector3.zero, Quaternion.identity, Vector3.one, m);
                return;
            }
            Vector3 c = session.ToWorld((x0 + x1) / 2.0, (y0 + y1) / 2.0);
            Static(Shapes.Cube, c + Vector3.up * ((from + to) / 2f), Quaternion.identity, new Vector3((float)(x1 - x0), to - from, (float)(y1 - y0)), m);
        }

        /// <summary>
        /// Tramo de muro: la planta completa es la del núcleo, repartida en dos cajas pegadas
        /// (exterior encalado y capa interior más sucia), sin sobresalir ni un centímetro.
        /// </summary>
        private void WallSlab(House h, double x0, double y0, double x1, double y1, float from, float to, Material exterior)
        {
            // Zócalo pintado como en las otras casas: la capa exterior cambia de material hasta 0,9 m.
            int hash = (int)(h.X0 * 7.0 + h.Y0 * 13.0);
            float dadoHeight = vegaPalette ? 0.43f : 0.9f;
            Material dado = vegaPalette ? stone
                : Paint((hash & 1) == 0 ? new Color(0.2f, 0.3f, 0.52f) : new Color(0.72f, 0.5f, 0.2f));
            WallLayers(h, x0, y0, x1, y1, from, System.Math.Min(to, dadoHeight), dado);
            WallLayers(h, x0, y0, x1, y1, System.Math.Max(from, dadoHeight), to, exterior);
        }

        private void WallLayers(House h, double x0, double y0, double x1, double y1, float from, float to, Material outer)
        {
            if (to <= from) return;
            double cx = (h.X0 + h.X1) / 2.0;
            double cy = (h.Y0 + h.Y1) / 2.0;
            double mx = (x0 + x1) / 2.0;
            double my = (y0 + y1) / 2.0;
            double inner = House.WallThickness / 4.0;
            // Eje del grosor: el más fino de la pieza; la capa interior cae hacia el centro de la casa.
            if (x1 - x0 < y1 - y0)
            {
                if (mx < cx) { Slab(x0, y0, x1 - inner, y1, from, to, outer); Slab(x1 - inner, y0, x1, y1, from, to, innerPlaster); }
                else { Slab(x0 + inner, y0, x1, y1, from, to, outer); Slab(x0, y0, x0 + inner, y1, from, to, innerPlaster); }
            }
            else
            {
                if (my < cy) { Slab(x0, y0, x1, y1 - inner, from, to, outer); Slab(x0, y1 - inner, x1, y1, from, to, innerPlaster); }
                else { Slab(x0, y0 + inner, x1, y1, from, to, outer); Slab(x0, y0, x1, y0 + inner, from, to, innerPlaster); }
            }
        }

        /// <summary>
        /// Casa hueca del núcleo: muros de House.Walls() (exactamente), dintel y marco en cada hueco, ventanas
        /// ciegas, suelo de baldosa, mobiliario pegado a la pared y tejado propio que se oculta al entrar.
        /// </summary>
        private void BuildHouse(House h, Material exterior, Material floor, Mesh bench, Mesh cupboard, Mesh table, bool furnish, bool roof)
        {
            double t = House.WallThickness;
            Material frame = wood;
            Material dark = Paint(new Color(0.07f, 0.06f, 0.06f));
            // Suelo y zócalo comparten las cuatro alturas del núcleo: nada flota en una loma.
            Slab(h.X0, h.Y0, h.X1, h.Y1, -0.32f, 0.03f, stone);
            Slab(h.X0, h.Y0, h.X1, h.Y1, 0.03f, 0.05f, floor);
            // Revisión 10: muros, huecos y aleros a la cota de la casa; el suelo de dentro sigue la ladera.
            houseLevel = HouseLevel(h);
            foreach (Obstacle w in h.Walls())
            {
                WallSlab(h, w.X0, w.Y0, w.X1, w.Y1, 0f, HouseWallHeight, exterior);
                bool alongX = (w.X1 - w.X0) >= (w.Y1 - w.Y0);
                double length = alongX ? w.X1 - w.X0 : w.Y1 - w.Y0;
                if (length < 2.5) continue;
                // Ventana ciega: plano oscuro de 2 cm a cada lado, centrado en el tramo.
                double mid = alongX ? (w.X0 + w.X1) / 2.0 : (w.Y0 + w.Y1) / 2.0;
                const float wy0 = 1.35f;
                const float wy1 = 2.35f;
                double half = 0.45;
                double p = 0.02;
                if (alongX)
                {
                    Slab(mid - half, w.Y0 - p, mid + half, w.Y0, wy0, wy1, dark);
                    Slab(mid - half, w.Y1, mid + half, w.Y1 + p, wy0, wy1, dark);
                }
                else
                {
                    Slab(w.X0 - p, mid - half, w.X0, mid + half, wy0, wy1, dark);
                    Slab(w.X1, mid - half, w.X1 + p, mid + half, wy0, wy1, dark);
                }
            }
            // Dinteles y marcos de madera en cada hueco.
            foreach (Door d in h.Doors)
            {
                bool onX = d.Edge < 2;
                double start = onX ? h.Y0 : h.X0;
                double a = start + d.Offset - House.DoorWidth / 2.0;
                double b = start + d.Offset + House.DoorWidth / 2.0;
                double wx0, wy0, wx1, wy1;
                if (d.Edge == 0) { wx0 = h.X0; wx1 = h.X0 + t; wy0 = a; wy1 = b; }
                else if (d.Edge == 1) { wx0 = h.X1 - t; wx1 = h.X1; wy0 = a; wy1 = b; }
                else if (d.Edge == 2) { wx0 = a; wx1 = b; wy0 = h.Y0; wy1 = h.Y0 + t; }
                else { wx0 = a; wx1 = b; wy0 = h.Y1 - t; wy1 = h.Y1; }
                WallSlab(h, wx0, wy0, wx1, wy1, DoorClear, HouseWallHeight, exterior);
                // Viga de madera bajo el dintel (por encima de la cabeza, 2,1 a 2,2 m).
                Slab(wx0, wy0, wx1, wy1, DoorClear - 0.1f, DoorClear, frame);
                // Jambas: tiras de 10 cm y 2 cm de relieve en las caras del muro junto al hueco, no en el paso.
                double j = 0.1;
                double p = 0.02;
                if (onX)
                {
                    foreach (double ya in new[] { a - j, b })
                    {
                        Slab(wx0 - p, ya, wx0, ya + j, 0.03f, DoorClear, frame);
                        Slab(wx1, ya, wx1 + p, ya + j, 0.03f, DoorClear, frame);
                    }
                }
                else
                {
                    foreach (double xa in new[] { a - j, b })
                    {
                        Slab(xa, wy0 - p, xa + j, wy0, 0.03f, DoorClear, frame);
                        Slab(xa, wy1, xa + j, wy1 + p, 0.03f, DoorClear, frame);
                    }
                }
            }
            // Los muebles siguen el suelo, no la cota.
            houseLevel = float.NaN;
            if (furnish)
            {
                Furnish(h, bench, cupboard);
                AmueblarCasa(h);
            }
            // Una mesa junto al muro norte de la casa oeste y su reflejo en la otra casa del Pueblo.
            if (table != null)
            {
                double middleX = (h.X0 + h.X1) / 2.0;
                double backY = middleX < session.Sim.World.Width / 2.0 ? h.Y0 + t + 0.45 : h.Y1 - t - 0.45;
                Static(table, session.ToWorld(middleX, backY) + Vector3.up * 0.03f, Quaternion.identity, new Vector3(1.9f, 0.83f, 0.8f), wood);
            }
            if (roof) MakeRoof(h);
            houseLevel = float.NaN;
        }

        /// <summary>Alacena, banco y cántaros pegados a las paredes (menos de 0,3 m), lejos de las puertas y del centro.</summary>
        private void Furnish(House h, Mesh bench, Mesh cupboard)
        {
            double t = House.WallThickness;
            Material pot = Paint(new Color(0.55f, 0.3f, 0.18f));
            int n = 0;
            for (int edge = 0; edge < 4; edge++)
            {
                bool onX = edge < 2;
                double start = onX ? h.Y0 : h.X0;
                double length = h.EdgeLength(edge);
                foreach (double f in new[] { 0.28, 0.72 })
                {
                    double at = start + length * f;
                    bool clear = at - start > 1.2 && start + length - at > 1.2;
                    foreach (Door d in h.Doors)
                    {
                        if (d.Edge == edge && System.Math.Abs(at - (start + d.Offset)) < House.DoorWidth / 2.0 + 1.0) clear = false;
                        // Tampoco tras una puerta de un borde contiguo, cerca de la esquina.
                    }
                    if (!clear) continue;
                    int kind = (n++) % 3;
                    double depth = 0.3;
                    double along = kind == 0 ? 0.55 : kind == 1 ? 0.7 : 0.15;
                    float height = kind == 0 ? 1.3f : kind == 1 ? 0.45f : 0.45f;
                    // Rectángulo en la cara interior del muro.
                    double x0, y0, x1, y1;
                    if (edge == 0) { x0 = h.X0 + t; x1 = x0 + depth; y0 = at - along; y1 = at + along; }
                    else if (edge == 1) { x1 = h.X1 - t; x0 = x1 - depth; y0 = at - along; y1 = at + along; }
                    else if (edge == 2) { y0 = h.Y0 + t; y1 = y0 + depth; x0 = at - along; x1 = at + along; }
                    else { y1 = h.Y1 - t; y0 = y1 - depth; x0 = at - along; x1 = at + along; }
                    if (kind == 2)
                    {
                        // Dos cántaros: cuerpos hexagonales de 0,3 m pegados al muro.
                        for (int k = -1; k <= 1; k += 2)
                        {
                            double cx = onX ? (x0 + x1) / 2.0 : at + k * 0.3;
                            double cy = onX ? at + k * 0.3 : (y0 + y1) / 2.0;
                            Static(Shapes.Hex, session.ToWorld(cx, cy) + Vector3.up * 0.25f, Quaternion.identity, new Vector3(0.28f, 0.5f, 0.28f), pot);
                        }
                    }
                    else
                    {
                        Mesh furniture = kind == 0 ? cupboard : bench;
                        if (furniture == null) Slab(x0, y0, x1, y1, 0.03f, height, wood);
                        else
                        {
                            Vector3 atFloor = session.ToWorld((x0 + x1) / 2.0, (y0 + y1) / 2.0) + Vector3.up * 0.03f;
                            float yaw = edge == 0 ? -90f : edge == 1 ? 90f : edge == 2 ? 0f : 180f;
                            Static(furniture, atFloor, Quaternion.Euler(0f, yaw, 0f), new Vector3((float)(along * 2.0), height, (float)depth), wood);
                        }
                    }
                }
            }
        }

        /// <summary>Tejado plano y vigas: estable al entrar, sin alternar mallas sobre la cabeza.</summary>
        private void MakeRoof(House h)
        {
            double e = 0.22;
            Slab(h.X0 - e, h.Y0 - e, h.X1 + e, h.Y1 + e, HouseWallHeight, HouseWallHeight + 0.18f, tiles);
            Slab(h.X0 + 0.2, h.Y0 + 0.2, h.X1 - 0.2, h.Y1 - 0.2, HouseWallHeight - 0.12f, HouseWallHeight - 0.04f, wood);
            double cx = (h.X0 + h.X1) / 2.0, cy = (h.Y0 + h.Y1) / 2.0;
            Static(Shapes.Cube, session.ToWorld(cx, cy) + Vector3.up * (HouseWallHeight + 0.45f), Quaternion.identity, new Vector3(0.55f, 0.7f, 0.55f), plaster);
        }

        /// <summary>Una pieza baja del núcleo: parapeto de sacos, muro de piedra seca, carro o escombros.</summary>
        private void Cover(Obstacle o)
        {
            Vector3 center = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0);
            float sx = (float)(o.X1 - o.X0);
            float sz = (float)(o.Y1 - o.Y0);
            float small = Mathf.Min(sx, sz);
            float big = Mathf.Max(sx, sz);
            bool alongX = sx >= sz;
            Quaternion turn = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            if (small < 1.6f)
            {
                if (random.NextDouble() < 0.35)
                {
                    // Muro bajo de piedra seca, con piedras sueltas encima.
                    Static(Shapes.Cube, center + Vector3.up * 0.5f, Quaternion.identity, new Vector3(sx, 1f, sz), stone);
                    for (float d = -big / 2f + 0.4f; d < big / 2f; d += 0.9f)
                    {
                        Static(Shapes.Ico, center + turn * new Vector3(d, Rand(0.95f, 1.1f), 0f), Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(0.7f, 0.35f, 0.6f), stone);
                    }
                    return;
                }
                // Parapeto de sacos terreros: tres hileras al tresbolillo sobre un caballón de tierra.
                for (int row = 0; row < 3; row++)
                {
                    float shift = row % 2 == 0 ? 0f : 0.3f;
                    for (float d = -big / 2f + 0.3f + shift; d < big / 2f - 0.2f; d += 0.6f)
                    {
                        Vector3 at = center + turn * new Vector3(d, 0.17f + row * 0.3f, Rand(-0.05f, 0.05f));
                        Static(Shapes.Cube, at, turn * Quaternion.Euler(0f, Rand(-6f, 6f), Rand(-3f, 3f)), new Vector3(0.62f, 0.3f, Mathf.Max(0.45f, small * 0.9f)), burlap);
                    }
                }
                Static(Shapes.Prism, center, turn * Quaternion.Euler(0f, 90f, 0f), new Vector3(small + 1.6f, 0.55f, big), ground);
                // Parapeto largo: trinchera detrás, hacia el borde del mapa (el enemigo viene del centro).
                if (big >= 6f) Trench(center, alongX, small, big, turn);
                return;
            }
            double pick = random.NextDouble();
            if (pick < 0.4)
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector3 at = center + new Vector3(Rand(-sx * 0.35f, sx * 0.35f), 0f, Rand(-sz * 0.35f, sz * 0.35f));
                    float r = Rand(0.5f, 1.1f);
                    Static(Shapes.Ico, at + Vector3.up * r * 0.3f, Quaternion.Euler(Rand(0f, 60f), Rand(0f, 360f), 0f), new Vector3(r * 1.5f, r, r * 1.3f), stone);
                }
                Static(Shapes.Cube, center + Vector3.up * 0.5f, Quaternion.Euler(0f, Rand(0f, 90f), 0f), new Vector3(sx * 0.6f, 1f, sz * 0.6f), stone);
            }
            else if (pick < 0.7)
            {
                // Carro volcado de madera.
                Static(Shapes.Cube, center + Vector3.up * 0.55f, turn * Quaternion.Euler(0f, 0f, 8f), new Vector3(big * 0.85f, 0.9f, small * 0.8f), wood);
                Static(Shapes.Hex, center + turn * new Vector3(-big * 0.25f, 0.7f, small * 0.45f), turn * Quaternion.Euler(90f, 0f, 0f), new Vector3(1.3f, 0.12f, 1.3f), wood);
                Static(Shapes.Hex, center + turn * new Vector3(big * 0.25f, 0.7f, small * 0.45f), turn * Quaternion.Euler(90f, 0f, 0f), new Vector3(1.3f, 0.12f, 1.3f), wood);
            }
            else
            {
                // Pila de cajas con un barril.
                Static(Shapes.Cube, center + Vector3.up * 0.5f, Quaternion.Euler(0f, Rand(-10f, 10f), 0f), new Vector3(sx * 0.9f, 1f, sz * 0.9f), wood);
                Static(Shapes.Hex, center + new Vector3(sx * 0.2f, 1.35f, 0f), Quaternion.identity, new Vector3(0.7f, 0.7f, 0.7f), Paint(new Color(0.35f, 0.25f, 0.16f)));
            }
        }

        /// <summary>
        /// Trinchera simulada tras un parapeto largo. No hay excavación: el terreno es una malla, así que son
        /// piezas planas a ras de suelo (tierra removida, pasarela de tablones) más un talud y postes de revestimiento.
        /// Va del lado contrario al de las alambradas de Dressing (hacia el borde del mapa, no hacia el centro).
        /// Máximo aprox. 4 + big/0,8 + 2·big/2 + big/2 piezas (unas 90 con big = 30).
        /// </summary>
        private void Trench(Vector3 center, bool alongX, float small, float big, Quaternion turn)
        {
            float w = (float)session.Sim.World.Width;
            float h = (float)session.Sim.World.Height;
            // Mismo criterio que las alambradas, pero invertido: el lado que mira al borde más cercano.
            Vector3 toward = alongX ? new Vector3(0f, 0f, center.z < h / 2f ? 1f : -1f) : new Vector3(center.x < w / 2f ? 1f : -1f, 0f, 0f);
            Vector3 behind = -toward;
            Vector3 along = alongX ? Vector3.right : Vector3.forward;
            float length = Mathf.Min(big, 30f);
            // Centro de la trinchera: pasado el caballón de sacos (semiancho small/2 + 0,8).
            float offset = small / 2f + 0.8f + 0.9f;
            Vector3 mid = center + behind * offset;
            Material soil = De("tierra", new Color(0.27f, 0.2f, 0.14f));
            Material mound = De("tierra", new Color(0.4f, 0.31f, 0.21f));
            // Fondo de tierra removida: más oscuro que el suelo y apenas sobre él (el suelo llega a y = 0,01).
            Static(Shapes.Cube, mid + Vector3.up * 0.025f, turn, new Vector3(length + 0.6f, 0.03f, 1.6f), soil);
            // Talud de tierra en el borde trasero (parapeto de retaguardia), de cuerpo triangular.
            Static(Shapes.Prism, mid + behind * 1.4f, turn * Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 0.45f, length + 0.4f), mound);
            // Tablones de pasarela cada ~0,8 m sobre el fondo.
            for (float d = -length / 2f + 0.3f; d < length / 2f; d += 0.8f)
            {
                Static(Shapes.Cube, mid + along * d + Vector3.up * 0.055f, turn * Quaternion.Euler(0f, Rand(-4f, 4f), 0f), new Vector3(0.55f, 0.03f, 1.1f), wood);
            }
            // Postes de revestimiento a ambos lados cada ~2 m, con un tablón a lo largo del borde trasero.
            for (float d = -length / 2f + 0.2f; d <= length / 2f; d += 2f)
            {
                Static(Shapes.Cube, mid + along * d + behind * 0.8f + Vector3.up * 0.3f, Quaternion.identity, new Vector3(0.1f, 0.6f, 0.1f), wood);
                Static(Shapes.Cube, mid + along * d - behind * 0.8f + Vector3.up * 0.3f, Quaternion.identity, new Vector3(0.1f, 0.6f, 0.1f), wood);
                if (d + 2f <= length / 2f)
                {
                    Static(Shapes.Cube, mid + along * (d + 1f) + behind * 0.8f + Vector3.up * 0.3f, turn, new Vector3(1.9f, 0.3f, 0.04f), wood);
                }
            }
        }

        /// <summary>
        /// Adoquines en los huecos entre casas cercanas (menos de 12 m): losetas pequeñas a ras de suelo en dos tonos.
        /// Máximo 2.500 losetas en todo el mapa; cada una se comprueba contra el núcleo para no pisar obstáculos.
        /// </summary>
        private void Cobbles(World world)
        {
            const int maxTiles = 2500;
            const double step = 0.55;
            Material cobbleA = Paint(new Color(0.46f, 0.44f, 0.4f));
            Material cobbleB = Paint(new Color(0.38f, 0.36f, 0.33f));
            List<Obstacle> houses = new List<Obstacle>();
            foreach (Obstacle o in world.Obstacles) if (o.Tall && !o.Unseen && !IsBarricadeBody(world, o) && !IsBreakableBody(world, o)) houses.Add(o);
            HashSet<long> used = new HashSet<long>();
            int count = 0;
            for (int i = 0; i < houses.Count && count < maxTiles; i++)
            {
                for (int j = i + 1; j < houses.Count && count < maxTiles; j++)
                {
                    Obstacle a = houses[i];
                    Obstacle b = houses[j];
                    double dx = System.Math.Max(0.0, System.Math.Max(a.X0 - b.X1, b.X0 - a.X1));
                    double dy = System.Math.Max(0.0, System.Math.Max(a.Y0 - b.Y1, b.Y0 - a.Y1));
                    double dist = System.Math.Sqrt(dx * dx + dy * dy);
                    if (dist < 1.5 || dist > 12.0) continue;
                    // Hueco entre ambas: en cada eje, el tramo libre entre bordes o el solape de los lados.
                    double x0 = dx > 0 ? System.Math.Min(a.X1, b.X1) : System.Math.Max(a.X0, b.X0);
                    double x1 = dx > 0 ? System.Math.Max(a.X0, b.X0) : System.Math.Min(a.X1, b.X1);
                    double y0 = dy > 0 ? System.Math.Min(a.Y1, b.Y1) : System.Math.Max(a.Y0, b.Y0);
                    double y1 = dy > 0 ? System.Math.Max(a.Y0, b.Y0) : System.Math.Min(a.Y1, b.Y1);
                    if (x1 <= x0 || y1 <= y0) continue;
                    for (double x = x0 + step / 2; x < x1 && count < maxTiles; x += step)
                    {
                        for (double y = y0 + step / 2; y < y1 && count < maxTiles; y += step)
                        {
                            long key = (long)System.Math.Floor(x / step) * 100003L + (long)System.Math.Floor(y / step);
                            if (!used.Add(key)) continue;
                            // Algún hueco en la calle: aspecto gastado y menos piezas.
                            if (random.NextDouble() < 0.12) continue;
                            if (world.Collides(x, y) || world.Collides(x - 0.25, y - 0.25) || world.Collides(x + 0.25, y - 0.25)
                                || world.Collides(x - 0.25, y + 0.25) || world.Collides(x + 0.25, y + 0.25)) continue;
                            Vector3 at = session.ToWorld(x + Rand(-0.04f, 0.04f), y + Rand(-0.04f, 0.04f));
                            Static(Shapes.Cube, at + Vector3.up * 0.022f, Quaternion.Euler(0f, Rand(-12f, 12f), 0f), new Vector3(Rand(0.4f, 0.5f), 0.025f, Rand(0.4f, 0.5f)), random.NextDouble() < 0.5 ? cobbleA : cobbleB);
                            count++;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Cuerdas de ropa tendida entre fachadas enfrentadas de la calle principal, a 4 m del suelo: la ropa cuelga
        /// hasta 3,5 m, por encima de cualquiera. Como mucho seis cuerdas; no ocupan suelo jugable.
        /// </summary>
        private void Laundry()
        {
            Material cord = Paint(new Color(0.2f, 0.18f, 0.15f));
            Color[] cloth = { new Color(0.9f, 0.88f, 0.8f), new Color(0.7f, 0.25f, 0.2f), new Color(0.3f, 0.4f, 0.6f), new Color(0.85f, 0.75f, 0.45f) };
            bool[] used = new bool[frontHouses.Count];
            int ropes = 0;
            for (int i = 0; i < frontHouses.Count && ropes < 6; i++)
            {
                if (used[i]) continue;
                FrontHouse a = frontHouses[i];
                for (int j = i + 1; j < frontHouses.Count; j++)
                {
                    FrontHouse b = frontHouses[j];
                    if (used[j] || Vector3.Dot(a.Toward, b.Toward) > -0.9f) continue;
                    Vector3 across = a.Toward;
                    Vector3 lateral = new Vector3(Mathf.Abs(across.z), 0f, Mathf.Abs(across.x));
                    float offset = Mathf.Abs(Vector3.Dot(b.Center - a.Center, lateral));
                    float gap = Mathf.Abs(Vector3.Dot(b.Center - a.Center, across)) - Half(a) - Half(b);
                    if (offset > 3f || gap < 6f || gap > 24f) continue;
                    used[i] = true;
                    used[j] = true;
                    ropes++;
                    Vector3 p0 = a.Center + a.Toward * (Half(a) + 0.04f) + Vector3.up * 4.2f;
                    Vector3 p1 = b.Center + b.Toward * (Half(b) + 0.04f) + Vector3.up * 4.2f;
                    Vector3 mid = (p0 + p1) / 2f - Vector3.up * 0.45f;
                    Static(Shapes.Cube, (p0 + mid) / 2f, Quaternion.LookRotation(mid - p0), new Vector3(0.025f, 0.025f, Vector3.Distance(p0, mid)), cord);
                    Static(Shapes.Cube, (mid + p1) / 2f, Quaternion.LookRotation(p1 - mid), new Vector3(0.025f, 0.025f, Vector3.Distance(mid, p1)), cord);
                    for (int k = 0; k < 4; k++)
                    {
                        float t = 0.25f + k * 0.17f;
                        Vector3 on = Vector3.Lerp(p0, p1, t);
                        on.y = 4.2f - 0.45f * (1f - Mathf.Pow(2f * t - 1f, 2f)) - 0.35f;
                        Static(Shapes.Cube, on, Quaternion.LookRotation(Vector3.Cross(Vector3.up, across)), new Vector3(0.5f, 0.7f, 0.02f), Paint(cloth[(i + k) % cloth.Length]));
                    }
                    break;
                }
            }
        }

        /// <summary>Medio ancho de la casa en la dirección de su fachada a la calle.</summary>
        private static float Half(FrontHouse h)
        {
            return (Mathf.Abs(h.Toward.x) * h.Sx + Mathf.Abs(h.Toward.z) * h.Sz) / 2f;
        }

        /// <summary>Olivos, cipreses y pinos en las lomas, siempre fuera de la zona de juego.</summary>
        private void Countryside(float w, float h)
        {
            Material trunk = De("corteza", new Color(0.3f, 0.24f, 0.18f));
            Material cypress = Paint(new Color(0.16f, 0.24f, 0.15f));
            Material pine = Paint(new Color(0.22f, 0.3f, 0.18f));
            for (int i = 0; i < 520; i++)
            {
                float x = Rand(-380f, w + 380f);
                float z = Rand(-380f, h + 380f);
                if ((x > -14f && x < w + 14f && z > -14f && z < h + 14f) || OuterStream(w, h, x, z)) continue;
                Vector3 at = new Vector3(x, OuterHeight(w, h, x, z) - 0.1f, z);
                float kind = (float)random.NextDouble();
                float s = Rand(0.8f, 1.3f);
                if (kind < 0.6f)
                {
                    Static(Shapes.Hex, at + Vector3.up * 0.9f * s, Quaternion.Euler(Rand(-8f, 8f), 0f, Rand(-8f, 8f)), new Vector3(0.45f, 1.8f, 0.45f) * s, trunk);
                    Static(Shapes.Ico, at + Vector3.up * 2.4f * s, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(3.2f, 1.8f, 3f) * s, leaves);
                    Static(Shapes.Ico, at + new Vector3(0.7f, 2.9f, 0.3f) * s, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(1.9f, 1.3f, 1.8f) * s, leaves);
                }
                else if (kind < 0.8f)
                {
                    Static(Shapes.Ico, at + Vector3.up * 3.5f * s, Quaternion.identity, new Vector3(1.4f, 7.5f, 1.4f) * s, cypress);
                }
                else
                {
                    Static(Shapes.Hex, at + Vector3.up * 2.5f * s, Quaternion.identity, new Vector3(0.4f, 5f, 0.4f) * s, trunk);
                    Static(Shapes.Ico, at + Vector3.up * 5.6f * s, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(4.5f, 2f, 4.5f) * s, pine);
                }
            }
        }

        /// <summary>Matas y piedras bajas dentro del campo: no tapan a nadie, igual que en el núcleo.</summary>
        private void Scrub(World world)
        {
            Material bush = Paint(new Color(0.42f, 0.42f, 0.27f));
            Material pebble = Paint(new Color(0.55f, 0.5f, 0.43f));
            for (int i = 0; i < 260; i++)
            {
                double x = random.NextDouble() * world.Width;
                double y = random.NextDouble() * world.Height;
                if (world.Collides(x, y) || (vegaPalette && VegaRouteTouches(world, x, y, 0.6))) continue;
                Vector3 at = session.ToWorld(x, y);
                if (i % 3 == 0) Static(Shapes.Ico, at + Vector3.up * 0.05f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.2f, 0.5f), 0.15f, Rand(0.2f, 0.45f)), pebble);
                else Static(Shapes.Ico, at + Vector3.up * 0.12f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.5f, 1f), Rand(0.25f, 0.45f), Rand(0.5f, 1f)), bush);
            }
        }

        /// <summary>
        /// Detalles que quitan el aire de campo de pruebas: cráteres, hierba, postes de telégrafo, alambradas
        /// y pueblos lejanos en las lomas. Nada de esto está en el núcleo: no tapa ni protege a nadie.
        /// </summary>
        private void Dressing(World world)
        {
            float w = (float)world.Width;
            float h = (float)world.Height;
            Material scorch = De("tierra", new Color(0.3f, 0.25f, 0.2f));
            Material earth = De("tierra", new Color(0.5f, 0.42f, 0.31f));
            // Cráteres de artillería en el terreno abierto.
            for (int i = 0; i < 26; i++)
            {
                double x = random.NextDouble() * world.Width;
                double y = random.NextDouble() * world.Height;
                if (world.Collides(x, y) || (vegaPalette && VegaRouteTouches(world, x, y, 0.6))) continue;
                Vector3 at = session.ToWorld(x, y);
                float r = Rand(1.2f, 2.8f);
                Static(Shapes.Hex, at + Vector3.up * 0.005f, Quaternion.Euler(0f, Rand(0f, 60f), 0f), new Vector3(r * 2f, 0.02f, r * 2f), scorch);
                for (int k = 0; k < 7; k++)
                {
                    float a = k * Mathf.PI * 2f / 7f + Rand(0f, 0.4f);
                    Static(Shapes.Wedge, at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 180f, 0f), new Vector3(r * 0.6f, Rand(0.15f, 0.3f), r * 0.9f), earth);
                }
            }
            // Matas de hierba seca: tres briznas inclinadas por mata.
            Material grass = Paint(new Color(0.6f, 0.55f, 0.33f));
            Material grassDark = Paint(new Color(0.46f, 0.45f, 0.27f));
            // Donde ya nace hierba de verdad, estas briznas sobran.
            for (int i = 0; i < (praderaComun ? 0 : 700); i++)
            {
                double x = random.NextDouble() * world.Width;
                double y = random.NextDouble() * world.Height;
                if (world.Collides(x, y) || (vegaPalette && VegaRouteTouches(world, x, y, 0.6))) continue;
                Vector3 at = session.ToWorld(x, y);
                Material m = i % 3 == 0 ? grassDark : grass;
                for (int k = 0; k < 3; k++)
                {
                    Static(Shapes.Cube, at + new Vector3(Rand(-0.1f, 0.1f), 0.15f, Rand(-0.1f, 0.1f)), Quaternion.Euler(Rand(-25f, 25f), Rand(0f, 180f), Rand(-25f, 25f)), new Vector3(0.03f, Rand(0.2f, 0.4f), 0.008f), m);
                }
            }
            // Línea de telégrafo a lo largo del camino, con los cables.
            Material pole = De("corteza", new Color(0.32f, 0.25f, 0.18f));
            Material wire = Paint(new Color(0.12f, 0.12f, 0.12f));
            float lineZ = h + 10f;
            Vector3 last = Vector3.zero;
            for (float x = -120f; x < w + 120f; x += 32f)
            {
                Vector3 at = new Vector3(x, 0f, lineZ + Mathf.Sin(x * 0.01f) * 4f);
                at.y = OuterHeight(w, h, at.x, at.z);
                Static(Shapes.Hex, at + Vector3.up * 3.5f, Quaternion.Euler(Rand(-3f, 3f), 0f, Rand(-3f, 3f)), new Vector3(0.2f, 7f, 0.2f), pole);
                Static(Shapes.Cube, at + Vector3.up * 6.7f, Quaternion.identity, new Vector3(0.1f, 0.1f, 1.2f), pole);
                if (x > -120f)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 a = last + new Vector3(0f, 6.75f, k * 0.5f);
                        Vector3 b = at + new Vector3(0f, 6.75f, k * 0.5f);
                        Vector3 mid = (a + b) / 2f - Vector3.up * 0.35f;
                        Static(Shapes.Cube, (a + mid) / 2f, Quaternion.LookRotation(mid - a), new Vector3(0.025f, 0.025f, Vector3.Distance(a, mid)), wire);
                        Static(Shapes.Cube, (mid + b) / 2f, Quaternion.LookRotation(b - mid), new Vector3(0.025f, 0.025f, Vector3.Distance(mid, b)), wire);
                    }
                }
                last = at;
            }
            // Alambradas de estacas y espino delante de los parapetos largos.
            Material stake = De("corteza", new Color(0.36f, 0.28f, 0.2f));
            foreach (Obstacle o in world.Obstacles)
            {
                float sx = (float)(o.X1 - o.X0);
                float sz = (float)(o.Y1 - o.Y0);
                if (o.Tall || Mathf.Max(sx, sz) < 6f || Mathf.Min(sx, sz) > 1.6f) continue;
                Vector3 center = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0);
                bool alongX = sx >= sz;
                // Del lado que mira al centro del mapa, por donde vendría el enemigo.
                Vector3 toward = alongX ? new Vector3(0f, 0f, center.z < h / 2f ? 1f : -1f) : new Vector3(center.x < w / 2f ? 1f : -1f, 0f, 0f);
                Vector3 along = alongX ? Vector3.right : Vector3.forward;
                float length = Mathf.Max(sx, sz);
                Vector3 start = center + toward * 3.2f - along * (length / 2f);
                Vector3 previous = start;
                for (float d = 0f; d <= length; d += 2.5f)
                {
                    Vector3 at = start + along * d;
                    Static(Shapes.Cube, at + Vector3.up * 0.5f, Quaternion.Euler(Rand(-8f, 8f), 0f, Rand(-8f, 8f)), new Vector3(0.07f, 1f, 0.07f), stake);
                    if (d > 0f)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 a = previous + Vector3.up * (0.25f + k * 0.3f);
                            Vector3 b = at + Vector3.up * (0.25f + ((k + 1) % 3) * 0.3f);
                            Static(Shapes.Cube, (a + b) / 2f, Quaternion.LookRotation(b - a), new Vector3(0.015f, 0.015f, Vector3.Distance(a, b)), wire);
                        }
                    }
                    previous = at;
                }
            }
            // Pueblos lejanos en las lomas, con su iglesia: dan escala y profundidad.
            for (int v = 0; v < 3; v++)
            {
                float angle = v * 2.1f + 0.6f;
                Vector3 village = new Vector3(w / 2f + Mathf.Cos(angle) * (w / 2f + 260f), 0f, h / 2f + Mathf.Sin(angle) * (h / 2f + 230f));
                for (int i = 0; i < 18; i++)
                {
                    Vector3 at = village + new Vector3(Rand(-45f, 45f), 0f, Rand(-35f, 35f));
                    at.y = OuterHeight(w, h, at.x, at.z) - 0.5f;
                    float sx = Rand(6f, 11f);
                    float sz = Rand(5f, 8f);
                    float tall = Rand(4f, 7f);
                    Quaternion turn = Quaternion.Euler(0f, Rand(-15f, 15f) + (i % 2) * 90f, 0f);
                    Static(Shapes.Cube, at + Vector3.up * tall / 2f, turn, new Vector3(sx, tall, sz), plaster);
                    Static(Shapes.Prism, at + Vector3.up * tall, turn * Quaternion.Euler(0f, 90f, 0f), new Vector3(sz + 0.6f, sz * 0.32f, sx + 0.6f), tiles);
                }
                Vector3 church = village + new Vector3(0f, 0f, 8f);
                church.y = Shapes.TerrainHeight(w, h, church.x, church.z, 7) - 0.5f;
                Static(Shapes.Cube, church + new Vector3(0f, 6f, 0f), Quaternion.identity, new Vector3(10f, 12f, 22f), stone);
                Static(Shapes.Prism, church + new Vector3(0f, 12f, 0f), Quaternion.identity, new Vector3(10.6f, 4f, 22.6f), tiles);
                Static(Shapes.Cube, church + new Vector3(0f, 11f, -13f), Quaternion.identity, new Vector3(5f, 22f, 5f), stone);
                Static(Shapes.Cube, church + new Vector3(0f, 22.6f, -13f), Quaternion.Euler(0f, 45f, 0f), new Vector3(3.6f, 3.2f, 3.6f), tiles);
            }
        }

        /// <summary>Mástil con tres banderas: blanca (neutral), tricolor republicana y rojigualda nacional.</summary>
        private void Flagpole(int index, Sector s)
        {
            Vector3 at = session.ToWorld(s.X, s.Y);
            Static(Shapes.Hex, at + Vector3.up * 4.5f, Quaternion.identity, new Vector3(0.14f, 9f, 0.14f), Paint(new Color(0.3f, 0.22f, 0.16f)));
            if (arenTono <= 0f) Static(Shapes.Cube, at + Vector3.up * 0.25f, Quaternion.identity, new Vector3(1.4f, 0.5f, 1.4f), stone);
            int marks = galeriaMap ? 0 : 32;
            Material stake = De("corteza", new Color(0.85f, 0.82f, 0.74f));
            for (int i = 0; i < marks; i++)
            {
                float a = i * Mathf.PI * 2f / marks;
                double x = s.X + Mathf.Cos(a) * s.Radius, y = s.Y + Mathf.Sin(a) * s.Radius;
                if (session.Sim.World.Collides(x, y)) continue;
                Static(Shapes.Hex, session.ToWorld(x, y) + Vector3.up * 0.25f, Quaternion.identity, new Vector3(0.12f, 0.5f, 0.12f), stake);
            }
            Color red = new Color(0.75f, 0.12f, 0.1f);
            Color yellow = new Color(0.95f, 0.8f, 0.15f);
            GameObject neutral = Cloth("Bandera neutral", at);
            Part(Shapes.Cube, neutral.transform, new Vector3(1.27f, 8.1f, 0f), new Vector3(2.4f, 1.5f, 0.06f), Paint(new Color(0.88f, 0.86f, 0.8f)));
            GameObject republic = Cloth("Bandera republicana", at);
            Part(Shapes.Cube, republic.transform, new Vector3(1.27f, 8.6f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(red));
            Part(Shapes.Cube, republic.transform, new Vector3(1.27f, 8.1f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(yellow));
            Part(Shapes.Cube, republic.transform, new Vector3(1.27f, 7.6f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(new Color(0.42f, 0.2f, 0.5f)));
            GameObject national = Cloth("Bandera nacional", at);
            Part(Shapes.Cube, national.transform, new Vector3(1.27f, 8.65f, 0f), new Vector3(2.4f, 0.38f, 0.06f), Paint(red));
            Part(Shapes.Cube, national.transform, new Vector3(1.27f, 8.1f, 0f), new Vector3(2.4f, 0.74f, 0.06f), Paint(yellow));
            Part(Shapes.Cube, national.transform, new Vector3(1.27f, 7.55f, 0f), new Vector3(2.4f, 0.38f, 0.06f), Paint(red));
            flags[index] = new[] { neutral, republic, national };
        }

        private GameObject Cloth(string name, Vector3 at)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            g.transform.localPosition = at;
            g.transform.localRotation = Quaternion.Euler(0f, 42f, 0f);
            return g;
        }

        // ---- soldados ---------------------------------------------------------

        /// <summary>Ropa y rasgos de un soldado. Provisional: pendiente de la investigación de uniformes.</summary>
        public sealed class Outfit
        {
            public Color Jacket, Trousers, Puttees, Boots, Belt, Hat, Skin, Hair, Pack;
            public int HatShape;
            public float Height, Build;
            public bool Moustache, Rolled, Blanket, Bandolier, Officer;
        }

        /// <summary>Uniforme y aspecto de cada soldado, siempre el mismo para el mismo soldado.</summary>
        public static Outfit Dress(Soldier s)
        {
            Outfit o = new Outfit();
            int k = s.Id * 7919 + s.Side * 104729;
            float Pick(int salt) { return ((k * (salt * 2 + 1)) >> 3 & 1023) / 1023f; }
            o.Skin = Color.Lerp(new Color(0.88f, 0.69f, 0.55f), new Color(0.6f, 0.43f, 0.31f), Pick(1));
            o.Hair = Color.Lerp(new Color(0.08f, 0.06f, 0.05f), new Color(0.35f, 0.24f, 0.15f), Pick(2) * Pick(2));
            o.Height = 0.94f + Pick(3) * 0.12f;
            o.Build = 0.93f + Pick(4) * 0.15f;
            o.Moustache = Pick(5) < 0.3f;
            o.Boots = Color.Lerp(new Color(0.17f, 0.12f, 0.08f), new Color(0.3f, 0.2f, 0.12f), Pick(6));
            o.Belt = new Color(0.33f, 0.22f, 0.13f);
            o.Officer = s.Role == Role.Leader;
            float fade = Pick(7) * 0.12f;
            if (s.Side == 0)
            {
                // Republicanos: mono azul de miliciano o uniforme caqui pardo del Ejército Popular.
                bool overalls = s.Id % 3 == 0 && !o.Officer;
                o.Jacket = overalls ? new Color(0.2f, 0.25f, 0.36f) : new Color(0.46f, 0.4f, 0.27f);
                o.Trousers = overalls ? o.Jacket : new Color(0.36f, 0.32f, 0.22f);
                o.Puttees = overalls ? o.Trousers : new Color(0.4f, 0.36f, 0.26f);
                o.HatShape = o.Officer ? HatCap : s.Kind == 2 || s.Id % 2 == 0 ? HatGorrillo : HatAdrian;
                o.Hat = o.HatShape == HatAdrian ? new Color(0.36f, 0.36f, 0.3f) : o.HatShape == HatCap ? new Color(0.26f, 0.24f, 0.2f) : new Color(0.44f, 0.38f, 0.26f);
                o.Rolled = !o.Officer && Pick(8) < 0.3f;
                o.Bandolier = s.Kind == 0 && Pick(9) < 0.5f;
                o.Pack = new Color(0.42f, 0.36f, 0.24f);
            }
            else
            {
                // Nacionales: caqui verdoso con polainas; casco o boina roja de requeté.
                bool earthCloth = s.Id % 3 == 1 && !o.Officer;
                o.Jacket = earthCloth ? new Color(0.49f, 0.43f, 0.31f) : new Color(0.41f, 0.45f, 0.31f);
                o.Trousers = earthCloth ? new Color(0.39f, 0.34f, 0.25f) : new Color(0.37f, 0.41f, 0.28f);
                o.Puttees = new Color(0.5f, 0.48f, 0.36f);
                o.HatShape = o.Officer ? HatGorrillo : s.Kind == 2 ? HatBoina : HatTrubia;
                o.Hat = o.HatShape == HatBoina ? new Color(0.68f, 0.1f, 0.08f) : o.HatShape == HatTrubia ? new Color(0.29f, 0.32f, 0.25f) : new Color(0.42f, 0.42f, 0.3f);
                o.Blanket = s.Kind == 0 && !o.Officer && Pick(8) < 0.55f;
                o.Rolled = !o.Officer && s.Kind == Arsenal.Assault;
                o.Pack = new Color(0.36f, 0.34f, 0.24f);
            }
            // Telas desteñidas de forma distinta en cada soldado.
            o.Jacket = Color.Lerp(o.Jacket, new Color(0.7f, 0.66f, 0.55f), fade);
            o.Trousers = Color.Lerp(o.Trousers, new Color(0.7f, 0.66f, 0.55f), fade * 0.7f);
            return o;
        }

        /// <summary>Equipo visual de cada función, unido al tronco para seguir posturas y animaciones.</summary>
        private void ClassGear(Transform torso, int kind, Outfit outfit, Material belt)
        {
            Material canvas = Paint(outfit.Pack);
            switch (kind)
            {
                case 1: // Apoyo
                case Arsenal.Heavy:
                    WoodenCrate(torso, new Vector3(0f, 0.14f, -0.225f), new Vector3(0.38f, 0.33f, 0.17f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Part(Shapes.Cube, torso, new Vector3(0.12f * side, 0.305f, -0.314f), new Vector3(0.032f, 0.34f, 0.014f), belt);
                    }
                    break;
                case Arsenal.Assault:
                    // Equipo compacto y asimétrico para dejar el hombro libre.
                    Part(Shapes.Cube, torso, new Vector3(0.21f, 0.16f, -0.15f), new Vector3(0.17f, 0.23f, 0.14f), canvas).localRotation = Quaternion.Euler(0f, 0f, -14f);
                    Part(Shapes.Cube, torso, new Vector3(0.23f, 0.24f, -0.226f), new Vector3(0.148f, 0.07f, 0.021f), Paint(outfit.Pack * 0.8f)).localRotation = Quaternion.Euler(0f, 0f, -14f);
                    break;
                case Arsenal.Medic:
                    // Bolsa clara al costado, visible por delante y en perfil. Conserva el brazalete existente.
                    Part(Shapes.Cube, torso, new Vector3(-0.2f, 0.04f, 0.112f), new Vector3(0.21f, 0.22f, 0.15f), Paint(new Color(0.7f, 0.66f, 0.54f)));
                    Part(Shapes.Cube, torso, new Vector3(-0.2f, 0.13f, 0.127f), new Vector3(0.205f, 0.068f, 0.155f), canvas);
                    Material red = Paint(new Color(0.75f, 0.1f, 0.08f));
                    Part(Shapes.Cube, torso, new Vector3(-0.2f, 0.035f, 0.191f), new Vector3(0.021f, 0.088f, 0.009f), red);
                    Part(Shapes.Cube, torso, new Vector3(-0.2f, 0.035f, 0.191f), new Vector3(0.088f, 0.021f, 0.009f), red);
                    break;
                case Arsenal.Engineer:
                    Transform spade = Pivot("Pala", torso, new Vector3(-0.075f, 0.27f, -0.175f));
                    spade.localRotation = Quaternion.Euler(0f, 0f, 23f);
                    Part(Shapes.Cube, spade, Vector3.zero, new Vector3(0.035f, 0.54f, 0.035f), Paint(new Color(0.39f, 0.27f, 0.15f)));
                    Part(Shapes.Hex, spade, new Vector3(0f, 0.30f, 0f), new Vector3(0.17f, 0.024f, 0.19f), Paint(new Color(0.33f, 0.34f, 0.32f))).localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Part(Shapes.Cube, torso, new Vector3(0.13f, 0.1f, -0.16f), new Vector3(0.16f, 0.12f, 0.14f), canvas);
                    Transform hammer = Pivot("Martillo", torso, new Vector3(0.19f, 0.07f, -0.16f));
                    hammer.localRotation = Quaternion.Euler(0f, 0f, -24f);
                    Part(Shapes.Cube, hammer, Vector3.zero, new Vector3(0.038f, 0.23f, 0.038f), wood);
                    Part(Shapes.Cube, hammer, new Vector3(0f, 0.11f, 0f), new Vector3(0.13f, 0.05f, 0.05f), Paint(new Color(0.26f, 0.26f, 0.24f)));
                    break;
                default:
                    // Macuto vertical y manta corta encima, dentro del ancho de los hombros.
                    Part(Shapes.Cube, torso, new Vector3(0f, 0.27f, -0.184f), new Vector3(0.245f, 0.32f, 0.147f), canvas);
                    Part(Shapes.Hex, torso, new Vector3(0f, 0.455f, -0.196f), new Vector3(0.11f, 0.28f, 0.11f), Paint(outfit.Trousers * 0.92f)).localRotation = Quaternion.Euler(0f, 0f, 90f);
                    break;
            }
        }

        /// <summary>Pieza de miembro: un tubo que nace en la articulación y crece hacia abajo.</summary>
        private Transform Down(Transform joint, float wide, float deep, float length, Material m)
        {
            Transform t = Part(Shapes.Limb, joint, Vector3.zero, new Vector3(wide, deep, length), m);
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return t;
        }

        /// <summary>Figura humana de unos 1,75 m: tronco, cuello, cabeza, piernas con rodilla y brazos con codo.</summary>
        private bool IsTrainingTarget(Soldier s)
        {
            return session.Scenario.Config.Training && s.Side == 1;
        }

        private Figure CreateTrainingTarget(Soldier s)
        {
            Transform target = Pivot("Diana " + (s.SquadIndex + 1), root.transform, session.PositionOf(s.Id));
            target.rotation = Quaternion.LookRotation(new Vector3((float)s.LookX, 0f, -(float)s.LookY));
            Material woodGrain = Paint(new Color(0.33f, 0.21f, 0.12f));
            Material canvas = Paint(new Color(0.89f, 0.8f, 0.59f));
            Material ring = Paint(new Color(0.22f, 0.18f, 0.15f));
            Material center = Paint(new Color(0.67f, 0.23f, 0.14f));
            Part(Shapes.Cube, target, new Vector3(0f, 0.04f, 0f), new Vector3(0.72f, 0.08f, 0.48f), woodGrain);
            Part(Shapes.Cube, target, new Vector3(0f, 0.63f, 0f), new Vector3(0.1f, 1.26f, 0.12f), woodGrain);
            Part(Shapes.Cube, target, new Vector3(0f, 1.17f, 0.02f), new Vector3(0.65f, 0.72f, 0.10f), woodGrain);
            Part(Shapes.Cube, target, new Vector3(0f, 1.17f, 0.075f), new Vector3(0.58f, 0.65f, 0.014f), canvas);
            Part(Shapes.Hex, target, new Vector3(0f, 1.17f, 0.087f), new Vector3(0.48f, 0.014f, 0.48f), ring).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(Shapes.Hex, target, new Vector3(0f, 1.17f, 0.099f), new Vector3(0.32f, 0.014f, 0.32f), canvas).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(Shapes.Hex, target, new Vector3(0f, 1.17f, 0.111f), new Vector3(0.15f, 0.014f, 0.15f), center).localRotation = Quaternion.Euler(90f, 0f, 0f);
            target.gameObject.SetActive(s.Alive);
            return new Figure { Root = target.gameObject };
        }

        private Figure CreateFigure(Soldier s)
        {
            Outfit o = Dress(s);
            Figure f = new Figure();
            f.Root = new GameObject("Soldado " + s.Id);
            f.Root.transform.SetParent(root.transform);
            // Escala uniforme: los brazos se colocan en coordenadas del mundo y no deben deformarse.
            f.Root.transform.localScale = Vector3.one * o.Height;
            f.Pose = Pivot("Postura", f.Root.transform, Vector3.zero);
            f.Hips = Pivot("Cadera", f.Pose, new Vector3(0f, 0.95f, 0f));
            Material jacket = Paint(o.Jacket);
            Material trousers = Paint(o.Trousers);
            Material puttees = Paint(o.Puttees);
            Material boots = Paint(o.Boots);
            Material belt = Paint(o.Belt);
            Material skin = Paint(o.Skin);
            Material hair = Paint(o.Hair);
            Part(Shapes.Cube, f.Hips, new Vector3(0f, -0.04f, 0f), new Vector3(0.36f, 0.16f, 0.22f), trousers);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform thigh = Pivot("Muslo", f.Hips, new Vector3(0.095f * side, -0.05f, 0f));
                Down(thigh, 0.17f, 0.19f, 0.46f, trousers);
                Transform shin = Pivot("Pierna", thigh, new Vector3(0f, -0.44f, 0f));
                Down(shin, 0.13f, 0.14f, 0.38f, puttees);
                Part(Shapes.Cube, shin, new Vector3(0f, -0.42f, 0.035f), new Vector3(0.12f, 0.1f, 0.27f), boots);
                Part(Shapes.Cube, shin, new Vector3(0f, -0.465f, 0.04f), new Vector3(0.13f, 0.025f, 0.29f), Paint(o.Boots * 0.6f));
                if (side < 0) { f.ThighL = thigh; f.ShinL = shin; }
                else { f.ThighR = thigh; f.ShinR = shin; }
            }
            f.Torso = Pivot("Tronco", f.Hips, Vector3.zero);
            Part(Shapes.Torso, f.Torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.44f * o.Build, 0.27f * o.Build, 0.56f), jacket).localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.07f, 0f), new Vector3(0.4f, 0.07f, 0.25f), belt);
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.07f, 0.13f), new Vector3(0.06f, 0.05f, 0.02f), Paint(new Color(0.6f, 0.55f, 0.4f)));
            // Cartucheras de cuero a ambos lados de la hebilla.
            Part(Shapes.Cube, f.Torso, new Vector3(-0.12f, 0.09f, 0.13f), new Vector3(0.11f, 0.09f, 0.06f), belt);
            Part(Shapes.Cube, f.Torso, new Vector3(0.12f, 0.09f, 0.13f), new Vector3(0.11f, 0.09f, 0.06f), belt);
            // Bolsillos de pecho y cuello de la guerrera.
            Part(Shapes.Cube, f.Torso, new Vector3(-0.1f, 0.42f, 0.125f), new Vector3(0.1f, 0.1f, 0.02f), Paint(o.Jacket * 0.88f));
            Part(Shapes.Cube, f.Torso, new Vector3(0.1f, 0.42f, 0.125f), new Vector3(0.1f, 0.1f, 0.02f), Paint(o.Jacket * 0.88f));
            Part(Shapes.Limb, f.Torso, new Vector3(0f, 0.56f, 0f), new Vector3(0.2f, 0.17f, 0.06f), Paint(o.Jacket * 0.92f)).localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (o.Bandolier) Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.32f, 0.13f), new Vector3(0.06f, 0.62f, 0.03f), belt).localRotation = Quaternion.Euler(0f, 0f, 34f);
            else Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.34f, 0.13f), new Vector3(0.045f, 0.6f, 0.02f), belt).localRotation = Quaternion.Euler(0f, 0f, 32f);
            if (o.Blanket)
            {
                // Manta enrollada en bandolera, muy de la infantería nacional.
                Part(Shapes.Limb, f.Torso, new Vector3(0.18f, 0.62f, 0f), new Vector3(0.11f, 0.11f, 0.78f), Paint(new Color(0.5f, 0.46f, 0.38f))).localRotation = Quaternion.Euler(90f, 0f, -38f);
            }
            ClassGear(f.Torso, s.Kind, o, belt);
            // Cantimplora y bayoneta o pistolera.
            Part(Shapes.Hex, f.Torso, new Vector3(0.2f, 0.0f, -0.06f), new Vector3(0.1f, 0.16f, 0.1f), Paint(new Color(0.3f, 0.32f, 0.28f)));
            if (o.Officer) Part(Shapes.Cube, f.Torso, new Vector3(-0.21f, 0.0f, 0.05f), new Vector3(0.05f, 0.16f, 0.1f), Paint(new Color(0.25f, 0.15f, 0.08f)));
            else Part(Shapes.Cube, f.Torso, new Vector3(-0.21f, -0.06f, -0.04f), new Vector3(0.025f, 0.3f, 0.04f), Paint(new Color(0.15f, 0.14f, 0.12f)));
            // Cuello, cabeza, nariz, orejas, pelo y bigote.
            Part(Shapes.Limb, f.Torso, new Vector3(0f, 0.57f, 0.01f), new Vector3(0.11f, 0.11f, 0.1f), skin).localRotation = Quaternion.Euler(-90f, 0f, 0f);
            Transform head = Pivot("Cabeza", f.Torso, new Vector3(0f, 0.75f, 0.015f));
            Part(Shapes.Ico, head, Vector3.zero, new Vector3(0.19f, 0.235f, 0.22f), skin);
            Part(Shapes.Cube, head, new Vector3(0f, -0.07f, 0.02f), new Vector3(0.14f, 0.07f, 0.15f), skin);
            Part(Shapes.Cube, head, new Vector3(0f, -0.005f, 0.11f), new Vector3(0.035f, 0.05f, 0.04f), skin).localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Part(Shapes.Cube, head, new Vector3(0.1f, 0f, -0.005f), new Vector3(0.025f, 0.055f, 0.04f), skin);
            Part(Shapes.Cube, head, new Vector3(-0.1f, 0f, -0.005f), new Vector3(0.025f, 0.055f, 0.04f), skin);
            Part(Shapes.Cube, head, new Vector3(0f, 0.035f, 0.1f), new Vector3(0.13f, 0.016f, 0.02f), hair);
            Part(Shapes.Cube, head, new Vector3(0f, 0.02f, -0.07f), new Vector3(0.18f, 0.12f, 0.08f), hair);
            if (o.Moustache) Part(Shapes.Cube, head, new Vector3(0f, -0.045f, 0.11f), new Vector3(0.07f, 0.014f, 0.02f), hair);
            Headgear(head, o.HatShape, Paint(o.Hat));
            f.Head = head;
            // Brazos: los tramos cuelgan de la raíz y se colocan cada fotograma hacia las manos.
            Material forearm = o.Rolled ? skin : jacket;
            f.Arms = new Transform[6];
            for (int side = 0; side < 2; side++)
            {
                Transform upper = Pivot(side == 0 ? "Brazo derecho" : "Brazo izquierdo", f.Root.transform, Vector3.zero);
                Part(Shapes.Limb, upper, Vector3.zero, new Vector3(0.11f, 0.11f, ArmUpper + 0.02f), jacket);
                Transform lower = Pivot("Antebrazo", f.Root.transform, Vector3.zero);
                Part(Shapes.Limb, lower, Vector3.zero, new Vector3(0.095f, 0.09f, ArmLower - 0.02f), forearm);
                Transform hand = Pivot("Mano", f.Root.transform, Vector3.zero);
                Part(Shapes.Cube, hand, new Vector3(0f, 0f, 0.03f), new Vector3(0.08f, 0.04f, 0.1f), skin);
                Part(Shapes.Cube, hand, new Vector3(0.035f * (side == 0 ? -1f : 1f), 0.015f, 0.04f), new Vector3(0.025f, 0.025f, 0.06f), skin);
                // Sanitario: brazalete blanco con cruz roja en el brazo izquierdo (side 1).
                if (s.IsMedic && side == 1)
                {
                    Material white = Paint(new Color(0.92f, 0.9f, 0.84f));
                    Material red = Paint(new Color(0.75f, 0.1f, 0.08f));
                    Part(Shapes.Limb, upper, new Vector3(0f, 0f, ArmUpper * 0.45f), new Vector3(0.125f, 0.125f, 0.09f), white);
                    for (int face = -1; face <= 1; face += 2)
                    {
                        Part(Shapes.Cube, upper, new Vector3(0.062f * face, 0f, ArmUpper * 0.45f + 0.045f), new Vector3(0.01f, 0.05f, 0.016f), red);
                        Part(Shapes.Cube, upper, new Vector3(0.062f * face, 0f, ArmUpper * 0.45f + 0.045f), new Vector3(0.01f, 0.016f, 0.05f), red);
                    }
                }
                f.Arms[side * 3] = upper;
                f.Arms[side * 3 + 1] = lower;
                f.Arms[side * 3 + 2] = hand;
            }
            f.Weapon = Pivot("Arma", f.Torso, new Vector3(0.12f, 0.3f, 0.3f));
            f.Gun = Gunsmith.Build(Gunsmith.ModelFor(s), f.Weapon, this, true);
            f.Showing = f.Gun;
            if (FiguraAnimada.Disponible)
            {
                FiguraAnimada.Precargar();
                Animar(f, s);
            }
            return f;
        }

        /// <summary>
        /// Pone encima el soldado de Blender con sus clips y apaga los cubos. La figura de cubos sigue moviéndose
        /// oculta: de ella salen la boca del arma (fogonazo, trazadores) y la vista en primera persona.
        /// </summary>
        private void Animar(Figure f, Soldier s)
        {
            try
            {
                f.Animated = new FiguraAnimada(f.Root.transform, s);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Soldado animado no disponible, se usan los cubos: " + e.Message);
                f.Animated = null;
                return;
            }
            f.Pose.gameObject.SetActive(false);
            for (int i = 0; i < f.Arms.Length; i++) f.Arms[i].gameObject.SetActive(false);
            f.ArmsVisible = false;
        }

        private const float ThrowSeconds = 0.5f;
        private const float ArmUpper = 0.31f;
        private const float ArmLower = 0.3f;

        private void Headgear(Transform head, int shape, Material hat)
        {
            switch (shape)
            {
                case HatAdrian:
                    // Casco Adrian: cúpula, ala estrecha y cresta.
                    Part(Shapes.Ico, head, new Vector3(0f, 0.065f, -0.005f), new Vector3(0.26f, 0.19f, 0.3f), hat);
                    Part(Shapes.Hex, head, new Vector3(0f, 0.03f, -0.005f), new Vector3(0.33f, 0.018f, 0.37f), hat);
                    Part(Shapes.Cube, head, new Vector3(0f, 0.16f, -0.005f), new Vector3(0.025f, 0.04f, 0.24f), hat);
                    break;
                case HatTrubia:
                    // Casco nacional: cúpula alta con el borde vuelto hacia abajo por detrás.
                    Part(Shapes.Ico, head, new Vector3(0f, 0.07f, -0.01f), new Vector3(0.27f, 0.22f, 0.3f), hat);
                    Part(Shapes.Hex, head, new Vector3(0f, 0.0f, -0.02f), new Vector3(0.3f, 0.07f, 0.33f), hat);
                    break;
                case HatBoina:
                    Part(Shapes.Ico, head, new Vector3(0.025f, 0.09f, 0f), new Vector3(0.28f, 0.09f, 0.27f), hat);
                    Part(Shapes.Cube, head, new Vector3(0f, 0.14f, 0f), new Vector3(0.02f, 0.035f, 0.02f), hat);
                    break;
                case HatCap:
                    // Gorra de plato de oficial.
                    Part(Shapes.Hex, head, new Vector3(0f, 0.1f, 0f), new Vector3(0.26f, 0.09f, 0.26f), hat);
                    Part(Shapes.Cube, head, new Vector3(0f, 0.06f, 0.12f), new Vector3(0.18f, 0.02f, 0.09f), Paint(new Color(0.12f, 0.1f, 0.08f)));
                    break;
                default:
                    // Gorrillo de cuartel con borla.
                    Part(Shapes.Cube, head, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.09f, 0.25f), hat);
                    Part(Shapes.Ico, head, new Vector3(0f, 0.12f, 0.13f), new Vector3(0.035f, 0.045f, 0.035f), Paint(new Color(0.7f, 0.15f, 0.1f)));
                    break;
            }
        }

        private bool sinPlantas, sinSoldados, sinPueblo;
        /// <summary>Milisegundos de este fotograma en colocar soldados y en preparar la vegetación.</summary>
        public float CosteSoldados { get; private set; }
        public float CostePlantas { get; private set; }

        private static float Pasado(long since)
        {
            return (System.Diagnostics.Stopwatch.GetTimestamp() - since) * 1000f / System.Diagnostics.Stopwatch.Frequency;
        }

        /// <summary>Solo para FrameBenchmark: quita partes de la imagen y así se sabe cuánto cuesta cada una.</summary>
        public void ApagaParaMedir(bool plants, bool soldiers, bool town)
        {
            sinPlantas = plants;
            sinSoldados = soldiers;
            sinPueblo = town;
            if (!town || root == null) return;
            CierraZonas();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.gameObject.name.StartsWith("Pueblo: ", System.StringComparison.Ordinal) && r.gameObject.name != "Pueblo: campo") r.enabled = false;
        }

        private void LateUpdate()
        {
            if (figures == null || session.Sim == null) return;
            float dt = Time.deltaTime;
            long planted = System.Diagnostics.Stopwatch.GetTimestamp();
            if (Camera.main != null) MueveZonas(Camera.main.transform.position);
            if (!sinPlantas) DibujaPlantas();
            CostePlantas = Pasado(planted);
            float now = session.Sim.Tick + session.Blend;
            UpdateTrucks(dt);
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            Camera cam = Camera.main;
            Vector3 ojo = cam != null ? cam.transform.position : Vector3.zero;
            // Con el visor lo lejano se ve grande: la distancia cuenta en proporción al aumento.
            float zoom = cam != null ? Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f) / 0.7f : 1f;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                Figure f = figures[s.Id];
                // Dentro del tanque o del avión no se ve a nadie.
                bool shown = s.Alive && !sinSoldados && !(s.Riding >= 0 && VehicleModelOf(s.Riding).Enclosed);
                if (f.Root.activeSelf != shown) f.Root.SetActive(shown);
                if (!shown) continue;
                // F03-023: montado, el soldado va sentado en su asiento y mira como el camión.
                Vector3 seatAt;
                float truckYaw;
                if (s.Riding >= 0 && RiderPose(s.Id, out seatAt, out truckYaw))
                {
                    f.Root.transform.position = seatAt;
                    Vector3[] apoyosDe;
                    f.Root.transform.rotation = RiderTurn(s, out apoyosDe);
                    if (f.Animated != null) f.Animated.Apoyos = apoyosDe;
                    if (f.Gun != null) Animate(f, s, dt, now);
                    if (f.Animated != null)
                    {
                        Vector3 eye;
                        f.Animated.AlturaAsiento = VehicleModelOf(s.Riding).Fixed ? 0.5f : RiderEye(s.Id, out eye) ? Mathf.Clamp(eye.y - seatAt.y - 0.66f, 0.12f, 1f) : 0.49f;
                        f.Animated.EnElAire = false;
                        f.Animated.Lejos = false;
                        f.Animated.EnDosRuedas = VehicleModelOf(s.Riding).Small;
                        f.Animated.Puerta = 0f;
                        f.Animated.Actualizar(s, now, false, f.ThrowAt, f.Flinch);
                    }
                    continue;
                }
                f.Root.transform.position = session.PositionOf(s.Id);
                if (f.Gun == null) continue;
                Vector3 look = new Vector3((float)s.LookX, 0f, -(float)s.LookY);
                if (look.sqrMagnitude > 0.001f) f.Root.transform.rotation = Quaternion.Slerp(f.Root.transform.rotation, Quaternion.LookRotation(look), dt * 12f);
                float away = (f.Root.transform.position - ojo).magnitude * zoom;
                // La figura de cubos va oculta bajo la animada; de lejos solo hace falta que se le pase el golpe.
                if (f.Animated == null || away < 25f) Animate(f, s, dt, now);
                else f.Flinch = Mathf.MoveTowards(f.Flinch, 0f, dt * 4f);
                if (f.Animated != null)
                {
                    // También se ve a quien se venda a sí mismo: antes solo se agachaba y se quedaba quieto.
                    bool other = s.IsMedic && s.BandageTarget >= 0 && s.BandageTarget != s.Id;
                    bool treating = s.BandageProgress > 0 && !s.Prone && (other || s.Speed < 0.3);
                    f.Animated.Reanimando = treating && other && !session.Sim.Soldiers[s.BandageTarget].Alive;
                    f.Animated.Lejos = away > 45f;
                    f.Animated.Detalle(away, away > 6f && Tapar && !horizonte.Vacio && horizonte.Tapa(new Bounds(f.Root.transform.position + Vector3.up, new Vector3(3f, 2.4f, 3f))));
                    World world = session.Sim.World;
                    f.Animated.Puerta = !s.Prone && s.Speed > 0.5 && world.IsNarrow(world.CellAt(s.X, s.Y)) ? 1f : 0f;
                    f.Animated.EnElAire = session.Sim.Airborne(s);
                    f.Animated.Actualizar(s, now, treating, f.ThrowAt, f.Flinch);
                }
            }
            CosteSoldados = Pasado(began);
            UpdateSurrenders(dt);
            LeaderGestures();
            for (int i = 0; i < flags.Length; i++)
            {
                Sector sec = session.Sim.World.Sectors[i];
                int show = sec.Owner < 0 || !sec.Active ? 0 : sec.Owner + 1;
                for (int k = 0; k < 3; k++)
                {
                    if (flags[i][k].activeSelf != (k == show)) flags[i][k].SetActive(k == show);
                }
                // La posición parte del pie del mástil, incluso cuando cambia el propietario.
                float lift = sec.Owner < 0 ? 0f : (1f - Mathf.Abs((float)sec.Control)) * -5f;
                flags[i][show].transform.localPosition = session.ToWorld(sec.X, sec.Y) + Vector3.up * lift;
            }
            UpdateBarricades();
            UpdateSandbags();
            UpdateBreakables();
            ShowAidCrates();
            ShowAmmoCrates();
            DrawGrenades(now);
            DibujaProyectiles();
            PonHoyos();
            CaenArboles(dt);
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                Effect e = effects[i];
                if (Time.time >= e.Until)
                {
                    Destroy(e.Item);
                    effects.RemoveAt(i);
                    continue;
                }
                if (e.Fall > 0f)
                {
                    // Escombro: parábola, giro y reposo al tocar el suelo.
                    e.Drift += Vector3.up * (-e.Fall * dt);
                    e.Item.transform.position += e.Drift * dt;
                    e.Item.transform.rotation = e.Item.transform.rotation * Quaternion.Euler(e.Spin.x * dt, e.Spin.y * dt, e.Spin.z * dt);
                    if (e.Item.transform.position.y < e.Floor + 0.06f)
                    {
                        Vector3 p = e.Item.transform.position;
                        e.Item.transform.position = new Vector3(p.x, e.Floor + 0.06f, p.z);
                        e.Fall = 0f;
                    }
                    continue;
                }
                if (e.Grow <= 0f) continue;
                float age = (Time.time - e.Born) / (e.Until - e.Born);
                if (e.Billboard && Camera.main != null) e.Item.transform.rotation = Camera.main.transform.rotation;
                float fade = e.Billboard ? 1f - Mathf.Clamp01((age - 0.65f) / 0.35f) : 1f - age * 0.3f;
                e.Item.transform.localScale = e.Size * ((1f + age * e.Grow) * fade);
                e.Item.transform.position += e.Drift * dt;
            }
            UpdateParticles(dt);
            Ambient(dt);
        }

        /// <summary>Paso, carrera, agacharse, tumbarse, apuntar, recargar y accionar el cerrojo.</summary>
        private void Animate(Figure f, Soldier s, float dt, float now)
        {
            // El sanitario que venda a otro se agacha junto al herido.
            bool treating = s.IsMedic && s.BandageTarget >= 0 && s.BandageTarget != s.Id && s.BandageProgress > 0;
            f.Crouch = Mathf.MoveTowards(f.Crouch, (s.Crouched || treating) && !s.Prone ? 1f : 0f, dt * 4f);
            f.Prone = Mathf.MoveTowards(f.Prone, s.Prone ? 1f : 0f, dt * 2.2f);
            f.Flinch = Mathf.MoveTowards(f.Flinch, 0f, dt * 4f);
            float reload = s.ReloadUntil > 0 ? Mathf.Clamp01(1f - (s.ReloadUntil - now) / s.Weapon.ReloadTicks) : -1f;
            float sinceShot = (now - s.LastShotTick) / Simulation.TicksPerSecond;
            bool raised = s.Intent.Aim || sinceShot < 2f;
            f.Raise = Mathf.MoveTowards(f.Raise, raised && reload < 0f ? 1f : 0f, dt * 5f);
            // Montado en un camión no anda: su velocidad es la del vehículo.
            bool seated = s.Riding >= 0;
            float speed = seated ? 0f : (float)s.Speed;
            bool running = speed > 4f;
            f.Run = Mathf.MoveTowards(f.Run, running ? 1f : 0f, dt * 4f);
            f.Stride += speed * dt * (running ? 2.6f : 3.2f);
            float amount = Mathf.Clamp01(speed / 3f) * (1f - f.Prone);
            float swing = Mathf.Sin(f.Stride) * (running ? 42f : 28f) * amount;
            float bendL = Mathf.Max(0f, -Mathf.Sin(f.Stride)) * 50f * amount;
            float bendR = Mathf.Max(0f, Mathf.Sin(f.Stride)) * 50f * amount;
            // Al tumbarse o levantarse pasa por la rodilla, como una persona.
            float kneel = Mathf.Max(f.Crouch, Mathf.Sin(f.Prone * Mathf.PI) * 0.9f);
            float flat = Ease(f.Prone);
            f.ThighL.localRotation = Quaternion.Euler(swing - kneel * 80f, 0f, -flat * 8f);
            f.ThighR.localRotation = Quaternion.Euler(-swing - kneel * 15f, 0f, flat * 14f);
            f.ShinL.localRotation = Quaternion.Euler(bendL + kneel * 85f, 0f, 0f);
            f.ShinR.localRotation = Quaternion.Euler(bendR + kneel * 100f + flat * 20f, 0f, 0f);
            float bob = Mathf.Abs(Mathf.Cos(f.Stride)) * 0.05f * amount;
            f.Hips.localPosition = new Vector3(0f, 0.95f - kneel * 0.42f + bob, 0f);
            if (seated)
            {
                // Sentado: muslos casi horizontales, piernas colgando y pies en el suelo del camión.
                f.ThighL.localRotation = Quaternion.Euler(-82f, 0f, -3f);
                f.ThighR.localRotation = Quaternion.Euler(-82f, 0f, 3f);
                f.ShinL.localRotation = Quaternion.Euler(84f, 0f, 0f);
                f.ShinR.localRotation = Quaternion.Euler(84f, 0f, 0f);
                f.Hips.localPosition = new Vector3(0f, 0.52f, 0f);
            }
            float lean = Mathf.Lerp(speed * 2f, 16f, f.Run);
            // Al encarar el arma, el tronco gira y adelanta el hombro izquierdo.
            f.Torso.localRotation = Quaternion.Euler(lean * (1f - f.Raise * 0.7f) + kneel * 8f - f.Flinch * 14f, Mathf.Sin(f.Stride) * 6f * amount * (1f - f.Raise) - f.Raise * 14f * (1f - flat), 0f);
            // Tumbado, la cabeza se levanta para mirar al frente.
            f.Head.localRotation = Quaternion.Euler(-flat * 70f + f.Flinch * 10f + (treating ? 25f : 0f), 0f, 0f);
            f.Pose.localRotation = Quaternion.Euler(flat * 84f, 0f, 0f);
            f.Pose.localPosition = new Vector3(0f, flat * 0.15f, -flat * 1.05f);

            // El arma: baja y cruzada al andar, al pecho al correr, al hombro al apuntar.
            Vector3 low = new Vector3(0.1f, 0.3f, 0.3f);
            Vector3 shoulder = new Vector3(0.13f, 0.53f, 0.36f);
            Vector3 port = new Vector3(0.02f, 0.4f, 0.24f);
            Vector3 at = Vector3.Lerp(Vector3.Lerp(low, shoulder, Ease(f.Raise)), port, Ease(f.Run) * (1f - f.Raise));
            // F03-033: arma larga o pistola. El modelo se cambia a mitad del gesto de sacar o guardar.
            float draw = (now - s.SwitchTick) / Simulation.DrawTicks;
            bool drawing = draw >= 0f && draw < 1f;
            bool wantSide = s.Slot == 1 && s.HasSidearm;
            if (wantSide && f.Side == null)
            {
                f.Side = Gunsmith.Build(s.Secondary.Rocket ? Gunsmith.Launcher : Gunsmith.Pistol, f.Weapon, this, true);
                f.Side.Root.SetActive(false);
                // Si es el soldado que el jugador ve en primera persona, sus renderizadores están ocultos: la pistola también.
                Renderer shown = f.Gun.Root.GetComponentInChildren<Renderer>(true);
                if (shown != null && !shown.enabled)
                {
                    foreach (Renderer r in f.Side.Root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                }
            }
            // F03-040: el jugador puede elegir otra arma larga al desplegar; el modelo se rehace entonces.
            int longModel = Gunsmith.ModelFor(s);
            if (f.Gun.Model != longModel)
            {
                Renderer before = f.Gun.Root.GetComponentInChildren<Renderer>(true);
                bool hidden = before != null && !before.enabled;
                bool was = f.Showing == f.Gun;
                Destroy(f.Gun.Root);
                f.Gun = Gunsmith.Build(longModel, f.Weapon, this, true);
                if (hidden) foreach (Renderer r in f.Gun.Root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                f.Gun.Root.SetActive(was);
                if (was) f.Showing = f.Gun;
            }
            GunModel wanted = wantSide ? f.Side : f.Gun;
            if (wanted != f.Showing && (!drawing || draw >= 0.5f))
            {
                f.Showing.Root.SetActive(false);
                f.Showing = wanted;
                f.Showing.Root.SetActive(true);
            }
            bool pistol = f.Showing == f.Side;
            Vector3 work;
            Vector3 handR;
            Vector3 handL;
            Gunsmith.Work(f.Showing, reload, sinceShot, s.Prone, out handR, out handL, out work);
            if (pistol)
            {
                // Arma corta: más adelantada y a la altura del pecho; las dos manos la sostienen.
                low = new Vector3(0.12f, 0.36f, 0.3f);
                shoulder = new Vector3(0.09f, 0.55f, 0.46f);
                port = new Vector3(0.06f, 0.42f, 0.3f);
                at = Vector3.Lerp(Vector3.Lerp(low, shoulder, Ease(f.Raise)), port, Ease(f.Run) * (1f - f.Raise));
            }
            Quaternion lowTurn = pistol ? Quaternion.Euler(22f, -10f, 0f) : Quaternion.Euler(28f, -18f, 0f);
            Quaternion portTurn = pistol ? Quaternion.Euler(-25f, -25f, 10f) : Quaternion.Euler(-35f, -55f, 35f);
            Quaternion turn = Quaternion.Slerp(Quaternion.Slerp(lowTurn, Quaternion.identity, Ease(f.Raise)), portTurn, Ease(f.Run) * (1f - f.Raise));
            if (reload >= 0f) at = Vector3.Lerp(at, new Vector3(0.08f, 0.36f, 0.32f), Ease(Mathf.Min(reload, 1f - reload) * 6f));
            // Tumbado, el tronco mira al frente: el arma se endereza y queda a ras de suelo.
            at = Vector3.Lerp(at, new Vector3(0.1f, 0.62f, 0.13f), flat);
            // Sacar o guardar: el arma baja a mitad del gesto y vuelve a subir.
            if (drawing) at += new Vector3(0f, -0.4f * Mathf.Sin(draw * Mathf.PI), 0f);
            turn = Quaternion.Slerp(turn, Quaternion.identity, flat);
            float recoil = sinceShot < 0.15f ? (0.15f - sinceShot) / 0.15f : 0f;
            f.Weapon.localPosition = at + new Vector3(0f, 0f, -recoil * 0.05f);
            f.Weapon.localRotation = Quaternion.Euler(-flat * 84f, 0f, 0f) * turn * Quaternion.Euler(work.x - recoil * 6f, work.y, work.z);
            f.HandsUp = Mathf.MoveTowards(f.HandsUp, s.Surrendered ? 1f : 0f, dt * 2.2f);
            if (!f.ArmsVisible) return;
            if (f.Weapon.gameObject.activeSelf == s.Surrendered) f.Weapon.gameObject.SetActive(!s.Surrendered);
            if (f.HandsUp > 0f)
            {
                RaiseArms(f);
                return;
            }
            Transform body = f.Root.transform;
            Vector3 gunAt = f.Weapon.position;
            Quaternion gunTurn = f.Weapon.rotation;
            Vector3 down = -f.Torso.up;
            float scale = body.localScale.y;
            Vector3 rightHand = gunAt + gunTurn * handR;
            float throwing = (Time.time - f.ThrowAt) / ThrowSeconds;
            if (throwing >= 0f && throwing < 1f)
            {
                // Brazo derecho atrás hasta el 40 % y, desde ahí, hacia delante soltando la granada.
                Vector3 back = f.Torso.position + f.Torso.rotation * new Vector3(0.3f, 0.66f, -0.4f) * scale;
                Vector3 front = f.Torso.position + f.Torso.rotation * new Vector3(0.2f, 0.52f, 0.55f) * scale;
                rightHand = throwing < 0.4f
                    ? Vector3.Lerp(rightHand, back, Ease(throwing / 0.4f))
                    : Vector3.Lerp(back, front, Ease((throwing - 0.4f) / 0.6f));
            }
            PoseArm(f, 0, f.Torso.position + f.Torso.rotation * new Vector3(0.21f, 0.5f, -0.03f) * scale, rightHand, down + body.right * 0.6f - body.forward * 0.3f);
            PoseArm(f, 1, f.Torso.position + f.Torso.rotation * new Vector3(-0.21f, 0.5f, 0.06f) * scale, gunAt + gunTurn * handL, down - body.right * 0.8f);
        }

        private void PoseArm(Figure f, int side, Vector3 shoulder, Vector3 hand, Vector3 pole)
        {
            float scale = f.Root.transform.localScale.y;
            Vector3 elbow = Gunsmith.Elbow(shoulder, hand, ArmUpper * scale, ArmLower * scale, pole);
            Vector3 up = f.Torso.up;
            Transform upper = f.Arms[side * 3];
            Transform lower = f.Arms[side * 3 + 1];
            Transform palm = f.Arms[side * 3 + 2];
            upper.position = shoulder;
            upper.rotation = Quaternion.LookRotation(elbow - shoulder, up);
            lower.position = elbow;
            lower.rotation = Quaternion.LookRotation(hand - elbow, up);
            palm.position = hand - (hand - elbow).normalized * 0.04f;
            palm.rotation = lower.rotation;
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // ---- efectos ----------------------------------------------------------

        private void OnEvent(GameEvent e)
        {
            if (root == null || session.Sim == null) return;
            if (e.Type == GameEvent.Shot) ShowShot(e);
            else if (e.Type == GameEvent.Death)
            {
                if (!IsTrainingTarget(session.Sim.Soldiers[e.A])) ShowFallen(e);
            }
            else if (e.Type == GameEvent.Surrendered) TakePrisoner(e);
            else if (e.Type == GameEvent.AmmoBoxPlaced)
            {
                Figure giver = figures == null ? null : figures[e.A];
                if (giver != null && giver.Animated != null && session.Sim.Soldiers[e.A].Speed < 0.5) giver.Animated.Accion("Apoyo_Dar_Municion", 1.8f);
            }
            else if (e.Type == GameEvent.Revived)
            {
                for (int i = fallen.Count - 1; i >= 0; i--)
                {
                    if (fallen[i].SoldierId != e.A) continue;
                    Destroy(fallen[i].Model);
                    fallen.RemoveAt(i);
                    break;
                }
            }
            else if (e.Type == GameEvent.GrenadeReady)
            {
                if (figures != null) figures[e.A].ThrowAt = Time.time;
            }
            else if (e.Type == GameEvent.Explosion)
            {
                Blast(session.ToWorld(e.X, e.Y), e.B);
                if (e.B > 0) TumbaSueltos(session.ToWorld(e.X, e.Y), (float)BlastKind.Edge(e.B) * 0.45f, false);
            }
            else if (SucesoAcorazado(e)) return;
            else if (e.Type == GameEvent.FlameShot) ShowFlameShot(e);
            else if (e.Type == GameEvent.MortarFired) ShowMortarShot(e);
            else if (e.Type == GameEvent.BarricadeHit || e.Type == GameEvent.BarricadeBroken || e.Type == GameEvent.BarricadeRebuilt) BarricadeEvent(e);
            else if (e.Type == GameEvent.SandbagsBuilt) SandbagEvent(e);
            else if (e.Type == GameEvent.StructureChanged || e.Type == GameEvent.StructureRepaired) BreakableEvent(e);
            else if (e.Type == GameEvent.Hit)
            {
                bool target = IsTrainingTarget(session.Sim.Soldiers[e.A]);
                Color impact = target ? new Color(0.8f, 0.65f, 0.43f) : new Color(0.45f, 0.12f, 0.1f);
                Puff(session.ToWorld(e.X, e.Y) + Vector3.up * 1.1f, impact, 0.1f, 0.25f, 2f);
                if (!target && figures != null)
                {
                    Figure hurt = figures[e.A];
                    hurt.Flinch = 1f;
                    if (hurt.Animated != null && e.B >= 0 && e.B < figures.Length && e.B != e.A)
                    {
                        Soldier from = session.Sim.Soldiers[e.B];
                        Vector3 side = hurt.Root.transform.InverseTransformPoint(session.ToWorld(from.X, from.Y));
                        hurt.Animated.LadoDelGolpe = Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg;
                    }
                }
            }
        }

        /// <summary>Boca del arma de un soldado: la real si su figura está montada, si no, la estimada.</summary>
        private Vector3 MuzzleOf(Soldier s)
        {
            // Arma montada: la boca está baja y delante, no en las manos.
            if (Simulation.Planted(s)) return session.ToWorld(s.X, s.Y) + new Vector3((float)s.LookX * 0.9f, 0.6f, -(float)s.LookY * 0.9f);
            Figure f = figures == null ? null : figures[s.Id];
            // Soldado animado: el fogonazo y el trazador salen del arma que se ve, no de la figura de cubos oculta.
            Vector3 visible;
            if (f != null && f.Animated != null && f.Root.activeSelf && f.Animated.Boca(f.Root.transform.forward, out visible)) return visible;
            if (f != null && f.Gun != null && f.Root.activeSelf) return f.Weapon.position + f.Weapon.rotation * (f.Showing ?? f.Gun).Muzzle;
            float height = s.Prone ? 0.35f : s.Crouched ? 0.95f : 1.45f;
            return session.ToWorld(s.X, s.Y) + Vector3.up * height;
        }

        /// <summary>Soldado cuya cámara en primera persona está activa, o -1.</summary>
        private int firstPerson = -1;
        private HeldWeapon held;

        private void ShowShot(GameEvent e)
        {
            if (effects.Count > 160) return;
            Soldier shooter = session.Sim.Soldiers[e.A];
            Vector3 from = MuzzleOf(shooter);
            Vector3 to = session.ToWorld(e.X, e.Y) + Vector3.up;
            float length = Vector3.Distance(from, to);
            if (length < 2f) return;
            Vector3 direction = (to - from).normalized;
            Quaternion facing = Quaternion.LookRotation(direction);
            // Trazador corto a mitad de recorrido: se ve la dirección sin una raya continua.
            float start = Mathf.Min(length * 0.3f, 8f);
            Flash(from + direction * (start + (length - start) * 0.5f), new Vector3(0.018f, 0.018f, (length - start) * 0.5f), facing, new Color(1f, 0.92f, 0.65f), 0.04f);
            // Fogonazo en estrella y humo de pólvora que se queda flotando.
            // P2-05: en primera persona, HeldWeapon ya dibuja el fogonazo (con su luz) en la boca del arma que se ve.
            // Este otro salía en la boca del cuerpo oculto, en otro sitio de la pantalla: dos fogonazos por disparo.
            // Con el visor o los prismáticos el arma en mano no se ve y este fogonazo se mantiene.
            if (held == null) held = GetComponent<HeldWeapon>();
            bool ownFlash = shooter.Id == firstPerson && held != null && held.Visible;
            if (!ownFlash)
            {
                Flash(from + direction * 0.08f, new Vector3(0.05f, 0.2f, 0.22f), facing * Quaternion.Euler(0f, 0f, e.Tick * 37f), new Color(1f, 0.78f, 0.38f), 0.05f);
                Flash(from + direction * 0.08f, new Vector3(0.2f, 0.05f, 0.22f), facing * Quaternion.Euler(0f, 0f, e.Tick * 37f), new Color(1f, 0.78f, 0.38f), 0.05f);
            }
            // P1 · humo: en primera persona, el humo opaco delante del cañón tapaba la mira y el blanco
            // durante más de un segundo. Para quien dispara desde sus propios ojos no se dibuja.
            if (shooter.Id != firstPerson) Puff(from + direction * 0.25f, new Color(0.78f, 0.76f, 0.72f), 0.22f, 1.2f, 3f);
            // Polvo donde pega la bala, sobre el relieve de ese punto (antes, a 0,1 m de altura fija).
            if (particles == null || Camera.main == null) return;
            Vector3 hit = session.ToWorld(e.X, e.Y);
            if ((hit - Camera.main.transform.position).sqrMagnitude > 32400f) return;
            Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
            World field = session.Sim.World;
            double bx = e.X + flat.x * 0.7, by = e.Y - flat.z * 0.7;
            bool wall = bx > 0.0 && by > 0.0 && bx < field.Width && by < field.Height && e.X > 0.0 && e.Y > 0.0 && e.X < field.Width && e.Y < field.Height
                && field.Covered(bx, by) != field.Covered(e.X, e.Y);
            Vector3 donde = hit + (wall ? Vector3.up * 1.15f - flat * 0.1f : Vector3.up * 0.1f);
            if (!moderno) { particles.Impacto(donde, -flat, wall); return; }
            particles.Impacto(donde, -flat, MateriaEn(e.X, e.Y, wall), clima == Weather.Rain);
            if (wall && (hit - Camera.main.transform.position).sqrMagnitude < 3600f) Agujero(e.X, e.Y, Rand(0.75f, 1.7f));
        }
        private void Flash(Vector3 position, Vector3 size, Quaternion rotation, Color color, float seconds)
        {
            Transform t = Part(Shapes.Cube, root.transform, position, size, Paint(color));
            t.rotation = rotation;
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effects.Add(new Effect { Item = t.gameObject, Born = Time.time, Until = Time.time + seconds });
        }

        private void Puff(Vector3 position, Color color, float size, float seconds, float grow)
        {
            Puff(position, color, size, seconds, grow, new Vector3(0.3f, 0.5f, 0.1f));
        }

        private void Puff(Vector3 position, Color color, float size, float seconds, float grow, Vector3 drift)
        {
            if (particles != null)
            {
                // Lámina suave en la malla común: ni objeto nuevo por disparo ni bolas con aristas.
                particles.Nube(position, drift, seconds, size * 1.5f, size * 1.5f * (1f + 0.7f * grow), color, 0.55f);
                return;
            }
            if (effects.Count > 260) return;
            Transform t = Part(Shapes.Ico, root.transform, position, Vector3.one * size, Paint(color));
            t.rotation = Quaternion.Euler(Rand(0f, 360f), Rand(0f, 360f), 0f);
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effects.Add(new Effect { Item = t.gameObject, Born = Time.time, Until = Time.time + seconds, Grow = grow, Size = Vector3.one * size, Drift = drift });
        }

        // ---- barricadas ---------------------------------------------------------

        /// <summary>Alto máximo de la barricada entera y de sus escombros, en metros.</summary>
        private const float BarricadeHeight = 2.3f;
        private const float RubbleHeight = 0.25f;

        /// <summary>Pieza suelta de una barricada: en pie en su sitio y caída cuando el daño llega a su nivel.</summary>
        private sealed class LoosePiece
        {
            public Transform Item;
            public Vector3 Rest, Fell;
            public Quaternion RestTurn, FellTurn;
            public int Level;
        }

        private sealed class BarricadeView
        {
            public Barricade Source;
            public Transform Pivot, Model, Rubble, Splinters;
            public List<LoosePiece> Loose = new List<LoosePiece>();
            /// <summary>-1 rota; 0 entera; 1 a 3 dañada. Nada se dibuja distinto si no cambia.</summary>
            public int State = -2;
            public float ShakeUntil;
            public Vector3 Center;
            public float Length, Width;
            public bool Along;
        }

        private BarricadeView[] barricades;

        private static bool IsBarricadeBody(World world, Obstacle o)
        {
            foreach (Barricade b in world.Barricades) if (ReferenceEquals(b.Body, o)) return true;
            return false;
        }

        /// <summary>Estado visual a partir del núcleo: roto, entero o nivel de daño 1 a 3 (por vida restante).</summary>
        private static int BarricadeState(Barricade b)
        {
            if (b.Broken) return -1;
            if (b.Health >= Barricade.MaxHealth) return 0;
            return b.Health >= 66.0 ? 1 : b.Health >= 33.0 ? 2 : 3;
        }

        private Transform Piece(Mesh mesh, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            Transform t = Part(mesh, parent, position, scale, material);
            t.localRotation = Quaternion.Euler(euler.x, euler.y, euler.z);
            return t;
        }

        private void Loosen(BarricadeView v, Transform item, Vector3 rest, Vector3 restEuler, Vector3 fell, Vector3 fellEuler, int level)
        {
            v.Loose.Add(new LoosePiece
            {
                Item = item, Rest = rest, RestTurn = Quaternion.Euler(restEuler.x, restEuler.y, restEuler.z),
                Fell = fell, FellTurn = Quaternion.Euler(fellEuler.x, fellEuler.y, fellEuler.z), Level = level
            });
        }

        /// <summary>
        /// Una barricada por cada del núcleo, con su propio objeto. Todo el modelo cabe en la caja del núcleo
        /// (X0..X1, Y0..Y1) con 6 cm de holgura, mide 2,3 m como mucho y se dibuja en el eje largo de la caja;
        /// los escombros miden 0,25 m como mucho y no se ven como obstáculo.
        /// </summary>
        private void BuildBarricades(World world)
        {
            barricades = new BarricadeView[world.Barricades.Length];
            for (int i = 0; i < barricades.Length; i++)
            {
                Barricade b = world.Barricades[i];
                BarricadeView v = new BarricadeView { Source = b };
                float sx = (float)(b.Body.X1 - b.Body.X0);
                float sz = (float)(b.Body.Y1 - b.Body.Y0);
                v.Along = sx >= sz;
                v.Length = Mathf.Max(sx, sz);
                v.Width = Mathf.Min(sx, sz);
                Vector3 c = session.ToWorld((b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0);
                v.Center = new Vector3(c.x, 0f, c.z);
                v.Pivot = Pivot("Barricada " + (i + 1), root.transform, v.Center);
                v.Pivot.localRotation = Quaternion.Euler(0f, v.Along ? 0f : 90f, 0f);
                v.Model = Pivot("Entera", v.Pivot, Vector3.zero);
                v.Splinters = Pivot("Astillas", v.Model, Vector3.zero);
                BuildBarricadeModel(v, i);
                v.Rubble = Pivot("Escombros", v.Pivot, Vector3.zero);
                BuildRubble(v, i);
                barricades[i] = v;
            }
        }

        private void BuildBarricadeModel(BarricadeView v, int index)
        {
            const float margin = 0.06f;
            float hx = v.Length / 2f - margin;
            float hz = v.Width / 2f - margin;
            Transform m = v.Model;
            Material beam = wood;
            Material sack = burlap;
            Material plank = Paint(new Color(0.36f, 0.25f, 0.15f));
            Material iron = Paint(new Color(0.22f, 0.21f, 0.2f));
            System.Random r = new System.Random(4100 + index);
            // Sacos terreros: tres hileras de 0,31 m hasta 0,95 m, a todo lo ancho y largo.
            int count = Mathf.Max(2, Mathf.RoundToInt(hx * 2f / 0.75f));
            for (int layer = 0; layer < 3; layer++)
            {
                bool shifted = layer % 2 == 1;
                int n = shifted ? count - 1 : count;
                float len = hx * 2f / count;
                float start = -hx + len * (shifted ? 1f : 0.5f);
                for (int k = 0; k < n; k++)
                {
                    float h = 0.3f + (float)r.NextDouble() * 0.04f;
                    Piece(Shapes.Ico, m, new Vector3(start + k * len, 0.16f + layer * 0.31f, 0f), Vector3.zero, new Vector3(len * 0.98f, h, hz * 1.96f), sack);
                }
            }
            // Postes y vigas horizontales en las dos caras.
            int posts = Mathf.Max(2, Mathf.RoundToInt(v.Length / 1.6f) + 1);
            float span = hx * 2f - 0.18f;
            float step = span / (posts - 1);
            int mid = (posts - 1) / 2;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (hz - 0.09f);
                for (int p = 0; p < posts; p++)
                {
                    float x = -hx + 0.09f + p * step;
                    Piece(Shapes.Cube, m, new Vector3(x, BarricadeHeight / 2f, z), Vector3.zero, new Vector3(0.18f, BarricadeHeight, 0.18f), beam);
                }
                Piece(Shapes.Cube, m, new Vector3(0f, 2.2f, z), Vector3.zero, new Vector3(hx * 2f, 0.14f, 0.12f), plank);
                Piece(Shapes.Cube, m, new Vector3(0f, 1.1f, z), Vector3.zero, new Vector3(hx * 2f, 0.12f, 0.12f), plank);
                // Vigas cruzadas entre cada par de postes: la del tramo central cae con el daño.
                for (int p = 0; p < posts - 1; p++)
                {
                    float x0 = -hx + 0.09f + p * step;
                    float dx = step;
                    float dy = 1.0f;
                    float length = Mathf.Sqrt(dx * dx + dy * dy) * 0.96f;
                    float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    // Reposo en el suelo del tramo: casi plana, con el largo cabiendo entre postes.
                    float cosFall = Mathf.Clamp((dx - 0.1f) / length, 0f, 1f);
                    float fall = Mathf.Atan2(Mathf.Sqrt(1f - cosFall * cosFall), cosFall) * Mathf.Rad2Deg;
                    Vector3 at = new Vector3(x0 + dx / 2f, 1.65f, z);
                    Vector3 size = new Vector3(length, 0.12f, 0.1f);
                    Transform a = Piece(Shapes.Cube, m, at, new Vector3(0f, 0f, angle), size, beam);
                    Transform b = Piece(Shapes.Cube, m, at, new Vector3(0f, 0f, -angle), size, beam);
                    if (p == mid)
                    {
                        Vector3 down = new Vector3(at.x, 1.08f + length * Mathf.Sin(fall * Mathf.Deg2Rad) / 2f + 0.06f, z);
                        Loosen(v, a, at, new Vector3(0f, 0f, angle), down, new Vector3(0f, 0f, fall), 1);
                        Loosen(v, b, at, new Vector3(0f, 0f, -angle), down + Vector3.up * 0.12f, new Vector3(0f, 0f, -fall), 3);
                    }
                }
            }
            // Puerta arrancada, de pie entre las dos caras y ligeramente inclinada; cae plana sobre los sacos.
            float doorWide = Mathf.Clamp(v.Length * 0.3f, 0.6f, 2f);
            float doorDeep = Mathf.Min(1.1f, hz * 1.8f);
            float doorX = Mathf.Clamp(-v.Length * 0.18f, -hx + doorWide / 2f + 0.2f, hx - doorWide / 2f - 0.2f);
            Transform door = Pivot("Puerta", m, new Vector3(doorX, 1.55f, 0f));
            Piece(Shapes.Cube, door, Vector3.zero, Vector3.zero, new Vector3(doorWide, doorDeep, 0.08f), plank);
            Piece(Shapes.Cube, door, new Vector3(0f, doorDeep * 0.28f, -0.05f), Vector3.zero, new Vector3(doorWide * 0.98f, 0.1f, 0.04f), beam);
            Piece(Shapes.Cube, door, new Vector3(0f, -doorDeep * 0.28f, -0.05f), Vector3.zero, new Vector3(doorWide * 0.98f, 0.1f, 0.04f), beam);
            Piece(Shapes.Hex, door, new Vector3(doorWide * 0.4f, 0f, 0.05f), new Vector3(90f, 0f, 0f), new Vector3(0.1f, 0.03f, 0.1f), iron);
            door.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Loosen(v, door, door.localPosition, new Vector3(-12f, 0f, 0f), new Vector3(doorX, 1.12f, 0f), new Vector3(-84f, 0f, 0f), 2);
            // Carro volcado: rueda de eje horizontal y varal torcido; cae plano.
            float wr = Mathf.Min(0.6f, Mathf.Min(hx * 0.7f, hz * 0.8f));
            float wheelX = Mathf.Clamp(v.Length * 0.22f, 0f, Mathf.Max(0f, hx - wr - 0.05f));
            Transform wheel = Pivot("Rueda", m, new Vector3(wheelX, 1.05f + wr, 0f));
            Piece(Shapes.Hex, wheel, Vector3.zero, Vector3.zero, new Vector3(wr * 2f, 0.1f, wr * 2f), plank);
            Piece(Shapes.Cube, wheel, Vector3.zero, Vector3.zero, new Vector3(wr * 1.8f, 0.14f, 0.07f), beam);
            Piece(Shapes.Cube, wheel, Vector3.zero, new Vector3(0f, 60f, 0f), new Vector3(wr * 1.8f, 0.14f, 0.07f), beam);
            Piece(Shapes.Cube, wheel, Vector3.zero, new Vector3(0f, 120f, 0f), new Vector3(wr * 1.8f, 0.14f, 0.07f), beam);
            Piece(Shapes.Cube, wheel, Vector3.zero, new Vector3(0f, -50f, 0f), new Vector3(wr * 2.6f, 0.1f, 0.1f), plank);
            wheel.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Loosen(v, wheel, wheel.localPosition, new Vector3(90f, 0f, 0f), new Vector3(wheelX, 1.1f, 0.1f), Vector3.zero, 3);
            // Astillas y tablas rotas sobre los sacos: solo se ven con daño.
            for (int k = 0; k < 7; k++)
            {
                Vector3 at = new Vector3((float)(r.NextDouble() * 2.0 - 1.0) * (hx - 0.3f), 1.0f + 0.02f * k, (float)(r.NextDouble() * 2.0 - 1.0) * (hz - 0.2f));
                Piece(Shapes.Cube, v.Splinters, at, new Vector3(0f, (float)r.NextDouble() * 180f, 0f), new Vector3(0.25f + (float)r.NextDouble() * 0.35f, 0.04f, 0.07f), plank);
            }
            v.Splinters.gameObject.SetActive(false);
        }

        /// <summary>Tablas, sacos reventados y arena, planos (menos de 0,25 m) dentro de la caja y en un metro a su alrededor.</summary>
        private void BuildRubble(BarricadeView v, int index)
        {
            System.Random r = new System.Random(9100 + index);
            Material plank = Paint(new Color(0.36f, 0.25f, 0.15f));
            Material sand = Paint(new Color(0.58f, 0.5f, 0.37f));
            int pieces = Mathf.RoundToInt(v.Length * v.Width * 1.6f) + 6;
            for (int k = 0; k < pieces; k++)
            {
                float x = ((float)r.NextDouble() * 2f - 1f) * (v.Length / 2f + 0.8f);
                float z = ((float)r.NextDouble() * 2f - 1f) * (v.Width / 2f + 0.8f);
                float yaw = (float)r.NextDouble() * 180f;
                int kind = k % 4;
                if (kind == 0 || kind == 1)
                {
                    float len = 0.5f + (float)r.NextDouble() * 1.0f;
                    Piece(Shapes.Cube, v.Rubble, new Vector3(x, 0.05f + (float)r.NextDouble() * 0.04f, z), new Vector3((float)r.NextDouble() * 6f - 3f, yaw, (float)r.NextDouble() * 6f - 3f), new Vector3(len, 0.05f, 0.12f), kind == 0 ? plank : wood);
                }
                else if (kind == 2)
                {
                    Piece(Shapes.Ico, v.Rubble, new Vector3(x, 0.06f, z), new Vector3(0f, yaw, 0f), new Vector3(0.55f, 0.12f, 0.42f), burlap);
                    Piece(Shapes.Ico, v.Rubble, new Vector3(x + 0.2f, 0.025f, z), new Vector3(0f, yaw, 0f), new Vector3(0.9f, 0.05f, 0.7f), sand);
                }
                else
                {
                    Piece(Shapes.Cube, v.Rubble, new Vector3(x, 0.025f, z), new Vector3(0f, yaw, 0f), new Vector3(0.2f + (float)r.NextDouble() * 0.2f, 0.04f, 0.05f), plank);
                }
            }
            v.Rubble.gameObject.SetActive(false);
        }

        /// <summary>Pone cada barricada como el núcleo la tiene: se llama cada frame y solo toca lo que cambió.</summary>
        private void UpdateBarricades()
        {
            if (barricades == null) return;
            foreach (BarricadeView v in barricades)
            {
                int state = BarricadeState(v.Source);
                if (state != v.State)
                {
                    v.State = state;
                    bool broken = state < 0;
                    v.Model.gameObject.SetActive(!broken);
                    v.Rubble.gameObject.SetActive(broken);
                    v.Splinters.gameObject.SetActive(state >= 1);
                    foreach (LoosePiece p in v.Loose)
                    {
                        bool fell = state >= p.Level;
                        p.Item.localPosition = fell ? p.Fell : p.Rest;
                        p.Item.localRotation = fell ? p.FellTurn : p.RestTurn;
                    }
                }
                // Sacudida breve tras un impacto, siempre dentro de la holgura de 6 cm.
                float left = v.ShakeUntil - Time.time;
                if (left > 0f && state >= 0)
                {
                    float s = Mathf.Clamp01(left / 0.3f);
                    v.Model.localPosition = new Vector3(Mathf.Sin(Time.time * 70f) * 0.025f * s, 0f, Mathf.Sin(Time.time * 53f) * 0.025f * s);
                }
                else if (v.Model.localPosition.sqrMagnitude > 0f) v.Model.localPosition = Vector3.zero;
            }
        }

        /// <summary>Nube, astillas y tablas de una barricada. Solo imagen.</summary>
        private void BarricadeEvent(GameEvent e)
        {
            if (barricades == null || e.B < 0 || e.B >= barricades.Length) return;
            BarricadeView v = barricades[e.B];
            Vector3 c = v.Center;
            Vector3 along = v.Pivot.rotation * Vector3.right;
            Color dust = new Color(0.66f, 0.58f, 0.45f);
            Color pale = new Color(0.74f, 0.69f, 0.6f);
            if (e.Type == GameEvent.BarricadeHit)
            {
                v.ShakeUntil = Time.time + 0.3f;
                Vector3 at = c + along * Rand(-v.Length * 0.3f, v.Length * 0.3f);
                Puff(at + Vector3.up * 1.2f, dust, 0.5f, 1.1f, 2.4f, new Vector3(0f, 0.5f, 0f));
                Puff(at + Vector3.up * 0.9f, pale, 0.4f, 0.9f, 2.4f, new Vector3(0.1f, 0.4f, 0f));
                Chips(at + Vector3.up * 1.2f, 6, 2.5f, 0.05f, 0.14f, 3f);
            }
            else if (e.Type == GameEvent.BarricadeBroken)
            {
                for (int k = 0; k < 11; k++)
                {
                    float t = (k / 10f - 0.5f) * v.Length * 0.9f;
                    Vector3 at = c + along * t + Vector3.up * Rand(0.4f, 1.8f);
                    Puff(at, k % 2 == 0 ? dust : pale, Rand(1.2f, 2.2f), Rand(3.8f, 6.5f), 1.8f, new Vector3(Rand(-0.25f, 0.25f), Rand(0.15f, 0.5f), Rand(-0.25f, 0.25f)));
                }
                Puff(c + Vector3.up * 0.5f, new Color(0.5f, 0.44f, 0.34f), 2.4f, 5f, 1.6f, new Vector3(0f, 0.2f, 0f));
                Chips(c + Vector3.up * 1.2f, 16, 5f, 0.09f, 0.9f, 5f);
            }
            else if (e.Type == GameEvent.BarricadeRebuilt)
            {
                for (int k = 0; k < 5; k++) Puff(c + along * ((k / 4f - 0.5f) * v.Length * 0.8f) + Vector3.up * 0.6f, dust, 0.5f, 1.2f, 2.2f, new Vector3(0f, 0.3f, 0f));
                Chips(c + Vector3.up * 1.0f, 5, 1.5f, 0.05f, 0.2f, 3f);
            }
        }

        // ---- F03-034: sacos terreros del Ingeniero ------------------------------------------

        private sealed class SandbagView
        {
            public Sandbags Source;
            public Transform Wall, Marker;
            public Vector3 Center;
            public float Length;
            public bool Shown;
        }

        private SandbagView[] sandbagViews;

        private static bool IsSandbagBody(World world, Obstacle o)
        {
            foreach (Sandbags b in world.Sandbags) if (ReferenceEquals(b.Body, o)) return true;
            return false;
        }

        /// <summary>
        /// Cada anclaje tiene dos objetos: el muro de sacos (dos hileras dentro de la caja del núcleo, 0,62 m de alto)
        /// y una marca tenue en el suelo (estacas y cuerda) mientras siga sin levantar. Solo imagen: el núcleo decide.
        /// </summary>
        private void BuildSandbags(World world)
        {
            sandbagViews = new SandbagView[world.Sandbags.Length];
            if (sandbagViews.Length == 0) return;
            Material sandbagMaterial = FieldPropsMaterial();
            Mesh sandbagMesh = LoadPropMesh("SandbagWall");
            Material peg = wood;
            Material rope = Paint(new Color(0.62f, 0.55f, 0.42f));
            for (int i = 0; i < sandbagViews.Length; i++)
            {
                Sandbags b = world.Sandbags[i];
                float sx = (float)(b.Body.X1 - b.Body.X0);
                float sz = (float)(b.Body.Y1 - b.Body.Y0);
                bool along = sx >= sz;
                float length = Mathf.Max(sx, sz);
                float width = Mathf.Min(sx, sz);
                Vector3 c = session.ToWorld((b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0);
                SandbagView v = new SandbagView { Source = b, Center = new Vector3(c.x, 0f, c.z), Length = length };
                Transform pivot = Pivot("Sacos " + (i + 1), root.transform, v.Center);
                pivot.localRotation = Quaternion.Euler(0f, along ? 0f : 90f, 0f);
                v.Wall = Pivot("Muro", pivot, Vector3.zero);
                System.Random r = new System.Random(5300 + i);
                float hx = length / 2f - 0.05f;
                float depth = Mathf.Max(0.3f, width - 0.1f);
                int count = Mathf.Max(2, Mathf.RoundToInt(hx * 2f / 0.7f));
                if (sandbagMesh != null && sandbagMaterial != null)
                {
                    Part(sandbagMesh, v.Wall, Vector3.zero, new Vector3(hx * 2f, 0.62f, depth), sandbagMaterial);
                }
                else
                {
                    for (int layer = 0; layer < 2; layer++)
                    {
                        bool shifted = layer == 1;
                        int n = shifted ? count - 1 : count;
                        float len = hx * 2f / count;
                        float start = -hx + len * (shifted ? 1f : 0.5f);
                        for (int k = 0; k < n; k++)
                        {
                            float h = 0.29f + (float)r.NextDouble() * 0.04f;
                            Piece(Shapes.Cube, v.Wall, new Vector3(start + k * len, layer * 0.31f + h / 2f, 0f),
                                new Vector3(0f, (float)r.NextDouble() * 6f - 3f, 0f), new Vector3(len * 0.96f, h, depth), burlap);
                        }
                    }
                }
                v.Marker = Pivot("Anclaje", pivot, Vector3.zero);
                for (int end = -1; end <= 1; end += 2)
                    Part(Shapes.Cube, v.Marker, new Vector3(end * hx, 0.2f, 0f), new Vector3(0.05f, 0.4f, 0.05f), peg);
                Part(Shapes.Cube, v.Marker, new Vector3(0f, 0.32f, 0f), new Vector3(hx * 2f, 0.015f, 0.015f), rope);
                float suppliesWidth = Mathf.Min(width * 0.75f, 0.45f);
                WoodenCrate(v.Marker, new Vector3(hx * 0.45f, 0f, 0f), new Vector3(0.45f, 0.28f, suppliesWidth));
                foreach (Renderer rend in v.Marker.GetComponentsInChildren<Renderer>(true)) rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                v.Shown = b.Built;
                v.Wall.gameObject.SetActive(b.Built);
                v.Marker.gameObject.SetActive(!b.Built);
                sandbagViews[i] = v;
            }
        }

        /// <summary>Muestra el muro si el núcleo dice que está levantado; vale también tras cargar una partida.</summary>
        private void UpdateSandbags()
        {
            if (sandbagViews == null) return;
            foreach (SandbagView v in sandbagViews)
            {
                bool built = v.Source.Built;
                if (built == v.Shown) continue;
                v.Shown = built;
                v.Wall.gameObject.SetActive(built);
                v.Marker.gameObject.SetActive(!built);
            }
        }

        private void SandbagEvent(GameEvent e)
        {
            if (sandbagViews == null || e.B < 0 || e.B >= sandbagViews.Length) return;
            SandbagView v = sandbagViews[e.B];
            Color dust = new Color(0.66f, 0.58f, 0.45f);
            for (int k = 0; k < 4; k++) Puff(v.Center + new Vector3(Rand(-0.4f, 0.4f) * v.Length, 0.4f, Rand(-0.3f, 0.3f)), dust, 0.4f, 1.0f, 2f, new Vector3(0f, 0.3f, 0f));
        }

        /// <summary>Astillas y tablas que saltan, giran y quedan en el suelo hasta desaparecer: sin física de restos.</summary>
        private void Chips(Vector3 at, int count, float speed, float minSize, float maxLength, float seconds)
        {
            for (int i = 0; i < count && effects.Count < 280; i++)
            {
                float a = Rand(0f, Mathf.PI * 2f);
                float s = Rand(0.4f, 1f) * speed;
                float length = Rand(minSize * 2f, maxLength);
                Transform piece = Part(Shapes.Cube, root.transform, at + new Vector3(Rand(-0.5f, 0.5f), 0f, Rand(-0.5f, 0.5f)), new Vector3(length, minSize, Mathf.Max(minSize, 0.07f)), i % 3 == 0 ? burlap : wood);
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                effects.Add(new Effect
                {
                    Item = piece.gameObject, Born = Time.time, Until = Time.time + seconds, Fall = 14f,
                    Drift = new Vector3(Mathf.Cos(a) * s, Rand(2f, 5f), Mathf.Sin(a) * s),
                    Spin = new Vector3(Rand(-400f, 400f), Rand(-400f, 400f), Rand(-400f, 400f))
                });
            }
        }

        // ---- granadas -----------------------------------------------------------

        private void BuildGrenadePool()
        {
            grenades = new Transform[GrenadePool];
            grenadeSmoke = new float[GrenadePool];
            for (int i = 0; i < GrenadePool; i++)
            {
                grenades[i] = BuildGrenade(root.transform);
                grenades[i].gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Granada de mano procedimental: cuerpo ovalado de chapa con un cinturón, cuello de espoleta, palanca y anilla.
        /// Unos 1,4 veces mayor que la real para que se lea a distancia. Sin marcas.
        /// </summary>
        private Transform BuildGrenade(Transform parent)
        {
            Transform g = Pivot("Granada", parent, Vector3.zero);
            Material metal = Paint(new Color(0.27f, 0.3f, 0.2f));
            Material dark = Paint(new Color(0.14f, 0.14f, 0.13f));
            Material steel = Paint(new Color(0.55f, 0.55f, 0.52f));
            Part(Shapes.Ico, g, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.14f, 0.1f), metal);
            Part(Shapes.Hex, g, new Vector3(0f, 0f, 0f), new Vector3(0.104f, 0.018f, 0.104f), dark);
            Part(Shapes.Hex, g, new Vector3(0f, 0.065f, 0f), new Vector3(0.05f, 0.05f, 0.05f), dark);
            Part(Shapes.Hex, g, new Vector3(0f, 0.095f, 0f), new Vector3(0.035f, 0.03f, 0.035f), steel);
            Transform lever = Part(Shapes.Cube, g, new Vector3(0.036f, 0.06f, 0f), new Vector3(0.012f, 0.1f, 0.026f), steel);
            lever.localRotation = Quaternion.Euler(0f, 0f, -10f);
            Part(Shapes.Hex, g, new Vector3(-0.03f, 0.1f, 0f), new Vector3(0.03f, 0.008f, 0.03f), steel);
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// <summary>
        /// Dibuja cada granada del núcleo: antes de LandTick vuela de From a (X, Y) en parábola de altura máxima 0,25 de
        /// la distancia, saliendo a 1,5 m; después reposa en el suelo con un hilo de humo de mecha hasta estallar.
        /// </summary>
        private void DrawGrenades(float now)
        {
            if (grenades == null) return;
            List<Grenade> list = session.Sim.Grenades;
            for (int i = 0; i < grenades.Length; i++)
            {
                if (i >= list.Count)
                {
                    if (grenades[i].gameObject.activeSelf) grenades[i].gameObject.SetActive(false);
                    continue;
                }
                Grenade g = list[i];
                if (!grenades[i].gameObject.activeSelf) grenades[i].gameObject.SetActive(true);
                Vector3 from = session.ToWorld(g.FromX, g.FromY);
                Vector3 to = session.ToWorld(g.X, g.Y);
                float span = Mathf.Max(1f, g.LandTick - g.ThrowTick);
                float t = Mathf.Clamp01((now - g.ThrowTick) / span);
                Transform t3 = grenades[i];
                t3.localScale = Vector3.one * (g.Shell ? 1.8f : 1f);
                if (g.Shell)
                {
                    // El proyectil sube casi en vertical, se pierde de vista y cae con una estela fina.
                    Vector3 path = Vector3.Lerp(from, to, t);
                    path.y += 0.9f + 4f * (30f + 0.35f * Vector3.Distance(from, to)) * t * (1f - t);
                    t3.position = path;
                    t3.rotation = Quaternion.Euler(t < 0.5f ? 0f : 180f, 0f, 0f);
                    if (Time.time >= grenadeSmoke[i] && particles != null)
                    {
                        grenadeSmoke[i] = Time.time + 0.03f;
                        particles.Hilo(path, 0.16f);
                    }
                    continue;
                }
                if (t < 1f)
                {
                    float distance = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
                    float height = Mathf.Lerp(1.5f, 0.1f, t) + 4f * 0.25f * distance * t * (1f - t);
                    Vector3 flat = Vector3.Lerp(from, to, t);
                    t3.position = flat + Vector3.up * height;
                    t3.rotation = Quaternion.Euler(Time.time * 540f, Time.time * 90f, Time.time * 260f);
                    grenadeSmoke[i] = Time.time + 0.2f;
                }
                else
                {
                    // En el suelo, tumbada de lado.
                    t3.position = to + Vector3.up * 0.09f;
                    t3.rotation = Quaternion.Euler(80f, g.Owner * 37f % 360f, 0f);
                    if (Time.time >= grenadeSmoke[i])
                    {
                        grenadeSmoke[i] = Time.time + 0.35f;
                        Puff(t3.position + Vector3.up * 0.12f, new Color(0.7f, 0.7f, 0.68f), 0.07f, 0.9f, 3.5f, new Vector3(0.1f, 0.45f, 0.05f));
                    }
                }
            }
        }

        /// <summary>Hacia donde miraba al caer: el cuerpo no gira de golpe.</summary>
        private static Quaternion FacingOf(Soldier s)
        {
            return Quaternion.Euler(0f, Mathf.Atan2((float)s.LookX, -(float)s.LookY) * Mathf.Rad2Deg, 0f);
        }

        /// <summary>
        /// Deja el cuerpo donde cayó, en una de tres posturas, con el arma soltada al lado.
        /// Se retiran los más antiguos para no acumular figuras.
        /// </summary>
        private void ShowFallen(GameEvent e)
        {
            Soldier s = session.Sim.Soldiers[e.A];
            if (FiguraAnimada.Disponible)
            {
                // Soldado nuevo: cae con una de las tres muertes animadas y se queda en su último fotograma.
                GameObject dead = null;
                try
                {
                    dead = FiguraAnimada.Caido(root.transform, s, session.ToWorld(e.X, e.Y), FacingOf(s), e.A + e.Tick, figures != null && figures[e.A].Animated != null && figures[e.A].Animated.Montada);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("Caído animado no disponible: " + ex.Message);
                }
                if (dead != null)
                {
                    fallen.Add((e.A, dead));
                    if (fallen.Count > 50)
                    {
                        Destroy(fallen[0].Model);
                        fallen.RemoveAt(0);
                    }
                    return;
                }
            }
            Figure body = CreateFigure(s);
            body.Root.name = "Caído " + s.Id;
            Transform t = body.Root.transform;
            t.position = session.ToWorld(e.X, e.Y);
            t.rotation = FacingOf(s);
            body.ArmsVisible = false;
            float mirror = e.A % 2 == 0 ? 1f : -1f;
            int pose = (e.A + e.Tick) % 3;
            Vector3 handR;
            Vector3 handL;
            if (pose == 0)
            {
                // Boca arriba, una rodilla doblada.
                body.Pose.localRotation = Quaternion.Euler(-86f, 0f, mirror * 10f);
                body.Pose.localPosition = new Vector3(0f, 0.13f, 0.9f);
                body.ThighR.localRotation = Quaternion.Euler(-30f, 0f, -10f);
                body.ShinR.localRotation = Quaternion.Euler(55f, 0f, 0f);
                body.ThighL.localRotation = Quaternion.Euler(0f, 0f, 10f);
                body.Head.localRotation = Quaternion.Euler(0f, mirror * 50f, 0f);
                handR = new Vector3(0.75f, 0.08f, 1.3f);
                handL = new Vector3(-0.55f, 0.08f, 1.65f);
            }
            else if (pose == 1)
            {
                // Boca abajo, un brazo bajo el cuerpo y la cara de lado.
                body.Pose.localRotation = Quaternion.Euler(88f, 0f, mirror * 6f);
                body.Pose.localPosition = new Vector3(0f, 0.12f, -1.0f);
                body.ThighL.localRotation = Quaternion.Euler(-35f, 0f, -12f);
                body.ShinL.localRotation = Quaternion.Euler(60f, 0f, 0f);
                body.ThighR.localRotation = Quaternion.Euler(0f, 0f, 6f);
                body.Head.localRotation = Quaternion.Euler(-20f, mirror * 75f, 0f);
                handR = new Vector3(0.6f, 0.06f, -0.15f);
                handL = new Vector3(-0.35f, 0.06f, 0.35f);
            }
            else
            {
                // De costado y encogido.
                body.Pose.localRotation = Quaternion.Euler(0f, 0f, mirror * 86f);
                body.Pose.localPosition = new Vector3(-mirror * 0.95f, 0.17f, 0f);
                body.ThighL.localRotation = Quaternion.Euler(-60f, 0f, 0f);
                body.ShinL.localRotation = Quaternion.Euler(80f, 0f, 0f);
                body.ThighR.localRotation = Quaternion.Euler(-45f, 0f, 0f);
                body.ShinR.localRotation = Quaternion.Euler(70f, 0f, 0f);
                body.Torso.localRotation = Quaternion.Euler(18f, 0f, 0f);
                handR = new Vector3(-mirror * 1.1f, 0.12f, 0.45f);
                handL = new Vector3(-mirror * 1.2f, 0.3f, 0.3f);
            }
            // Brazos tirados en el suelo, con los codos calculados igual que en vida.
            Vector3 shoulderR = body.Torso.position + body.Torso.rotation * new Vector3(0.22f, 0.5f, 0f) * t.localScale.y;
            Vector3 shoulderL = body.Torso.position + body.Torso.rotation * new Vector3(-0.22f, 0.5f, 0f) * t.localScale.y;
            PoseArm(body, 0, shoulderR, t.position + t.rotation * handR, Vector3.up + t.right);
            PoseArm(body, 1, shoulderL, t.position + t.rotation * handL, Vector3.up - t.right);
            // El arma cae a un paso del cuerpo.
            body.Weapon.SetParent(t, true);
            body.Weapon.position = t.position + t.rotation * new Vector3(mirror * 0.7f, 0.04f, 0.6f);
            body.Weapon.rotation = t.rotation * Quaternion.Euler(0f, mirror * 70f + e.Tick % 40, 90f);
            Gunsmith.Work(body.Gun, -1f, 10f, false, out handR, out handL, out handR);
            foreach (Renderer r in body.Root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Puff(t.position + Vector3.up * 0.2f, new Color(0.65f, 0.58f, 0.46f), 0.4f, 1f, 3f);
            fallen.Add((e.A, body.Root));
            if (fallen.Count <= 50) return;
            Destroy(fallen[0].Model);
            fallen.RemoveAt(0);
        }

        private void ShowAidCrates()
        {
            if (aidCrates == null) return;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                bool active = s.AidCharges > 0 && session.Sim.Tick < s.AidUntil;
                Transform crate = aidCrates[s.Id];
                if (active && crate == null)
                {
                    crate = Pivot("Caja de curas", root.transform, Vector3.zero);
                    WoodenCrate(crate, Vector3.zero, new Vector3(0.55f, 0.29f, 0.40f));
                    Material mark = Paint(new Color(0.78f, 0.85f, 0.69f));
                    Part(Shapes.Cube, crate, new Vector3(0f, 0.296f, 0f), new Vector3(0.25f, 0.008f, 0.065f), mark);
                    Part(Shapes.Cube, crate, new Vector3(0f, 0.296f, 0f), new Vector3(0.065f, 0.008f, 0.25f), mark);
                    aidCrates[s.Id] = crate;
                }
                if (crate == null) continue;
                if (active) crate.localPosition = session.ToWorld(s.AidX, s.AidY);
                if (crate.gameObject.activeSelf != active) crate.gameObject.SetActive(active);
            }
        }
        /// <summary>Caja de munición: madera oscura con franja verde oliva y dos cargadores encima, visible a los dos bandos.</summary>
        private void ShowAmmoCrates()
        {
            if (ammoCrates == null) return;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                bool active = session.Sim.AmmoBoxActive(s);
                Transform crate = ammoCrates[s.Id];
                if (active && crate == null)
                {
                    crate = Pivot("Caja de munición", root.transform, Vector3.zero);
                    WoodenCrate(crate, Vector3.zero, new Vector3(0.62f, 0.32f, 0.42f));
                    Material band = Paint(new Color(0.36f, 0.4f, 0.25f));
                    Material steel = Paint(new Color(0.22f, 0.22f, 0.2f));
                    Part(Shapes.Cube, crate, new Vector3(0f, 0.18f, 0f), new Vector3(0.64f, 0.07f, 0.44f), band);
                    Part(Shapes.Cube, crate, new Vector3(-0.1f, 0.34f, 0.05f), new Vector3(0.05f, 0.03f, 0.2f), steel);
                    Part(Shapes.Cube, crate, new Vector3(0.08f, 0.34f, -0.04f), new Vector3(0.05f, 0.03f, 0.2f), steel).localRotation = Quaternion.Euler(0f, 25f, 0f);
                    ammoCrates[s.Id] = crate;
                }
                if (crate == null) continue;
                if (active) crate.localPosition = session.ToWorld(s.AmmoX, s.AmmoY);
                if (crate.gameObject.activeSelf != active) crate.gameObject.SetActive(active);
            }
        }

        public void HideForFirstPerson(int soldierId)
        {
            firstPerson = soldierId;
            if (figures == null) return;
            for (int i = 0; i < figures.Length; i++)
            {
                bool hide = i == soldierId;
                foreach (Renderer r in figures[i].Root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.enabled == hide) r.enabled = !hide;
                }
            }
        }
    }
}
