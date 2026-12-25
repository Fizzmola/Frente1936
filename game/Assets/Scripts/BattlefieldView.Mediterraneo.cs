using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    public sealed partial class BattlefieldView
    {
        private const float TerrainMargin = 420f;
        private const float MediterraneanTerrainStep = 4f;
        private readonly List<(Mesh Mesh, Material Surface)> mediterraneanMeshes
            = new List<(Mesh, Material)>();
        private readonly HashSet<(int X, int Y, int Width, int Depth)> mediterraneanFootprints
            = new HashSet<(int, int, int, int)>();
        private Material mediterraneanTerrain;
        private readonly List<(Mesh Mesh, Material Surface)> ruralMeshes = new List<(Mesh, Material)>();
        private readonly HashSet<(int X, int Y, int Width, int Depth)> ruralFootprints = new HashSet<(int, int, int, int)>();

        private bool DrawRuralLandscape(World world)
        {
            if (ruralMeshes.Count == 0)
            {
                TextAsset packed = Resources.Load<TextAsset>("PuebloMediterraneo/paisaje_rural");
                Shader shader = Resources.Load<Shader>("PuebloMediterraneo/PaisajeRural");
                if (packed == null || shader == null) return false;
                using (BinaryReader reader = new BinaryReader(new GZipStream(new MemoryStream(packed.bytes), CompressionMode.Decompress)))
                {
                    if (reader.ReadInt32() != 0x31305250) throw new InvalidDataException("Versión de malla de paisaje rural");
                    int footprints = reader.ReadInt32(), images = reader.ReadInt32(), groups = reader.ReadInt32();
                    for (int i = 0; i < footprints; i++)
                        ruralFootprints.Add((reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
                    if (!ruralFootprints.IsSubsetOf(world.Obstacles.Select(MediterraneanFootprint))) return false;

                    Texture2D[] textures = new Texture2D[images];
                    for (int i = 0; i < images; i++)
                        textures[i] = Resources.Load<Texture2D>("PuebloMediterraneo/paisaje_rural_" + i);
                    for (int group = 0; group < groups; group++)
                    {
                        int texture = reader.ReadInt32(), vertexCount = reader.ReadInt32(), indexCount = reader.ReadInt32();
                        Vector3[] positions = new Vector3[vertexCount];
                        Vector3[] normals = new Vector3[vertexCount];
                        Vector2[] uv = new Vector2[vertexCount];
                        Color[] colors = new Color[vertexCount];
                        for (int v = 0; v < vertexCount; v++)
                        {
                            Vector3 position = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            normals[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            uv[v] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                            colors[v] = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), 1f);
                            float x = reader.ReadSingle(), y = reader.ReadSingle();
                            position.y += x >= 0f && x <= world.Width && y >= 0f && y <= world.Height
                                ? (float)world.Ground(x, y)
                                : Shapes.TerrainHeight((float)world.Width, (float)world.Height, x, (float)world.Height - y, 7);
                            positions[v] = position;
                        }
                        int[] triangles = new int[indexCount];
                        for (int i = 0; i < triangles.Length; i++) triangles[i] = reader.ReadInt32();
                        Mesh mesh = new Mesh { name = "Paisaje rural " + group };
                        if (vertexCount > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        mesh.vertices = positions;
                        mesh.normals = normals;
                        mesh.uv = uv;
                        mesh.colors = colors;
                        mesh.triangles = triangles;
                        mesh.RecalculateBounds();
                        Material surface = new Material(shader);
                        if (texture >= 0) surface.mainTexture = textures[texture];
                        ruralMeshes.Add((mesh, surface));
                    }
                }
            }
            if (!ruralFootprints.IsSubsetOf(world.Obstacles.Select(MediterraneanFootprint))) return false;
            foreach (var piece in ruralMeshes) Static(piece.Mesh, Vector3.zero, Quaternion.identity, Vector3.one, piece.Surface);
            return true;
        }

        private bool DrawMediterraneanVillage(World world)
        {
            if (mediterraneanMeshes.Count == 0)
            {
                TextAsset packed = Resources.Load<TextAsset>("PuebloMediterraneo/casco");
                if (packed == null)
                {
                    Debug.LogWarning("Falta la escena visual de Pueblo Mediterráneo; se dibujan las huellas del escenario.");
                    return false;
                }

                // El exportador empaqueta vértices, normales y UV en coordenadas del escenario.
                using (BinaryReader reader = new BinaryReader(new GZipStream(new MemoryStream(packed.bytes), CompressionMode.Decompress)))
                {
                    if (reader.ReadInt32() != 0x32304D50) throw new InvalidDataException("Versión de malla de Pueblo Mediterráneo");
                    int materials = reader.ReadInt32();
                    int footprints = reader.ReadInt32();
                    for (int i = 0; i < footprints; i++)
                        mediterraneanFootprints.Add((reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32()));
                    for (int i = 0; i < materials; i++)
                    {
                        int vertexCount = reader.ReadInt32();
                        int indexCount = reader.ReadInt32();
                        int texture = reader.ReadInt32();
                        Material surface = new Material(Base());
                        surface.color = MediterraneanTone(i, new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
                        if (texture >= 0)
                            surface.mainTexture = Resources.Load<Texture2D>("PuebloMediterraneo/superficie" + texture);

                        Vector3[] vertices = new Vector3[vertexCount];
                        Vector3[] normals = new Vector3[vertexCount];
                        Vector2[] uv = new Vector2[vertexCount];
                        for (int v = 0; v < vertexCount; v++)
                        {
                            vertices[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            normals[v] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                            uv[v] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                        }
                        int[] triangles = new int[indexCount];
                        for (int index = 0; index < indexCount; index++) triangles[index] = reader.ReadInt32();

                        Mesh mesh = new Mesh { name = "Pueblo Mediterráneo " + i };
                        if (vertexCount > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                        mesh.vertices = vertices;
                        mesh.normals = normals;
                        mesh.uv = uv;
                        mesh.triangles = triangles;
                        mesh.RecalculateBounds();
                        mediterraneanMeshes.Add((mesh, surface));
                    }
                }
            }

            // Una partida guardada puede traer el trazado anterior. En ese caso se dibuja su propia geometría.
            if (!mediterraneanFootprints.IsSubsetOf(world.Obstacles.Select(MediterraneanFootprint))) return false;

            GameObject village = new GameObject("Pueblo Mediterráneo · casco");
            village.transform.SetParent(root.transform, false);
            foreach (var piece in mediterraneanMeshes)
            {
                GameObject batch = new GameObject(piece.Mesh.name);
                batch.transform.SetParent(village.transform, false);
                batch.AddComponent<MeshFilter>().sharedMesh = mapaSencillo && piece.Mesh.name.EndsWith(" 10") ? SueltaHojas(piece.Mesh, piece.Surface.color) : piece.Mesh;
                batch.AddComponent<MeshRenderer>().sharedMaterial = piece.Surface;
            }
            return true;
        }

        private void DrawMediterraneanStreets(World world)
        {
            Material path = De("tierra", new Color(0.52f, 0.44f, 0.33f));
            Material lane = De("tierra", new Color(0.63f, 0.56f, 0.45f));
            foreach (StreetSegment segment in world.Streets)
            {
                var strip = new StreetSegment(segment.Ax, segment.Ay, segment.Bx, segment.By, segment.Width, segment.Kind);
                Mesh ribbon = Shapes.Ribbon(world, strip, 0.058f,
                    (x, y) => Shapes.ReliefSurface(world, x, y, TerrainMargin, MediterraneanTerrainStep));
                Static(ribbon, Vector3.zero, Quaternion.identity, Vector3.one, segment.Kind == "path" ? path : lane);
            }
        }

        private void DrawMediterraneanWall(Obstacle wall)
        {
            Material rubble = De("mamposteria", new Color(0.52f, 0.49f, 0.42f));
            Material coping = De("mamposteria", new Color(0.63f, 0.59f, 0.49f));
            Slab(wall.X0, wall.Y0, wall.X1, wall.Y1, -0.07f, 1.85f, rubble);
            Slab(wall.X0 - 0.06, wall.Y0 - 0.06, wall.X1 + 0.06, wall.Y1 + 0.06, 1.85f, 2.01f, coping);
        }

        private bool IsMediterraneanFootprint(Obstacle obstacle)
        {
            return mediterraneanFootprints.Contains(MediterraneanFootprint(obstacle));
        }

        private static (int X, int Y, int Width, int Depth) MediterraneanFootprint(Obstacle obstacle)
        {
            return (Centimeters(obstacle.X0), Centimeters(obstacle.Y0),
                Centimeters(obstacle.X1 - obstacle.X0), Centimeters(obstacle.Y1 - obstacle.Y0));
        }

        private static int Centimeters(double meters)
        {
            return (int)System.Math.Round(meters * 100.0);
        }

        private Material MediterraneanGround(Mesh terrain, World world)
        {
            const float edge = 56f;
            float spanX = (float)world.Width + edge * 2f, spanY = (float)world.Height + edge * 2f;
            Vector3[] vertices = terrain.vertices;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                uv[i] = new Vector2((vertices[i].x + edge) / spanX, ((float)world.Height - vertices[i].z + edge) / spanY);
            terrain.uv = uv;
            if (mediterraneanTerrain != null) return mediterraneanTerrain;

            const int size = 768;
            Color[] pixels = new Color[size * size];
            Color grass = new Color(0.42f, 0.45f, 0.28f);
            Color earth = new Color(0.57f, 0.46f, 0.32f);
            Color dust = new Color(0.65f, 0.57f, 0.45f);
            Color field = new Color(0.39f, 0.30f, 0.21f);
            List<Dressing> fields = session.Scenario.Dresses.FindAll(d => d.Kind == "field");
            for (int row = 0; row < size; row++)
            for (int column = 0; column < size; column++)
            {
                float x = (column + 0.5f) * spanX / size - edge;
                float y = (row + 0.5f) * spanY / size - edge;
                float noise = Mathf.PerlinNoise(21f + x * 0.07f, 57f + y * 0.07f);
                float detail = Mathf.PerlinNoise(96f + x * 0.72f, 28f + y * 0.72f);
                float nearVillage = Mathf.Clamp01(1f - (Mathf.Abs(x - 108f) / 58f + Mathf.Abs(y - 60f) / 42f));
                Color tone = Color.Lerp(Color.Lerp(grass, earth, noise), dust, nearVillage * 0.68f);
                foreach (Dressing d in fields)
                {
                    if (x < d.X0 || x > d.X1 || y < d.Y0 || y > d.Y1) continue;
                    float furrow = 0.90f + 0.10f * Mathf.Cos(y * 6.3f);
                    tone = Color.Lerp(tone, field * furrow, 0.64f);
                    break;
                }
                tone *= 0.88f + detail * 0.23f;
                tone.a = 1f;
                pixels[row * size + column] = tone;
            }
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Pueblo Mediterráneo · tierra y parcelas";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels);
            texture.Apply(true);
            mediterraneanTerrain = new Material(Base());
            mediterraneanTerrain.mainTexture = texture;
            mediterraneanTerrain.color = Color.white;
            return mediterraneanTerrain;
        }
    }
}
