using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Dibuja el estado del núcleo en low-poly. Solo lee: nada de lo que hay aquí cambia la batalla.
    /// Todo el arte es provisional y está generado por código: formas, texturas, uniformes y pueblos.
    /// </summary>
    public sealed class BattlefieldView : MonoBehaviour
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
            public float Stride;
            public float Crouch;
            public float Prone;
            public float Raise;
        }

        private sealed class Effect
        {
            public GameObject Item;
            public float Born;
            public float Until;
            public float Grow;
            public Vector3 Size;
            public Vector3 Drift;
        }

        /// <summary>Ropa provisional de cada bando. Pendiente de la investigación de uniformes.</summary>
        private sealed class Outfit
        {
            public Color Jacket, Trousers, Puttees, Boots, Belt, Hat, Skin;
            public int HatShape;
        }

        private const int HatAdrian = 0, HatGorrillo = 1, HatCap = 2, HatTrubia = 3, HatBoina = 4;

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly List<Effect> effects = new List<Effect>();
        private readonly List<GameObject> fallen = new List<GameObject>();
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
        private Light sun;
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
            road = Textured("Camino", new Color(0.66f, 0.58f, 0.44f), new Color(0.58f, 0.5f, 0.37f), 4f, 0.15f, 53);
            burlap = Textured("Arpillera", new Color(0.62f, 0.55f, 0.4f), new Color(0.5f, 0.44f, 0.31f), 6f, 0.25f, 61);
            wood = Textured("Madera", new Color(0.42f, 0.3f, 0.18f), new Color(0.33f, 0.23f, 0.14f), 8f, 0.1f, 71);
            leaves = Textured("Hojas de olivo", new Color(0.4f, 0.44f, 0.3f), new Color(0.3f, 0.35f, 0.24f), 6f, 0.2f, 83);
            tiles = Tiles();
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
            List<CombineInstance> list;
            if (!batches.TryGetValue(material, out list))
            {
                list = new List<CombineInstance>();
                batches[material] = list;
            }
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
        }

        /// <summary>Una malla por material: cientos de piezas en unas pocas llamadas de dibujo.</summary>
        private void Flush()
        {
            foreach (KeyValuePair<Material, List<CombineInstance>> pair in batches)
            {
                Mesh combined = new Mesh();
                combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                combined.CombineMeshes(pair.Value.ToArray(), true, true);
                WorldUv(combined, TileOf(pair.Key));
                combined.RecalculateBounds();
                GameObject holder = new GameObject("Escenario: " + pair.Key.name);
                holder.transform.SetParent(root.transform, false);
                holder.AddComponent<MeshFilter>().sharedMesh = combined;
                holder.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
            }
            batches.Clear();
        }

        /// <summary>Metros que ocupa una repetición de la textura de cada material.</summary>
        private float TileOf(Material m)
        {
            if (m == ground) return 7f;
            if (m == road) return 4f;
            if (m == plaster) return 3f;
            if (m == stone) return 1.6f;
            if (m == tiles) return 1.2f;
            if (m == burlap) return 0.6f;
            if (m == wood) return 1f;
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

            Sky();
            GameObject land = new GameObject("Terreno");
            land.transform.SetParent(root.transform, false);
            land.AddComponent<MeshFilter>().sharedMesh = Shapes.Terrain(w, h, 420f, 9f, 7);
            land.AddComponent<MeshRenderer>().sharedMaterial = dryGrass;
            // El campo de juego, de tierra pisada, sobre el pasto.
            Static(Shapes.Cube, new Vector3(w / 2f, -0.04f, h / 2f), Quaternion.identity, new Vector3(w + 16f, 0.1f, h + 16f), ground);

            Roads(world);
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.Tall) Building(o);
                else Cover(o);
            }
            Countryside(w, h);
            Scrub(world);
            flags = new GameObject[world.Sectors.Length][];
            for (int i = 0; i < world.Sectors.Length; i++) Flagpole(i, world.Sectors[i]);
            Flush();

            figures = new Figure[session.Sim.Soldiers.Length];
            foreach (Soldier s in session.Sim.Soldiers) figures[s.Id] = CreateFigure(s);
            ApplyDistance();
        }

        public void Clear()
        {
            if (root != null) Destroy(root);
            root = null;
            figures = null;
            effects.Clear();
            fallen.Clear();
            batches.Clear();
        }

        /// <summary>Cielo, sol alto de verano y bruma de polvo.</summary>
        private void Sky()
        {
            GameObject light = new GameObject("Sol");
            light.transform.SetParent(root.transform);
            light.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            sun = light.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 1.25f;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;
            if (skybox == null)
            {
                Shader procedural = Shader.Find("Skybox/Procedural");
                if (procedural != null)
                {
                    skybox = new Material(procedural);
                    skybox.SetFloat("_SunSize", 0.035f);
                    skybox.SetFloat("_AtmosphereThickness", 1.15f);
                    skybox.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.75f));
                    skybox.SetColor("_GroundColor", new Color(0.52f, 0.47f, 0.4f));
                    skybox.SetFloat("_Exposure", 1.15f);
                }
            }
            RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.6f, 0.55f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.31f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.8f, 0.76f, 0.68f);
            RenderSettings.fogMode = FogMode.Linear;
        }

        /// <summary>La distancia de dibujado decide también hasta dónde llega la bruma. Lo llama la cámara.</summary>
        public void ApplyDistance()
        {
            RenderSettings.fogStartDistance = Prefs.DrawDistance * 0.22f;
            RenderSettings.fogEndDistance = Prefs.DrawDistance;
            if (sun != null) sun.shadows = Prefs.Shadows == 0 ? LightShadows.None : Prefs.Shadows == 1 ? LightShadows.Hard : LightShadows.Soft;
        }

        public bool HasSky { get { return skybox != null; } }

        /// <summary>Camino de tierra que une los sectores de oeste a este.</summary>
        private void Roads(World world)
        {
            List<Vector3> points = new List<Vector3>();
            foreach (Sector s in world.Sectors) points.Add(session.ToWorld(s.X, s.Y));
            if (points.Count == 0) return;
            points.Sort((a, b) => a.x.CompareTo(b.x));
            points.Insert(0, new Vector3(-6f, 0f, points[0].z));
            points.Add(new Vector3((float)world.Width + 6f, 0f, points[points.Count - 1].z));
            Material rut = Paint(new Color(0.48f, 0.4f, 0.3f));
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 b = points[i + 1];
                Vector3 mid = (a + b) / 2f;
                mid.y = 0.015f;
                float length = Vector3.Distance(a, b);
                Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, 0f);
                Static(Shapes.Cube, mid, turn, new Vector3(4.5f, 0.04f, length + 4f), road);
                // Rodadas de carro, más oscuras.
                Static(Shapes.Cube, mid + turn * new Vector3(-1.1f, 0.012f, 0f), turn, new Vector3(0.35f, 0.04f, length + 4f), rut);
                Static(Shapes.Cube, mid + turn * new Vector3(1.1f, 0.012f, 0f), turn, new Vector3(0.35f, 0.04f, length + 4f), rut);
            }
        }

        /// <summary>
        /// Una pieza alta del núcleo: casa encalada con tejado, casa en ruinas o tapia de piedra.
        /// La planta es exactamente la del núcleo; la altura es solo visual.
        /// </summary>
        private void Building(Obstacle o)
        {
            Vector3 center = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0);
            float sx = (float)(o.X1 - o.X0);
            float sz = (float)(o.Y1 - o.Y0);
            if (Mathf.Min(sx, sz) < 2.5f)
            {
                const float wall = 2.4f;
                Static(Shapes.Cube, center + Vector3.up * wall / 2f, Quaternion.identity, new Vector3(sx, wall, sz), stone);
                Static(Shapes.Cube, center + Vector3.up * (wall + 0.08f), Quaternion.identity, new Vector3(sx + 0.15f, 0.16f, sz + 0.15f), Paint(new Color(0.5f, 0.45f, 0.38f)));
                return;
            }
            bool ruined = random.NextDouble() < 0.3;
            int floors = sx * sz > 180f ? 2 : 1;
            float height = floors * 3.1f + 0.5f;
            Material walls = random.NextDouble() < 0.25 ? stone : plaster;
            Static(Shapes.Cube, center + Vector3.up * 0.4f, Quaternion.identity, new Vector3(sx + 0.1f, 0.8f, sz + 0.1f), stone);
            if (!ruined)
            {
                Static(Shapes.Cube, center + Vector3.up * height / 2f, Quaternion.identity, new Vector3(sx, height, sz), walls);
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
            Openings(center, sx, sz, floors, height, ruined);
        }

        /// <summary>Ventanas con contraventanas y una puerta en cada fachada.</summary>
        private void Openings(Vector3 center, float sx, float sz, int floors, float height, bool ruined)
        {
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
                        if (isDoor) continue;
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

        /// <summary>Olivos, cipreses y pinos en las lomas, siempre fuera de la zona de juego.</summary>
        private void Countryside(float w, float h)
        {
            Material trunk = Paint(new Color(0.3f, 0.24f, 0.18f));
            Material cypress = Paint(new Color(0.16f, 0.24f, 0.15f));
            Material pine = Paint(new Color(0.22f, 0.3f, 0.18f));
            for (int i = 0; i < 520; i++)
            {
                float x = Rand(-380f, w + 380f);
                float z = Rand(-380f, h + 380f);
                if (x > -14f && x < w + 14f && z > -14f && z < h + 14f) continue;
                Vector3 at = new Vector3(x, Shapes.TerrainHeight(w, h, x, z, 7) - 0.1f, z);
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
                if (world.Collides(x, y)) continue;
                Vector3 at = session.ToWorld(x, y);
                if (i % 3 == 0) Static(Shapes.Ico, at + Vector3.up * 0.05f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.2f, 0.5f), 0.15f, Rand(0.2f, 0.45f)), pebble);
                else Static(Shapes.Ico, at + Vector3.up * 0.12f, Quaternion.Euler(0f, Rand(0f, 360f), 0f), new Vector3(Rand(0.5f, 1f), Rand(0.25f, 0.45f), Rand(0.5f, 1f)), bush);
            }
        }

        /// <summary>Mástil con tres banderas: blanca (neutral), tricolor republicana y rojigualda nacional.</summary>
        private void Flagpole(int index, Sector s)
        {
            Vector3 at = session.ToWorld(s.X, s.Y);
            Static(Shapes.Hex, at + Vector3.up * 4.5f, Quaternion.identity, new Vector3(0.14f, 9f, 0.14f), Paint(new Color(0.3f, 0.22f, 0.16f)));
            Static(Shapes.Cube, at + Vector3.up * 0.25f, Quaternion.identity, new Vector3(1.4f, 0.5f, 1.4f), stone);
            const int marks = 32;
            Material stake = Paint(new Color(0.85f, 0.82f, 0.74f));
            for (int i = 0; i < marks; i++)
            {
                float a = i * Mathf.PI * 2f / marks;
                Static(Shapes.Hex, at + new Vector3(Mathf.Cos(a) * (float)s.Radius, 0.25f, Mathf.Sin(a) * (float)s.Radius), Quaternion.identity, new Vector3(0.12f, 0.5f, 0.12f), stake);
            }
            Color red = new Color(0.75f, 0.12f, 0.1f);
            Color yellow = new Color(0.95f, 0.8f, 0.15f);
            GameObject neutral = Cloth("Bandera neutral");
            Part(Shapes.Cube, neutral.transform, at + new Vector3(1.3f, 8.1f, 0f), new Vector3(2.4f, 1.5f, 0.06f), Paint(new Color(0.88f, 0.86f, 0.8f)));
            GameObject republic = Cloth("Bandera republicana");
            Part(Shapes.Cube, republic.transform, at + new Vector3(1.3f, 8.6f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(red));
            Part(Shapes.Cube, republic.transform, at + new Vector3(1.3f, 8.1f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(yellow));
            Part(Shapes.Cube, republic.transform, at + new Vector3(1.3f, 7.6f, 0f), new Vector3(2.4f, 0.5f, 0.06f), Paint(new Color(0.42f, 0.2f, 0.5f)));
            GameObject national = Cloth("Bandera nacional");
            Part(Shapes.Cube, national.transform, at + new Vector3(1.3f, 8.65f, 0f), new Vector3(2.4f, 0.38f, 0.06f), Paint(red));
            Part(Shapes.Cube, national.transform, at + new Vector3(1.3f, 8.1f, 0f), new Vector3(2.4f, 0.74f, 0.06f), Paint(yellow));
            Part(Shapes.Cube, national.transform, at + new Vector3(1.3f, 7.55f, 0f), new Vector3(2.4f, 0.38f, 0.06f), Paint(red));
            flags[index] = new[] { neutral, republic, national };
        }

        private GameObject Cloth(string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            return g;
        }

        // ---- soldados ---------------------------------------------------------

        private static Outfit Dress(Soldier s)
        {
            Outfit o = new Outfit();
            o.Skin = Color.Lerp(new Color(0.86f, 0.66f, 0.52f), new Color(0.62f, 0.44f, 0.32f), (s.Id * 37 % 10) / 10f);
            o.Boots = new Color(0.17f, 0.12f, 0.08f);
            o.Belt = new Color(0.33f, 0.22f, 0.13f);
            if (s.Side == 0)
            {
                // Republicanos: mono azul de miliciano o uniforme caqui pardo del Ejército Popular.
                bool overalls = s.Id % 3 == 0;
                o.Jacket = overalls ? new Color(0.2f, 0.25f, 0.36f) : new Color(0.46f, 0.4f, 0.27f);
                o.Trousers = overalls ? o.Jacket : new Color(0.36f, 0.32f, 0.22f);
                o.Puttees = overalls ? o.Trousers : new Color(0.4f, 0.36f, 0.26f);
                o.HatShape = s.Role == Role.Leader ? HatCap : s.Kind == 2 || s.Id % 2 == 0 ? HatGorrillo : HatAdrian;
                o.Hat = o.HatShape == HatAdrian ? new Color(0.36f, 0.36f, 0.3f) : o.HatShape == HatCap ? new Color(0.26f, 0.24f, 0.2f) : new Color(0.44f, 0.38f, 0.26f);
            }
            else
            {
                // Nacionales: caqui verdoso con polainas; casco o boina roja de requeté.
                o.Jacket = new Color(0.43f, 0.44f, 0.31f);
                o.Trousers = new Color(0.4f, 0.41f, 0.29f);
                o.Puttees = new Color(0.5f, 0.48f, 0.36f);
                o.HatShape = s.Role == Role.Leader ? HatGorrillo : s.Kind == 2 ? HatBoina : HatTrubia;
                o.Hat = o.HatShape == HatBoina ? new Color(0.68f, 0.1f, 0.08f) : o.HatShape == HatTrubia ? new Color(0.29f, 0.32f, 0.25f) : new Color(0.42f, 0.42f, 0.3f);
            }
            return o;
        }

        /// <summary>Figura humana de 1,75 m con articulaciones en cadera y rodillas.</summary>
        private Figure CreateFigure(Soldier s)
        {
            Outfit o = Dress(s);
            Figure f = new Figure();
            f.Root = new GameObject("Soldado " + s.Id);
            f.Root.transform.SetParent(root.transform);
            f.Pose = Pivot("Postura", f.Root.transform, Vector3.zero);
            f.Hips = Pivot("Cadera", f.Pose, new Vector3(0f, 0.95f, 0f));
            Material jacket = Paint(o.Jacket);
            Material trousers = Paint(o.Trousers);
            Material puttees = Paint(o.Puttees);
            Material boots = Paint(o.Boots);
            Material belt = Paint(o.Belt);
            Material skin = Paint(o.Skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Transform thigh = Pivot("Muslo", f.Hips, new Vector3(0.1f * side, -0.02f, 0f));
                Part(Shapes.Cube, thigh, new Vector3(0f, -0.23f, 0f), new Vector3(0.16f, 0.47f, 0.18f), trousers);
                Transform shin = Pivot("Pierna", thigh, new Vector3(0f, -0.46f, 0f));
                Part(Shapes.Cube, shin, new Vector3(0f, -0.2f, 0f), new Vector3(0.13f, 0.4f, 0.14f), puttees);
                Part(Shapes.Cube, shin, new Vector3(0f, -0.43f, 0.04f), new Vector3(0.13f, 0.1f, 0.27f), boots);
                if (side < 0) { f.ThighL = thigh; f.ShinL = shin; }
                else { f.ThighR = thigh; f.ShinR = shin; }
            }
            f.Torso = Pivot("Tronco", f.Hips, Vector3.zero);
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.56f, 0.24f), jacket);
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.06f, 0f), new Vector3(0.44f, 0.08f, 0.26f), belt);
            Part(Shapes.Cube, f.Torso, new Vector3(-0.12f, 0.08f, 0.13f), new Vector3(0.12f, 0.1f, 0.06f), belt);
            Part(Shapes.Cube, f.Torso, new Vector3(0.12f, 0.08f, 0.13f), new Vector3(0.12f, 0.1f, 0.06f), belt);
            // Correaje cruzado y, a la espalda, manta enrollada o macuto.
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.34f, 0.125f), new Vector3(0.06f, 0.58f, 0.02f), belt).localRotation = Quaternion.Euler(0f, 0f, 32f);
            if (s.Id % 2 == 0) Part(Shapes.Hex, f.Torso, new Vector3(0f, 0.56f, -0.16f), new Vector3(0.16f, 0.5f, 0.16f), Paint(o.Trousers * 0.85f)).localRotation = Quaternion.Euler(0f, 0f, 90f);
            else Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.28f, -0.17f), new Vector3(0.3f, 0.3f, 0.12f), Paint(new Color(0.42f, 0.36f, 0.24f)));
            Part(Shapes.Cube, f.Torso, new Vector3(0f, 0.62f, 0f), new Vector3(0.12f, 0.08f, 0.12f), skin);
            Part(Shapes.Ico, f.Torso, new Vector3(0f, 0.78f, 0.01f), new Vector3(0.22f, 0.26f, 0.24f), skin);
            Headgear(f.Torso, o.HatShape, Paint(o.Hat));
            // Brazos en posición de llevar el arma.
            Transform armR = Pivot("Brazo derecho", f.Torso, new Vector3(0.25f, 0.52f, 0f));
            Part(Shapes.Cube, armR, new Vector3(0f, -0.25f, 0f), new Vector3(0.11f, 0.52f, 0.12f), jacket);
            Part(Shapes.Cube, armR, new Vector3(0f, -0.53f, 0f), new Vector3(0.09f, 0.09f, 0.1f), skin);
            armR.localRotation = Quaternion.Euler(-55f, 0f, -8f);
            Transform armL = Pivot("Brazo izquierdo", f.Torso, new Vector3(-0.25f, 0.52f, 0f));
            Part(Shapes.Cube, armL, new Vector3(0f, -0.27f, 0f), new Vector3(0.11f, 0.56f, 0.12f), jacket);
            Part(Shapes.Cube, armL, new Vector3(0f, -0.57f, 0f), new Vector3(0.09f, 0.09f, 0.1f), skin);
            armL.localRotation = Quaternion.Euler(-75f, 0f, 22f);
            f.Weapon = Pivot("Arma", f.Torso, new Vector3(0.06f, 0.36f, 0.3f));
            BuildWeapon(f.Weapon, s.Kind);
            return f;
        }

        private void Headgear(Transform torso, int shape, Material hat)
        {
            Vector3 head = new Vector3(0f, 0.8f, 0.01f);
            switch (shape)
            {
                case HatAdrian:
                    // Casco Adrian: cúpula, ala estrecha y cresta.
                    Part(Shapes.Ico, torso, head + new Vector3(0f, 0.08f, 0f), new Vector3(0.3f, 0.2f, 0.32f), hat);
                    Part(Shapes.Hex, torso, head + new Vector3(0f, 0.04f, 0f), new Vector3(0.36f, 0.02f, 0.38f), hat);
                    Part(Shapes.Cube, torso, head + new Vector3(0f, 0.18f, 0f), new Vector3(0.03f, 0.05f, 0.24f), hat);
                    break;
                case HatTrubia:
                    // Casco nacional: cúpula alta con el borde vuelto hacia abajo.
                    Part(Shapes.Ico, torso, head + new Vector3(0f, 0.08f, -0.01f), new Vector3(0.31f, 0.24f, 0.33f), hat);
                    Part(Shapes.Hex, torso, head + new Vector3(0f, 0f, -0.01f), new Vector3(0.33f, 0.07f, 0.35f), hat);
                    break;
                case HatBoina:
                    Part(Shapes.Ico, torso, head + new Vector3(0.02f, 0.11f, 0f), new Vector3(0.32f, 0.1f, 0.3f), hat);
                    Part(Shapes.Cube, torso, head + new Vector3(0f, 0.17f, 0f), new Vector3(0.03f, 0.04f, 0.03f), hat);
                    break;
                case HatCap:
                    // Gorra de plato de oficial.
                    Part(Shapes.Hex, torso, head + new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.1f, 0.3f), hat);
                    Part(Shapes.Cube, torso, head + new Vector3(0f, 0.08f, 0.14f), new Vector3(0.2f, 0.02f, 0.1f), Paint(new Color(0.12f, 0.1f, 0.08f)));
                    break;
                default:
                    // Gorrillo de cuartel con borla.
                    Part(Shapes.Cube, torso, head + new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.1f, 0.28f), hat);
                    Part(Shapes.Ico, torso, head + new Vector3(0f, 0.14f, 0.15f), new Vector3(0.04f, 0.05f, 0.04f), Paint(new Color(0.7f, 0.15f, 0.1f)));
                    break;
            }
        }

        /// <summary>Fusil, fusil ametrallador con bípode y cargador superior, o subfusil.</summary>
        private void BuildWeapon(Transform holder, int kind)
        {
            Material steel = Paint(new Color(0.16f, 0.17f, 0.18f));
            float length = kind == 1 ? 1.15f : kind == 2 ? 0.8f : 1.12f;
            Part(Shapes.Cube, holder, new Vector3(0f, -0.03f, -length * 0.3f), new Vector3(0.05f, 0.11f, length * 0.32f), wood);
            Part(Shapes.Cube, holder, new Vector3(0f, -0.01f, length * 0.05f), new Vector3(0.045f, 0.05f, length * 0.45f), wood);
            Part(Shapes.Cube, holder, new Vector3(0f, 0.015f, length * 0.25f), new Vector3(0.022f, 0.022f, length * 0.55f), steel);
            if (kind == 1)
            {
                Part(Shapes.Cube, holder, new Vector3(0f, 0.09f, 0.02f), new Vector3(0.03f, 0.14f, 0.1f), steel);
                Part(Shapes.Cube, holder, new Vector3(0.04f, -0.1f, length * 0.45f), new Vector3(0.015f, 0.22f, 0.015f), steel).localRotation = Quaternion.Euler(20f, 0f, 15f);
                Part(Shapes.Cube, holder, new Vector3(-0.04f, -0.1f, length * 0.45f), new Vector3(0.015f, 0.22f, 0.015f), steel).localRotation = Quaternion.Euler(20f, 0f, -15f);
            }
            else if (kind == 2)
            {
                Part(Shapes.Cube, holder, new Vector3(0f, -0.11f, 0.05f), new Vector3(0.025f, 0.16f, 0.05f), steel);
            }
        }

        private void LateUpdate()
        {
            if (figures == null || session.Sim == null) return;
            float dt = Time.deltaTime;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                Figure f = figures[s.Id];
                if (f.Root.activeSelf != s.Alive) f.Root.SetActive(s.Alive);
                if (!s.Alive) continue;
                f.Root.transform.position = session.PositionOf(s.Id);
                Vector3 look = new Vector3((float)s.LookX, 0f, -(float)s.LookY);
                if (look.sqrMagnitude > 0.001f) f.Root.transform.rotation = Quaternion.Slerp(f.Root.transform.rotation, Quaternion.LookRotation(look), dt * 12f);
                Animate(f, s, dt);
            }
            for (int i = 0; i < flags.Length; i++)
            {
                Sector sec = session.Sim.World.Sectors[i];
                int show = sec.Owner < 0 || !sec.Active ? 0 : sec.Owner + 1;
                for (int k = 0; k < 3; k++)
                {
                    if (flags[i][k].activeSelf != (k == show)) flags[i][k].SetActive(k == show);
                }
                // La bandera sube por el mástil según el control del sector.
                float lift = sec.Owner < 0 ? 0f : (1f - Mathf.Abs((float)sec.Control)) * -5f;
                flags[i][show].transform.localPosition = new Vector3(0f, lift, 0f);
            }
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                Effect e = effects[i];
                if (Time.time >= e.Until)
                {
                    Destroy(e.Item);
                    effects.RemoveAt(i);
                    continue;
                }
                if (e.Grow <= 0f) continue;
                float age = (Time.time - e.Born) / (e.Until - e.Born);
                e.Item.transform.localScale = e.Size * ((1f + age * e.Grow) * (1f - age * 0.3f));
                e.Item.transform.position += e.Drift * dt;
            }
        }

        /// <summary>Paso, carrera, agacharse, tumbarse y alzar el arma al disparar o apuntar.</summary>
        private void Animate(Figure f, Soldier s, float dt)
        {
            f.Crouch = Mathf.MoveTowards(f.Crouch, s.Crouched && !s.Prone ? 1f : 0f, dt * 5f);
            f.Prone = Mathf.MoveTowards(f.Prone, s.Prone ? 1f : 0f, dt * 3f);
            bool raised = s.Intent.Aim || session.Sim.Tick - s.LastShotTick < 40;
            f.Raise = Mathf.MoveTowards(f.Raise, raised ? 1f : 0f, dt * 6f);
            float speed = (float)s.Speed;
            bool running = speed > 4f;
            f.Stride += speed * dt * (running ? 2.6f : 3.2f);
            float amount = Mathf.Clamp01(speed / 3f) * (1f - f.Prone);
            float swing = Mathf.Sin(f.Stride) * (running ? 42f : 28f) * amount;
            float bendL = Mathf.Max(0f, -Mathf.Sin(f.Stride)) * 45f * amount;
            float bendR = Mathf.Max(0f, Mathf.Sin(f.Stride)) * 45f * amount;
            float kneel = f.Crouch;
            f.ThighL.localRotation = Quaternion.Euler(swing - kneel * 80f, 0f, 0f);
            f.ThighR.localRotation = Quaternion.Euler(-swing - kneel * 15f, 0f, 0f);
            f.ShinL.localRotation = Quaternion.Euler(bendL + kneel * 85f, 0f, 0f);
            f.ShinR.localRotation = Quaternion.Euler(bendR + kneel * 100f, 0f, 0f);
            float bob = Mathf.Abs(Mathf.Cos(f.Stride)) * 0.05f * amount;
            f.Hips.localPosition = new Vector3(0f, 0.95f - kneel * 0.42f + bob, 0f);
            float lean = running ? 14f : speed * 2f;
            f.Torso.localRotation = Quaternion.Euler(lean * (1f - f.Raise) + kneel * 8f, 0f, 0f);
            // Al correr, el arma cruzada sobre el pecho; al apuntar, al hombro.
            f.Weapon.localRotation = running ? Quaternion.Euler(-35f, -30f, 30f) : Quaternion.Euler((1f - f.Raise) * 18f, 0f, 0f);
            f.Weapon.localPosition = new Vector3(0.06f, 0.36f + f.Raise * 0.16f, 0.3f);
            // Tumbado: todo el cuerpo gira hacia delante sobre los pies.
            f.Pose.localRotation = Quaternion.Euler(f.Prone * 84f, 0f, 0f);
            f.Pose.localPosition = new Vector3(0f, f.Prone * 0.15f, -f.Prone * 1.05f);
        }

        // ---- efectos ----------------------------------------------------------

        private void OnEvent(GameEvent e)
        {
            if (root == null || session.Sim == null) return;
            if (e.Type == GameEvent.Shot) ShowShot(e);
            else if (e.Type == GameEvent.Death) ShowFallen(e);
            else if (e.Type == GameEvent.Hit) Puff(session.ToWorld(e.X, e.Y) + Vector3.up * 1.1f, new Color(0.45f, 0.12f, 0.1f), 0.12f, 0.25f, 2f);
        }

        private void ShowShot(GameEvent e)
        {
            if (effects.Count > 160) return;
            Soldier shooter = session.Sim.Soldiers[e.A];
            float muzzle = shooter.Prone ? 0.35f : shooter.Crouched ? 0.95f : 1.45f;
            Vector3 from = session.ToWorld(shooter.X, shooter.Y) + Vector3.up * muzzle;
            Vector3 to = session.ToWorld(e.X, e.Y) + Vector3.up;
            float length = Vector3.Distance(from, to);
            if (length < 2f) return;
            Vector3 direction = (to - from).normalized;
            Quaternion facing = Quaternion.LookRotation(direction);
            from += direction * 0.9f;
            // Trazador corto a mitad de recorrido: se ve la dirección sin una raya continua.
            float start = Mathf.Min(length * 0.3f, 8f);
            Flash(from + direction * (start + (length - start) * 0.5f), new Vector3(0.02f, 0.02f, (length - start) * 0.6f), facing, new Color(1f, 0.92f, 0.65f), 0.04f);
            Flash(from, new Vector3(0.18f, 0.18f, 0.35f), facing, new Color(1f, 0.82f, 0.4f), 0.05f);
            Puff(from + direction * 0.3f, new Color(0.75f, 0.73f, 0.68f), 0.25f, 0.7f, 2.5f);
            Puff(to - Vector3.up * 0.9f, new Color(0.68f, 0.6f, 0.46f), 0.3f, 0.5f, 3f);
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
            if (effects.Count > 200) return;
            Transform t = Part(Shapes.Ico, root.transform, position, Vector3.one * size, Paint(color));
            t.rotation = Quaternion.Euler(Rand(0f, 360f), Rand(0f, 360f), 0f);
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effects.Add(new Effect { Item = t.gameObject, Born = Time.time, Until = Time.time + seconds, Grow = grow, Size = Vector3.one * size, Drift = new Vector3(0.3f, 0.5f, 0.1f) });
        }

        /// <summary>Deja el cuerpo tendido boca arriba donde cayó. Se retiran los más antiguos.</summary>
        private void ShowFallen(GameEvent e)
        {
            Soldier s = session.Sim.Soldiers[e.A];
            Figure body = CreateFigure(s);
            body.Root.name = "Caído " + s.Id;
            body.Root.transform.position = session.ToWorld(e.X, e.Y);
            body.Root.transform.rotation = Quaternion.Euler(0f, e.A * 67f % 360f, 0f);
            body.Pose.localRotation = Quaternion.Euler(-86f, 0f, (e.A % 2 == 0 ? 1f : -1f) * 12f);
            body.Pose.localPosition = new Vector3(0f, 0.13f, 0.9f);
            body.ThighL.localRotation = Quaternion.Euler(0f, 0f, 8f);
            body.ThighR.localRotation = Quaternion.Euler(-12f, 0f, -10f);
            body.ShinR.localRotation = Quaternion.Euler(25f, 0f, 0f);
            body.Weapon.localPosition = new Vector3(0.5f, 0.1f, 0.2f);
            body.Weapon.localRotation = Quaternion.Euler(0f, 70f, 90f);
            foreach (Renderer r in body.Root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fallen.Add(body.Root);
            if (fallen.Count <= 50) return;
            Destroy(fallen[0]);
            fallen.RemoveAt(0);
        }

        public void HideForFirstPerson(int soldierId)
        {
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
