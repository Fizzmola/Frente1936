using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    public sealed partial class BattlefieldView
    {
        private readonly List<(Mesh Mesh, Material Surface)> mediterraneanMeshes
            = new List<(Mesh, Material)>();

        private bool DrawMediterraneanVillage()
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
                    if (reader.ReadInt32() != 0x31304D50) throw new InvalidDataException("Versión de malla de Pueblo Mediterráneo");
                    int materials = reader.ReadInt32();
                    for (int i = 0; i < materials; i++)
                    {
                        int vertexCount = reader.ReadInt32();
                        int indexCount = reader.ReadInt32();
                        int texture = reader.ReadInt32();
                        Material surface = new Material(Base());
                        surface.color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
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

            GameObject village = new GameObject("Pueblo Mediterráneo · casco");
            village.transform.SetParent(root.transform, false);
            foreach (var piece in mediterraneanMeshes)
            {
                GameObject batch = new GameObject(piece.Mesh.name);
                batch.transform.SetParent(village.transform, false);
                batch.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
                batch.AddComponent<MeshRenderer>().sharedMaterial = piece.Surface;
            }
            return true;
        }

        private void DrawMediterraneanStreets(World world)
        {
            Material path = Paint(new Color(0.52f, 0.44f, 0.33f));
            Material lane = Paint(new Color(0.63f, 0.56f, 0.45f));
            foreach (StreetSegment segment in world.Streets)
            {
                Mesh ribbon = Shapes.Ribbon(world, segment.Ax, segment.Ay, segment.Bx, segment.By, (float)segment.Width, 0.021f);
                Static(ribbon, Vector3.zero, Quaternion.identity, Vector3.one, segment.Kind == "path" ? path : lane);
            }
        }

        private static bool IsMediterraneanFootprint(Obstacle obstacle)
        {
            // Rectángulo reservado a las huellas importadas. Los elementos del campo quedan fuera.
            return obstacle.X0 >= 79 && obstacle.X1 <= 137 && obstacle.Y0 >= 69 && obstacle.Y1 <= 87;
        }
    }
}
